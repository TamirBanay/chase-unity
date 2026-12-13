using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Chase.EditorTools
{
    /// <summary>
    /// The game is played in landscape. Set the player orientation before every build so the
    /// phone's Info.plist / manifest only allows the two landscape orientations.
    /// </summary>
    public class LandscapeBuildSettings : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }
    }
}
