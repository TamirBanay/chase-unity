using System.Collections;
using System.Collections.Generic;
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
    /// With -gifPath also records a few seconds of the run into an animated GIF; -shotGap sets the seconds between run shots (default 4).
    /// </summary>
    [InitializeOnLoad]
    public static class AutoShot
    {
        const string Key = "Chase.AutoShot.Path";
        const string GifKey = "Chase.AutoShot.Gif";
        const string BackgroundKey = "Chase.AutoShot.RunInBackground";

        static AutoShot()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(Key, ""))) return;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                var go = new GameObject("AutoShot");
                Object.DontDestroyOnLoad(go);
                var runner = go.AddComponent<Runner>();
                runner.path = SessionState.GetString(Key, "");
                runner.gifPath = SessionState.GetString(GifKey, "");
            };
        }

        public static void Run()
        {
            string path = Arg("-shotPath") ?? "Builds/shot.png";
            SessionState.SetString(Key, System.IO.Path.GetFullPath(path));
            string gif = Arg("-gifPath");
            SessionState.SetString(GifKey, gif == null ? "" : System.IO.Path.GetFullPath(gif));
            // keep playing while the editor window is in the background (restored when done)
            SessionState.SetBool(BackgroundKey, PlayerSettings.runInBackground);
            PlayerSettings.runInBackground = true;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            EditorApplication.EnterPlaymode(); // the domain reloads; the static constructor picks up from here
        }

        class Runner : MonoBehaviour
        {
            public string path, gifPath;
            bool recording;

            const int GifWidth = 480, GifFrames = 70, GifDelay = 8; // 70 frames, 0.08 s each: about 5.6 seconds

            IEnumerator Start()
            {
                yield return new WaitForSecondsRealtime(3f);
                Shot("menu");
                yield return new WaitForSecondsRealtime(1f);

                var gm = FindAnyObjectByType<GameManager>();
                gm?.GetType().GetMethod("StartRun", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);
                if (!string.IsNullOrEmpty(gifPath)) StartCoroutine(Record());

                float gap = float.TryParse(Arg("-shotGap"), out var g) ? g : 4f;
                for (int i = 1; i <= 3; i++)
                {
                    yield return new WaitForSecondsRealtime(gap);
                    Shot("run" + i);
                }
                yield return new WaitForSecondsRealtime(1f);
                while (recording) yield return null;

                PlayerSettings.runInBackground = SessionState.GetBool(BackgroundKey, false);
                SessionState.EraseString(Key);
                EditorApplication.Exit(0);
            }

            IEnumerator Record()
            {
                recording = true;
                yield return new WaitForSecondsRealtime(4.5f); // let the police arrive first
                var frames = new List<Color32[]>();
                int w = 0, h = 0;
                float next = Time.realtimeSinceStartup;
                while (frames.Count < GifFrames)
                {
                    yield return new WaitForEndOfFrame();
                    if (Time.realtimeSinceStartup < next) continue;
                    next += GifDelay / 100f;
                    var shot = ScreenCapture.CaptureScreenshotAsTexture();
                    w = GifWidth;
                    h = Mathf.RoundToInt(shot.height * (float)GifWidth / shot.width);
                    frames.Add(Shrink(shot.GetPixels32(), shot.width, shot.height, w, h));
                    Destroy(shot);
                }
                GifWriter.Write(gifPath, frames, w, h, GifDelay);
                Debug.Log("AutoShot saved " + gifPath);
                recording = false;
            }

            /// <summary>Box-filter downscale: each output pixel is the average of the source pixels it covers.</summary>
            static Color32[] Shrink(Color32[] src, int sw, int sh, int dw, int dh)
            {
                var dst = new Color32[dw * dh];
                for (int y = 0; y < dh; y++)
                {
                    int y0 = y * sh / dh, y1 = Mathf.Max(y0 + 1, (y + 1) * sh / dh);
                    for (int x = 0; x < dw; x++)
                    {
                        int x0 = x * sw / dw, x1 = Mathf.Max(x0 + 1, (x + 1) * sw / dw);
                        int r = 0, g = 0, b = 0, n = 0;
                        for (int yy = y0; yy < y1; yy++)
                            for (int xx = x0; xx < x1; xx++)
                            {
                                var c = src[yy * sw + xx];
                                r += c.r; g += c.g; b += c.b; n++;
                            }
                        dst[y * dw + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                    }
                }
                return dst;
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
