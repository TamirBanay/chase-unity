#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Chase.EditorTools
{
    /// <summary>
    /// New Xcode versions turn on User Script Sandboxing and the Module Verifier, which break
    /// Unity's il2cpp build script. Turn both off in every generated Xcode project.
    /// Also declare that the app uses no non-exempt encryption (only HTTPS), so App Store Connect
    /// doesn't ask the export-compliance question on every upload.
    /// </summary>
    public static class IosBuildFix
    {
        [PostProcessBuild(1000)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;

            string projPath = PBXProject.GetPBXProjectPath(path);
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);

            foreach (var guid in new[]
                     {
                         proj.ProjectGuid(), proj.GetUnityMainTargetGuid(),
                         proj.GetUnityFrameworkTargetGuid(), proj.TargetGuidByName("GameAssembly")
                     })
            {
                if (string.IsNullOrEmpty(guid)) continue;
                proj.SetBuildProperty(guid, "ENABLE_USER_SCRIPT_SANDBOXING", "NO");
                proj.SetBuildProperty(guid, "ENABLE_MODULE_VERIFIER", "NO");
                proj.SetBuildProperty(guid, "IPHONEOS_DEPLOYMENT_TARGET", "15.0"); // current Xcode rejects < 15
            }

            proj.WriteToFile(projPath);

            string plistPath = System.IO.Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
