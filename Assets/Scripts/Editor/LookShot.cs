using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Takes the same pictures of the game every time, to compare the graphics before and after a change:
    /// the same seed, start and frame count in clear weather, rain and night, plus the menu.
    ///   Unity -projectPath . -buildTarget iOS -executeMethod Chase.EditorTools.LookShot.Run -shotDir Builds/look
    /// Needs a window (the batch-mode renderer mixes up textures).
    /// </summary>
    [InitializeOnLoad]
    public static class LookShot
    {
        const string Key = "Chase.LookShot.Dir";

        static LookShot()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(Key, ""))) return;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                var go = new GameObject("LookShot");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<Runner>().dir = SessionState.GetString(Key, "");
            };
        }

        public static void Run()
        {
            string dir = "Builds/look";
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-shotDir") dir = args[i + 1];
            SessionState.SetInt(Key + ".View", int.TryParse(System.Environment.GetEnvironmentVariable("CHASE_VIEW"), out int view) ? view : (int)CameraFollow.View);
            dir = System.IO.Path.GetFullPath(dir);
            System.IO.Directory.CreateDirectory(dir);
            SessionState.SetString(Key, dir);
            Application.runInBackground = true;
            QualitySettings.SetQualityLevel(0); // the phones' quality level
            PlayModeWindow.SetCustomRenderingResolution(1920, 886, "Phone held sideways");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            EditorApplication.EnterPlaymode(); // the domain reloads; the static constructor picks up from here
        }

        class Runner : MonoBehaviour
        {
            public string dir;
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            IEnumerator Start()
            {
                Application.runInBackground = true;
                CameraFollow.View = (CameraFollow.CameraView)SessionState.GetInt(Key + ".View", (int)CameraFollow.View);
                Time.captureFramerate = 30; // a fixed step per frame, so every run plays out the same
                yield return Frames(60);
                yield return Shot("menu");

                var gm = FindAnyObjectByType<GameManager>();
                var t = typeof(GameManager);
                var save = t.GetField("save", Any).GetValue(gm);
                save.GetType().GetField("tutorialSeen", Any)?.SetValue(save, 99);
                var player = (PlayerCar)t.GetField("player", Any).GetValue(gm);
                var ui = (UIManager)t.GetField("ui", Any).GetValue(gm);
                var heat = (Heat)t.GetField("heat", Any).GetValue(gm);
                foreach (WeatherKind kind in System.Enum.GetValues(typeof(WeatherKind)))
                {
                    Random.InitState(7);
                    t.GetMethod("StartRun", Any).Invoke(gm, null);
                    Weather.Apply(kind, player.transform);
                    ui.SetRain(kind == WeatherKind.Rain);
                    Random.InitState(7);
                    for (int i = 0; i < Cfg.MaxStars - 1; i++) heat.AddStar();
                    for (int shot = 1; shot <= 3; shot++)
                    {
                        for (int f = 0; f < 120; f++) { player.hearts = 3; yield return null; } // never busted
                        yield return Shot(kind.ToString().ToLower() + shot);
                    }
                }
                SessionState.EraseString(Key);
                EditorApplication.Exit(0);
            }

            static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

            IEnumerator Shot(string tag)
            {
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, tag + ".png"), tex.EncodeToPNG());
                Destroy(tex);
                Debug.Log("LookShot saved " + tag);
            }
        }
    }
}
