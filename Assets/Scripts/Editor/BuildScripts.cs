using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Command-line builds, so a build doesn't need the editor open:
    ///   Unity -batchmode -projectPath . -executeMethod Chase.EditorTools.BuildScripts.IOS -quit
    ///   Unity -batchmode -projectPath . -executeMethod Chase.EditorTools.BuildScripts.AndroidApk -quit
    /// The iOS build appends to Builds/ (keeps Xcode changes), like choosing Append in the editor.
    /// Android builds go to Builds-Android/: an .apk to test on a phone or emulator, an .aab for Google Play.
    /// Only the store builds (AndroidBundle, IOSStore) can define CHASE_REAL_ADS, and only while StoreBuildsUseRealAds
    /// is true; every other build shows Google's test ads.
    /// </summary>
    public static class BuildScripts
    {
        const string RealAds = "CHASE_REAL_ADS";

        /// <summary>
        /// THE SWITCH FOR REAL ADS. false: the store builds (Google Play AAB, App Store) show Google's test ads too, so the
        /// closed-test testers see where the ads go and how CONTINUE and x2 COINS work, with no earnings and no risk to the
        /// AdMob account. Set it to true when the game goes public, and the store builds use the real Chase ad units again.
        /// </summary>
        public const bool StoreBuildsUseRealAds = false;

        static string[] StoreDefines(bool store) => store && StoreBuildsUseRealAds ? new[] { RealAds } : null;

        [MenuItem("Chase/Build iOS (append)")]
        public static void IOS() => BuildIOS("Builds", false, false);

        /// <summary>App Store build: real ads when StoreBuildsUseRealAds is on, its own Xcode project in Builds-AppStore. Archive it with tools/ios-archive.sh.</summary>
        [MenuItem("Chase/Build iOS for the App Store")]
        public static void IOSStore() => BuildIOS("Builds-AppStore", true, false);

        /// <summary>Build for the iOS Simulator (store screenshots), in Builds-Sim.</summary>
        [MenuItem("Chase/Build iOS Simulator")]
        public static void IOSSimulator() => BuildIOS("Builds-Sim", false, true);

        static void BuildIOS(string folder, bool store, bool simulator)
        {
            var savedSdk = PlayerSettings.iOS.sdkVersion;
            PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
            var savedSimArch = PlayerSettings.iOS.simulatorSdkArchitecture;
            if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64; // Apple Silicon Macs
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = folder,
                target = BuildTarget.iOS,
                options = System.IO.Directory.Exists(folder + "/Unity-iPhone.xcodeproj")
                    ? BuildOptions.AcceptExternalModificationsToPlayer
                    : BuildOptions.None,
                extraScriptingDefines = StoreDefines(store),
            };
            var report = BuildPipeline.BuildPlayer(options);
            PlayerSettings.iOS.sdkVersion = savedSdk;
            PlayerSettings.iOS.simulatorSdkArchitecture = savedSimArch;
            Debug.Log($"iOS build ({folder}{(store && StoreBuildsUseRealAds ? ", real ads" : ", test ads")}): {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        const string AndroidId = "com.tamirbanay.chase";

        [MenuItem("Chase/Build Android APK (test)")]
        public static void AndroidApk() => Android(false);

        [MenuItem("Chase/Build Android AAB (Google Play)")]
        public static void AndroidBundle() => Android(true);

        static void Android(bool bundle)
        {
            // Google Play needs 64-bit ARM, built with IL2CPP; the Google ads SDK needs Android 7 (API 24) or newer
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AndroidId);
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            if ((int)PlayerSettings.Android.minSdkVersion < 24) PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            EditorUserBuildSettings.buildAppBundle = bundle;
            int savedVersionCode = PlayerSettings.Android.bundleVersionCode;
            if (bundle)
            {
                if (!UseUploadKey()) { if (Application.isBatchMode) EditorApplication.Exit(1); return; }
                // every upload to Google Play needs a higher version code: minutes since 2026 always grow
                PlayerSettings.Android.bundleVersionCode = (int)((System.DateTime.UtcNow - new System.DateTime(2026, 1, 1)).TotalMinutes);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = "Builds-Android/Chase." + (bundle ? "aab" : "apk"),
                target = BuildTarget.Android,
                extraScriptingDefines = StoreDefines(bundle),
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"Android build: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalTime}, {options.locationPathName}"
                      + (bundle ? $", version code {PlayerSettings.Android.bundleVersionCode}, {(StoreBuildsUseRealAds ? "real" : "test")} ads" : ""));
            if (bundle)
            {
                // keep the key's path and the version code out of ProjectSettings, which is committed
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.bundleVersionCode = savedVersionCode;
            }
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// Signs with the Google Play upload key. The key and its passwords never live in the repo: they are read
        /// from ~/.chase-signing/keystore.properties (keystore=, alias=, storePassword=, keyPassword=).
        /// Lose this key and you must ask Google Play support to reset it, so keep a backup.
        /// </summary>
        static bool UseUploadKey()
        {
            string file = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                                                 ".chase-signing", "keystore.properties");
            if (!System.IO.File.Exists(file)) { Debug.LogError("No upload key: " + file + " is missing."); return false; }
            var props = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var line in System.IO.File.ReadAllLines(file))
            {
                int eq = line.IndexOf('=');
                if (eq > 0) props[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            foreach (var key in new[] { "keystore", "alias", "storePassword", "keyPassword" })
                if (!props.ContainsKey(key)) { Debug.LogError("Upload key settings miss " + key); return false; }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = props["keystore"];
            PlayerSettings.Android.keystorePass = props["storePassword"];
            PlayerSettings.Android.keyaliasName = props["alias"];
            PlayerSettings.Android.keyaliasPass = props["keyPassword"];
            return true;
        }
    }
}
