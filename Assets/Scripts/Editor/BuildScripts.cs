using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Command-line builds, so a build doesn't need the editor open:
    ///   Unity -batchmode -projectPath . -executeMethod Chase.EditorTools.BuildScripts.IOS -quit
    /// The iOS build appends to Builds/ (keeps Xcode changes), like choosing Append in the editor.
    /// </summary>
    public static class BuildScripts
    {
        [MenuItem("Chase/Build iOS (append)")]
        public static void IOS()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = "Builds",
                target = BuildTarget.iOS,
                options = System.IO.Directory.Exists("Builds/Unity-iPhone.xcodeproj")
                    ? BuildOptions.AcceptExternalModificationsToPlayer
                    : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"iOS build: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
