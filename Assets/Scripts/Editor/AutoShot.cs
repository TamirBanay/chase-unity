using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Opens the game, starts a run, saves game-view screenshots and quits, so the real look can be
    /// checked without anyone at the keyboard (the batch-mode renderer mixes up textures, so it can't be used).
    ///   Unity -projectPath . -executeMethod Chase.EditorTools.AutoShot.Run -shotPath Builds/shot.png
    /// Saves shot-menu.png, shot-run1.png, shot-run2.png and shot-run3.png next to the given path.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoShot
    {
        const string Key = "Chase.AutoShot.Path";
        const string BackgroundKey = "Chase.AutoShot.RunInBackground";

        static AutoShot()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(Key, ""))) return;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                var go = new GameObject("AutoShot");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<Runner>().path = SessionState.GetString(Key, "");
            };
        }

        public static void Run()
        {
            string path = Arg("-shotPath") ?? "Builds/shot.png";
            SessionState.SetString(Key, System.IO.Path.GetFullPath(path));
            // keep playing while the editor window is in the background (restored when done)
            SessionState.SetBool(BackgroundKey, PlayerSettings.runInBackground);
            PlayerSettings.runInBackground = true;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            EditorApplication.EnterPlaymode(); // the domain reloads; the static constructor picks up from here
        }

        class Runner : MonoBehaviour
        {
            public string path;

            IEnumerator Start()
            {
                yield return new WaitForSecondsRealtime(3f);
                Shot("menu");
                yield return new WaitForSecondsRealtime(1f);

                var gm = FindAnyObjectByType<GameManager>();
                gm?.GetType().GetMethod("StartRun", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);

                for (int i = 1; i <= 3; i++)
                {
                    yield return new WaitForSecondsRealtime(4f);
                    Shot("run" + i);
                }
                yield return new WaitForSecondsRealtime(1f);

                PlayerSettings.runInBackground = SessionState.GetBool(BackgroundKey, false);
                SessionState.EraseString(Key);
                EditorApplication.Exit(0);
            }

            void Shot(string tag)
            {
                string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path),
                    System.IO.Path.GetFileNameWithoutExtension(path) + "-" + tag + ".png");
                ScreenCapture.CaptureScreenshot(file);
                Debug.Log("AutoShot saved " + file);
            }
        }

        static string Arg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
