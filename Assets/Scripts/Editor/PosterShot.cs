using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Stages the opening picture and the app icon (Assets/Branding) in the game's own city: your car coming at the camera in the rain
    /// with the police behind it. Needs a window.
    ///   Unity -projectPath . -buildTarget iOS -executeMethod Chase.EditorTools.PosterShot.Run -shotDir Builds/poster
    /// </summary>
    [InitializeOnLoad]
    public static class PosterShot
    {
        const string Key = "Chase.PosterShot.Dir";

        static PosterShot()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(Key, ""))) return;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode) new GameObject("PosterShot").AddComponent<Runner>().dir = SessionState.GetString(Key, "");
            };
        }

        public static void Run()
        {
            string dir = "Builds/poster";
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-shotDir") dir = args[i + 1];
            dir = System.IO.Path.GetFullPath(dir);
            System.IO.Directory.CreateDirectory(dir);
            SessionState.SetString(Key, dir);
            Application.runInBackground = true;
            QualitySettings.SetQualityLevel(0);
            PlayModeWindow.SetCustomRenderingResolution(2400, 1200, "Poster");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            EditorApplication.EnterPlaymode();
        }

        class Runner : MonoBehaviour
        {
            public string dir;
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            Vector3 street;

            Transform Place(CarParts parts, float x, float z, float yaw)
            {
                parts.model.SetParent(null);
                parts.model.position = street + new Vector3(x, 0f, z);
                parts.model.rotation = Quaternion.Euler(0f, 180f + yaw, 0f); // towards the camera, which looks up the street
                return parts.model;
            }

            void Lamp(Vector3 at, Color c, float power, float range)
            {
                var l = new GameObject("Lamp").AddComponent<Light>();
                l.type = LightType.Point; l.color = c; l.intensity = power; l.range = range;
                l.transform.position = street + at;
            }

            void Cop(CopKind kind, float x, float z, float yaw, bool flip)
            {
                var parts = CarModel.Build(transform, Color.white, true, kind);
                Place(parts, x, z, yaw);
                parts.red.sharedMaterial = CarModel.LightMat(CarModel.RedOn, CarModel.RedOff, true);
                parts.blue.sharedMaterial = CarModel.LightMat(CarModel.BlueOn, CarModel.BlueOff, true);
                Lamp(new Vector3(x + (flip ? 1f : -1f), 1.9f, z - 1.6f), new Color(1f, .08f, .06f), 14f, 9f);
                Lamp(new Vector3(x - (flip ? 1f : -1f), 1.9f, z - 1.6f), new Color(.08f, .25f, 1f), 18f, 9f);
                foreach (float s in new[] { -.42f, .42f })
                    Prims.SoftFlat(null, street + new Vector3(x + s, .06f, z - 5f), new Vector2(2.6f, 7f), Prims.SoftMat(new Color(1f, .92f, .75f, .5f), Prims.SoftShape.Disc, true));
            }

            IEnumerator Start()
            {
                Time.captureFramerate = 30;
                for (int i = 0; i < 40; i++) yield return null;
                var gm = FindAnyObjectByType<GameManager>();
                var player = (PlayerCar)typeof(GameManager).GetField("player", Any).GetValue(gm);
                var ui = FindAnyObjectByType<UIManager>();
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
                gm.enabled = false;
                player.gameObject.SetActive(false);
                var cam = Camera.main;
                cam.GetComponent<CameraFollow>().enabled = false;
                Shader.SetGlobalVector("_ChaseCar", Vector4.zero);
                Weather.Apply(WeatherKind.Rain, player.transform);
                const float C = Cfg.Cell;
                street = new Vector3(Mathf.Round(player.transform.position.x / C) * C, 0f, Mathf.Floor(player.transform.position.z / C) * C + C * .32f);
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) // nothing else on this stretch of road
                    if (r.bounds.size.magnitude < 14f && r.bounds.max.y < 6f && Mathf.Abs(r.bounds.center.x - street.x) < 3.6f
                        && r.bounds.center.z > street.z - 14f && r.bounds.center.z < street.z + 40f) r.enabled = false;

                Place(CarModel.Build(transform, new Color(.62f, .04f, .04f), false), 0f, 0f, -9f);
                foreach (float s in new[] { -.45f, .45f })
                    Prims.SoftFlat(null, street + new Vector3(s, .06f, -5.4f), new Vector2(3f, 8f), Prims.SoftMat(new Color(1.2f, 1.05f, .8f, .6f), Prims.SoftShape.Disc, true));
                Lamp(new Vector3(-2.6f, 2.2f, -4.4f), new Color(1f, .85f, .68f), 5f, 9f);
                Cop(CopKind.Car, -2.3f, 4.2f, 6f, false);
                Cop(CopKind.Car, 2.3f, 5.2f, -7f, true);
                Cop(CopKind.Swat, -.1f, 10f, 0f, false);

                var shots = new (Vector3 from, Vector3 at, float fov)[]
                {
                    (new Vector3(-.5f, .8f, -5.6f), new Vector3(.05f, 1.25f, 3f), 46f),
                    (new Vector3(.7f, .5f, -5f), new Vector3(0f, 1.3f, 3f), 50f),
                    // the app icon is cut from the middle square of these
                    (new Vector3(-.9f, .75f, -5.2f), new Vector3(.02f, .85f, 0f), 34f),
                    (new Vector3(-.25f, .6f, -5.4f), new Vector3(0f, .9f, 0f), 34f),
                    (new Vector3(-1.3f, 1.25f, -5.4f), new Vector3(.05f, .8f, 0f), 34f),
                };
                for (int k = 0; k < shots.Length; k++)
                {
                    cam.transform.position = street + shots[k].from;
                    cam.transform.LookAt(street + shots[k].at);
                    cam.transform.Rotate(0f, 0f, k == 0 ? -2f : 2f);
                    cam.fieldOfView = shots[k].fov;
                    for (int i = 0; i < 8; i++) yield return null;
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    System.IO.File.WriteAllBytes($"{dir}/poster{k}.png", tex.EncodeToPNG());
                    Debug.Log("LookShot saved poster" + k);
                }
                SessionState.EraseString(Key);
                EditorApplication.Exit(0);
            }
        }
    }
}
