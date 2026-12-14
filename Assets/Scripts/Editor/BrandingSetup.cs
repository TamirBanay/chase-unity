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
        static readonly Color Background = new Color(.047f, .067f, .114f); // #0c111d, the bottom of the icon

        static BrandingSetup() => EditorApplication.delayCall += Apply;

        [MenuItem("Chase/Apply Icon and Splash")]
        static void Apply()
        {
            var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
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

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
            if (tex == null) return;

            var current = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (current.Length == 0 || current[0] != tex)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);

            // Splash: the icon on a dark background, without the Unity logo.
            if (sprite != null && (PlayerSettings.SplashScreen.logos.Length != 1 || PlayerSettings.SplashScreen.logos[0].logo != sprite))
            {
                PlayerSettings.SplashScreen.show = true;
                PlayerSettings.SplashScreen.showUnityLogo = false;
                PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
                PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
                PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
                PlayerSettings.SplashScreen.backgroundColor = Background;
                PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(1.6f, sprite) };
                PlayerSettings.SplashScreen.overlayOpacity = 0f;
                AssetDatabase.SaveAssets();
                Debug.Log("Chase: app icon and splash screen set.");
            }
        }
    }
}
