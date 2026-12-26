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
        IPurchasesService shop;
        ILeaderboard board; // the daily challenge's leaderboard (see Services/LeaderboardService.cs)
        readonly RemoveAdsOffer removeAdsOffer = new RemoveAdsOffer();
        bool offerOpen; // the Remove ads offer is on screen, between an interstitial and the next run
        bool whatsNewOpen; // the "what's new" card is on screen, over the menu

        static readonly Color PopGold = Prims.Hex("#ffc533"), PopRed = Prims.Hex("#ff4d57"), PopBlue = Prims.Hex("#38d6ff");

        readonly List<PoliceCar> cops = new List<PoliceCar>();
        readonly List<Transform> coins = new List<Transform>();
        readonly List<(Vector3 pos, float age, bool heavy)> arrowTargets = new List<(Vector3, float, bool)>();
        PowerUps powerUps;
        Objectives objectives;
        readonly Heat heat = new Heat();
        readonly List<(Vector3 pos, Color color)> goals = new List<(Vector3, Color)>();
        Traffic traffic;
        Spikes spikes;
        Ramps ramps;
        SmokeTrail smokeTrail;
        readonly Smoke smoke = new Smoke();    // the smoke screen, bought from the power bar (see Core/Smoke.cs)
        int copsNear;                          // moving police within Smoke.Range, counted each frame
        float puffTimer;
        readonly PowerBar powerBar = new PowerBar(); // fills while you run; spend it on a power (see Core/PowerBar.cs)
        int powerPressed = -1;                 // the power button tapped this frame (a PowerChoice), -1 for none
        float shadowLeft;                      // seconds left on shadow
        bool smashThreat;                      // a roadblock or armoured van is in the car's path (the SMASH button pulses)
        readonly bool[] powerCanBuy = new bool[PowerBar.Count], powerPulse = new bool[PowerBar.Count];
        readonly float[] powerLeft = new float[PowerBar.Count];
        bool recordShown;                      // NEW RECORD already celebrated this run
        float hintTimer;                       // seconds left on the first-time hint card
        bool rampPlaced;                       // the run's first roadblock always gets a ramp, so every player meets one
        readonly Style style = new Style();
        Helicopter heli;
        bool spotted;
        float bossTimer, spikesTimer, styleCooldown;
        int runCrashes, runHeists, runEscapes, runBosses, xpGranted;
        bool dailyRun, lastDaily, dailyWon;
        Daily.Challenge daily;
        float elapsed, spawnTimer, roadblockTimer;
        int runCoins, banked;
        readonly CrashPay crashPay = new CrashPay();
        int continues;      // continues used this run (rewarded ads, see AdRewards)
        bool doubled;       // the double-coins ad was used this run
        int doubleBonus;    // coins it added, shown on the game-over screen
        bool overNewBest;
        readonly Tutorial tutorial = new Tutorial(); // first-run steps: drive, rob, deposit (see Core/Tutorial.cs)
        bool labelArrows, shopHinted;                // the tutorial run puts words next to the arrows
        readonly AdPacing pacing = new AdPacing();
        int lastPlace, recorded;
        int copSerial;                 // police cars spawned this run, for their roles (see Core/PoliceTactics.cs)
        RunStats run = new RunStats(); // this run's numbers, logged at the end (see Core/RunStats.cs)
        string lastHit = "";           // what hurt the player last: the cause if it ended the run

        int Stars => heat.Stars;

        /// <summary>How many police may chase you now: grows with the heat (see Core/Heat.cs), so heists bring more and escaping fewer.</summary>
        int MaxCopsNow => Ramp.MaxCops(Mathf.Min(Cfg.MaxCops, Cfg.CopsAtStart + Mathf.FloorToInt(CopPressure / Cfg.SecondsPerExtraCop)), Warmup);

        /// <summary>The five-star daily starts at full difficulty, with no gentle start.</summary>
        bool NoWarmup => dailyRun && daily.Rule == DailyRule.FiveStars;

        /// <summary>
        /// How far through the gentle start the run is, 0 to 1 (see Core/Ramp.cs). The five-star daily skips it.
        /// It counts from when the police start: the run's start, or the first deposit on a tutorial run.
        /// </summary>
        float Warmup => NoWarmup ? 1f : Ramp.Progress(elapsed - chaseStart);

        /// <summary>The heat pressure that sets how many police come and how often; the gentle start's own seconds don't count.</summary>
        float CopPressure => NoWarmup ? heat.PressureSeconds : Ramp.Pressure(heat.PressureSeconds, elapsed - chaseStart);

        float chaseStart; // run time when the police were let loose

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindAnyObjectByType<GameManager>() == null) new GameObject("Chase Game").AddComponent<GameManager>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            if (MeasureAsked())
            {
                SaveData.Frozen = true;
                StartCoroutine(MeasureFrames());
            }
            gameObject.AddComponent<SteadyFrames>();
            Debug.developerConsoleEnabled = false; // players never see Unity's error console

            // Landscape only: the phone is held sideways, either way round.
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            save = SaveData.Load();
            if (save.paint != Paints.Stock) CarPreview.Repaint(save.paint); // the garage in the worn paint
            Missions.EnsureToday(save);

            var camera = Camera.main;
            if (camera == null)
            {
                camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                camera.tag = "MainCamera";
            }
            RenderSettings.skybox = Resources.Load<Material>("ChaseSky");
            camera.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            camera.backgroundColor = Prims.Hex("#2b3a4a");
            camera.fieldOfView = 45f;
            camera.farClipPlane = 600f;
            Look.Apply(camera);

            Sfx.Create(gameObject, save.muted);
            Effects.Create();
            powerUps = new GameObject("Power-ups").AddComponent<PowerUps>();
            objectives = new GameObject("Objectives").AddComponent<Objectives>();
            traffic = new GameObject("Traffic").AddComponent<Traffic>();
            spikes = new GameObject("Spikes").AddComponent<Spikes>();
            ramps = new GameObject("Ramps").AddComponent<Ramps>();
            smokeTrail = new GameObject("Smoke").AddComponent<SmokeTrail>();

            player = new GameObject("Player").AddComponent<PlayerCar>();
            InitPlayer();

            city = new GameObject("City").AddComponent<CityBuilder>();
            city.target = player.transform;

            cam = camera.gameObject.AddComponent<CameraFollow>();
            cam.target = player;
            cam.city = city;
            cam.Snap();

            ui = new GameObject("UI").AddComponent<UIManager>();
            ui.Build();
            ui.OnStart += StartRun;
            ui.OnDaily += StartDaily;
            ui.OnTutorial += () => { save.tutorialSeen = 0; StartRun(); }; // the menu's TUTORIAL button: a run that starts with it
            ui.OnAgain += AgainAfterOver;
            ui.OnGarage += () => { pacing.RunFinished(); ToMenu(); };
            ui.OnRevive += Revive;
            ui.OnDoubleCoins += DoubleCoins;
            ui.OnPause += Pause;
            ui.OnResume += Resume;
            ui.OnQuit += () => { BankCoins(); ToMenu(); };
            ui.OnSelectCar += SelectCar;
            ui.OnPaint += TapPaint;
            ui.OnUpgrade += Upgrade;
            ui.OnPrivacy += () => ads.ShowPrivacyOptions();
            ui.OnSkipTutorial += SkipTutorial;
            ui.OnPower += i => powerPressed = i;
            ui.OnToggleSound += () =>
            {
                save.muted = !save.muted; save.Save(); Sfx.SetMuted(save.muted);
                if (state == State.Menu) ui.ShowMenu(save); else ui.SetSound(save.muted); // from the pause screen: stay paused
            };

#if CHASE_ADMOB && !UNITY_EDITOR
            ads = gameObject.AddComponent<AdMobAds>();
#else
            var fakeAds = gameObject.AddComponent<FakeAds>();
            fakeAds.ui = ui;
            ads = fakeAds;
#endif

#if UNITY_EDITOR
            shop = gameObject.AddComponent<FakePurchases>();
#elif UNITY_ANDROID
            shop = gameObject.AddComponent<GooglePlayPurchases>();
#else
            shop = new NoPurchases(); // iOS: later, with an Apple developer account
#endif
#if UNITY_EDITOR
            board = new EditorLeaderboard();
#else
            board = new NoLeaderboard(); // until Play Games / Game Center are set up (docs/14-improvements.md)
#endif
            shop.OnRemoveAds += RemoveAdsOwned;
            shop.OnNote += key => { if (state == State.Menu) ui.MenuNote(key, key == "restored"); };
            ui.OnBuyRemoveAds += () => shop.BuyRemoveAds();
            ui.OnRestore += () => shop.Restore();
            ui.OnOfferLater += CloseOffer;
            ui.OnWhatsNewOk += CloseWhatsNew;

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
                    ui.SetPrivacyButton(ads.PrivacyOptionsRequired);
                    ui.SetShop(shop.Ready, save.noAds, shop.RemoveAdsPrice);
                    if (startKey) { if (whatsNewOpen) CloseWhatsNew(); else StartRun(); }
                    break;
                case State.Over:
                    if (startKey) StartRun();
                    break;
            }

            if (state != State.Playing) Sfx.Drive(false, 0f, 999f, false, false);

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
            float steer = ReadSteer();
            if (tutorial.Active) TutorialTick(dt, steer);
            TickThreats();
            player.Tick(dt, steer, false);
            TickRamps();
            if (player.KerbNow) cam.Shake(.12f);
            TickHint(dt);
            if (player.DriftBoostNow) { ui.Popup(Loc.T("drift"), PowerUps.NitroColor); Sfx.Play(Sound.Nitro, .7f); }

            if (!tutorial.HoldsPolice) SpawnPolice(dt, stars); // no police until the tutorial's first deposit

            float boost = Ramp.CopSpeed(Warmup);
            bool hidden = shadowLeft > 0f;                                     // shadow: the police can't see you
            if (heli)
            {
                heli.Tick(dt, player);
                bool spots = heli.Spotting && !hidden;
                if (spots && !spotted) { ui.Popup(Loc.T("spotted"), PopRed); Sfx.Play(Sound.Alert, .7f); }
                spotted = spots;
                if (spotted) boost *= Cfg.SpottedCopBoost;
            }

            TickPursuit(dt, stars);
            foreach (var cop in cops)
            {
                if (hidden && !cop.parked) cop.confused = Mathf.Max(cop.confused, .25f); // lost you: straight on, slower
                if (cop.Tick(dt, player, boost)) Crash(cop, true);
            }

            for (int i = 0; i < cops.Count; i++)
            for (int j = i + 1; j < cops.Count; j++)
            {
                PoliceCar a = cops[i], b = cops[j];
                if (a.dead || b.dead || (a.parked && b.parked)) continue;
                if (Vector2.Distance(a.pos, b.pos) >= Cfg.CopHitDistance + (a.Radius + b.Radius - 2f * Cfg.CarRadius) * .5f) continue;
                // a heavy van or the interceptor shoves anything lighter off the road; two heavies just bump
                if (a.Heavy) { if (a.kind == CopKind.Boss) BossHit(a); } else Crash(a, true);
                if (b.Heavy) { if (b.kind == CopKind.Boss) BossHit(b); } else Crash(b, true);
            }

            float nearest = 999f; int near = 0;
            bool copLeft = false, copRight = false;
            foreach (var cop in cops)
            {
                if (cop.dead) continue;
                float d = Vector2.Distance(cop.pos, player.pos);
                if (!cop.parked)
                {
                    nearest = Mathf.Min(nearest, d);
                    if (d < Smoke.Range) near++;
                    if (smokeTrail.Inside(cop.pos)) cop.confused = CarPerks.ConfuseSeconds(player.Def.Id);
                    if (d < Cfg.ThreadDistance)
                    {
                        var to = cop.pos - player.pos;
                        if (player.Dir.x * to.y - player.Dir.y * to.x > 0f) copLeft = true; else copRight = true;
                    }
                }
                if (d < Cfg.PlayerHitDistance + cop.Radius - Cfg.CarRadius)
                {
                    if (player.Airborne) continue; // jumping over them
                    if (hidden) continue;          // shadow: they pass right through you
                    if (player.Smashing) { Rammed(cop); continue; } // the ram power-up or a SMASH burst: every hit wrecks them, no damage
                    if (player.Def.Id == "van" && !cop.Heavy) { Crash(cop, true); Haptics.Play(Haptic.Medium); continue; } // battering ram
                    if (cop.kind == CopKind.Boss)
                    {
                        cop.speed = 0f; // bounces off; the interceptor only goes down by crashing
                        if (player.invulnerable <= 0f) Hurt(cop.Damage, "boss");
                        if (state != State.Playing) break;
                        continue;
                    }
                    // fighting back (see Core/Bump.cs): your nose into a police car wrecks it and pays;
                    // a police car into your side or tail still costs a life, and now coins too.
                    // The armoured SWAT van is too heavy to wreck head-on, and a roadblock (parked cars) is
                    // always met nose first, so both still hurt as before; the ram power-up gets through them.
                    var bump = Bump.Classify(player.Dir.x, player.Dir.y, cop.pos.x - player.pos.x, cop.pos.y - player.pos.y);
                    if (bump == BumpKind.HeadOn && !cop.parked && cop.kind != CopKind.Swat) { HeadOn(cop, false); continue; }
                    Crash(cop, false);
                    if (player.invulnerable <= 0f)
                    {
                        if (bump != BumpKind.HeadOn) SideHit(bump);
                        Hurt(cop.Damage, cop.parked ? "roadblock" : cop.kind == CopKind.Swat ? "swat" : bump == BumpKind.HeadOn ? "head-on" : bump.ToString().ToLowerInvariant());
                    }
                    if (state != State.Playing) break;
                }
                else if (d > 150f) cop.dead = true; // too far behind: quietly remove
                else if (!cop.parked && !cop.paidCloseCall)
                {
                    // a cop that came really close and then went past pays a "close call" bonus
                    if (d < Cfg.NearMissDistance) cop.closeCall = true;
                    else if (cop.closeCall && d > Cfg.NearMissDistance + 1.5f && player.invulnerable <= 0f)
                    {
                        cop.paidCloseCall = true;
                        int pay = style.Apply(Cfg.NearMissReward);
                        runCoins += pay;
                        StyleMove(null);
                        ui.Popup(Loc.T("closeCall", pay), PopBlue);
                        Sfx.Play(Sound.NearMiss, .8f);
                        Haptics.Play(Haptic.Light);
                        Mission(MissionKind.NearMiss, 1);
                    }
                }
            }
            if (state != State.Playing) return;

            copsNear = near;
            TickSmoke(dt);
            TickPowers(dt, stars);
            // in shadow nobody can see you, so the escape bar fills as if the police were far away
            if (!tutorial.HoldsPolice && heat.Tick(dt, hidden ? 999f : nearest, spotted, objectives.Carrying, Ramp.HeatRate(Warmup))) LostThem();
            TickObjectives(dt);
            if (state != State.Playing) return;
            TickTraffic(dt);
            TickSpikes(dt, stars);
            if (state != State.Playing) return;
            TickStyle(dt, nearest, copLeft && copRight);
            TickDaily();

            for (int i = cops.Count - 1; i >= 0; i--)
                if (cops[i].dead) { Prims.Recycle(cops[i].gameObject); cops.RemoveAt(i); }

            if (!(dailyRun && daily.Rule == DailyRule.NoPowerUps))
            {
                var got = powerUps.Tick(player.pos);
                if (got.HasValue) PickUp(got.Value);
            }

            UpdateCoins(dt);
            ui.UpdateHud(player.hearts, Stars, elapsed, runCoins);
            if (!recordShown && save.best > 0 && elapsed > save.best) NewRecord();
            ui.UpdateBest(save.best, elapsed, recordShown);
            ui.UpdatePowers(player.nitro, player.ram, player.magnet);
            ui.SpeedLines(player.nitro > 0f ? 1f : 0f);
            ui.SetStyle(style.Multiplier, style.Left / Style.Window);

            mapMarks.Clear();
            mapMarks.Add((objectives.Shop, Objectives.ShopColor, 20f));
            if (objectives.Goal.HasValue) mapMarks.Add((objectives.Goal.Value, objectives.GoalColor, 28f));
            foreach (var cop in cops)
                if (!cop.dead) mapMarks.Add((cop.pos, PoliceCar.ThreatColor, cop.Heavy ? 24f : 17f));
            ui.UpdateMap(player.pos, player.heading, mapMarks);

            arrowTargets.Clear();
            foreach (var cop in cops)
                if (!cop.parked && !cop.dead) arrowTargets.Add((CityGrid.ToWorld(cop.pos), elapsed - cop.bornAt, cop.Heavy));
            var camera = cam.GetComponent<Camera>();
            ui.UpdateArrows(arrowTargets, camera, CityGrid.ToWorld(player.pos));
            UpdateGoalHud();
            ui.SetLoot(objectives.Carrying ? objectives.Loot : 0);

            Sfx.Drive(true, Mathf.Clamp01(player.speed / 30f), nearest, heli != null, player.nitro > 0f);
        }

        void SpawnPolice(float dt, int stars)
        {
            int moving = 0;
            foreach (var c in cops) if (!c.parked) moving++;
            run.Cops(moving);

            spawnTimer -= dt;
            if (spawnTimer <= 0f && moving < MaxCopsNow)
            {
                SpawnCop(stars);
                spawnTimer = Ramp.SpawnEvery(Mathf.Max(Cfg.SpawnEveryMin, Cfg.SpawnEveryAtStart - CopPressure * Cfg.SpawnSpeedUp), Warmup);
            }

            if (stars >= Cfg.RoadblockFromStars && (roadblockTimer -= dt) <= 0f)
                roadblockTimer = TryRoadblock() ? Cfg.RoadblockEvery : 1f;

            if (stars < Cfg.MaxStars) bossTimer = Cfg.BossFirstAt;
            else if ((bossTimer -= dt) <= 0f)
            {
                bool alive = false;
                foreach (var c in cops) if (c.kind == CopKind.Boss && !c.dead) alive = true;
                if (!alive) SpawnBoss();
                bossTimer = Cfg.BossEvery;
            }

            if (heli == null && stars >= Cfg.HelicopterFromStars)
            {
                heli = new GameObject("Helicopter").AddComponent<Helicopter>();
                heli.Init(player.pos - player.Dir * 40f);
                ui.Popup(Loc.T("helicopter"), PopRed);
                Sfx.Play(Sound.Alert, .8f);
            }
            else if (heli != null && stars <= Cfg.HelicopterFromStars - 2)
            {
                Prims.Recycle(heli.gameObject); // the heat is down: the helicopter goes home
                heli = null;
                spotted = false;
            }
        }

        /// <summary>Parks three police cars across the road just past the next junction ahead, so the player must turn.</summary>
        bool TryRoadblock()
        {
            var d = player.Dir;
            var axis = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0f) : new Vector2(0f, Mathf.Sign(d.y));
            var side = new Vector2(-axis.y, axis.x);
            var snap = CityGrid.Snap(player.pos);
            if (Mathf.Abs(Vector2.Dot(player.pos - snap, side)) > Cfg.Road * .7f) return false; // not driving along a road
            var junction = snap + axis * Cfg.Cell * 2f;
            if (Vector2.Dot(junction - player.pos, axis) < 32f) junction += axis * Cfg.Cell;
            var block = junction + axis * 7.5f;
            float facing = Mathf.Atan2(side.y, side.x);
            // Every roadblock has a way through besides SMASH: a ramp in front, or a gap in the middle
            // (two cars at the road's edges, a car's width to spare each side of the centre line).
            bool ramp = !rampPlaced || Random.value < Cfg.RampChance;
            rampPlaced |= ramp;
            foreach (float o in ramp ? new[] { -2.6f, 0f, 2.6f } : new[] { -Cfg.RoadblockGapOffset, Cfg.RoadblockGapOffset })
            {
                var cop = new GameObject("Roadblock").AddComponent<PoliceCar>();
                cop.Init(block + side * o, facing + Random.Range(-.12f, .12f), 0f, 0f, CopKind.Car, true);
                cops.Add(cop);
            }
            ui.Popup(Loc.T("roadblock"), PopRed);
            Sfx.Play(Sound.Alert, .6f);
            // the ramp: hit it straight and fast to jump the block (see Core/Jump.cs)
            if (ramp) ramps.Place(junction - axis * 10f + side * Vector2.Dot(snap - junction, side), axis);
            Hint(ramp ? "roadblockRamp" : "roadblockGap");
            return true;
        }

        /// <summary>The player stayed clear of the police long enough: one star down, and the ones far away give up.</summary>
        void LostThem()
        {
            foreach (var cop in cops)
                if (!cop.parked && Vector2.Distance(cop.pos, player.pos) > Heat.EscapeDistance + 5f) cop.dead = true;
            runEscapes++;
            ui.Popup(Loc.T("lostThem"), PopBlue);
            Sfx.Play(Sound.Mission, .7f);
            Haptics.Play(Haptic.Success);
        }

        readonly List<(Vector2 pos, Color color, float size)> mapMarks = new List<(Vector2, Color, float)>();
        readonly List<PoliceCar> chasing = new List<PoliceCar>();
        readonly List<PursuitCop> pursuit = new List<PursuitCop>();

        /// <summary>
        /// 0.2.9 tester: late in a run the police were chaos. Only a few police press at once (the rest hold back
        /// outside the screen), the one or two about to reach you get a red ring, and the camera pulls back with the
        /// wanted level. See Core/Pursuit.cs.
        /// </summary>
        void TickPursuit(float dt, int stars)
        {
            chasing.Clear(); pursuit.Clear();
            foreach (var cop in cops)
            {
                if (cop.dead || cop.parked) { cop.SetThreat(false); continue; }
                float d = Vector2.Distance(cop.pos, player.pos);
                float closing = cop.lastDist < 0f || dt <= 0f ? 0f : (cop.lastDist - d) / dt;
                cop.lastDist = d;
                chasing.Add(cop);
                pursuit.Add(new PursuitCop { Distance = d, Closing = closing, Pressing = cop.pressing, Always = cop.kind == CopKind.Boss });
            }
            var press = Pursuit.Assign(pursuit, Pursuit.Slots(stars));
            var threat = Pursuit.Threats(pursuit, press);
            PoliceCar nearest = null; // the closest one about to hit you
            for (int i = 0; i < chasing.Count; i++)
            {
                chasing[i].pressing = press[i];
                chasing[i].SetThreat(threat[i]);
                if (threat[i] && (nearest == null || chasing[i].lastDist < nearest.lastDist)) nearest = chasing[i];
            }
            var view = cam.GetComponent<Camera>();
            ui.UpdateThreat(nearest ? CityGrid.ToWorld(nearest.pos, 1f) : (Vector3?)null, view);
            cam.viewScale = Pursuit.ViewScale(stars);
        }

        /// <summary>Where the player's car is on the screen, in pixels (the flying coins start there).</summary>
        Vector3 CarScreen() => cam.GetComponent<Camera>().WorldToScreenPoint(CityGrid.ToWorld(player.pos));

        void TickObjectives(float dt)
        {
            switch (objectives.TickHeist(dt, player.pos, Cfg.HeistBase + Cfg.HeistPerStar * Stars))
            {
                case HeistEvent.Grabbed:
                    heat.AddStar();
                    // 0.2.9 tester: stealing should sound and look like you just got money
                    ui.Stolen(objectives.Loot, CarScreen());
                    Sfx.Play(Sound.Steal);
                    Haptics.Play(Haptic.Medium);
                    cam.Shake(.3f);
                    cam.Punch(.35f);
                    FillBar(PowerBar.HeistFill);
                    run.Heist();
                    if (tutorial.Grabbed()) ShowTutorialStep();
                    break;
                case HeistEvent.Delivered:
                    runCoins += objectives.Loot;
                    runHeists++;
                    // the pay-off, bigger than the steal: coins pour into the counter, which counts up with ticks
                    ui.Deposited(objectives.Loot, CarScreen());
                    Sfx.Play(Sound.Deposit);
                    Haptics.Play(Haptic.Success);
                    cam.Punch(.55f);
                    Debris.Sparks(CityGrid.ToWorld(player.pos), 16);
                    Mission(MissionKind.Heist, 1);
                    FillBar(PowerBar.DepositFill);
                    run.Deposit();
                    if (tutorial.Delivered()) TutorialFirstWin();
                    break;
            }

            if (!objectives.TickShop(player.pos) || player.hearts >= player.Stats.Hearts) return;
            if (runCoins < Cfg.RepairPrice)
            {
                ui.Popup(Loc.T("repairNeed", Cfg.RepairPrice - runCoins), PopRed);
                return;
            }
            runCoins -= Cfg.RepairPrice;
            player.hearts++;
            objectives.MoveShop(player.pos);
            ui.Popup(Loc.T("repaired", Cfg.RepairPrice), Objectives.ShopColor);
            Sfx.Play(Sound.PowerUp);
            Haptics.Play(Haptic.Medium);
        }

        /// <summary>Civilian cars: the player loses speed hitting one; a police car that hits one (or a wreck) crashes.</summary>
        void TickTraffic(float dt)
        {
            traffic.Tick(dt, player.pos);
            foreach (var car in traffic.Cars)
            {
                var at = car.Pos;
                if (!car.bumped && !player.Airborne && Vector2.Distance(at, player.pos) < Traffic.Radius + Cfg.CarRadius)
                {
                    car.bumped = true;
                    traffic.Wreck(car, at - player.pos);
                    if (!player.Smashing && player.Def.Id != "van") player.speed *= Cfg.TrafficSlowdown;
                    cam.Shake(.3f);
                    Debris.Sparks(CityGrid.ToWorld(at));
                    Sfx.Play(Sound.Crash, .35f);
                    Haptics.Play(Haptic.Light);
                }
                foreach (var cop in cops)
                {
                    if (cop.dead || cop.parked || Vector2.Distance(cop.pos, at) > Traffic.Radius + cop.Radius) continue;
                    traffic.Wreck(car, at - cop.pos);
                    // the police car shoves the civilian car aside and loses speed; it used to be wrecked too,
                    // and traffic took out more police than the player did, so few ever reached you
                    if (cop.kind == CopKind.Boss) BossHit(cop);
                    else cop.speed *= Cfg.CopTrafficSlowdown;
                }
            }
        }

        /// <summary>Spike strips: laid ahead at three stars and up. They cost the player a life; police that hit them crash.</summary>
        void TickSpikes(float dt, int stars)
        {
            spikes.Tick(player.pos);
            ramps.Tick(player.pos);
            if (stars >= Cfg.SpikesFromStars && (spikesTimer -= dt) <= 0f)
                spikesTimer = TrySpikes() ? Cfg.SpikesEvery : 1f;

            if (!player.Airborne && spikes.Hit(player.pos, Cfg.CarRadius, true) && !player.Smashing)
            {
                player.speed *= .35f;
                if (player.invulnerable <= 0f)
                {
                    ui.Popup(Loc.T("spikes"), PopRed);
                    Hurt(1, "spikes");
                }
            }
            foreach (var cop in cops)
                if (!cop.dead && !cop.parked && !cop.Heavy && spikes.Hit(cop.pos, cop.Radius, false)) Crash(cop, true);
        }

        bool TrySpikes()
        {
            var d = player.Dir;
            var axis = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0f) : new Vector2(0f, Mathf.Sign(d.y));
            var side = new Vector2(-axis.y, axis.x);
            var snap = CityGrid.Snap(player.pos);
            if (Mathf.Abs(Vector2.Dot(player.pos - snap, side)) > Cfg.Road * .7f) return false; // not driving along a road
            var junction = snap + axis * Cfg.Cell * 2f;
            if (Vector2.Dot(junction - player.pos, axis) < 32f) junction += axis * Cfg.Cell;
            // on the road just before the junction, so the player can still turn off before it
            spikes.Place(junction - axis * 9f + side * Vector2.Dot(snap - junction, side), axis);
            ui.Popup(Loc.T("spikesAhead"), PopRed);
            Sfx.Play(Sound.Alert, .5f);
            return true;
        }

        void SpawnBoss()
        {
            var p = CityGrid.RandomRoadPoint(player.pos, 55f, 70f);
            var cop = new GameObject("Interceptor").AddComponent<PoliceCar>();
            float facing = Mathf.Atan2(player.pos.y - p.y, player.pos.x - p.x);
            cop.Init(p, facing, 25f * (1f + .06f * Cfg.MaxStars) * 1.06f, (2.3f + .15f * Cfg.MaxStars) * 1.1f, CopKind.Boss);
            cop.bornAt = elapsed;
            cops.Add(cop);
            ui.Popup(Loc.T("boss"), PopRed);
            Sfx.Play(Sound.Alert);
            Haptics.Play(Haptic.Heavy);
        }

        /// <summary>The interceptor took a hit; three hits and it is down.</summary>
        void BossHit(PoliceCar boss)
        {
            if (boss.dead || !boss.CanBeHit) return;
            if (boss.HitBoss()) { Crash(boss, true); return; }
            Debris.Sparks(CityGrid.ToWorld(boss.pos), 16);
            Sfx.Play(Sound.Crash, .5f);
            ui.Popup(Loc.T("bossHit", boss.hp), PopRed);
        }

        /// <summary>Style moves: drifting right next to a cop, or threading between two. They raise the coin multiplier.</summary>
        void TickStyle(float dt, float nearest, bool threading)
        {
            style.Tick(dt);
            if ((styleCooldown -= dt) > 0f) return;
            if (threading) StyleMove(Loc.T("styleThread"));
            else if (player.drift > .5f && nearest < Cfg.StyleDriftDistance) StyleMove(Loc.T("styleDrift"));
        }

        void StyleMove(string name)
        {
            style.Move();
            styleCooldown = 1.2f;
            if (name != null) ui.Popup(name + "  " + Loc.T("styleX", style.Multiplier), Prims.Hex("#c77dff"));
            Sfx.Play(Sound.NearMiss, .5f);
        }

        /// <summary>Turbo Taxi's SMASH (see Core/CarPerks.cs): a blast that wrecks every police car around it.</summary>
        void Shockwave()
        {
            foreach (var cop in cops)
            {
                if (cop.dead || Vector2.Distance(cop.pos, player.pos) >= Cfg.ShockwaveRadius) continue;
                if (cop.kind == CopKind.Boss) BossHit(cop); else Crash(cop, true);
            }
            Debris.Burst(CityGrid.ToWorld(player.pos), 30);
            Sfx.Play(Sound.Nitro);
            cam.Shake(.9f);
            cam.Punch(.8f);
            ui.Flash(PowerUps.ShockColor, .3f);
            ui.BigPop(Loc.T("shockwave"), PowerUps.ShockColor);
            Haptics.Play(Haptic.Heavy);
        }

        void TickDaily()
        {
            if (!dailyRun || dailyWon || save.dailyDone) return;
            if (Daily.Progress(daily, Mathf.FloorToInt(elapsed), runHeists, runCrashes) < daily.Target) return;
            dailyWon = true;
            save.dailyDone = true;
            save.dailyBest = Mathf.Max(save.dailyBest, daily.Target);
            save.coins += Daily.Reward;
            save.Save();
            ui.Popup(Loc.T("dailyWin", Daily.Reward), PopGold);
            Sfx.Play(Sound.Mission);
            Haptics.Play(Haptic.Success);
        }

        /// <summary>Goal arrows (heist or drop-off, and the workshop while damaged), the goal line and the escape bar.</summary>
        void UpdateGoalHud()
        {
            goals.Clear();
            string text = "";
            var goal = objectives.Goal;
            if (goal.HasValue)
            {
                goals.Add((CityGrid.ToWorld(goal.Value), objectives.GoalColor));
                int m = Mathf.RoundToInt(Vector2.Distance(goal.Value, player.pos));
                text = objectives.Carrying ? Loc.T("goalDeliver", objectives.Loot, m) : Loc.T("goalHeist", m);
            }
            if (dailyRun)
            {
                string challenge = Loc.T("dailyResult", Daily.Progress(daily, Mathf.FloorToInt(elapsed), runHeists, runCrashes), daily.Target);
                text = text.Length > 0 ? text + "   ·   " + challenge : challenge;
            }
            if (player.hearts < player.Stats.Hearts)
            {
                goals.Add((CityGrid.ToWorld(objectives.Shop), Objectives.ShopColor));
                if (labelArrows && !shopHinted) { shopHinted = true; ui.Popup(Loc.T("tutShop"), Objectives.ShopColor); }
                Hint("repair"); // once per player, after the tutorial: testers didn't know what the blue arrow was
            }
            ui.UpdateGoals(goals, cam.GetComponent<Camera>(), CityGrid.ToWorld(player.pos), text, objectives.GoalColor, heat.Escape);
        }

        void PickUp(PowerKind kind)
        {
            switch (kind)
            {
                case PowerKind.Cell:
                    FillBar(PowerBar.CellFill);
                    run.Cell();
                    Sfx.Play(Sound.PowerUp);
                    ui.Popup(Loc.T("cellGot"), PowerUps.CellColor);
                    break;
                default: player.magnet = Cfg.MagnetSeconds; Sfx.Play(Sound.PowerUp); ui.Popup(Loc.T("magnet"), PowerUps.MagnetColor); break;
            }
            Haptics.Play(Haptic.Medium);
            Mission(MissionKind.PowerUps, 1);
        }

        void Mission(MissionKind kind, int amount)
        {
            int earned = Missions.Report(save, kind, amount);
            if (earned <= 0) return;
            ui.Popup(Loc.T("missionDone", earned), PopGold);
            Sfx.Play(Sound.Mission);
            Haptics.Play(Haptic.Success);
        }

        // ---------------- first-run tutorial ----------------

        void TutorialTick(float dt, float steer)
        {
            if (!tutorial.Tick(dt, steer)) return;
            if (tutorial.Stage == TutorialStage.Rob) objectives.ShowHeistNow(); // the gold beam appears once they can steer
            if (tutorial.Active) { ShowTutorialStep(); return; }
            ui.ShowTutorial(false);
            ui.Popup(Loc.T("tutDone"), PopBlue);
        }

        void ShowTutorialStep()
        {
            if (!tutorial.Active) { ui.ShowTutorial(false); return; }
            if (tutorial.Stage == TutorialStage.Power) powerBar.FillTo(PowerBar.TutorialGift); // enough for a first power
            string key = tutorial.Stage.ToString();
            ui.ShowTutorialStep(tutorial.Number, Tutorial.Stages, Loc.T("tut_" + key), Loc.T("tutText_" + key),
                                tutorial.Stage == TutorialStage.Steer);
        }

        /// <summary>The first deposit: a win to remember, then the chase starts from one star.</summary>
        void TutorialFirstWin()
        {
            heat.Reset(); // the tutorial's heist star goes, so the first chase starts gently
            chaseStart = elapsed; // and the gentle start counts from here
            objectives.Near = false;
            MarkTutorialSeen();
            ui.Popup(Loc.T("tutFirstWin"), PopGold);
            Debris.Sparks(CityGrid.ToWorld(player.pos), 20);
            ShowTutorialStep();
        }

        void SkipTutorial()
        {
            if (!tutorial.Active) return;
            bool wasHolding = tutorial.HoldsPolice;
            tutorial.Skip();
            objectives.Near = false;
            if (wasHolding) { objectives.ShowHeistNow(); chaseStart = elapsed; }
            labelArrows = false;
            ui.LabelArrows = false;
            ui.ShowTutorial(false);
            MarkTutorialSeen();
        }

        void MarkTutorialSeen()
        {
            save.tutorialDone = true;
            save.tutorialSeen = Tutorial.Version;
            save.whatsNewSeen = WhatsNew.Version; // a new player has just learned it all: no card
            save.Save();
        }

        /// <summary>Steering from the screen halves (or the arrow keys). Both sides at once cancel out: straight on.</summary>
        float ReadSteer()
        {
            bool left = false, right = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) left = true;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) right = true;
            }
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    var at = t.position.ReadValue();
                    if (ui.OverPowers(at)) continue; // a tap on a power button doesn't steer
                    if (at.x < Screen.width * .5f) left = true; else right = true; // left or right half of the screen
                }
            }
            return (right ? 1f : 0f) - (left ? 1f : 0f);
        }

        // ---------------- smash threats, ramps and first-time hints ----------------

        /// <summary>
        /// Looks for a roadblock or an armoured van in the car's path, so the SMASH power pulses.
        /// (Holding both sides used to charge a smash; it went in 0.2.7: SMASH is bought from the power bar only.)
        /// </summary>
        void TickThreats()
        {
            // a roadblock or an armoured van in the car's path: the power bar's SMASH button pulses
            smashThreat = false;
            foreach (var cop in cops)
            {
                if (cop.dead || !(cop.parked || cop.kind == CopKind.Swat)) continue;
                var to = cop.pos - player.pos;
                if (Charge.InPath(player.Dir.x, player.Dir.y, to.x, to.y)) { smashThreat = true; break; }
            }
        }

        /// <summary>The start of a smashing burst, from the power bar's SMASH.</summary>
        void Burst()
        {
            Sfx.Play(Sound.Nitro);
            Haptics.Play(Haptic.Medium);
            cam.Punch(.5f);
            ui.Flash(PowerUps.RamColor, .25f);
            ui.BigPop(Loc.T("smash"), PowerUps.RamColor);
        }

        /// <summary>Takes off from a ramp when the car is on it straight and fast enough; pays on landing.</summary>
        void TickRamps()
        {
            if (player.LandedNow)
            {
                int pay = style.Apply(Jump.Reward);
                runCoins += pay;
                StyleMove(null);
                cam.Shake(.35f);
                Debris.Sparks(CityGrid.ToWorld(player.pos));
                Sfx.Play(Sound.Crash, .3f);
                Haptics.Play(Haptic.Medium);
                ui.BigPop(Loc.T("jumped", pay), PopGold);
                return;
            }
            if (player.Airborne || !ramps.Over(player.pos, out var axis)) return;
            if (Jump.Takes(player.speed, Vector2.Angle(player.Dir, axis)))
            {
                player.StartJump();
                Sfx.Play(Sound.Nitro, .6f);
                Haptics.Play(Haptic.Light);
            }
            else Hint("rampMiss");
        }

        /// <summary>
        /// Shows a short card the first time something new happens (a roadblock, SWAT, a hit from the side...),
        /// once per player. Waits while the tutorial card is up.
        /// </summary>
        void Hint(string key)
        {
            if (tutorial.Active || hintTimer > 0f || save.hintsSeen.Contains(key)) return;
            save.hintsSeen.Add(key);
            save.Save();
            ui.ShowHint(Loc.T("hintT_" + key), Loc.T("hint_" + key));
            hintTimer = Cfg.HintSeconds;
        }

        void TickHint(float dt)
        {
            if (hintTimer <= 0f) return;
            if ((hintTimer -= dt) <= 0f) HideHint();
        }

        /// <summary>The smoke screen, once bought from the power bar: lays puffs behind the car while it lasts.</summary>
        void TickSmoke(float dt)
        {
            smoke.Tick(dt);
            smokeTrail.Tick(dt);
            if (smoke.Emitting && (puffTimer -= dt) <= 0f)
            {
                puffTimer = .1f;
                smokeTrail.Drop(player.pos - player.Dir * 2.5f);
            }
        }

        // ---------------- the power bar ----------------

        /// <summary>
        /// The power bar fills while the police are out; a power button (or the keys 1 to 4, E for smoke, Q for smash)
        /// buys that power if the bar is high enough. Also runs slow-mo and shadow and draws the bar.
        /// </summary>
        void TickPowers(float dt, int stars)
        {
            bool on = !tutorial.HoldsPolice;
            if (shadowLeft > 0f && (shadowLeft -= dt) <= 0f) { shadowLeft = 0f; ui.Popup(Loc.T("shadowOver"), UIManager.ShadowColor); }
            player.ghost = shadowLeft;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) powerPressed = (int)PowerChoice.Boost;
                if (kb.digit2Key.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) powerPressed = (int)PowerChoice.Smoke;
                if (kb.digit3Key.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) powerPressed = (int)PowerChoice.Smash;
                if (kb.digit4Key.wasPressedThisFrame) powerPressed = (int)PowerChoice.Shadow;
            }
            if (powerPressed >= 0 && on) TryPower((PowerChoice)powerPressed);
            powerPressed = -1;

            ui.ShowPowerBar(on);
            if (!on) return;
            for (int i = 0; i < PowerBar.Count; i++)
            {
                var p = (PowerChoice)i;
                powerCanBuy[i] = powerBar.CanBuy(p) && Usable(p);
                powerLeft[i] = p == PowerChoice.Boost ? player.nitro : p == PowerChoice.Smoke ? smoke.EmitLeft
                             : p == PowerChoice.Smash ? player.burst : shadowLeft;
            }
            // pulse a power at the moment it helps most
            powerPulse[(int)PowerChoice.Smoke] = copsNear >= Smoke.CopsToSuggest;
            powerPulse[(int)PowerChoice.Smash] = smashThreat;
            powerPulse[(int)PowerChoice.Shadow] = copsNear >= 4 || (player.hearts == 1 && copsNear >= 1);
            if (powerPulse[(int)PowerChoice.Smoke] && powerCanBuy[(int)PowerChoice.Smoke]) Hint("smoke");
            ui.UpdatePowerBar(powerBar.Fraction, powerBar.Full, powerCanBuy, powerLeft, powerPulse);
            if (shadowLeft > 0f) ui.SetTint(UIManager.ShadowColor, .16f);
            else ui.SetTint(Color.clear, 0f);
        }

        /// <summary>Can this power start now (not mid-air, and not already running)? The bar's level is checked apart.</summary>
        bool Usable(PowerChoice p)
        {
            if (player.Airborne) return false;
            switch (p)
            {
                case PowerChoice.Boost: return player.nitro <= 0f;
                case PowerChoice.Smoke: return smoke.Ready;
                case PowerChoice.Smash: return player.burst <= 0f;
                default: return shadowLeft <= 0f;
            }
        }

        void TryPower(PowerChoice p)
        {
            // every tap answers: a shake and a buzz when it can't be bought now, a press-in and a tap when it is
            if (!Usable(p)) { ui.PowerFeedback((int)p, false); Haptics.Play(Haptic.Fail); return; }
            if (!powerBar.Buy(p))
            {
                ui.PowerFeedback((int)p, false);
                Haptics.Play(Haptic.Fail);
                Sfx.Play(Sound.Click, .5f);
                ui.Popup(Loc.T("pwNeed", Mathf.CeilToInt(PowerBar.Cost(p) - powerBar.Level)), PopRed);
                return;
            }
            ui.PowerFeedback((int)p, true);
            Haptics.Play(Haptic.Medium);
            var color = UIManager.PowerColor(p);
            bool powerStep = tutorial.Stage == TutorialStage.Power; // 
            switch (p)
            {
                case PowerChoice.Boost:
                    player.nitro = Mathf.Max(player.nitro, CarPerks.BoostSeconds(player.Def.Id));
                    Sfx.Play(Sound.Nitro);
                    cam.Shake(.25f);
                    ui.BigPop(Loc.T("pwBoostGo"), color);
                    break;
                case PowerChoice.Smoke:
                    smoke.Use();
                    puffTimer = 0f;
                    Sfx.Play(Sound.PowerUp, .8f);
                    ui.BigPop(Loc.T("smokeGo"), color);
                    break;
                case PowerChoice.Smash:
                    if (CarPerks.SmashIsShockwave(player.Def.Id)) { Shockwave(); break; } // Turbo Taxi
                    player.burst = CarPerks.SmashSeconds(player.Def.Id); // long enough to reach a roadblock ahead
                    Burst();
                    break;
                default:
                    shadowLeft = PowerBar.ShadowSeconds;
                    player.ghost = shadowLeft;
                    Sfx.Play(Sound.Shadow);
                    ui.Flash(color, .45f);
                    ui.BigPop(Loc.T("pwShadowGo"), color);
                    break;
            }
            run.Bought(p, elapsed);
            Haptics.Play(Haptic.Medium);
            if (powerStep && tutorial.BoughtPower()) ShowTutorialStep();
        }

        /// <summary>Adds to the power bar for playing well (only once the police are out).</summary>
        void FillBar(float amount)
        {
            if (!tutorial.HoldsPolice && powerBar.Add(amount)) BarFull();
        }

        /// <summary>The bar just filled up: a sound, a flash and a big word, so the player knows SHADOW is on offer.</summary>
        void BarFull()
        {
            Sfx.Play(Sound.BarFull);
            ui.Flash(UIManager.PowerGold, .22f);
            ui.BigPop(Loc.T("barFull"), UIManager.PowerGold);
            Haptics.Play(Haptic.Success);
            Hint("barFull");
        }

        /// <summary>The run just passed the player's best time: celebrate it now, not only on the game-over screen.</summary>
        void NewRecord()
        {
            recordShown = true;
            Sfx.Play(Sound.Record);
            ui.Flash(PopGold, .4f);
            ui.BigPop(Loc.T("newRecord"), PopGold);
            cam.Punch(.6f);
            Debris.Sparks(CityGrid.ToWorld(player.pos), 30);
            Haptics.Play(Haptic.Success);
        }

        void HideHint()
        {
            hintTimer = 0f;
            ui.ShowHint(null, null);
        }

        void SpawnCop(int stars)
        {
            var p = CityGrid.RandomRoadPoint(player.pos, 45f, 62f); // just off screen, so they reach you sooner
            var cop = new GameObject("Police").AddComponent<PoliceCar>();
            float facing = Mathf.Atan2(player.pos.y - p.y, player.pos.x - p.x);
            // a little faster than the starter car, so driving in a straight line is never enough
            float speed = 25f * (1f + .08f * stars), turn = 2.3f + .15f * stars;

            int swat = 0;
            foreach (var c in cops) if (c.kind == CopKind.Swat && !c.dead) swat++;
            var kind = CopKind.Car;
            float roll = Random.value;
            if (stars >= Cfg.SwatFromStars && swat < Cfg.MaxSwat && roll < .14f) kind = CopKind.Swat;
            else if (stars >= Cfg.BikeFromStars && roll < .4f) kind = CopKind.Bike;
            if (kind == CopKind.Bike) { speed *= 1.14f; turn *= 1.35f; }
            if (kind == CopKind.Swat) { speed *= .92f; turn *= .85f; }

            // plain police cars play a part: some cut you off at the junction ahead, some come from the side street
            var role = kind == CopKind.Car ? PoliceTactics.RoleFor(copSerial, stars) : CopRole.Chaser;
            copSerial++;
            cop.Init(p, facing, speed, turn, kind, false, role);
            cop.bornAt = elapsed; // its arrow blinks for a moment: a new police car is coming from there
            cops.Add(cop);
            if (kind == CopKind.Swat) Hint("swat");
        }

        void Crash(PoliceCar cop, bool reward)
        {
            if (cop.dead) return;
            cop.dead = true;
            var at = CityGrid.ToWorld(cop.pos);
            Debris.Burst(at);
            Debris.Sparks(at);
            Effects.Wreck(at);
            float near = Mathf.Clamp01(1f - Vector2.Distance(cop.pos, player.pos) / 60f);
            cam.Shake(.35f * (.4f + near));
            cam.Punch(.5f * near);
            Sfx.Play(Sound.Crash, .35f + .65f * near);
            if (!reward) return;
            runCrashes++;
            if (cop.kind == CopKind.Boss)
            {
                runBosses++;
                int bonus = style.Apply(Cfg.BossReward);
                runCoins += bonus;
                ui.Popup(Loc.T("bossDown", bonus), PopGold);
                Haptics.Play(Haptic.Success);
            }

            // near crashes pay in full and build a combo; far ones pay a token coin (see CrashPay)
            float distance = Vector2.Distance(cop.pos, player.pos);
            int pay = style.Apply(crashPay.Crash(distance, elapsed));
            runCoins += pay;
            int combo = crashPay.Combo;
            if (distance <= CrashPay.NearDistance)
                ui.Popup(combo > 1 ? Loc.T("combo", combo, pay) : Loc.T("crash", pay), combo > 1 ? PopRed : PopGold);
            if (near > .5f) Haptics.Play(Haptic.Light);
            Mission(MissionKind.Crash, 1);
        }

        /// <summary>
        /// The player drove their nose into a police car (or rammed it with the ram power-up): it is wrecked
        /// and pays a bonus on top of the crash combo (see Core/Bump.cs), with a gold flash and a big "+N".
        /// </summary>
        void HeadOn(PoliceCar cop, bool rammed)
        {
            if (cop.dead) return;
            Crash(cop, false); // the wreck, the shake and the sound, without the ordinary crash pay
            runCrashes++;
            int pay = style.Apply(Bump.HeadOnReward + crashPay.Crash(0f, elapsed));
            runCoins += pay;
            if (!rammed) player.speed *= Bump.HeadOnSpeedKept; // the bump costs a little speed
            cam.Punch(.6f);
            ui.Flash(PopGold, .3f);
            ui.BigPop(Loc.T(rammed ? "ram" : "headOn", pay), PopGold);
            Haptics.Play(Haptic.Medium);
            Mission(MissionKind.Crash, 1);
        }

        /// <summary>With the ram power-up on, anything you touch is rammed; the interceptor loses a hit point instead.</summary>
        void Rammed(PoliceCar cop)
        {
            if (cop.kind == CopKind.Boss) { BossHit(cop); cop.speed = 0f; return; }
            HeadOn(cop, true);
        }

        /// <summary>A police car hit the player's side or tail: it costs coins (the life is taken by Hurt), with a red flash and a big "-N".</summary>
        void SideHit(BumpKind bump)
        {
            int lose = Bump.Penalty(runCoins - banked); // coins already banked (before a continue) stay banked
            runCoins -= lose;
            ui.Flash(PopRed, .45f);
            ui.BigPop(Loc.T(bump == BumpKind.Rear ? "hitRear" : "hitSide", lose), PopRed);
            Hint("sideHit");
        }

        void Hurt(int damage, string cause)
        {
            lastHit = cause;
            // a single hit never ends the run from full health, even a SWAT van's
            if (player.hearts >= player.Stats.Hearts) damage = Mathf.Min(damage, player.hearts - 1);
            player.hearts -= damage;
            player.invulnerable = Cfg.HitGraceSeconds;
            cam.Shake(1f);
            cam.Punch(1f);
            Debris.Sparks(CityGrid.ToWorld(player.pos), 22);
            Sfx.Play(Sound.Hurt);
            Haptics.Play(Haptic.Heavy);
            if (damage > 1) ui.Popup(Loc.T("swatHit"), PopRed);
            if (player.hearts <= 0) GameOver();
        }

        void UpdateCoins(float dt)
        {
            int picked = 0;
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                var c = coins[i];
                var cp = new Vector2(c.position.x, c.position.z);
                c.GetChild(0).localRotation = Quaternion.Euler(0f, Time.time * 150f + i * 40f, 0f) * Quaternion.Euler(90f, 0f, 0f);
                float d = Vector2.Distance(cp, player.pos);
                if (player.magnet > 0f && d < Cfg.MagnetRange)
                {
                    // the magnet pulls coins in, faster the closer they get
                    cp = Vector2.MoveTowards(cp, player.pos, (30f + 200f / Mathf.Max(d, 1f)) * dt);
                    c.position = new Vector3(cp.x, c.position.y, cp.y);
                    d = Vector2.Distance(cp, player.pos);
                }
                if (d < Cfg.CoinPickupDistance) picked++;
                if (d < Cfg.CoinPickupDistance || d > 95f)
                {
                    // reuse the coin somewhere else instead of destroying it
                    var p = CityGrid.RandomRoadPoint(player.pos, 18f, 85f);
                    c.position = CityGrid.ToWorld(p, 1.2f);
                }
            }
            while (coins.Count < Cfg.CoinsOnMap)
            {
                var p = CityGrid.RandomRoadPoint(player.pos, 18f, 85f);
                var coin = new GameObject("Coin"); // its first child is the coin, standing up and spinning
                coin.transform.position = CityGrid.ToWorld(p, 1.2f);
                Prims.GlowBox(coin.transform, Vector3.zero, new Vector3(1.4f, .09f, 1.4f), CoinColor, 1.8f, PrimitiveType.Cylinder);
                Prims.SoftFlat(coin.transform, new Vector3(0f, -1.12f, 0f), Vector2.one * 4f,
                               Prims.SoftMat(new Color(1.3f, .9f, .25f, .6f), Prims.SoftShape.Disc, true)); // its light on the road
                coins.Add(coin.transform);
            }
            if (picked > 0)
            {
                runCoins += style.Apply(picked);
                run.Coins(picked);
                FillBar(picked * PowerBar.CoinFill); // the power bar fills from coins, heists and deposits
                Sfx.Play(Sound.Coin, .55f);
                Mission(MissionKind.Coins, picked);
            }
        }

        // ---------------- states ----------------

        void ClearWorld()
        {
            foreach (var c in cops) Prims.Recycle(c.gameObject);
            cops.Clear();
            foreach (var c in coins) Prims.Recycle(c.gameObject);
            coins.Clear();
            powerUps.Clear();
            objectives.Clear();
            traffic.Clear();
            spikes.Clear();
            ramps.Clear();
            smokeTrail.Clear();
            smoke.Reset();
            copsNear = 0;
            powerBar.Reset();
            powerPressed = -1;
            shadowLeft = 0f;
            smashThreat = false;
            ui.ShowPowerBar(false);
            HideHint();
            if (heli) { Prims.Recycle(heli.gameObject); heli = null; }
            spotted = false;
            Effects.Clear();
            ui.UpdateArrows(null, null, Vector3.zero);
            ui.UpdateThreat(null, null);
            ui.UpdateGoals(null, null, Vector3.zero, "", Color.white, 0f);
        }

        void ToMenu() => ToMenu("");

        void ToMenu(string message)
        {
            Time.timeScale = 1f;
            state = State.Menu;
            ClearWorld();
            InitPlayer();
            Weather.Apply(WeatherKind.Clear, player.transform);
            ui.SetRain(false);
            Missions.EnsureToday(save);
            EnsureDaily();
            ui.ShowMenu(save, message);
            if (WhatsNew.ShowCard(save.tutorialSeen, save.whatsNewSeen)) { whatsNewOpen = true; ui.ShowWhatsNew(); }
        }

        /// <summary>The "what's new" card was closed: seen for this version, back to the menu.</summary>
        void CloseWhatsNew()
        {
            if (!whatsNewOpen) return;
            whatsNewOpen = false;
            save.whatsNewSeen = WhatsNew.Version;
            save.Save();
            ui.ShowMenu(save);
        }

        void StartRun() => Begin(false);

        /// <summary>
        /// Started with the environment variable CHASE_FPS=1: drives by itself for 40 seconds at five stars, prints the frame rate, and
        /// quits. Nothing is saved. On Android: adb shell am start -n com.tamirbanay.chase/com.unity3d.player.UnityPlayerGameActivity --es CHASE_FPS 1
        /// </summary>
        static bool MeasureAsked()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            return intent.Call<string>("getStringExtra", "CHASE_FPS") == "1";
#else
            return System.Environment.GetEnvironmentVariable("CHASE_FPS") == "1";
#endif
        }

        IEnumerator MeasureFrames()
        {
            yield return new WaitForSecondsRealtime(4f);
            save.tutorialSeen = 99;
            StartRun();
            while (heat.Stars < Cfg.MaxStars) heat.AddStar();
            var times = new List<float>();
            float started = Time.realtimeSinceStartup, next = started + 10f;
            while (Time.realtimeSinceStartup < started + 40f)
            {
                player.hearts = 3;
                if (Time.frameCount % 90 < 30) player.heading -= 1.2f * Time.deltaTime; // wanders through corners
                times.Add(Time.unscaledDeltaTime);
                if (Time.realtimeSinceStartup >= next)
                {
                    times.Sort();
                    float sum = 0f;
                    foreach (float t in times) sum += t;
                    Debug.Log($"CHASEFPS average {times.Count / sum:0.0} slowest1% {1f / times[times.Count * 99 / 100]:0.0} police {cops.Count} weather {Weather.Current} scale {SteadyFrames.Scale:0.00} {SystemInfo.graphicsDeviceName}");
                    times.Clear();
                    next += 10f;
                }
                yield return null;
            }
            Application.Quit();
        }

        void StartDaily() => Begin(true);

        /// <summary>Today's challenge, and resets yesterday's progress.</summary>
        void EnsureDaily()
        {
            daily = Daily.For(System.DateTime.Now);
            string today = Daily.Key(System.DateTime.Now);
            if (save.dailyDay == today) return;
            save.dailyDay = today;
            save.dailyBest = 0;
            save.dailyDone = false;
            save.Save();
        }

        void Begin(bool isDaily)
        {
            Time.timeScale = 1f;
            ClearWorld();
            InitPlayer();
            run = new RunStats { car = save.car }; lastHit = ""; copSerial = 0;
            ui.SetSignature(CarPerks.Signature(save.car), CarPerks.SmashIsShockwave(save.car));
            elapsed = 0f; chaseStart = 0f; runCoins = 0; banked = 0; spawnTimer = Ramp.FirstCopAfter; continues = 0; doubled = false; doubleBonus = 0;
            roadblockTimer = Cfg.RoadblockEvery; crashPay.Reset(); rampPlaced = false;
            spikesTimer = Cfg.SpikesEvery; bossTimer = Cfg.BossFirstAt; styleCooldown = 0f;
            recordShown = false;
            runCrashes = runHeists = runEscapes = runBosses = xpGranted = 0;
            style.Reset();
            heat.Reset();
            heat.EscapeTime = player.Def.Id == "sedan" ? Cfg.SedanEscapeSeconds : Heat.EscapeSeconds;
            // the tutorial runs once per Tutorial.Version (so testers who saw the old hint see the new one), never on a daily
            bool firstRun = !isDaily && WhatsNew.ShowTutorial(save.tutorialSeen);
            objectives.Near = firstRun;
            objectives.Begin(player.pos, firstRun);

            EnsureDaily();
            dailyRun = lastDaily = isDaily;
            dailyWon = false;
            var weather = firstRun ? WeatherKind.Clear : Weather.Roll();
            if (dailyRun)
            {
                weather = daily.Rule == DailyRule.NightShift ? WeatherKind.Night : daily.Rule == DailyRule.Storm ? WeatherKind.Rain : WeatherKind.Clear;
                if (daily.Rule == DailyRule.FiveStars) for (int i = 0; i < Cfg.MaxStars - 1; i++) heat.AddStar();
                if (daily.Rule == DailyRule.GlassCar) player.hearts = 1;
            }
            Weather.Apply(weather, player.transform);
            ui.SetRain(weather == WeatherKind.Rain);
            if (firstRun) tutorial.Start(); else tutorial.Skip();
            labelArrows = firstRun; shopHinted = false;
            ui.LabelArrows = firstRun;
            Missions.EnsureToday(save);
            state = State.Playing;
            ui.ShowHud();
            ui.SnapCoins(0);
            cam.ResetView();
            ShowTutorialStep();
            ui.UpdateHud(player.hearts, Stars, elapsed, runCoins);
            if (dailyRun) ui.Popup(DailyText(daily), PopGold);
            else if (weather == WeatherKind.Rain) ui.Popup(Loc.T("rain"), PopBlue);
            else if (weather == WeatherKind.Night) ui.Popup(Loc.T("night"), PopBlue);
        }

        public static string DailyText(Daily.Challenge c) => Loc.T("d_" + c.Rule, c.Target);

        void InitPlayer()
        {
            var def = Cars.Get(save.car);
            player.Init(def, Cars.Stats(def, save.UpgradesFor(def.Id)), save.paint);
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
            // a run that ends mid shadow: drop the tint and the shimmer, which only TickPowers clears
            shadowLeft = 0f;
            player.ghost = 0f;
            ui.SetTint(Color.clear, 0f);
            Debris.Burst(CityGrid.ToWorld(player.pos), 24);
            Effects.Wreck(CityGrid.ToWorld(player.pos));
            Sfx.Play(Sound.Crash);
            Haptics.Play(Haptic.Fail);
            player.gameObject.SetActive(false);
            ui.UpdateArrows(null, null, Vector3.zero);
            ui.UpdateThreat(null, null);
            ui.UpdateGoals(null, null, Vector3.zero, "", Color.white, 0f);
            int seconds = Mathf.FloorToInt(elapsed);
            Mission(MissionKind.Survive, seconds);
            BankCoins();
            bool newBest = seconds > save.best;
            if (newBest) { save.best = seconds; save.Save(); }
            lastPlace = save.AddRun(seconds); // taken back out if the player continues this run
            run.Died(lastHit, elapsed);
            RunStats.Add(save.runLog, run); // taken back out too if the player continues
            save.Save();
            Debug.Log("[RunStats] " + run.Summary() + "\n[RunStats] " + RunStats.Averages(save.runLog));
            recorded = seconds;
            if (dailyRun)
            {
                int progress = Daily.Progress(daily, seconds, runHeists, runCrashes);
                save.dailyBest = Mathf.Max(save.dailyBest, progress);
                if (board.Ready) board.SubmitDaily(progress);
            }
            GrantXp(seconds);
            StartCoroutine(ShowOverLater(seconds, newBest));
        }

        string overExtra = "";

        /// <summary>XP for the run so far (a continued run only adds what is new) and any rank-up reward.</summary>
        void GrantXp(int seconds)
        {
            int total = Ranks.RunXp(seconds, runCrashes, runHeists, runEscapes, runBosses);
            int gain = Mathf.Max(0, total - xpGranted);
            xpGranted = total;
            int before = Ranks.RankOf(save.xp);
            save.xp += gain;
            int after = Ranks.RankOf(save.xp);
            overExtra = Loc.T("xpGain", gain);
            if (after > before)
            {
                int reward = Ranks.RankUpReward(before, after);
                save.coins += reward;
                overExtra += "    " + Loc.T("rankUp", Ranks.NameOf(after), reward);
                Sfx.Play(Sound.Mission);
            }
            if (dailyRun) overExtra += "    " + Loc.T("dailyResult", Daily.Progress(daily, seconds, runHeists, runCrashes), daily.Target);
            save.Save();
        }

        IEnumerator ShowOverLater(int seconds, bool newBest)
        {
            yield return new WaitForSecondsRealtime(.7f); // let the explosion play
            if (state != State.Over) yield break;
            overNewBest = newBest;
            ShowOverScreen();
        }

        /// <summary>The game-over screen with the rewarded ads still on offer for this run.</summary>
        void ShowOverScreen()
        {
            bool ready = ads.RewardedReady;
            string extra = doubleBonus > 0 ? overExtra + "    " + Loc.T("coinsDoubled", doubleBonus) : overExtra;
            ui.ShowOver(Mathf.FloorToInt(elapsed), runCoins + doubleBonus, save.best, overNewBest,
                        AdRewards.CanContinue(continues, ready), AdRewards.IsLastContinue(continues),
                        AdRewards.CanDouble(doubled, runCoins, ready), save.topRuns, lastPlace, extra);
        }

        /// <summary>"x2 COINS": a rewarded ad that adds the run's coins again, once per run.</summary>
        void DoubleCoins()
        {
            if (state != State.Over || !AdRewards.CanDouble(doubled, runCoins, ads.RewardedReady)) return;
            doubled = true;
            state = State.Ad;
            ads.ShowRewarded(watched =>
            {
                state = State.Over;
                if (watched)
                {
                    doubleBonus = AdRewards.DoubleBonus(runCoins);
                    save.coins += doubleBonus;
                    save.Save();
                    Sfx.Play(Sound.Mission);
                }
                ShowOverScreen();
            });
        }

        /// <summary>"New run" on the game-over screen: an interstitial first when one is due (see AdPacing).</summary>
        void AgainAfterOver()
        {
            if (state != State.Over) return;
            pacing.RunFinished();
            if (pacing.InterstitialDue(save.noAds) && ads.InterstitialReady)
            {
                state = State.Ad;
                ads.ShowInterstitial(() => { pacing.InterstitialShown(); AfterInterstitial(); });
                return;
            }
            Begin(lastDaily);
        }

        /// <summary>After an interstitial: once per session, offer Remove ads before the next run starts.</summary>
        void AfterInterstitial()
        {
            if (removeAdsOffer.ShouldOffer(save.noAds, shop.Ready))
            {
                removeAdsOffer.Offered();
                offerOpen = true;
                state = State.Ad;
                ui.ShowOffer(shop.RemoveAdsPrice);
                return;
            }
            Begin(lastDaily);
        }

        void CloseOffer()
        {
            if (!offerOpen) return;
            offerOpen = false;
            Begin(lastDaily);
        }

        /// <summary>Remove ads is owned (bought now, or found on the account): no more interstitials, saved at once.</summary>
        void RemoveAdsOwned()
        {
            bool isNew = !save.noAds;
            if (isNew) { save.noAds = true; save.Save(); }
            if (offerOpen) CloseOffer(); // bought from the offer: on with the run
            else if (isNew && state == State.Menu) ui.MenuNote("adsRemoved", true);
        }

        void Revive()
        {
            if (state != State.Over || !AdRewards.CanContinue(continues, ads.RewardedReady)) return;
            continues++;
            state = State.Ad;
            ads.ShowRewarded(watched =>
            {
                if (!watched) { state = State.Over; ShowOverScreen(); return; } // no reward: the screen again, this continue used
                if (lastPlace > 0) { save.topRuns.Remove(recorded); save.Save(); lastPlace = 0; }
                if (save.runLog.Count > 0 && save.runLog[save.runLog.Count - 1] == run) save.runLog.RemoveAt(save.runLog.Count - 1); // the run goes on
                for (int i = cops.Count - 1; i >= 0; i--)
                    if (Vector2.Distance(cops[i].pos, player.pos) < 60f) { Prims.Recycle(cops[i].gameObject); cops.RemoveAt(i); }
                player.gameObject.SetActive(true);
                player.hearts = 1;
                player.invulnerable = 2.5f;
                player.speed = 0f;
                state = State.Playing;
                ui.ShowHud();
                ui.Popup(Loc.T("getReady"), PopBlue);
            });
        }

        string paintAsked = ""; // the paint whose price was shown by the first tap (see Paints.OnTap)

        /// <summary>A paint swatch in the garage: wear it, or (two taps) buy it.</summary>
        void TapPaint(string id)
        {
            if (state != State.Menu) return;
            int coins = save.coins;
            string worn = save.paint;
            var result = Paints.OnTap(id, save.paintsOwned, ref coins, ref worn, ref paintAsked);
            var p = Paints.Get(id);
            switch (result)
            {
                case Paints.Tap.AskToBuy: ui.ShowMenu(save, Loc.T("paintAsk", p.Price)); return;
                case Paints.Tap.TooPoor: ui.ShowMenu(save, Loc.T("need", p.Price - save.coins)); return;
            }
            if (result == Paints.Tap.Bought) Sfx.Play(Sound.Mission); else Sfx.Play(Sound.Click);
            save.coins = coins;
            save.paint = worn;
            save.Save();
            InitPlayer();
            CarPreview.Repaint(worn);
            ui.ShowMenu(save);
        }

        void SelectCar(string id)
        {
            var car = Cars.Get(id);
            if (!save.owned.Contains(id))
            {
                int need = Ranks.CarRank(id);
                if (Ranks.RankOf(save.xp) < need) { ui.ShowMenu(save, Loc.T("needRank", need)); return; }
                if (save.coins < car.Price) { ui.ShowMenu(save, Loc.T("need", car.Price - save.coins)); return; }
                save.coins -= car.Price;
                save.owned.Add(id);
                Sfx.Play(Sound.Mission);
            }
            save.car = id;
            save.Save();
            InitPlayer();
            ui.ShowMenu(save);
        }

        /// <summary>Buys the next level of an upgrade for the selected car. stat: 0 speed, 1 handling, 2 armor.</summary>
        void Upgrade(int stat)
        {
            var up = save.UpgradesFor(save.car);
            int level = stat == 0 ? up.speed : stat == 1 ? up.handling : up.armor;
            int max = stat == 2 ? Cfg.MaxArmor : Cfg.MaxUpgrade;
            if (level >= max) return;
            int price = Cfg.UpgradePrice[level];
            if (save.coins < price) { ui.ShowMenu(save, Loc.T("need", price - save.coins)); return; }
            save.coins -= price;
            if (stat == 0) up.speed++; else if (stat == 1) up.handling++; else up.armor++;
            save.Save();
            Sfx.Play(Sound.PowerUp);
            Haptics.Play(Haptic.Medium);
            InitPlayer();
            ui.ShowMenu(save);
        }
    }
}
