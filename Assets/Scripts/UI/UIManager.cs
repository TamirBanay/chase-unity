using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Chase
{
    /// <summary>
    /// Builds every screen in code (HUD, menu + garage + missions, game over, ad, pause) so the project needs no scene setup.
    /// Laid out for a landscape phone. Rounded shapes and arrows are drawn into small textures at start-up.
    /// All words come from Loc.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public event Action OnStart, OnDaily, OnRevive, OnAgain, OnGarage, OnPause, OnResume, OnQuit, OnToggleSound, OnPrivacy, OnSkipTutorial, OnTutorial,
                            OnBuyRemoveAds, OnRestore, OnOfferLater, OnDoubleCoins, OnWhatsNewOk;
        public static readonly Color SmokeColor = new Color(.84f, .87f, .91f);
        static readonly Color SmokeWait = new Color(.36f, .39f, .44f);

        /// <summary>A power from the power bar was tapped (its PowerChoice as an int).</summary>
        public event Action<int> OnPower;

        // the power bar, bottom centre (see Core/PowerBar.cs): the bar, and a button for each power with its price
        public static readonly Color ShadowColor = Prims.Hex("#7b6cf0");
        public static readonly Color PowerGold = Prims.Hex("#ffc533");
        /// <summary>Each power's colour, in PowerChoice order.</summary>
        public static Color PowerColor(PowerChoice p) =>
            p == PowerChoice.Boost ? PowerUps.NitroColor : p == PowerChoice.Smoke ? SmokeColor : p == PowerChoice.Smash ? PowerUps.RamColor : ShadowColor;
        static readonly string[] PowerNameKeys = { "pwBoost", "pwSmoke", "pwSmash", "pwShadow" };
        GameObject powerStrip;
        RectTransform powerFill;
        Image powerFillImg;
        const float PowerBarWidth = 880f;
        // the power buttons, bigger than before (they were 170x124: hard to hit with a thumb mid-chase)
        const float PowerBtnW = 210f, PowerBtnH = 150f, PowerBtnGap = 222f, PowerBtnY = 24f;
        readonly RectTransform[] powerBtns = new RectTransform[PowerBar.Count];
        // each button's touch area: wider than the button (no gaps between them) and down to the screen's edge
        readonly RectTransform[] powerHits = new RectTransform[PowerBar.Count];
        RectTransform powerBarRect;
        // feedback: a press-in on a buy, a shake when the bar is too low (seconds since each)
        readonly float[] powerPressAge = { 9f, 9f, 9f, 9f }, powerDenyAge = { 9f, 9f, 9f, 9f };
        readonly GameObject[] powerStars = new GameObject[PowerBar.Count];
        readonly Image[] powerImgs = new Image[PowerBar.Count];
        readonly Text[] powerNames = new Text[PowerBar.Count], powerCosts = new Text[PowerBar.Count];
        readonly bool[] powerCouldBuy = new bool[PowerBar.Count];
        readonly float[] powerPopAge = { 9f, 9f, 9f, 9f, 9f };
        Image tintImg; // a light full-screen tint while slow-mo or shadow is on
        Text hudBestText; // "BEST 1:23" under the time, then "NEW RECORD"
        public event Action<string> OnSelectCar, OnPaint;
        public event Action<int> OnUpgrade;

        static readonly Color Gold = Prims.Hex("#ffc533"), Ink = Prims.Hex("#f4f5f7"), Muted = Prims.Hex("#a9b1bd");
        static readonly Color Red = Prims.Hex("#ff4d57"), Green = Prims.Hex("#4dff9a");
        static readonly Color Card = Prims.Hex("#232833"), CardHi = Prims.Hex("#2e3442"), Dark = Prims.Hex("#15181d");
        static readonly Color Pill = new Color(.08f, .09f, .12f, .72f);
        static readonly Color Shade = new Color(.05f, .06f, .09f, .78f);
        static readonly Color Dim = new Color(1f, 1f, 1f, .18f);

        Font font;
        Sprite rounded, circle, arrow;
        RectTransform safe, carGrid, missionList, upgradeRow, paintRow, perkChip, arrowLayer;
        GameObject hud, menu, over, ad, pause, tutorial, offer, whatsNew, credits;
        GameObject removeAdsBtn, restoreBtn;
        Text removeAdsText, offerBuyText, storeNote;
        string shownPrice;
        GameObject privacyBtn;
        Text timeText, coinText, bestText, bankText, msgText, overStats, newBestText, topRunsText, adText, soundText, pauseSoundText, adTitle;
        readonly List<Image> hearts = new List<Image>(), stars = new List<Image>();
        readonly List<(Text text, string key)> labels = new List<(Text, string)>();
        RectTransform heartRow;
        Button reviveBtn, doubleBtn;
        Text reviveText;
        Rect lastSafe;

        // power-up timers under the lives
        readonly RectTransform[] powerPills = new RectTransform[3];
        readonly Text[] powerTexts = new Text[3];
        static readonly string[] PowerKeys = { "nitro", "ramPower", "magnet" };

        // floating messages ("+5", "COMBO x3", ...)
        class Pop { public Text text; public Color color; public float age = 99f, lift; }
        readonly Pop[] pops = new Pop[6];
        int nextPop;

        // collisions with the police: a full-screen tint and a big word in the middle ("HEAD-ON +15", "HIT FROM BEHIND -10")
        Image flashImg;
        float flashAlpha;
        Color flashColor;
        Text bigText;
        float bigAge = 99f;
        Color bigColor;
        const float BigLife = 1.1f;

        /// <summary>Tints the whole screen with a colour that fades out quickly; strength is the starting opacity (0 to 1).</summary>
        public void Flash(Color color, float strength)
        {
            flashColor = color;
            flashAlpha = Mathf.Max(flashAlpha, strength);
        }

        /// <summary>A big message in the middle of the screen, above the car, that pops in and fades: for things you must notice at once.</summary>
        public void BigPop(string text, Color color)
        {
            bigText.text = text;
            bigColor = color;
            bigAge = 0f;
            bigText.gameObject.SetActive(true);
        }

        // white streaks rushing out from the centre while nitro is on
        const int LineCount = 22;
        readonly List<(RectTransform rt, Image img, Vector2 dir, float phase, float speed)> lines =
            new List<(RectTransform, Image, Vector2, float, float)>();
        float linesOn, linesWant;

        /// <summary>0 hides the nitro speed lines, 1 shows them; they fade in and out.</summary>
        public void SpeedLines(float amount) => linesWant = amount;

        // arrows at the screen edge pointing at police that are off screen: police from about the same direction share
        // one arrow (no count: Tamir found the numbers confusing), and an arrow blinks while a police car it stands for has just arrived (see Core/ArrowGroups.cs)
        static int MaxArrows => ArrowGroups.MaxArrows;
        readonly List<Image> arrows = new List<Image>();
        readonly List<(float angle, float distance, float age, bool heavy)> arrowScratch = new List<(float, float, float, bool)>();

        // money moments (0.2.9): coins fly from the car, the coin counter counts up with ticks (see Core/CoinTicker.cs),
        // and a pill next to it shows the loot you are carrying until you deposit it
        readonly CoinTicker coinTicker = new CoinTicker();
        int coinTarget;
        bool tickSounds;
        RectTransform coinPill, lootPill, flyLayer;
        Text lootText;
        float coinPunch, lootPunch;
        class Fly { public RectTransform rt; public Vector2 from, ctrl, to; public float age = 99f, delay, life; public bool toCoins; }
        const int FlyCount = 18;
        readonly List<Fly> flies = new List<Fly>();
        static readonly Color LootPillColor = new Color(.30f, .21f, .03f, .86f);

        // goals: bigger coloured arrows (heist, drop-off, workshop), the goal line, and the escape bar
        const int MaxGoalArrows = 2;
        readonly List<Image> goalArrows = new List<Image>();
        RectTransform goalPill, escapeBar, escapeFill;
        Text goalText;
        const float EscapeWidth = 360f;

        // first-run tutorial: the step card, and words next to the arrows and beams ("ROB", "DEPOSIT", "POLICE", "REPAIR")
        GameObject tutorialCard, tapHalves;
        GameObject hintCard;                 // first-time hint card under the goal
        Text hintTitle, hintText;
        Text tutorialStep, tutorialText;
        readonly List<Text> goalLabels = new List<Text>();
        Text policeLabel;

        /// <summary>Puts a word next to each goal arrow and the nearest police arrow, saying what it points at.</summary>
        public bool LabelArrows { get; set; } // the first run: the POLICE word next to the red arrows too

        // style multiplier under the coins, rain streaks, rank line, ability line, the extra game-over line
        Text styleText, rankText, abilityText, overExtraText;
        const int RainCount = 46;
        readonly List<(RectTransform rt, float x, float phase, float speed)> rain = new List<(RectTransform, float, float, float)>();
        RectTransform rainLayer;
        bool raining;
        static readonly Color StyleColor = Prims.Hex("#c77dff");

        public void Build()
        {
            // Russo One (SIL Open Font License, see Resources/Fonts/RussoOne-OFL.txt); the system font is the fallback
            font = Resources.Load<Font>("Fonts/RussoOne-Regular");
            if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Avenir Next", "Helvetica Neue", "Arial" }, 64);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded = MakeRoundedSprite(32, 72);
            circle = MakeRoundedSprite(32, 64);
            arrow = MakeArrowSprite(64);

            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); // landscape
            scaler.matchWidthOrHeight = 1f; // keep sizes steady by screen height

            safe = NewRect("Safe area", canvasGo.transform);
            ApplySafeArea();

            var c = new Vector2(.5f, .5f);
            BuildHud();
            BuildMenu();

            // ---- Game over ----
            over = Screen_("Game over", true);
            var busted = L(Label(over.transform, "", 170, Red, c, new Vector2(0, 330), new Vector2(1200, 200)), "busted");
            busted.fontStyle = Heavy;
            AddShadow(busted, 8);
            overStats = Label(over.transform, "", 50, Ink, c, new Vector2(0, 205), new Vector2(1400, 80));
            newBestText = L(Label(over.transform, "", 46, Gold, c, new Vector2(0, 140), new Vector2(1000, 70)), "newbest");
            newBestText.fontStyle = Heavy;
            topRunsText = Label(over.transform, "", 34, Muted, c, new Vector2(0, 84), new Vector2(1400, 60));
            overExtraText = Label(over.transform, "", 34, Gold, c, new Vector2(0, 30), new Vector2(1600, 50));
            overExtraText.fontStyle = Heavy;
            // the optional rewarded ads, side by side (one alone sits in the middle; see ShowOver)
            reviveBtn = Btn(over.transform, "", c, new Vector2(-215, -60), new Vector2(410, 140), Gold, Dark, () => OnRevive?.Invoke(), 40);
            reviveText = reviveBtn.GetComponentInChildren<Text>();
            doubleBtn = Btn(over.transform, "doubleCoins", c, new Vector2(215, -60), new Vector2(410, 140), Gold, Dark, () => OnDoubleCoins?.Invoke(), 40);
            Btn(over.transform, "newrun", c, new Vector2(-200, -230), new Vector2(380, 120), CardHi, Ink, () => OnAgain?.Invoke());
            Btn(over.transform, "toGarage", c, new Vector2(200, -230), new Vector2(380, 120), CardHi, Ink, () => OnGarage?.Invoke());

            // ---- Simulated ad ----
            ad = Screen_("Ad", true);
            adTitle = Label(ad.transform, "", 44, Muted, c, new Vector2(0, 150), new Vector2(1400, 70));
            var ring = Box(ad.transform, circle, CardHi, c, new Vector2(0, -40), new Vector2(260, 260), 0);
            adText = Label(ring, "3", 150, Ink, c, Vector2.zero, new Vector2(260, 260));
            adText.fontStyle = Heavy;

            // ---- Pause ----
            pause = Screen_("Pause", true);
            var paused = L(Label(pause.transform, "", 150, Ink, c, new Vector2(0, 220), new Vector2(1000, 180)), "paused");
            paused.fontStyle = Heavy;
            AddShadow(paused, 6);
            Btn(pause.transform, "resume", c, new Vector2(0, 30), new Vector2(560, 140), Gold, Dark, () => OnResume?.Invoke());
            Btn(pause.transform, "quit", c, new Vector2(0, -140), new Vector2(560, 120), CardHi, Ink, () => OnQuit?.Invoke());
            // sound on/off while paused too (Tamir: no need to quit the run to mute it)
            pauseSoundText = Btn(pause.transform, "", c, new Vector2(0, -280), new Vector2(560, 110), CardHi, Ink, () => OnToggleSound?.Invoke(), 36)
                             .GetComponentInChildren<Text>();

            // ---- What's new: once after an update, for players who have played before (see WhatsNew) ----
            // the cars' licence (CC BY 4.0) asks for the author, the source, the licence and that they were changed
            credits = Screen_("Credits", true);
            L(Label(credits.transform, "", 90, Gold, c, new Vector2(0, 400), new Vector2(1400, 120)), "credits");
            var card = Box(credits.transform, rounded, Pill, c, new Vector2(0, 20), new Vector2(1640, 620), 36);
            Label(card, CreditsText, 30, Ink, c, Vector2.zero, new Vector2(1560, 590));
            Btn(credits.transform, "licence", c, new Vector2(-290, -400), new Vector2(460, 110), CardHi, Ink,
                () => Application.OpenURL("https://creativecommons.org/licenses/by/4.0/"), 36);
            Btn(credits.transform, "creditsAuthor", c, new Vector2(190, -400), new Vector2(460, 110), CardHi, Ink,
                () => Application.OpenURL("https://sketchfab.com/DanielZhabotinsky"), 36);
            Btn(credits.transform, "back", c, new Vector2(580, -400), new Vector2(280, 110), Gold, Dark, () => Show(menu), 40);

            whatsNew = Screen_("What's new", true);
            var wnTitle = L(Label(whatsNew.transform, "", 110, Gold, c, new Vector2(0, 330), new Vector2(1400, 140)), "whatsNewTitle");
            wnTitle.fontStyle = Heavy;
            AddShadow(wnTitle, 6);
            for (int i = 0; i < WhatsNew.Lines; i++)
            {
                var row = Box(whatsNew.transform, rounded, Pill, c, new Vector2(0, 185 - i * 115), new Vector2(1660, 96), 36);
                L(Label(row, "", 33, Ink, c, Vector2.zero, new Vector2(1620, 90)), "whatsNew" + (i + 1));
            }
            Btn(whatsNew.transform, "whatsNewOk", c, new Vector2(0, -330), new Vector2(520, 130), Gold, Dark, () => OnWhatsNewOk?.Invoke(), 48);

            // ---- Remove ads offer (after an interstitial, once per session) ----
            offer = Screen_("Remove ads offer", true);
            var offerTitle = L(Label(offer.transform, "", 120, Gold, c, new Vector2(0, 230), new Vector2(1400, 150)), "offerTitle");
            offerTitle.fontStyle = Heavy;
            AddShadow(offerTitle, 6);
            L(Label(offer.transform, "", 44, Ink, c, new Vector2(0, 100), new Vector2(1500, 70)), "offerText");
            offerBuyText = Btn(offer.transform, "", c, new Vector2(0, -60), new Vector2(720, 140), Gold, Dark, () => OnBuyRemoveAds?.Invoke(), 50)
                           .GetComponentInChildren<Text>();
            Btn(offer.transform, "offerLater", c, new Vector2(0, -220), new Vector2(420, 110), CardHi, Ink, () => OnOfferLater?.Invoke());

            Relabel();
        }

        // Russo One is already a heavy face with a single weight; Unity's fake bold would only smear it
        const FontStyle Heavy = FontStyle.Normal;

        const float ColW = 840f;
        const float CardY = -240f; // the tutorial and hint cards' top edge: under the goal, so they never cover the car
        RectTransform leftCol, rightCol;

        /// <summary>Scales the two menu columns down when the screen is too narrow for both side by side.</summary>
        void FitMenu()
        {
            if (!leftCol) return;
            Canvas.ForceUpdateCanvases();
            float w = safe.rect.width, h = safe.rect.height;
            float k = Mathf.Min(1f, (w - 120f) / (2f * ColW), h / 1080f);
            leftCol.localScale = rightCol.localScale = Vector3.one * k;
            leftCol.anchoredPosition = new Vector2(40, 0);
            rightCol.anchoredPosition = new Vector2(-40, 0);
        }

        void BuildMenu()
        {
            var c = new Vector2(.5f, .5f);
            menu = Screen_("Menu", true);

            // ---- left: title, records, today's missions ----
            // Two columns pinned to the screen edges; FitMenu shrinks them together on narrow screens
            // so the garage never runs into the title and missions.
            leftCol = NewRect("Left column", menu.transform, false);
            Place(leftCol, new Vector2(0f, .5f), new Vector2(40, 0), new Vector2(ColW, 1080));
            rightCol = NewRect("Right column", menu.transform, false);
            Place(rightCol, new Vector2(1f, .5f), new Vector2(-40, 0), new Vector2(ColW, 1080));
            var left = c;
            var title = L(Label(leftCol, "", 170, Gold, left, new Vector2(0, 370), new Vector2(800, 200)), "title");
            title.fontStyle = Heavy;
            AddShadow(title, 8);
            L(Label(leftCol, "", 40, Muted, left, new Vector2(0, 268), new Vector2(800, 60)), "subtitle");
            var bestPill = Box(leftCol, rounded, Pill, left, new Vector2(-150, 175), new Vector2(280, 90), 45);
            bestText = Label(bestPill, "", 38, Ink, c, Vector2.zero, new Vector2(280, 90));
            var bankPill = Box(leftCol, rounded, Pill, left, new Vector2(150, 175), new Vector2(280, 90), 45);
            bankText = Label(bankPill, "", 38, Gold, c, Vector2.zero, new Vector2(280, 90));

            rankText = Label(leftCol, "", 28, Muted, left, new Vector2(0, 110), new Vector2(800, 40));
            rankText.fontStyle = Heavy;
            var missions = Box(leftCol, rounded, Pill, left, new Vector2(0, -135), new Vector2(780, 440), 36);
            var mh = L(Label(missions, "", 32, Muted, new Vector2(.5f, 1f), new Vector2(0, -24), new Vector2(700, 50)), "missions");
            mh.fontStyle = Heavy;
            missionList = NewRect("Mission list", missions);
            missionList.offsetMax = new Vector2(0, -80);

            // between the missions and the bottom buttons (it used to reach down onto them)
            msgText = Label(leftCol, "", 32, Red, left, new Vector2(0, -392), new Vector2(800, 50));

            // sound switch, bottom left
            var bl = new Vector2(0f, 0f);
            soundText = Btn(menu.transform, "", bl, new Vector2(40, 36), new Vector2(270, 84), CardHi, Ink, () => OnToggleSound?.Invoke(), 30)
                        .GetComponentInChildren<Text>();
            privacyBtn = Btn(menu.transform, "privacy", bl, new Vector2(330, 36), new Vector2(230, 84), CardHi, Ink, () => OnPrivacy?.Invoke(), 30)
                         .gameObject;
            privacyBtn.SetActive(false);
            // play the tutorial again (a run that starts with it), for anyone who skipped it or wants a refresher
            Btn(menu.transform, "replayTutorial", bl, new Vector2(580, 36), new Vector2(270, 84), CardHi, Ink, () => OnTutorial?.Invoke(), 30);

            Btn(menu.transform, "credits", bl, new Vector2(868, 36), new Vector2(200, 84), CardHi, Muted, () => Show(credits), 30);

            // ---- right: cars, upgrades for the selected car, drive ----
            var right = c;
            var gh = L(Label(rightCol, "", 34, Muted, right, new Vector2(0, 450), new Vector2(800, 56)), "garage");
            gh.fontStyle = Heavy;
            carGrid = NewRect("Cars", rightCol, false);
            Place(carGrid, right, new Vector2(0, 275), new Vector2(820, 300));
            // the selected car's ability, above its upgrades
            // the selected car's power: a chip in the power's colour (Core/CarPerks.cs), then its ability
            perkChip = NewRect("Perk", rightCol, false);
            Place(perkChip, right, new Vector2(0, 92), new Vector2(820, 50));
            abilityText = Label(rightCol, "", 26, Muted, right, new Vector2(140, 92), new Vector2(520, 50), TextAnchor.MiddleLeft);
            abilityText.fontStyle = Heavy;
            upgradeRow = NewRect("Upgrades", rightCol, false);
            Place(upgradeRow, right, new Vector2(0, -40), new Vector2(820, 210));
            // paints (see Core/Paints.cs): a row of swatches between the upgrades and DRIVE
            paintRow = NewRect("Paints", rightCol, false);
            Place(paintRow, right, new Vector2(0, -190), new Vector2(620, 70));
            Btn(rightCol, "drive", right, new Vector2(0, -308), new Vector2(560, 128), Gold, Dark, () => OnStart?.Invoke(), 64);
            // the one in-app purchase, under DRIVE; both stay hidden until the store can sell (see SetShop)
            var removeAds = Btn(rightCol, "", right, new Vector2(-200, -445), new Vector2(420, 84), CardHi, Gold, () => OnBuyRemoveAds?.Invoke(), 30);
            removeAdsBtn = removeAds.gameObject;
            removeAdsText = removeAds.GetComponentInChildren<Text>();
            restoreBtn = Btn(rightCol, "restore", right, new Vector2(230, -445), new Vector2(400, 84), CardHi, Ink, () => OnRestore?.Invoke(), 28)
                         .gameObject;
            removeAdsBtn.SetActive(false);
            restoreBtn.SetActive(false);
            storeNote = Label(rightCol, "", 28, Gold, right, new Vector2(0, -515), new Vector2(820, 40));
        }

        void BuildHud()
        {
            hud = Screen_("HUD", false);
            var tl = new Vector2(0, 1); var tc = new Vector2(.5f, 1); var tr = new Vector2(1, 1);

            // the collision flash goes first, so everything else on the HUD draws over it
            var flashRect = NewRect("Flash", hud.transform);
            flashRect.anchorMin = new Vector2(-1, -1); flashRect.anchorMax = new Vector2(2, 2); // the whole screen, not just the safe area
            flashRect.offsetMin = flashRect.offsetMax = Vector2.zero;
            flashImg = flashRect.gameObject.AddComponent<Image>();
            flashImg.raycastTarget = false;
            flashImg.color = Color.clear;
            flashImg.enabled = false;

            var tintRect = NewRect("Power tint", hud.transform);
            tintRect.anchorMin = new Vector2(-1, -1); tintRect.anchorMax = new Vector2(2, 2);
            tintRect.offsetMin = tintRect.offsetMax = Vector2.zero;
            tintImg = tintRect.gameObject.AddComponent<Image>();
            tintImg.raycastTarget = false;
            tintImg.enabled = false;

            var lineLayer = NewRect("Speed lines", hud.transform);
            for (int i = 0; i < LineCount; i++)
            {
                float a = (i + UnityEngine.Random.value * .6f) / LineCount * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .6f);
                var line = Box(lineLayer, null, Color.white, new Vector2(.5f, .5f), Vector2.zero,
                               new Vector2(UnityEngine.Random.Range(140f, 280f), UnityEngine.Random.Range(3f, 6f)), 0);
                line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                var img = line.GetComponent<Image>();
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, 0f);
                lines.Add((line, img, dir.normalized, UnityEngine.Random.value, UnityEngine.Random.Range(1.6f, 2.6f)));
            }

            var mapAt = NewRect("Minimap", hud.transform, false);
            Place(mapAt, tl, new Vector2(34, -150), Vector2.one * Minimap.Size);
            minimap = Minimap.Create(mapAt, circle, rounded, arrow, PlayerCar.YouColor);

            arrowLayer = NewRect("Arrows", hud.transform);
            for (int i = 0; i < MaxArrows; i++)
            {
                var a = Box(arrowLayer, arrow, Red, new Vector2(.5f, .5f), Vector2.zero, new Vector2(70, 70), 0);
                arrows.Add(a.GetComponent<Image>());
                a.gameObject.SetActive(false);
            }

            for (int i = 0; i < MaxGoalArrows; i++)
            {
                var a = Box(arrowLayer, arrow, Gold, new Vector2(.5f, .5f), Vector2.zero, new Vector2(104, 104), 0);
                goalArrows.Add(a.GetComponent<Image>());
                a.gameObject.SetActive(false);
            }

            // words next to the arrows (and above a goal beam that is on screen): goals always, POLICE on the first run
            for (int i = 0; i < MaxGoalArrows; i++) goalLabels.Add(ArrowLabel(Gold));
            policeLabel = ArrowLabel(Red);

            // first-run tutorial: a step card at the top, and (in the steering step) the two halves of the screen
            tutorial = NewRect("Tutorial", hud.transform).gameObject;
            tapHalves = NewRect("Tap halves", tutorial.transform).gameObject;
            for (int side = 0; side < 2; side++)
            {
                var half = NewRect(side == 0 ? "Left" : "Right", tapHalves.transform);
                half.anchorMin = new Vector2(side * .5f, 0f);
                half.anchorMax = new Vector2(side * .5f + .5f, 1f);
                half.offsetMin = new Vector2(24, 24); half.offsetMax = new Vector2(-24, -160);
                var img = half.gameObject.AddComponent<Image>();
                img.sprite = rounded; img.type = Image.Type.Sliced; img.color = new Color(1f, 1f, 1f, .07f); img.raycastTarget = false;
                var a = Box(half, arrow, Ink, new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(150, 150), 0);
                a.localRotation = Quaternion.Euler(0, 0, side == 0 ? 180 : 0);
                var t = L(Label(half, "", 54, Ink, new Vector2(.5f, .5f), new Vector2(0, -150), new Vector2(800, 160)), side == 0 ? "tapLeft" : "tapRight");
                t.fontStyle = Heavy;
                AddShadow(t, 4);
            }
            // the card sits at the top, under the goal, so the car and the road stay in view (arrows are drawn on top of it)
            var card = Box(tutorial.transform, rounded, Shade, new Vector2(.5f, 1f), new Vector2(0, CardY), new Vector2(1180, 170), 36);
            tutorialCard = card.gameObject;
            tutorialStep = Label(card, "", 32, Gold, new Vector2(0, .5f), new Vector2(40, 50), new Vector2(900, 50), TextAnchor.MiddleLeft);
            tutorialStep.fontStyle = Heavy;
            tutorialText = Label(card, "", 34, Ink, new Vector2(0, .5f), new Vector2(40, -22), new Vector2(900, 96), TextAnchor.MiddleLeft);
            tutorialText.horizontalOverflow = HorizontalWrapMode.Wrap; // up to two lines, shrinking a little for a long step
            tutorialText.resizeTextForBestFit = true; tutorialText.resizeTextMinSize = 26; tutorialText.resizeTextMaxSize = 34;
            Btn(card, "tutSkip", new Vector2(1f, .5f), new Vector2(-24, 0), new Vector2(190, 96), CardHi, Ink, () => OnSkipTutorial?.Invoke(), 38);
            tutorial.transform.SetSiblingIndex(arrowLayer.GetSiblingIndex()); // just below the arrows
            tutorial.SetActive(false);

            // first-time hints (a roadblock, SWAT, a hit from the side...): the same card, without the Skip button
            var hc = Box(hud.transform, rounded, Shade, new Vector2(.5f, 1f), new Vector2(0, CardY), new Vector2(1180, 170), 36);
            hintCard = hc.gameObject;
            hintTitle = Label(hc, "", 32, Gold, new Vector2(0, .5f), new Vector2(40, 50), new Vector2(1100, 50), TextAnchor.MiddleLeft);
            hintTitle.fontStyle = Heavy;
            hintText = Label(hc, "", 34, Ink, new Vector2(0, .5f), new Vector2(40, -22), new Vector2(1100, 96), TextAnchor.MiddleLeft);
            hintText.horizontalOverflow = HorizontalWrapMode.Wrap;
            hintText.resizeTextForBestFit = true; hintText.resizeTextMinSize = 26; hintText.resizeTextMaxSize = 34;
            hc.SetSiblingIndex(arrowLayer.GetSiblingIndex());
            hintCard.SetActive(false);

            Btn(hud.transform, "", tl, new Vector2(30, -30), new Vector2(110, 110), Pill, Ink, () => OnPause?.Invoke(), 48)
                .GetComponentInChildren<Text>(true).text = "II";

            // lives: a row of red dots in a pill
            heartRow = Box(hud.transform, rounded, Pill, tl, new Vector2(160, -38), new Vector2(260, 94), 47);
            for (int i = 0; i < 7; i++)
            {
                var dot = Box(heartRow, circle, Red, new Vector2(0, .5f), new Vector2(24 + i * 52, 0), new Vector2(40, 40), 0);
                hearts.Add(dot.GetComponent<Image>());
            }

            // power-up timers
            for (int i = 0; i < 3; i++)
            {
                var col = PowerUps.ColorOf((PowerKind)i);
                powerPills[i] = Box(hud.transform, rounded, Pill, tl, new Vector2(30, -430 - i * 78), new Vector2(250, 66), 33);
                Box(powerPills[i], circle, col, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(30, 30), 0);
                powerTexts[i] = Label(powerPills[i], "", 30, col, new Vector2(0, .5f), new Vector2(62, 0), new Vector2(180, 60), TextAnchor.MiddleLeft);
                powerTexts[i].fontStyle = Heavy;
                powerPills[i].gameObject.SetActive(false);
            }


            // the power bar: bottom centre, between the thumbs, so steering at the screen's edges doesn't hit it
            powerStrip = NewRect("Power bar", hud.transform).gameObject;
            var bar = Box(powerStrip.transform, rounded, Pill, new Vector2(.5f, 0f), new Vector2(0, PowerBtnY + PowerBtnH + 14f), new Vector2(PowerBarWidth + 20f, 34), 17);
            powerBarRect = bar;
            powerFill = Box(bar, rounded, PowerGold, new Vector2(0f, .5f), new Vector2(10, 0), new Vector2(0, 20), 10);
            powerFillImg = powerFill.GetComponent<Image>();
            for (int i = 0; i < PowerBar.Count; i++)
            {
                // a notch at each power's price, in its colour
                var p = (PowerChoice)i;
                Box(bar, null, PowerColor(p), new Vector2(0f, .5f), new Vector2(10f + PowerBarWidth * PowerBar.Cost(p) / PowerBar.Max - 2f, 0), new Vector2(4, 34), 0);
            }
            for (int i = 0; i < PowerBar.Count; i++)
            {
                int index = i;
                var p = (PowerChoice)i;
                var button = Btn(powerStrip.transform, "", new Vector2(.5f, 0f), new Vector2((i - (PowerBar.Count - 1) * .5f) * PowerBtnGap, PowerBtnY),
                                 new Vector2(PowerBtnW, PowerBtnH), PowerColor(p), Dark, () => { }, 30, false);
                button.onClick.RemoveAllListeners(); // fires on touch-down instead (PressDown), not on release
                button.gameObject.AddComponent<PressDown>().OnDown = () => OnPower?.Invoke(index);
                var b = (RectTransform)button.transform;
                powerBtns[i] = b;
                // the touch area: the full slot between neighbours, from the screen's bottom edge to a little above
                var hit = NewRect("Hit area", b, false);
                Place(hit, new Vector2(.5f, 0f), new Vector2(0, -PowerBtnY), new Vector2(PowerBtnGap, PowerBtnH + PowerBtnY + 30f));
                var hitImg = hit.gameObject.AddComponent<Image>();
                hitImg.color = Color.clear;
                hitImg.raycastTarget = true;
                powerHits[i] = hit;
                powerImgs[i] = b.GetComponent<Image>();
                var fg = p == PowerChoice.Shadow ? Ink : Dark;
                powerNames[i] = L(Label(b, "", 34, fg, new Vector2(.5f, .5f), new Vector2(0, 26), new Vector2(PowerBtnW, 50)), PowerNameKeys[i]);
                powerNames[i].fontStyle = Heavy;
                // the car's signature power (see Core/CarPerks.cs): a gold dot in the corner
                powerStars[i] = Box(b, circle, PowerGold, new Vector2(1f, 1f), new Vector2(-14, -14), new Vector2(26, 26), 0).gameObject;
                powerStars[i].SetActive(false);
                powerCosts[i] = Label(b, PowerBar.Cost(p).ToString("0"), 40, fg, new Vector2(.5f, .5f), new Vector2(0, -30), new Vector2(PowerBtnW, 56));
                powerCosts[i].fontStyle = Heavy;
            }
            powerStrip.SetActive(false);

            // wanted level: five diamonds
            var wanted = Box(hud.transform, rounded, Pill, tc, new Vector2(0, -38), new Vector2(470, 94), 47);
            var wl = L(Label(wanted, "", 30, Muted, new Vector2(0, .5f), new Vector2(26, 0), new Vector2(150, 60), TextAnchor.MiddleLeft), "wanted");
            wl.fontStyle = Heavy;
            for (int i = 0; i < Cfg.MaxStars; i++)
            {
                var star = Box(wanted, rounded, Gold, new Vector2(0, .5f), new Vector2(205 + i * 54, 0), new Vector2(30, 30), 6);
                star.localRotation = Quaternion.Euler(0, 0, 45);
                stars.Add(star.GetComponent<Image>());
            }

            // escape bar under the stars: fills while no police car is near
            escapeBar = Box(hud.transform, rounded, Pill, tc, new Vector2(0, -140), new Vector2(EscapeWidth, 14), 7);
            escapeFill = Box(escapeBar, rounded, Prims.Hex("#38d6ff"), new Vector2(0, .5f), Vector2.zero, new Vector2(0, 14), 7);
            escapeBar.gameObject.SetActive(false);

            // the current goal: "HEIST · 120m" or "DELIVER 80 · 150m"
            goalPill = Box(hud.transform, rounded, Pill, tc, new Vector2(0, -164), new Vector2(560, 66), 33);
            goalText = Label(goalPill, "", 34, Gold, new Vector2(.5f, .5f), Vector2.zero, new Vector2(560, 66));
            goalText.fontStyle = Heavy;
            goalPill.gameObject.SetActive(false);

            styleText = Label(hud.transform, "", 46, StyleColor, tr, new Vector2(-250, -140), new Vector2(230, 64));
            styleText.fontStyle = Heavy;
            AddShadow(styleText, 4);

            rainLayer = NewRect("Rain", hud.transform);
            for (int i = 0; i < RainCount; i++)
            {
                var drop = Box(rainLayer, null, new Color(.8f, .88f, 1f, .28f), new Vector2(.5f, .5f), Vector2.zero,
                               new Vector2(3f, UnityEngine.Random.Range(50f, 95f)), 0);
                drop.localRotation = Quaternion.Euler(0f, 0f, -16f);
                rain.Add((drop, UnityEngine.Random.Range(-1100f, 1100f), UnityEngine.Random.value, UnityEngine.Random.Range(1.4f, 2.2f)));
            }
            rainLayer.gameObject.SetActive(false);

            // time and coins
            var timePill = Box(hud.transform, rounded, Pill, tr, new Vector2(-30, -38), new Vector2(200, 94), 47);
            timeText = Label(timePill, "0:00", 50, Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(200, 94));
            timeText.fontStyle = Heavy;
            hudBestText = Label(hud.transform, "", 28, Muted, tr, new Vector2(-30, -138), new Vector2(260, 40), TextAnchor.MiddleRight);
            hudBestText.fontStyle = Heavy;
            AddShadow(hudBestText, 3);
            coinPill = Box(hud.transform, rounded, Pill, tr, new Vector2(-250, -38), new Vector2(230, 94), 47);
            Box(coinPill, circle, Gold, new Vector2(0, .5f), new Vector2(26, 0), new Vector2(46, 46), 0);
            coinText = Label(coinPill, "0", 46, Gold, new Vector2(0, .5f), new Vector2(92, 0), new Vector2(130, 94), TextAnchor.MiddleLeft);
            coinText.fontStyle = Heavy;

            // the loot you carry, left of the coins: gold on dark gold, "not yours yet" until you deposit it
            lootPill = Box(hud.transform, rounded, LootPillColor, tr, new Vector2(-490, -38), new Vector2(220, 94), 47);
            var bag = Box(lootPill, circle, Gold, new Vector2(0, .5f), new Vector2(26, 0), new Vector2(46, 46), 0);
            var dollar = Label(bag, "$", 34, Dark, new Vector2(.5f, .5f), Vector2.zero, new Vector2(46, 46));
            dollar.fontStyle = Heavy;
            lootText = Label(lootPill, "", 44, Gold, new Vector2(0, .5f), new Vector2(84, 0), new Vector2(130, 94), TextAnchor.MiddleLeft);
            lootText.fontStyle = Heavy;
            lootPill.gameObject.SetActive(false);

            for (int i = 0; i < pops.Length; i++)
            {
                // small, on the right edge below the time and coins, so the road in the middle stays clear
                var t = Label(hud.transform, "", 36, Ink, new Vector2(1f, .5f), Vector2.zero, new Vector2(620, 56), TextAnchor.MiddleRight);
                t.fontStyle = Heavy;
                AddShadow(t, 3);
                t.gameObject.SetActive(false);
                pops[i] = new Pop { text = t };
            }

            bigText = Label(hud.transform, "", 84, Ink, new Vector2(.5f, .5f), new Vector2(0, 190), new Vector2(1400, 120));
            bigText.fontStyle = Heavy;
            AddShadow(bigText, 6);
            bigText.gameObject.SetActive(false);

            // coins that fly from the car to the loot pill (stealing) or from the loot to the coin counter (depositing)
            flyLayer = NewRect("Flying coins", hud.transform);
            for (int i = 0; i < FlyCount; i++)
            {
                var c = Box(flyLayer, circle, Gold, new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 40), 0);
                c.gameObject.SetActive(false);
                flies.Add(new Fly { rt = c });
            }
        }

        void Update()
        {
            if (safe && Screen.safeArea != lastSafe) ApplySafeArea(); // phone rotated or notch changed

            float dt = Time.unscaledDeltaTime;
            linesOn = Mathf.MoveTowards(linesOn, linesWant, dt * 4f);
            if (linesOn > 0f || lines.Count > 0 && lines[0].img.color.a > 0f)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    var l = lines[i];
                    float t = (l.phase + Time.unscaledTime * l.speed) % 1f; // 0 near the centre, 1 off the edge
                    l.rt.anchoredPosition = l.dir * Mathf.Lerp(520f, 1250f, t);
                    l.img.color = new Color(1f, 1f, 1f, linesOn * .55f * Mathf.Sin(t * Mathf.PI));
                }
            }
            if (raining)
            {
                foreach (var (rt, x, phase, speed) in rain)
                {
                    float t = (phase + Time.unscaledTime * speed) % 1f; // top of the screen to the bottom
                    rt.anchoredPosition = new Vector2(x - t * 160f, Mathf.Lerp(620f, -620f, t));
                }
            }
            if (flashAlpha > 0f)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 2.2f);
                var fc = flashColor;
                fc.a = flashAlpha;
                flashImg.color = fc;
                flashImg.enabled = flashAlpha > 0f;
            }
            if (bigAge < BigLife)
            {
                bigAge += dt;
                if (bigAge >= BigLife) bigText.gameObject.SetActive(false);
                else
                {
                    bigText.rectTransform.anchoredPosition = new Vector2(0, (hintCard.activeSelf || tutorial.activeSelf && tutorialCard.activeSelf ? 40f : 190f) + bigAge * 40f); // clear of a card
                    bigText.rectTransform.localScale = Vector3.one * (1f + .35f * Mathf.Max(0f, 1f - bigAge * 8f)); // pops in big
                    var bc = bigColor;
                    bc.a = 1f - Mathf.Clamp01((bigAge - .7f) / (BigLife - .7f));
                    bigText.color = bc;
                }
            }
            foreach (var p in pops)
            {
                if (p.age > 2f) continue;
                p.age += dt;
                if (p.age > 1.6f) { p.text.gameObject.SetActive(false); continue; }
                var rt = p.text.rectTransform;
                rt.anchoredPosition = new Vector2(-40, 120 + p.lift + p.age * 22f);
                float pop = 1f + .15f * Mathf.Max(0f, 1f - p.age * 6f);
                rt.localScale = Vector3.one * pop;
                var col = p.color;
                col.a = 1f - Mathf.Clamp01((p.age - 1f) / .6f);
                p.text.color = col;
            }
            if (hud && hud.activeSelf) UpdateMoney(dt);
        }

        void UpdateMoney(float dt)
        {
            // flying coins: out from where they start, then into the pill they are going to
            foreach (var f in flies)
            {
                if (f.age > 50f) continue;
                f.age += dt;
                float t = (f.age - f.delay) / f.life;
                if (t < 0f) { f.rt.gameObject.SetActive(false); continue; }
                if (t >= 1f)
                {
                    f.age = 99f;
                    f.rt.gameObject.SetActive(false);
                    if (f.toCoins) coinPunch = 1f; else lootPunch = 1f;
                    continue;
                }
                float u = 1f - t;
                f.rt.anchoredPosition = u * u * f.from + 2f * u * t * f.ctrl + t * t * f.to;
                f.rt.localScale = Vector3.one * Mathf.Lerp(1.15f, .7f, t);
                f.rt.gameObject.SetActive(true);
            }

            // the counter counts up; after a deposit each step ticks, rising in pitch
            if (coinTicker.Tick(dt, coinTarget) > 0 && tickSounds)
            {
                Sfx.CoinTick(coinTicker.Progress(coinTarget));
                coinPunch = Mathf.Max(coinPunch, .35f);
            }
            if (!coinTicker.Busy) tickSounds = false;
            coinText.text = coinTicker.Shown.ToString();
            coinText.color = coinTicker.Counting && tickSounds ? Color.Lerp(Gold, Ink, .5f + .5f * Mathf.Sin(Time.unscaledTime * 30f)) : Gold;

            coinPunch = Mathf.MoveTowards(coinPunch, 0f, dt * 4f);
            coinPill.localScale = Vector3.one * (1f + .22f * coinPunch);
            lootPunch = Mathf.MoveTowards(lootPunch, 0f, dt * 4f);
            lootPill.localScale = Vector3.one * (1f + .25f * lootPunch + .04f * Mathf.Sin(Time.unscaledTime * 5f));
        }

        /// <summary>A point on the screen (pixels) in the flying-coin layer's own units.</summary>
        Vector2 FlyPoint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(flyLayer, screen, null, out var local);
            return local;
        }

        Vector2 FlyPoint(RectTransform rt) => FlyPoint(RectTransformUtility.WorldToScreenPoint(null, rt.position));

        /// <summary>Sends 'count' coins from one point to another, a few at a time. Returns when the first one lands (seconds).</summary>
        float FlyCoins(int count, Vector2 from, Vector2 to, bool toCoins)
        {
            const float Life = .55f, Stagger = .035f;
            int sent = 0;
            foreach (var f in flies)
            {
                if (sent >= count) break;
                if (f.age < 50f) continue; // still flying
                // they burst outward (mostly up) first, then curve into the target
                var away = UnityEngine.Random.insideUnitCircle * 170f + new Vector2(0f, 110f);
                f.from = from; f.to = to; f.ctrl = from + away;
                f.delay = sent * Stagger; f.life = Life + UnityEngine.Random.Range(-.06f, .06f);
                f.age = 0f; f.toCoins = toCoins;
                sent++;
            }
            return Life * .9f;
        }

        /// <summary>The coin counter shows this right away, with no counting (a new run).</summary>
        public void SnapCoins(int coins)
        {
            coinTarget = coins;
            coinTicker.Snap(coins);
            tickSounds = false;
            coinText.text = coins.ToString();
            foreach (var f in flies) { f.age = 99f; f.rt.gameObject.SetActive(false); }
        }

        /// <summary>The loot you carry, shown next to the coins (0 hides it).</summary>
        public void SetLoot(int loot)
        {
            bool on = loot > 0;
            if (lootPill.gameObject.activeSelf != on) lootPill.gameObject.SetActive(on);
            if (on) lootText.text = "+" + loot;
        }

        /// <summary>You grabbed the loot: coins burst from the car into the loot pill, a big "+45 STOLEN!" and a gold flash.</summary>
        public void Stolen(int loot, Vector3 carScreen)
        {
            SetLoot(loot);
            FlyCoins(8, FlyPoint(carScreen), FlyPoint(lootPill), false);
            BigPop(Loc.T("stolen", loot), Gold);
            Flash(Gold, .2f);
        }

        /// <summary>
        /// You deposited it: the loot pours from its pill into the coin counter, which counts up with rising ticks,
        /// under a big "+45 BANKED!" and a stronger flash. Bigger than the steal on purpose: this is the pay-off.
        /// </summary>
        public void Deposited(int loot, Vector3 carScreen)
        {
            var from = lootPill.gameObject.activeSelf ? FlyPoint(lootPill) : FlyPoint(carScreen);
            SetLoot(0);
            coinTicker.Hold(FlyCoins(14, from, FlyPoint(coinPill), true));
            tickSounds = true;
            BigPop(Loc.T("banked", loot), Green);
            Flash(Gold, .32f);
        }

        // ---------- what GameManager calls ----------

        /// <summary>The stats card's bars (speed, handling, lives) for a car, scaled to the best any car reaches fully upgraded.</summary>
        static StatRow[] StatRows(CarDef car, CarUpgrades up)
        {
            var full = new CarUpgrades { speed = Cfg.MaxUpgrade, handling = Cfg.MaxUpgrade, armor = Cfg.MaxArmor };
            float maxSpeed = 0f, maxTurn = 0f, maxHearts = 0f;
            foreach (var c in Cars.All)
            {
                var f = Cars.Stats(c, full);
                maxSpeed = Mathf.Max(maxSpeed, f.Speed); maxTurn = Mathf.Max(maxTurn, f.Turn); maxHearts = Mathf.Max(maxHearts, f.Hearts);
            }
            var stock = Cars.Stats(car, new CarUpgrades());
            var now = Cars.Stats(car, up);
            return new[]
            {
                GarageStats.Row(stock.Speed, now.Speed, maxSpeed, false),
                GarageStats.Row(stock.Turn, now.Turn, maxTurn, false),
                GarageStats.Row(stock.Hearts, now.Hearts, maxHearts, true),
            };
        }

        /// <summary>Puts every fixed label back in the current language.</summary>
        public void Relabel()
        {
            foreach (var (text, key) in labels) text.text = Loc.T(key);
        }

        public void ShowMenu(SaveData save, string message = "")
        {
            Show(menu);
            FitMenu();
            bestText.text = Loc.T("best", save.best);
            bankText.text = Loc.T("coins", save.coins);
            msgText.text = message;
            storeNote.text = "";
            SetSound(save.muted);
            int rank = Ranks.RankOf(save.xp);
            rankText.text = Loc.T("rank", rank, Ranks.NameOf(rank)) + "     " + Loc.T("rankXp", save.xp, Ranks.XpFor(rank + 1));
            abilityText.text = Loc.T("ab_" + save.car);
            Clear(perkChip);
            var sig = CarPerks.Signature(save.car);
            var chip = Box(perkChip, rounded, PowerColor(sig), new Vector2(0f, .5f), new Vector2(20, 0), new Vector2(220, 48), 24);
            Box(chip, circle, PowerGold, new Vector2(0f, .5f), new Vector2(10, 0), new Vector2(24, 24), 0);
            Label(chip, Loc.T("perk_" + save.car), 26, sig == PowerChoice.Shadow ? Ink : Dark, new Vector2(0f, .5f), new Vector2(44, 0),
                  new Vector2(170, 48), TextAnchor.MiddleLeft).fontStyle = Heavy;

            // cars
            Clear(carGrid);
            for (int i = 0; i < Cars.All.Length; i++)
            {
                var car = Cars.All[i];
                bool own = save.owned.Contains(car.Id), selected = save.car == car.Id;
                var stats = Cars.Stats(car, save.UpgradesFor(car.Id));
                bool locked = !own && rank < Ranks.CarRank(car.Id);
                string line2 = locked ? Loc.T("lockedRank", Ranks.CarRank(car.Id)) : !own ? Loc.T("coins", car.Price) : selected ? Loc.T("selected") : Loc.T("carline", stats.Speed.ToString("0"), stats.Hearts);
                int col = i % 2;
                var pos = new Vector2(col == 0 ? -205 : 205, i < 2 ? 75 : -75);
                var b = Btn(carGrid, "", new Vector2(.5f, .5f), pos, new Vector2(390, 140), selected ? CardHi : Card, Ink,
                            () => OnSelectCar?.Invoke(car.Id), 46, false);
                if (selected) Outline(b.gameObject, Gold, 5);

                var edge = new Vector2(0, .5f);
                var align = TextAnchor.MiddleLeft;
                // a turning 3D model of the car; a colour swatch if previews are not available
                var tex = CarPreview.For(car.Id);
                if (tex != null)
                {
                    var shot = new GameObject("Preview", typeof(RectTransform), typeof(RawImage));
                    shot.transform.SetParent(b.transform, false);
                    Place((RectTransform)shot.transform, edge, new Vector2(4, 0), new Vector2(170, 117));
                    var raw = shot.GetComponent<RawImage>();
                    raw.texture = tex;
                    raw.raycastTarget = false;
                    raw.color = own ? Color.white : new Color(.45f, .45f, .5f, .85f);
                }
                else
                {
                    var swatch = Box(b.transform, rounded, car.Color, edge, new Vector2(24, 0), new Vector2(60, 96), 18);
                    if (!own) swatch.GetComponent<Image>().color = Color.Lerp(car.Color, Card, .55f);
                }
                float textX = tex != null ? 172 : 108, textW = tex != null ? 205 : 260;
                var name = Label(b.transform, Loc.T("car_" + car.Id), tex != null ? 34 : 40, own ? Ink : Muted, edge, new Vector2(textX, 22),
                                 new Vector2(textW, 56), align);
                name.fontStyle = Heavy;
                Label(b.transform, line2, tex != null ? 24 : 28, selected || !own ? Gold : Muted, edge, new Vector2(textX, -28),
                      new Vector2(textW + 10, 46), align);
            }

            // paints: the worn one ringed, the ones not owned yet with their price
            Clear(paintRow);
            var mid = new Vector2(.5f, .5f);
            for (int i = 0; i < Paints.All.Length; i++)
            {
                var p = Paints.All[i];
                bool owns = Paints.Owns(save.paintsOwned, p.Id), worn = save.paint == p.Id;
                var x = new Vector2((i - (Paints.All.Length - 1) * .5f) * 100f, 0);
                if (worn) Box(paintRow, circle, Gold, mid, x, new Vector2(70, 70), 0);
                var sw = Box(paintRow, circle, Prims.Hex(p.Hex), mid, x, new Vector2(58, 58), 0);
                var img = sw.GetComponent<Image>();
                img.raycastTarget = true;
                string id = p.Id;
                sw.gameObject.AddComponent<Button>().onClick.AddListener(() => OnPaint?.Invoke(id));
                if (!owns) Label(sw, p.Price.ToString(), 20, Prims.Hex(p.Hex).grayscale < .4f ? Ink : Dark, mid, Vector2.zero, new Vector2(64, 30)).fontStyle = Heavy;
            }

            // upgrades for the selected car
            Clear(upgradeRow);
            var up = save.UpgradesFor(save.car);
            string[] keys = { "up_speed", "up_handling", "up_armor" };
            int[] levels = { up.speed, up.handling, up.armor };
            int[] maxes = { Cfg.MaxUpgrade, Cfg.MaxUpgrade, Cfg.MaxArmor };
            var rows = StatRows(Cars.Get(save.car), up);
            for (int s = 0; s < 3; s++)
            {
                int stat = s, level = levels[s], max = maxes[s];
                int slot = s;
                var tile = Box(upgradeRow, rounded, Card, new Vector2(.5f, .5f), new Vector2((slot - 1) * 275, 0), new Vector2(260, 210), 28);
                // the stat: name and value, and a bar with the upgrades' part in gold (Core/GarageStats.cs)
                var n = Label(tile, Loc.T(keys[s]), 30, Ink, new Vector2(0f, 1f), new Vector2(18, -34), new Vector2(150, 46), TextAnchor.MiddleLeft);
                n.fontStyle = Heavy;
                var row = rows[s];
                var v = Label(tile, row.Value.ToString(), 32, Ink, new Vector2(1f, 1f), new Vector2(row.Bonus > 0 ? -66 : -18, -34),
                              new Vector2(90, 46), TextAnchor.MiddleRight);
                v.fontStyle = Heavy;
                if (row.Bonus > 0)
                    Label(tile, "+" + row.Bonus, 26, Gold, new Vector2(1f, 1f), new Vector2(-16, -34), new Vector2(54, 46), TextAnchor.MiddleRight).fontStyle = Heavy;
                const float BarW = 224f;
                var track = Box(tile, rounded, Dim, new Vector2(.5f, 1f), new Vector2(0, -86), new Vector2(BarW, 16), 8);
                if (row.Fill > row.BaseFill)
                    Box(track, rounded, Gold, new Vector2(0f, .5f), Vector2.zero, new Vector2(BarW * row.Fill, 16), 8);
                Box(track, rounded, Ink, new Vector2(0f, .5f), Vector2.zero, new Vector2(BarW * row.BaseFill, 16), 8);

                bool maxed = level >= max;
                int price = maxed ? 0 : Cfg.UpgradePrice[level];
                bool afford = !maxed && save.coins >= price;
                var b = Btn(tile, "", new Vector2(.5f, 0f), new Vector2(0, 18), new Vector2(220, 70), afford ? Gold : CardHi, afford ? Dark : Muted,
                            () => OnUpgrade?.Invoke(stat), 32, false);
                var t = Label(b.transform, maxed ? Loc.T("max") : price.ToString(), 32, afford ? Dark : maxed ? Muted : Gold,
                              new Vector2(.5f, .5f), new Vector2(maxed ? 0 : 18, 0), new Vector2(200, 70));
                t.fontStyle = Heavy;
                if (!maxed) Box(b.transform, circle, afford ? Dark : Gold, new Vector2(.5f, .5f), new Vector2(-38, 0), new Vector2(26, 26), 0);
                b.interactable = !maxed;
            }

            // today's missions
            Clear(missionList);
            for (int i = 0; i < save.missionKinds.Count; i++)
            {
                bool done = save.missionDone[i];
                float y = -10 - i * 92;
                var row = Box(missionList, rounded, done ? new Color(.3f, 1f, .6f, .12f) : new Color(1f, 1f, 1f, .05f),
                              new Vector2(.5f, 1f), new Vector2(0, y), new Vector2(730, 80), 24);
                var edge = new Vector2(0, .5f);
                var far = new Vector2(1, .5f);
                Box(row, circle, done ? Green : Dim, edge, new Vector2(20, 0), new Vector2(36, 36), 0);
                var desc = Label(row, Missions.Describe(save, i), 32, done ? Muted : Ink, edge, new Vector2(72, 0), new Vector2(420, 70),
                                 TextAnchor.MiddleLeft);
                string progress = $"{save.missionProgress[i]}/{save.missionTargets[i]}";
                Label(row, progress, 30, Muted, far, new Vector2(-130, 0), new Vector2(120, 60),
                      TextAnchor.MiddleRight);
                var reward = Box(row, rounded, done ? Dim : new Color(1f, .77f, .2f, .18f), far, new Vector2(-14, 0), new Vector2(104, 52), 26);
                Label(reward, "+" + Missions.Rewards[i], 30, Gold, new Vector2(.5f, .5f), Vector2.zero, new Vector2(104, 52)).fontStyle = Heavy;
            }

            // today's challenge: one row with its own PLAY button
            {
                var challenge = Daily.For(DateTime.Now);
                bool done = save.dailyDone && save.dailyDay == Daily.Key(DateTime.Now);
                var row = Box(missionList, rounded, done ? new Color(.3f, 1f, .6f, .12f) : new Color(1f, .77f, .2f, .1f),
                              new Vector2(.5f, 1f), new Vector2(0, -10 - 3 * 92 - 8), new Vector2(730, 96), 24);
                var edge = new Vector2(0, .5f);
                // rebuilt every time the menu opens, so these labels take their text directly (L() would keep dead labels)
                var head = Label(row, Loc.T("daily"), 24, Gold, edge, new Vector2(24, 22), new Vector2(460, 34), TextAnchor.MiddleLeft);
                head.fontStyle = Heavy;
                Label(row, GameManager.DailyText(challenge), 30, done ? Muted : Ink, edge, new Vector2(24, -16), new Vector2(480, 44),
                      TextAnchor.MiddleLeft);
                var far = new Vector2(1, .5f);
                if (done)
                    Label(row, Loc.T("dailyDone"), 32, Green, far, new Vector2(-24, 0), new Vector2(170, 60), TextAnchor.MiddleRight).fontStyle = Heavy;
                else
                {
                    var play = Btn(row, "", far, new Vector2(-14, 0), new Vector2(190, 72), Gold, Dark, () => OnDaily?.Invoke(), 34, false);
                    Label(play.transform, Loc.T("dailyPlay"), 34, Dark, new Vector2(.5f, .5f), Vector2.zero, new Vector2(190, 72)).fontStyle = Heavy;
                }
            }
        }

        public void ShowHud() => Show(hud);

        /// <summary>The style multiplier under the coins; hidden at x1. 'left' (0 to 1) fades it as it runs out.</summary>
        public void SetStyle(int multiplier, float left)
        {
            styleText.gameObject.SetActive(multiplier > 1);
            if (multiplier <= 1) return;
            styleText.text = "x" + multiplier;
            var c = StyleColor;
            c.a = .35f + .65f * Mathf.Clamp01(left);
            styleText.color = c;
        }

        public void SetRain(bool on)
        {
            raining = on;
            rainLayer.gameObject.SetActive(on);
        }

        public void ShowTutorial(bool on) => tutorial.SetActive(on);

        /// <summary>
        /// Shows one tutorial step: step and total (0 hides the step line), its words, whether the tap-left/tap-right
        /// halves show, and whether the Skip button and card show at all. Pass null text to hide the card.
        /// </summary>
        public void ShowTutorialStep(int step, int total, string title, string text, bool tapHalvesOn)
        {
            tutorial.SetActive(true);
            tapHalves.SetActive(tapHalvesOn);
            tutorialCard.SetActive(text != null);
            tutorialStep.text = step > 0 ? Loc.T("tutStep", step, total, title) : title;
            tutorialText.text = text ?? "";
        }

        /// <summary>Shows or hides the power bar (it shows once the police are out).</summary>
        public void ShowPowerBar(bool on)
        {
            if (powerStrip.activeSelf != on) powerStrip.SetActive(on);
            if (!on) tintImg.enabled = false;
        }

        /// <summary>
        /// The power bar each frame: how full it is (it blinks when full), and per power whether it can be bought,
        /// the seconds left while it runs (0 when it doesn't), and whether its button should pulse (the moment it helps most).
        /// A button that has just become affordable pops.
        /// </summary>
        public void UpdatePowerBar(float fraction, bool full, bool[] canBuy, float[] runningLeft, bool[] pulse)
        {
            if (!powerStrip.activeSelf) return;
            powerFill.sizeDelta = new Vector2(PowerBarWidth * Mathf.Clamp01(fraction), 20);
            powerFillImg.color = full && Mathf.FloorToInt(Time.unscaledTime * 6f) % 2 == 0 ? Ink : PowerGold;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < PowerBar.Count; i++)
            {
                var p = (PowerChoice)i;
                bool running = runningLeft[i] > 0f;
                bool lit = canBuy[i] || running;
                if (canBuy[i] && !powerCouldBuy[i]) powerPopAge[i] = 0f;
                powerCouldBuy[i] = canBuy[i];
                powerPopAge[i] += dt;
                var fg = p == PowerChoice.Shadow ? Ink : Dark;
                powerImgs[i].color = lit ? PowerColor(p) : SmokeWait;
                powerNames[i].color = lit ? fg : Muted;
                powerCosts[i].color = lit ? fg : Muted;
                powerCosts[i].text = running ? Mathf.CeilToInt(runningLeft[i]).ToString() + "s" : PowerBar.Cost(p).ToString("0");
                float scale = 1f + .25f * Mathf.Max(0f, 1f - powerPopAge[i] * 4f);
                if (pulse[i] && canBuy[i]) scale *= 1f + .08f * Mathf.Sin(Time.unscaledTime * 9f);
                // bought: pressed in, springing back; too low: a quick side-to-side shake
                powerPressAge[i] += dt; powerDenyAge[i] += dt;
                scale *= .86f + .14f * Mathf.Clamp01(powerPressAge[i] / .18f);
                powerBtns[i].localScale = Vector3.one * scale;
                float shake = powerDenyAge[i] < .3f ? Mathf.Sin(powerDenyAge[i] * 70f) * 14f * (1f - powerDenyAge[i] / .3f) : 0f;
                powerBtns[i].anchoredPosition = new Vector2((i - (PowerBar.Count - 1) * .5f) * PowerBtnGap + shake, PowerBtnY);
            }
        }

        /// <summary>A light tint over the whole screen while slow-mo or shadow is on; alpha 0 hides it.</summary>
        public void SetTint(Color color, float alpha)
        {
            tintImg.enabled = alpha > 0f;
            if (alpha > 0f) { color.a = alpha; tintImg.color = color; }
        }

        /// <summary>Marks the car's signature power on the bar, and names SMASH "SHOCK" for the taxi (Core/CarPerks.cs).</summary>
        public void SetSignature(PowerChoice signature, bool smashIsShock)
        {
            for (int i = 0; i < PowerBar.Count; i++) if (powerStars[i]) powerStars[i].SetActive(i == (int)signature);
            var smash = powerNames[(int)PowerChoice.Smash];
            if (!smash) return;
            string key = smashIsShock ? "pwShock" : "pwSmash";
            for (int i = 0; i < labels.Count; i++) if (labels[i].Item1 == smash) labels[i] = (smash, key);
            smash.text = Loc.T(key);
        }

        /// <summary>Is this screen point on one of the power buttons (so the tap doesn't also steer)?</summary>
        public bool OverPowers(Vector2 screen)
        {
            if (!powerStrip || !powerStrip.activeInHierarchy) return false;
            // the whole strip: each button's wide touch area and the bar above them, so a near-miss doesn't steer
            foreach (var h in powerHits)
                if (RectTransformUtility.RectangleContainsScreenPoint(h, screen, null)) return true;
            return RectTransformUtility.RectangleContainsScreenPoint(powerBarRect, screen, null);
        }

        /// <summary>Feedback on a power button: pressed in when bought, a shake when it can't be bought now.</summary>
        public void PowerFeedback(int i, bool bought)
        {
            if (bought) powerPressAge[i] = 0f; else powerDenyAge[i] = 0f;
        }

        /// <summary>"BEST 1:23" under the time; it pulses gold when the record is near, and says NEW RECORD once it's beaten.</summary>
        public void UpdateBest(int best, float seconds, bool beaten)
        {
            if (best <= 0) { hudBestText.text = ""; return; }
            if (beaten)
            {
                hudBestText.text = Loc.T("recordHud");
                hudBestText.color = Gold;
                return;
            }
            hudBestText.text = Loc.T("bestHud", $"{best / 60}:{best % 60:00}");
            bool close = best - seconds <= 10f;
            hudBestText.color = close ? Color.Lerp(Muted, Gold, .5f + .5f * Mathf.Sin(Time.unscaledTime * 8f)) : Muted;
        }

        /// <summary>A first-time hint card; null title hides it.</summary>
        public void ShowHint(string title, string text)
        {
            hintCard.SetActive(title != null);
            if (title == null) return;
            hintTitle.text = title;
            hintText.text = text;
        }

        public void UpdateHud(int hp, int wanted, float seconds, int coins)
        {
            int shown = Mathf.Clamp(hp, 0, hearts.Count);
            for (int i = 0; i < hearts.Count; i++) hearts[i].gameObject.SetActive(i < Mathf.Max(shown, 1));
            for (int i = 0; i < hearts.Count; i++) hearts[i].color = i < shown ? Red : Dim;
            heartRow.sizeDelta = new Vector2(Mathf.Max(shown, 1) * 52 + 36, 94);
            for (int i = 0; i < stars.Count; i++) stars[i].color = i < wanted ? Gold : Dim;
            timeText.text = $"{(int)seconds / 60}:{(int)seconds % 60:00}";
            coinTarget = coins; // the counter counts up to it (see UpdateMoney)
        }

        public void UpdatePowers(float nitro, float ram, float magnet)
        {
            float[] left = { nitro, ram, magnet };
            int row = 0;
            for (int i = 0; i < 3; i++)
            {
                bool on = left[i] > 0f;
                powerPills[i].gameObject.SetActive(on);
                if (!on) continue;
                powerPills[i].anchoredPosition = new Vector2(30, -430 - row++ * 78);
                powerTexts[i].text = (Loc.L(PowerKeys[i]) + "  " + Mathf.CeilToInt(left[i]));
            }
        }

        /// <summary>A short message that pops up at the right edge of the screen and fades away.</summary>
        public void Popup(string text, Color color)
        {
            foreach (var p in pops) if (p.age < 1.6f) p.lift -= 50f; // older messages step down the stack
            var pop = pops[nextPop];
            nextPop = (nextPop + 1) % pops.Length;
            pop.age = 0f; pop.lift = 0f; pop.color = color;
            pop.text.text = text;
            pop.text.color = color;
            pop.text.gameObject.SetActive(true);
        }

        /// <summary>
        /// Coloured arrows at the screen edge for goals that are off screen, the goal line, and the escape bar (0 hides it).
        /// Pass null goals to hide the arrows.
        /// </summary>
        public void UpdateGoals(List<(Vector3 pos, Color color)> goals, Camera cam, Vector3 player, string text, Color textColor, float escape)
        {
            for (int i = 0; i < goalArrows.Count; i++)
            {
                var img = goalArrows[i];
                if (goals == null || cam == null || i >= goals.Count) { img.gameObject.SetActive(false); continue; }
                var vp = cam.WorldToViewportPoint(goals[i].pos);
                bool onScreen = vp.z > 0f && vp.x > .04f && vp.x < .96f && vp.y > .04f && vp.y < .96f;
                if (onScreen)
                {
                    img.gameObject.SetActive(false);
                    // the beam itself is on screen: the word goes just above where it stands on the road
                    ShowLabel(goalLabels[i], GoalWord(goals[i].color), goals[i].color, new Vector2(vp.x, vp.y), new Vector2(0, 90));
                    continue;
                }
                vp = OffScreen(cam, goals[i].pos, vp);
                EdgeArrow(img, vp, .24f); // at the top, kept clear of the top bar and the goal line, which they would hide behind
                if (CameraFollow.StreetLevel) BesideTheCar(i);
                float pulse = 1f + .08f * Mathf.Sin(Time.unscaledTime * 6f);
                img.rectTransform.localScale = Vector3.one * pulse;
                img.color = goals[i].color;
                img.gameObject.SetActive(true);
                // two goal arrows side by side (say DEPOSIT and REPAIR): the second word goes further in, so they don't overlap
                float inward = 100f;
                if (i > 0 && goalArrows[0].gameObject.activeSelf
                    && Vector2.Distance(goalArrows[0].rectTransform.anchorMin, img.rectTransform.anchorMin) < .12f) inward += 55f;
                ShowLabel(goalLabels[i], GoalWord(goals[i].color), goals[i].color, img.rectTransform.anchorMin, Inward(img.rectTransform.anchorMin, inward));
            }
            for (int i = 0; i < goalLabels.Count; i++)
                if (goals == null || cam == null || i >= goals.Count) goalLabels[i].gameObject.SetActive(false);

            goalPill.gameObject.SetActive(!string.IsNullOrEmpty(text));
            goalText.text = text;
            goalText.color = textColor;

            escapeBar.gameObject.SetActive(escape > 0f);
            escapeFill.sizeDelta = new Vector2(EscapeWidth * Mathf.Clamp01(escape), 14);
        }

        /// <summary>
        /// Where an arrow should point for something off screen. From street level a compass is clearest: ahead is up,
        /// behind is down, whatever the camera's tilt.
        /// </summary>
        static Vector3 OffScreen(Camera cam, Vector3 at, Vector3 vp)
        {
            if (!CameraFollow.StreetLevel)
            {
                if (vp.z < 0f) { vp.x = 1f - vp.x; vp.y = 1f - vp.y; }
                return vp;
            }
            var to = at - cam.transform.position;
            float a = Mathf.DeltaAngle(cam.transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            return new Vector3(.5f + Mathf.Sin(a) * 1000f / Screen.width, .5f + Mathf.Cos(a) * 1000f / Screen.height, 1f);
        }

        readonly float[] goalSide = new float[MaxGoalArrows];

        /// <summary>From street level the car is in the bottom middle: a goal behind it is shown to one side, not over the car.</summary>
        void BesideTheCar(int i)
        {
            var rt = goalArrows[i].rectTransform;
            float dx = rt.anchorMin.x - .5f;
            if (goalSide[i] == 0f || Mathf.Abs(dx) > .06f) goalSide[i] = dx < 0f ? -1f : 1f; // no jumping when it is right behind
            if (rt.anchorMin.y > .5f || Mathf.Abs(dx) > .3f) return;
            var at = new Vector2(.5f + goalSide[i] * .3f, .27f);
            for (int j = 0; j < i; j++)
                if (goalArrows[j].gameObject.activeSelf && Vector2.Distance(goalArrows[j].rectTransform.anchorMin, at) < .1f) at.y += .15f;
            rt.anchorMin = rt.anchorMax = at;
        }

        const string CreditsText =
            "CARS by Daniel Zhabotinsky\nsketchfab.com/DanielZhabotinsky\n" +
            "Illinois '90  ·  Illinois '90 Police Cruiser  ·  Illinois '90 Taxi  ·  Sigil '07\nShvan '92  ·  MD '84 Armored  ·  Urban '10 Cop Enforcer\n" +
            "Licensed under CC BY 4.0: creativecommons.org/licenses/by/4.0\n" +
            "Changed: badges, slogans and cabins removed, colours changed, textures reduced\n\n" +
            "CITY TEXTURES by ambientCG (CC0)\nCITY MODELS by Kenney (CC0)";

        Minimap minimap;
        public void UpdateMap(Vector2 player, float heading, List<(Vector2 pos, Color color, float size)> marks) => minimap.Show(player, heading, marks);

        Image threatGlow;

        /// <summary>
        /// A red glow at the screen edge on the side of a police car that is about to hit you and that you can't see
        /// (from street level its red ring is out of view). Null hides it.
        /// </summary>
        public void UpdateThreat(Vector3? at, Camera cam)
        {
            bool show = false;
            var vp = Vector3.zero;
            if (at.HasValue && cam && CameraFollow.StreetLevel)
            {
                vp = cam.WorldToViewportPoint(at.Value);
                show = vp.z < 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f;
            }
            if (!show) { if (threatGlow) threatGlow.gameObject.SetActive(false); return; }
            if (!threatGlow)
            {
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Clamp01(1f - new Vector2(x - N / 2f + .5f, y - N / 2f + .5f).magnitude / (N / 2f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
                }
                tex.Apply();
                threatGlow = Box(arrowLayer, Sprite.Create(tex, new Rect(0, 0, N, N), Vector2.one * .5f), Red, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1100, 1100), 0).GetComponent<Image>();
                threatGlow.raycastTarget = false;
                threatGlow.transform.SetAsFirstSibling(); // behind the arrows
            }
            var edge = OffScreen(cam, at.Value, vp) - new Vector3(.5f, .5f, 0f);
            edge *= .5f / Mathf.Max(Mathf.Abs(edge.x), Mathf.Abs(edge.y), 1e-4f);
            threatGlow.rectTransform.anchorMin = threatGlow.rectTransform.anchorMax = new Vector2(.5f + edge.x, .5f + edge.y);
            var c = Red;
            c.a = .55f + .3f * Mathf.Sin(Time.time * 12f); // in step with the ring
            threatGlow.color = c;
            threatGlow.gameObject.SetActive(true);
        }

        /// <summary>
        /// Puts an arrow on the screen edge, pointing toward a viewport point outside the screen.
        /// topLimit: how far up from the centre it may go (the bottom edge is always .43).
        /// </summary>
        const float PowerBandHalfWidth = .24f; // the power bar and buttons span the bottom middle of the screen...
        const float PowerBandLimit = .23f;     // ...up to about a quarter of its height: arrows stay above that
                void EdgeArrow(Image img, Vector3 vp, float topLimit)
        {
            float dx = vp.x - .5f, dy = vp.y - .5f;
            float yLimit = dy > 0f ? topLimit : .43f;
            float k = Mathf.Min(.46f / Mathf.Max(Mathf.Abs(dx), 1e-4f), yLimit / Mathf.Max(Mathf.Abs(dy), 1e-4f));
            // police behind you: keep the arrow above the power bar and buttons in the bottom middle, not hidden under them
            if (dy < 0f && Mathf.Abs(dx * k) < PowerBandHalfWidth)
                k = Mathf.Min(.46f / Mathf.Max(Mathf.Abs(dx), 1e-4f), PowerBandLimit / Mathf.Max(Mathf.Abs(dy), 1e-4f));
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f + dx * k, .5f + dy * k);
            rt.anchoredPosition = Vector2.zero;
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dy * Screen.height, dx * Screen.width) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// Points arrows at the police that are off screen: police from about the same direction share one
        /// arrow, the nearest few directions only, and an arrow blinks white while one of its police cars has just
        /// arrived, so you can tell what is coming and from where. Each target is (position, seconds since it arrived,
        /// heavy). Pass null to hide them all.
        /// </summary>
        public void UpdateArrows(List<(Vector3 pos, float age, bool heavy)> targets, Camera cam, Vector3 player)
        {
            arrowScratch.Clear();
            if (targets != null && cam != null)
            {
                foreach (var t in targets)
                {
                    var vp = cam.WorldToViewportPoint(t.pos);
                    if (vp.z > 0f && vp.x > -.02f && vp.x < 1.02f && vp.y > -.02f && vp.y < 1.02f) continue; // on screen
                    vp = OffScreen(cam, t.pos, vp);
                    float angle = Mathf.Atan2((vp.y - .5f) * Screen.height, (vp.x - .5f) * Screen.width);
                    arrowScratch.Add((angle, Vector3.Distance(t.pos, player), t.age, t.heavy));
                }
            }
            var groups = ArrowGroups.Group(arrowScratch, arrows.Count);

            bool blinkOn = Mathf.FloorToInt(Time.unscaledTime * 8f) % 2 == 0;
            for (int i = 0; i < arrows.Count; i++)
            {
                var img = arrows[i];
                if (i >= groups.Count) { img.gameObject.SetActive(false); continue; }
                var g = groups[i];
                // a viewport point far out along the group's direction: EdgeArrow pins it to the screen edge
                var vp = new Vector3(.5f + Mathf.Cos(g.Angle) * 1000f / Screen.width, .5f + Mathf.Sin(g.Angle) * 1000f / Screen.height, 1f);
                EdgeArrow(img, vp, .43f);
                var rt = img.rectTransform;
                float close = Mathf.Clamp01(1f - (g.Distance - 35f) / 90f); // nearer police: bigger, brighter arrow
                float scale = (.65f + .55f * close) * (g.Heavy ? 1.2f : 1f) * (g.Count > 1 ? 1.1f : 1f);
                if (g.Fresh) scale *= 1.25f;
                rt.localScale = Vector3.one * scale;
                var col = g.Fresh && blinkOn ? Ink : Red;
                col.a = g.Fresh ? 1f : .45f + .55f * close;
                img.color = col;
                img.gameObject.SetActive(true);
            }
            if (groups.Count > 0)
            {
                var at = arrows[0].rectTransform.anchorMin;
                ShowLabel(policeLabel, LabelArrows ? Loc.T("lblPolice") : "", Red, at, Inward(at, 80f)); // first run only: it would jump between red arrows
            }
            else policeLabel.gameObject.SetActive(false);
        }

        Text ArrowLabel(Color color)
        {
            var t = Label(arrowLayer, "", 34, color, new Vector2(.5f, .5f), Vector2.zero, new Vector2(320, 50));
            t.fontStyle = Heavy;
            AddShadow(t, 3);
            Outline(t.gameObject, new Color(0f, 0f, 0f, .7f), 2f);
            t.gameObject.SetActive(false);
            return t;
        }

        /// <summary>
        /// Shows a word at a screen point (0 to 1 on each axis), nudged by 'offset' canvas units; an empty word hides it.
        /// The goal words (ROB, DEPOSIT, REPAIR) are always on, so the arrow colours never need remembering (testers
        /// didn't know the blue one); POLICE only while LabelArrows is on (the first run).
        /// </summary>
        void ShowLabel(Text label, string word, Color color, Vector2 at, Vector2 offset)
        {
            bool on = !string.IsNullOrEmpty(word);
            label.gameObject.SetActive(on);
            if (!on) return;
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(Mathf.Clamp(at.x, .1f, .9f), Mathf.Clamp(at.y, .08f, .92f));
            rt.anchoredPosition = offset;
            label.text = word;
            label.color = color;
        }

        /// <summary>An offset of 'distance' canvas units from a screen-edge point toward the middle of the screen.</summary>
        static Vector2 Inward(Vector2 at, float distance)
        {
            var dir = new Vector2((.5f - at.x) * Screen.width, (.5f - at.y) * Screen.height);
            return dir.sqrMagnitude < 1f ? Vector2.zero : dir.normalized * distance;
        }

        static string GoalWord(Color c)
        {
            if (c == Objectives.HeistColor) return Loc.T("lblHeist");
            if (c == Objectives.DropColor) return Loc.T("lblDrop");
            if (c == Objectives.ShopColor) return Loc.T("lblShop");
            return "";
        }

        public void ShowOver(int seconds, int coins, int best, bool newBest, bool canRevive, bool lastContinue, bool canDouble,
                             List<int> topRuns, int place, string extra = "")
        {
            Show(over);
            overExtraText.text = extra;
            overStats.text = Loc.T("overstats", seconds, coins, best);
            newBestText.gameObject.SetActive(newBest);
            reviveBtn.gameObject.SetActive(canRevive);
            doubleBtn.gameObject.SetActive(canDouble);
            reviveText.text = Loc.T(lastContinue ? "lastContinue" : "continue");
            bool both = canRevive && canDouble;
            ((RectTransform)reviveBtn.transform).anchoredPosition = new Vector2(both ? -215 : 0, -60);
            ((RectTransform)doubleBtn.transform).anchoredPosition = new Vector2(both ? 215 : 0, -60);

            var line = Loc.L("topRuns") + "    ";
            for (int i = 0; i < topRuns.Count; i++)
                line += (i > 0 ? "   ·   " : "") + (i + 1 == place ? "▶ " : "") + topRuns[i] + "s";
            topRunsText.text = topRuns.Count > 0 ? line : "";
        }

        public void ShowAd(int secondsLeft, bool rewarded = true)
        {
            Show(ad);
            adTitle.text = Loc.T(rewarded ? "ad" : "adBreak");
            adText.text = secondsLeft.ToString();
        }

        /// <summary>The Privacy button shows only where the law requires a way to change ad consent.</summary>
        public void SetPrivacyButton(bool on)
        {
            if (privacyBtn.activeSelf != on) privacyBtn.SetActive(on);
        }

        /// <summary>The menu's Remove ads and Restore buttons: shown only when the store can sell; Remove ads hides once owned.</summary>
        public void SetShop(bool ready, bool noAds, string price)
        {
            bool buy = ready && !noAds;
            if (removeAdsBtn.activeSelf != buy) removeAdsBtn.SetActive(buy);
            if (restoreBtn.activeSelf != ready) restoreBtn.SetActive(ready);
            if (buy && shownPrice != price)
            {
                shownPrice = price;
                removeAdsText.text = RemoveAds.BuyLabel(Loc.T("removeAds"), price);
            }
        }

        /// <summary>A short store result under the store buttons. Good news in gold, problems in red.</summary>
        public void MenuNote(string key, bool good)
        {
            storeNote.text = Loc.T(key);
            storeNote.color = good ? Gold : Red;
        }

        public void ShowOffer(string price)
        {
            Show(offer);
            offerBuyText.text = RemoveAds.BuyLabel(Loc.T("removeAds"), price);
        }

        public void ShowWhatsNew() => Show(whatsNew);

        /// <summary>The sound switch's text, on the menu and on the pause screen.</summary>
        public void SetSound(bool muted)
        {
            soundText.text = pauseSoundText.text = Loc.T(muted ? "soundOff" : "soundOn");
        }

        public void ShowPause()
        {
            Show(pause);
            hud.SetActive(true);
        }

        // ---------- building blocks ----------

        void Show(GameObject which)
        {
            foreach (var s in new[] { hud, menu, over, ad, pause, offer, whatsNew, credits }) s.SetActive(s == which);
            CarPreview.Active = which == menu;
        }

        static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
        }

        /// <summary>Remembers that this label shows a translated text, so a language switch can update it.</summary>
        Text L(Text t, string key)
        {
            labels.Add((t, key));
            return t;
        }

        GameObject Screen_(string name, bool shaded)
        {
            var rt = NewRect(name, safe);
            if (shaded)
            {
                // the shade covers the whole screen, not just the safe area
                var bg = NewRect("Shade", rt);
                bg.anchorMin = new Vector2(-1, -1); bg.anchorMax = new Vector2(2, 2);
                bg.offsetMin = bg.offsetMax = Vector2.zero;
                bg.gameObject.AddComponent<Image>().color = Shade;
            }
            return rt.gameObject;
        }

        RectTransform NewRect(string name, Transform parent, bool stretch = true)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            if (stretch) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
            return rt;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>A coloured shape. With the rounded sprite, 'radius' sets the corner radius in canvas units.</summary>
        RectTransform Box(Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, float radius)
        {
            var rt = NewRect("Box", parent, false);
            Place(rt, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite == rounded)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 32f / Mathf.Max(1f, radius);
            }
            return rt;
        }

        Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box,
                   TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = NewRect("Text", parent, false);
            Place(rt, anchor, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
            t.supportRichText = false; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>A rounded button. 'key' is a Loc key for its label (or empty for no label).</summary>
        Button Btn(Transform parent, string key, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color fg, UnityAction onClick,
                   int fontSize = 46, bool withLabel = true)
        {
            var rt = Box(parent, rounded, bg, anchor, pos, size, Mathf.Min(36f, size.y / 2f));
            rt.name = "Button";
            var img = rt.GetComponent<Image>();
            img.raycastTarget = true;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .35f);
            shadow.effectDistance = new Vector2(0, -6);

            var b = rt.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.pressedColor = new Color(.82f, .82f, .82f);
            colors.disabledColor = Color.white;
            colors.fadeDuration = .06f;
            b.colors = colors;
            b.onClick.AddListener(() => { Sfx.Play(Sound.Click, .6f); Haptics.Play(Haptic.Light); });
            b.onClick.AddListener(onClick);
            if (withLabel)
            {
                var label = Label(rt, "", fontSize, fg, new Vector2(.5f, .5f), Vector2.zero, size);
                label.fontStyle = Heavy;
                if (!string.IsNullOrEmpty(key)) L(label, key);
            }
            return b;
        }

        static void AddShadow(Text t, float distance)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, .5f);
            s.effectDistance = new Vector2(0, -distance);
        }

        static void Outline(GameObject g, Color color, float width)
        {
            var o = g.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(width, -width);
            o.useGraphicAlpha = false;
        }

        /// <summary>A white rounded square (corner radius r pixels) usable as a 9-sliced sprite.</summary>
        static Sprite MakeRoundedSprite(int r, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Rounded"
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + .5f, r, size - r), cy = Mathf.Clamp(y + .5f, r, size - r);
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(r - d + .5f) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            float border = Mathf.Min(r, size / 2f - 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect,
                                 new Vector4(border, border, border, border));
        }

        /// <summary>A white dart-shaped arrow pointing right (+X), smoothed by sampling each pixel 16 times.</summary>
        static Sprite MakeArrowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Arrow"
            };
            Vector2 tip = new Vector2(.92f, .5f) * size, top = new Vector2(.12f, .9f) * size,
                    bottom = new Vector2(.12f, .1f) * size, notch = new Vector2(.34f, .5f) * size;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                {
                    var p = new Vector2(x + (sx + .5f) / 4f, y + (sy + .5f) / 4f);
                    if (InTriangle(p, tip, top, notch) || InTriangle(p, tip, notch, bottom)) hits++;
                }
                px[y * size + x] = new Color32(255, 255, 255, (byte)(hits * 255 / 16));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
        }

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float Cross(Vector2 u, Vector2 v, Vector2 w) => (v.x - u.x) * (w.y - u.y) - (v.y - u.y) * (w.x - u.x);
            float d1 = Cross(a, b, p), d2 = Cross(b, c, p), d3 = Cross(c, a, p);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        void ApplySafeArea()
        {
            var r = Screen.safeArea;
            lastSafe = r;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safe.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
            safe.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            FitMenu();
        }
    }
}
