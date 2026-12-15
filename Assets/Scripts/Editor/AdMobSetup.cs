using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Turns real AdMob ads on: writes the app ids from AdConfig into the Google Mobile Ads settings
    /// and adds the CHASE_ADMOB define for iOS and Android. Run once after installing the plugin:
    ///   Unity -batchmode -projectPath . -executeMethod Chase.EditorTools.AdMobSetup.Enable -quit
    /// </summary>
    public static class AdMobSetup
    {
        const string Define = "CHASE_ADMOB";
        const string IOSAppId = "ca-app-pub-8519040473391587~1898128222";      // Chase iOS, see AdConfig
        const string AndroidAppId = "ca-app-pub-8519040473391587~3994129324";  // Chase Android, see AdConfig

        [MenuItem("Chase/Enable AdMob")]
        public static void Enable()
        {
            // the plugin's settings class is internal, so it is reached by name
            var type = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            if (type == null) { Debug.LogError("Google Mobile Ads plugin not found: install com.google.ads.mobile first."); return; }
            var settings = (ScriptableObject)type.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.NonPublic)
                                                 .Invoke(null, null);
            var so = new SerializedObject(settings);
            so.FindProperty("adMobIOSAppId").stringValue = IOSAppId;
            so.FindProperty("adMobAndroidAppId").stringValue = AndroidAppId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);

            foreach (var target in new[] { NamedBuildTarget.iOS, NamedBuildTarget.Android })
            {
                var defines = PlayerSettings.GetScriptingDefineSymbols(target);
                if (!(";" + defines + ";").Contains(";" + Define + ";"))
                    PlayerSettings.SetScriptingDefineSymbols(target, string.IsNullOrEmpty(defines) ? Define : defines + ";" + Define);
            }
            // the Google SDK and current Xcode need iOS 15 or newer
            if (new Version(PlayerSettings.iOS.targetOSVersionString) < new Version(15, 0))
                PlayerSettings.iOS.targetOSVersionString = "15.0";

            AssetDatabase.SaveAssets();
            Debug.Log("AdMob enabled with the Chase app ids.");
        }
    }
}
