using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Opens the game, starts a run, saves game-view screenshots and quits. For checking the real look
    /// without anyone at the keyboard (the background batch-mode renderer mixes up textures).
    ///   Unity -projectPath . -executeMethod Chase.EditorTools.AutoShot.Run -shotPath Builds/shot.png
    /// Saves shot-menu.png, shot-run1.png and shot-run2.png next to the given path.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoShot
    {
        const string Key = "Chase.AutoShot.Path";
        static double startedAt;
        static int step;

        static AutoShot()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(Key, ""))) return;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            string path = Arg("-shotPath") ?? "Builds/shot.png";
            SessionState.SetString(Key, System.IO.Path.GetFullPath(path));
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            EditorApplication.EnterPlaymode(); // the domain reloads; the static constructor picks up from here
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            if (startedAt == 0) startedAt = EditorApplication.timeSinceStartup;
            double t = EditorApplication.timeSinceStartup - startedAt;
            string path = SessionState.GetString(Key, "");

            if (step == 0 && t > 4) { Shot(path, "menu"); step++; }
            else if (step == 1 && t > 5)
            {
                // press DRIVE
                var gm = Object.FindAnyObjectByType<GameManager>();
                gm?.GetType().GetMethod("StartRun", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);
                step++;
            }
            else if (step == 2 && t > 9) { Shot(path, "run1"); step++; }
            else if (step == 3 && t > 14) { Shot(path, "run2"); step++; }
            else if (step == 4 && t > 16)
            {
                SessionState.EraseString(Key);
                EditorApplication.update -= Tick;
                EditorApplication.Exit(0);
            }
        }

        static void Shot(string path, string tag)
        {
            string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path),
                System.IO.Path.GetFileNameWithoutExtension(path) + "-" + tag + ".png");
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log("AutoShot saved " + file);
        }

        static string Arg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
