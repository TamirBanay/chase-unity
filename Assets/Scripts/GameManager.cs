using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chase
{
    /// <summary>
    /// Runs the game: states, spawning police and coins, collisions, score, saving.
    /// It creates itself in any scene you press Play in (see AutoStart), and builds everything else in code.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        enum State { Menu, Playing, Paused, Ad, Over }

        static readonly Color CoinColor = Prims.Hex("#ffc533");

        State state = State.Menu;
        SaveData save;
        PlayerCar player;
        CameraFollow cam;
        CityBuilder city;
        UIManager ui;
        IAdsService ads;

        readonly List<PoliceCar> cops = new List<PoliceCar>();
        readonly List<Transform> coins = new List<Transform>();
        float elapsed, spawnTimer;
        int runCoins, banked;
        bool revived;

        int Stars => Mathf.Min(Cfg.MaxStars, 1 + Mathf.FloorToInt(elapsed / Cfg.SecondsPerStar));

        /// <summary>How many police may chase you now: grows steadily the longer the run lasts.</summary>
        int MaxCopsNow => Mathf.Min(Cfg.MaxCops, Cfg.CopsAtStart + Mathf.FloorToInt(elapsed / Cfg.SecondsPerExtraCop));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindAnyObjectByType<GameManager>() == null) new GameObject("Chase Game").AddComponent<GameManager>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;

            // Landscape only: the phone is held sideways, either way round.
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            save = SaveData.Load();

            var camera = Camera.main;
            if (camera == null)
            {
                camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                camera.tag = "MainCamera";
            }
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Prims.Hex("#2b3a4a");
            camera.fieldOfView = 45f;
            camera.farClipPlane = 600f;
            Look.Apply(camera);

            player = new GameObject("Player").AddComponent<PlayerCar>();
            player.Init(Cars.Get(save.car));

            city = new GameObject("City").AddComponent<CityBuilder>();
            city.target = player.transform;

            cam = camera.gameObject.AddComponent<CameraFollow>();
            cam.target = player;
            cam.city = city;
            cam.Snap();

            ui = new GameObject("UI").AddComponent<UIManager>();
            ui.Build();
            ui.OnStart += StartRun;
            ui.OnAgain += StartRun;
            ui.OnGarage += ToMenu;
            ui.OnRevive += Revive;
            ui.OnPause += Pause;
            ui.OnResume += Resume;
            ui.OnQuit += () => { BankCoins(); ToMenu(); };
            ui.OnSelectCar += SelectCar;

            var fakeAds = gameObject.AddComponent<FakeAds>();
            fakeAds.ui = ui;
            ads = fakeAds; // later: replace with a real ad network (see AdsService.cs)

            ToMenu();
        }

        void Update()
        {
            var kb = Keyboard.current;
            bool pauseKey = kb != null && (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame);
            bool startKey = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);

            switch (state)
            {
                case State.Playing:
                    if (pauseKey) { Pause(); return; }
                    Tick(Mathf.Min(Time.deltaTime, 1f / 30f));
                    break;
                case State.Paused:
                    if (pauseKey) Resume();
                    break;
                case State.Menu:
                case State.Over:
                    if (startKey) StartRun();
                    break;
            }

            float bob = Mathf.Sin(Time.time * 4f) * .2f;
            foreach (var c in coins)
            {
                var p = c.position; p.y = 1.2f + bob; c.position = p;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Pause(); // phone call, home button, etc.
        }

        // ---------------- the game loop ----------------

        void Tick(float dt)
        {
            elapsed += dt;
            int stars = Stars;
            player.Tick(dt, ReadSteer());

            spawnTimer -= dt;
            if (spawnTimer <= 0f && cops.Count < MaxCopsNow)
            {
                SpawnCop(stars);
                spawnTimer = Mathf.Max(Cfg.SpawnEveryMin, Cfg.SpawnEveryAtStart - elapsed * Cfg.SpawnSpeedUp);
            }

            foreach (var cop in cops)
                if (cop.Tick(dt, player)) Crash(cop, true);

            for (int i = 0; i < cops.Count; i++)
            for (int j = i + 1; j < cops.Count; j++)
            {
                PoliceCar a = cops[i], b = cops[j];
                if (a.dead || b.dead || Vector2.Distance(a.pos, b.pos) >= Cfg.CopHitDistance) continue;
                Crash(a, true);
                Crash(b, true); // two cops in one crash pay double
            }

            foreach (var cop in cops)
            {
                if (cop.dead) continue;
                float d = Vector2.Distance(cop.pos, player.pos);
                if (d < Cfg.PlayerHitDistance)
                {
                    Crash(cop, false);
                    if (player.invulnerable <= 0f) Hurt();
                    if (state != State.Playing) break;
                }
                else if (d > 150f) { cop.dead = true; } // too far behind: quietly remove
            }

            for (int i = cops.Count - 1; i >= 0; i--)
                if (cops[i].dead) { Destroy(cops[i].gameObject); cops.RemoveAt(i); }

            UpdateCoins();
            if (state == State.Playing) ui.UpdateHud(player.hearts, stars, elapsed, runCoins);
        }

        float ReadSteer()
        {
            float s = 0f;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) s -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) s += 1f;
            }
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    s += t.position.ReadValue().x < Screen.width * .5f ? -1f : 1f; // left or right half of the screen
                }
            }
            return Mathf.Clamp(s, -1f, 1f);
        }

        void SpawnCop(int stars)
        {
            var p = CityGrid.RandomRoadPoint(player.pos, 52f, 70f);
            var cop = new GameObject("Police").AddComponent<PoliceCar>();
            float facing = Mathf.Atan2(player.pos.y - p.y, player.pos.x - p.x);
            // a little faster than the starter car, so driving in a straight line is never enough
            cop.Init(p, facing, 25f * (1f + .06f * stars), 2.3f + .15f * stars);
            cops.Add(cop);
        }

        void Crash(PoliceCar cop, bool reward)
        {
            if (cop.dead) return;
            cop.dead = true;
            Debris.Burst(CityGrid.ToWorld(cop.pos));
            cam.Shake(.35f);
            if (reward) runCoins += Cfg.CrashReward;
        }

        void Hurt()
        {
            player.hearts--;
            player.invulnerable = 1.3f;
            cam.Shake(1f);
            if (player.hearts <= 0) GameOver();
        }

        void UpdateCoins()
        {
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                var c = coins[i];
                float d = Vector2.Distance(new Vector2(c.position.x, c.position.z), player.pos);
                if (d < Cfg.CoinPickupDistance) runCoins++;
                if (d < Cfg.CoinPickupDistance || d > 95f) { Destroy(c.gameObject); coins.RemoveAt(i); }
            }
            while (coins.Count < Cfg.CoinsOnMap)
            {
                var p = CityGrid.RandomRoadPoint(player.pos, 18f, 85f);
                var coin = Prims.GlowBox(null, CityGrid.ToWorld(p, 1.2f), new Vector3(1.4f, .12f, 1.4f), CoinColor, 1.8f, PrimitiveType.Cylinder);
                coin.name = "Coin"; // a flat disc, so the top-down camera sees a full circle
                coins.Add(coin.transform);
            }
        }

        // ---------------- states ----------------

        void ClearWorld()
        {
            foreach (var c in cops) Destroy(c.gameObject);
            cops.Clear();
            foreach (var c in coins) Destroy(c.gameObject);
            coins.Clear();
        }

        void ToMenu() => ToMenu("");

        void ToMenu(string message)
        {
            Time.timeScale = 1f;
            state = State.Menu;
            ClearWorld();
            player.Init(Cars.Get(save.car));
            ui.ShowMenu(save, message);
        }

        void StartRun()
        {
            Time.timeScale = 1f;
            ClearWorld();
            player.Init(Cars.Get(save.car));
            elapsed = 0f; runCoins = 0; banked = 0; spawnTimer = 2.5f; revived = false;
            state = State.Playing;
            ui.ShowHud();
            ui.UpdateHud(player.hearts, Stars, elapsed, runCoins);
        }

        void Pause()
        {
            if (state != State.Playing) return;
            state = State.Paused;
            Time.timeScale = 0f;
            ui.ShowPause();
        }

        void Resume()
        {
            if (state != State.Paused) return;
            state = State.Playing;
            Time.timeScale = 1f;
            ui.ShowHud();
        }

        void BankCoins()
        {
            save.coins += runCoins - banked;
            banked = runCoins;
            save.Save();
        }

        void GameOver()
        {
            state = State.Over;
            Debris.Burst(CityGrid.ToWorld(player.pos), 24);
            player.gameObject.SetActive(false);
            BankCoins();
            int seconds = Mathf.FloorToInt(elapsed);
            bool newBest = seconds > save.best;
            if (newBest) { save.best = seconds; save.Save(); }
            StartCoroutine(ShowOverLater(seconds, newBest));
        }

        IEnumerator ShowOverLater(int seconds, bool newBest)
        {
            yield return new WaitForSecondsRealtime(.7f); // let the explosion play
            if (state == State.Over) ui.ShowOver(seconds, runCoins, save.best, newBest, !revived);
        }

        void Revive()
        {
            if (revived || state != State.Over) return;
            revived = true;
            state = State.Ad;
            ads.ShowRewarded(watched =>
            {
                if (!watched) { state = State.Over; ui.ShowOver(Mathf.FloorToInt(elapsed), runCoins, save.best, false, false); return; }
                for (int i = cops.Count - 1; i >= 0; i--)
                    if (Vector2.Distance(cops[i].pos, player.pos) < 60f) { Destroy(cops[i].gameObject); cops.RemoveAt(i); }
                player.gameObject.SetActive(true);
                player.hearts = 1;
                player.invulnerable = 2.5f;
                player.speed = 0f;
                state = State.Playing;
                ui.ShowHud();
            });
        }

        void SelectCar(string id)
        {
            var car = Cars.Get(id);
            if (!save.owned.Contains(id))
            {
                if (save.coins < car.Price) { ui.ShowMenu(save, $"You need {car.Price - save.coins} more coins"); return; }
                save.coins -= car.Price;
                save.owned.Add(id);
            }
            save.car = id;
            save.Save();
            player.Init(car);
            ui.ShowMenu(save);
        }
    }
}
