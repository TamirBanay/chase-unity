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
            bool store = System.Environment.GetEnvironmentVariable("CHASE_STORE") == "1";
            SessionState.SetBool(Key + ".Store", store);
            bool tablet = System.Environment.GetEnvironmentVariable("CHASE_TABLET") == "1";
            if (store && tablet) PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Store page, tablet"); // tablets: exactly 16:9
            else if (store) PlayModeWindow.SetCustomRenderingResolution(2160, 1080, "Store page"); // Google allows 2:1 at most
            else PlayModeWindow.SetCustomRenderingResolution(1920, 886, "Phone held sideways");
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
                var screens = FindAnyObjectByType<UIManager>();
                foreach (var name in new[] { "whatsNew", "credits", "menu" })
                {
                    typeof(UIManager).GetMethod("Show", Any, null, new[] { typeof(GameObject) }, null).Invoke(screens, new[] { typeof(UIManager).GetField(name, Any).GetValue(screens) });
                    yield return Frames(3);
                    yield return Shot("screen-" + name);
                }

                var gm = FindAnyObjectByType<GameManager>();
                var t = typeof(GameManager);
                var save = t.GetField("save", Any).GetValue(gm);
                save.GetType().GetField("tutorialSeen", Any)?.SetValue(save, 99);
                var player = (PlayerCar)t.GetField("player", Any).GetValue(gm);
                var ui = (UIManager)t.GetField("ui", Any).GetValue(gm);
                var heat = (Heat)t.GetField("heat", Any).GetValue(gm);
                if (SessionState.GetBool(Key + ".Store", false))
                {
                    yield return StoreRuns(gm, player, ui, heat);
                    SessionState.EraseString(Key);
                    EditorApplication.Exit(0);
                    yield break;
                }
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
                // every car from close up, front and back
                var cam = Camera.main;
                cam.GetComponent<CameraFollow>().enabled = false;
                gm.enabled = false;
                player.gameObject.SetActive(false);
                var show = new GameObject("Show").transform;
                float street = Mathf.Round(player.transform.position.x / Cfg.Cell) * Cfg.Cell;
                show.position = new Vector3(street, 0f, (Mathf.Floor(player.transform.position.z / Cfg.Cell) + .5f) * Cfg.Cell);
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) // clear the spot
                    if (r.bounds.size.magnitude < 14f && r.bounds.max.y < 6f && Vector3.Distance(r.bounds.center, show.position) < 9f) r.enabled = false;
                var cars = new (string name, System.Func<CarParts> build)[]
                {
                    ("police", () => CarModel.Build(show, Color.white, true)), ("swat", () => CarModel.Build(show, Color.white, true, CopKind.Swat)),
                    ("boss", () => CarModel.Build(show, Color.white, true, CopKind.Boss)), ("sedan", () => CarModel.Build(show, Cars.All[0].Color, false)),
                    ("sport", () => CarModel.Build(show, Cars.All[1].Color, false, CopKind.Car, "sport")), ("van", () => CarModel.Build(show, Cars.All[2].Color, false, CopKind.Car, "van")),
                    ("taxi", () => CarModel.Build(show, Cars.All[3].Color, false, CopKind.Car, "turbo")),
                };
                // a tree between the camera and the car: its leaves must dissolve
                player.gameObject.SetActive(true);
                player.pos = new Vector2(show.position.x, show.position.z);
                player.transform.position = show.position;
                Shader.SetGlobalVector("_ChaseCar", new Vector4(show.position.x, .7f, show.position.z, 1f));
                var tree = new GameObject("Tree").transform;
                typeof(CityBuilder).GetMethod("Tree", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { tree, show.position + new Vector3(.4f, 0f, -3.4f), 3.2f, 3 });
                cam.transform.position = show.position + new Vector3(0f, 3.3f, -7.4f);
                cam.transform.LookAt(show.position + new Vector3(0f, .1f, 6.5f));
                yield return Frames(4);
                yield return Shot("tree");
                Destroy(tree.gameObject);
                player.gameObject.SetActive(false);

                foreach (var (name, build) in cars)
                {
                    var car = build();
                    if (car.red) { car.red.sharedMaterial = CarModel.LightMat(CarModel.RedOn, CarModel.RedOff, true); car.blue.sharedMaterial = CarModel.LightMat(CarModel.BlueOn, CarModel.BlueOff, true); }
                    foreach (var (side, from) in new[] { ("front", new Vector3(2.4f, 1.3f, 4f)), ("back", new Vector3(-1.6f, 1.5f, -4f)) })
                    {
                        cam.transform.position = show.position + from;
                        cam.transform.LookAt(show.position + Vector3.up * .5f);
                        yield return Frames(4);
                        yield return Shot("car-" + name + "-" + side);
                    }
                    car.model.gameObject.SetActive(false);
                }
                SessionState.EraseString(Key);
                EditorApplication.Exit(0);
            }

            /// <summary>
            /// The store page's screenshots (CHASE_STORE=1): real chases driven down the middle of the road, photographed whenever police
            /// or a jump ramp are in view. Pick the best by eye.
            /// </summary>
            IEnumerator StoreRuns(GameManager gm, PlayerCar player, UIManager ui, Heat heat)
            {
                SaveData.Frozen = true;
                var power = (PowerBar)typeof(GameManager).GetField("powerBar", Any).GetValue(gm);
                var cops = (System.Collections.Generic.List<PoliceCar>)typeof(GameManager).GetField("cops", Any).GetValue(gm);
                typeof(GameManager).GetMethod("SelectCar", Any).Invoke(gm, new object[] { "sedan" });
                var cam = Camera.main;
                int seed = 40;
                foreach (WeatherKind kind in System.Enum.GetValues(typeof(WeatherKind)))
                {
                    Random.InitState(++seed);
                    typeof(GameManager).GetMethod("StartRun", Any).Invoke(gm, null);
                    Weather.Apply(kind, player.transform);
                    ui.SetRain(kind == WeatherKind.Rain);
                    for (int i = 0; i < Cfg.MaxStars - 1; i++) heat.AddStar();
                    var way = Vector2.up;
                    int turned = 0, shot = -40;
                    for (int f = 1; f <= 1500; f++)
                    {
                        player.hearts = 3;
                        if (f == 30) power.FillTo(45f);
                        var line = new Vector2(Mathf.Round(player.pos.x / Cfg.Cell), Mathf.Round(player.pos.y / Cfg.Cell)) * Cfg.Cell;
                        if (f > turned + 110 && Vector2.Distance(line, player.pos) < 4f) { turned = f; way = Random.value < .5f ? new Vector2(way.y, -way.x) : new Vector2(-way.y, way.x); }
                        var aim = way.x == 0f ? new Vector2(line.x, player.pos.y + way.y * 11f) : new Vector2(player.pos.x + way.x * 11f, line.y);
                        aim -= player.pos;
                        player.heading = Mathf.MoveTowardsAngle(player.heading * Mathf.Rad2Deg, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, 130f * Time.deltaTime) * Mathf.Deg2Rad;
                        yield return null;
                        int seen = 0;
                        foreach (var cop in cops)
                        {
                            var v = cam.WorldToViewportPoint(CityGrid.ToWorld(cop.pos, .7f));
                            if (v.z > 4f && v.z < 30f && v.x > .08f && v.x < .92f && v.y > .3f && v.y < .8f) seen++;
                        }
                        if (f < 60 || seen == 0 || f - shot < (seen > 1 ? 12 : 30)) continue;
                        shot = f;
                        yield return Shot($"store-{seen}-{kind}-{f:0000}".ToLower());
                    }
                }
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
