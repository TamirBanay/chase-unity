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
    /// Only the store builds (AndroidBundle, IOSStore) define CHASE_REAL_ADS; every other build shows Google's test ads.
    /// </summary>
    public static class BuildScripts
    {
        const string RealAds = "CHASE_REAL_ADS";

        [MenuItem("Chase/Build iOS (append)")]
        public static void IOS() => BuildIOS(false);

        [MenuItem("Chase/Build iOS for the App Store (real ads)")]
        public static void IOSStore() => BuildIOS(true);

        static void BuildIOS(bool store)
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = "Builds",
                target = BuildTarget.iOS,
                options = System.IO.Directory.Exists("Builds/Unity-iPhone.xcodeproj")
                    ? BuildOptions.AcceptExternalModificationsToPlayer
                    : BuildOptions.None,
                extraScriptingDefines = store ? new[] { RealAds } : null,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"iOS build{(store ? " (store, real ads)" : "")}: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalTime}");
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

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = "Builds-Android/Chase." + (bundle ? "aab" : "apk"),
                target = BuildTarget.Android,
                extraScriptingDefines = bundle ? new[] { RealAds } : null,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"Android build: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalTime}, {options.locationPathName}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
