using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Sets the app icon and the start-up splash from Assets/Branding/AppIcon.png, once, when the editor loads scripts.
    /// The icon was drawn by a script (no art files needed).
    /// </summary>
    [InitializeOnLoad]
    class BrandingSetup : UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report) => Apply(); // also right before every build

        const string IconPath = "Assets/Branding/AppIcon.png";
        const string AdaptivePath = "Assets/Branding/AppIconAndroid.png"; // the icon at two thirds, its surroundings blurred
        const string SplashPath = "Assets/Branding/Splash.png"; // the icon art turned sideways, for the landscape screen
        // A see-through logo: Unity shows the splash only as long as its logos, so this keeps the art on screen.
        const string TimerPath = "Assets/Branding/SplashTimer.png";
        const float SplashSeconds = 2f;
        static readonly Color Background = new Color(.047f, .067f, .114f); // #0c111d, the bottom of the icon

        static BrandingSetup() => EditorApplication.delayCall += Apply;

        static void ImportAsSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                || importer.alphaSource != TextureImporterAlphaSource.None)
            {
                importer.textureType = TextureImporterType.Sprite; // a sprite works both as icon and as splash logo
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaSource = TextureImporterAlphaSource.None; // iOS icons must not have transparency
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        [MenuItem("Chase/Apply Icon and Splash")]
        static void Apply()
        {
            ImportAsSprite(IconPath);
            ImportAsSprite(SplashPath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
            if (tex == null) return;

            var current = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (current.Length == 0 || current[0] != tex)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);

            // Android cuts its own shape out of a picture with a wide margin, and slides an (empty) layer over it.
            ImportAsSprite(AdaptivePath);
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptivePath);
            var front = AssetDatabase.LoadAssetAtPath<Texture2D>(TimerPath);
            var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (back != null && front != null && icons.Length > 0 && icons[0].GetTexture(0) != back)
            {
                foreach (var icon in icons) icon.SetTextures(back, front);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
                AssetDatabase.SaveAssets();
            }

            // Splash: the art fills the whole screen (cropped to the road band), no logo on top.
            var splash = AssetDatabase.LoadAssetAtPath<Sprite>(SplashPath);
            var timer = AssetDatabase.LoadAssetAtPath<Sprite>(TimerPath);
            var logos = PlayerSettings.SplashScreen.logos;
            if (splash != null && timer != null && (PlayerSettings.SplashScreen.background != splash
                || logos.Length != 1 || logos[0].logo != timer || logos[0].duration != SplashSeconds
                || PlayerSettings.SplashScreen.blurBackgroundImage))
            {
                PlayerSettings.SplashScreen.show = true;
                PlayerSettings.SplashScreen.showUnityLogo = false;
                PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
                PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
                PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
                PlayerSettings.SplashScreen.backgroundColor = Background;
                PlayerSettings.SplashScreen.background = splash;         // landscape and default
                PlayerSettings.SplashScreen.backgroundPortrait = splash;
                PlayerSettings.SplashScreen.blurBackgroundImage = false;
                PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(SplashSeconds, timer) };
                PlayerSettings.SplashScreen.overlayOpacity = 0f;
                AssetDatabase.SaveAssets();
                Debug.Log("Chase: app icon and full-screen splash set.");
            }
        }
    }
}
