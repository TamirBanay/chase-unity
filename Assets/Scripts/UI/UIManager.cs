using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Chase
{
    /// <summary>
    /// Builds every screen in code (HUD, menu + garage, game over, ad, pause) so the project needs no scene setup.
    /// Text is English for now: Unity's built-in text does not lay out Hebrew right-to-left (see README).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public event Action OnStart, OnRevive, OnAgain, OnGarage, OnPause, OnResume, OnQuit;
        public event Action<string> OnSelectCar;

        static readonly Color Gold = Prims.Hex("#ffc533"), Ink = Prims.Hex("#eef0f3"), Muted = Prims.Hex("#a3aab4");
        static readonly Color Red = Prims.Hex("#ff3d47"), Panel = Prims.Hex("#262930"), Dark = Prims.Hex("#1b1d21");
        static readonly Color Shade = new Color(.055f, .06f, .07f, .8f);

        Font font;
        RectTransform safe, carGrid;
        GameObject hud, menu, over, ad, pause;
        Text hpText, starsText, timeText, coinText, bestText, bankText, msgText, overStats, newBestText, adText;
        Button reviveBtn;
        Rect lastSafe;

        public void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = .5f;

            safe = NewRect("Safe area", canvasGo.transform);
            ApplySafeArea();

            // ---- HUD ----
            hud = Screen_("HUD", false);
            var tl = new Vector2(0, 1); var tc = new Vector2(.5f, 1); var tr = new Vector2(1, 1);
            hpText = Label(hud.transform, "", 52, Red, tl, new Vector2(40, -36), new Vector2(360, 80), TextAnchor.UpperLeft);
            starsText = Label(hud.transform, "", 40, Gold, tc, new Vector2(0, -44), new Vector2(420, 70));
            timeText = Label(hud.transform, "0:00", 48, Ink, tr, new Vector2(-40, -36), new Vector2(300, 80), TextAnchor.UpperRight);
            coinText = Label(hud.transform, "0", 44, Gold, tr, new Vector2(-40, -110), new Vector2(300, 70), TextAnchor.UpperRight);
            Btn(hud.transform, "II", tl, new Vector2(40, -130), new Vector2(110, 110), Shade, Ink, () => OnPause?.Invoke());

            // ---- Menu + garage ----
            menu = Screen_("Menu", true);
            var c = new Vector2(.5f, .5f);
            Label(menu.transform, "CHASE", 140, Ink, c, new Vector2(0, 560), new Vector2(1000, 180));
            Label(menu.transform, "Survive. Make the cops crash.", 40, Muted, c, new Vector2(0, 450), new Vector2(1000, 70));
            bestText = Label(menu.transform, "", 44, Ink, c, new Vector2(-220, 340), new Vector2(420, 70));
            bankText = Label(menu.transform, "", 44, Gold, c, new Vector2(220, 340), new Vector2(420, 70));
            carGrid = NewRect("Cars", menu.transform);
            Place(carGrid, c, new Vector2(0, 110), new Vector2(940, 360));
            msgText = Label(menu.transform, "", 36, Red, c, new Vector2(0, -130), new Vector2(1000, 60));
            Btn(menu.transform, "DRIVE", c, new Vector2(0, -270), new Vector2(560, 150), Gold, Dark, () => OnStart?.Invoke());

            // ---- Game over ----
            over = Screen_("Game over", true);
            Label(over.transform, "BUSTED!", 120, Ink, c, new Vector2(0, 420), new Vector2(1000, 160));
            overStats = Label(over.transform, "", 46, Ink, c, new Vector2(0, 280), new Vector2(1000, 80));
            newBestText = Label(over.transform, "New best!", 42, Gold, c, new Vector2(0, 200), new Vector2(1000, 70));
            reviveBtn = Btn(over.transform, "CONTINUE  -  watch ad", c, new Vector2(0, 40), new Vector2(760, 140), Gold, Dark, () => OnRevive?.Invoke());
            Btn(over.transform, "New run", c, new Vector2(0, -130), new Vector2(560, 120), Panel, Ink, () => OnAgain?.Invoke());
            Btn(over.transform, "Garage", c, new Vector2(0, -280), new Vector2(560, 120), Panel, Ink, () => OnGarage?.Invoke());

            // ---- Simulated ad ----
            ad = Screen_("Ad", true);
            Label(ad.transform, "A rewarded ad plays here (simulated)", 40, Muted, c, new Vector2(0, 120), new Vector2(1000, 70));
            adText = Label(ad.transform, "3", 180, Ink, c, new Vector2(0, -60), new Vector2(400, 240));

            // ---- Pause ----
            pause = Screen_("Pause", true);
            Label(pause.transform, "PAUSED", 120, Ink, c, new Vector2(0, 260), new Vector2(1000, 160));
            Btn(pause.transform, "Resume", c, new Vector2(0, 60), new Vector2(560, 140), Gold, Dark, () => OnResume?.Invoke());
            Btn(pause.transform, "Quit to garage", c, new Vector2(0, -110), new Vector2(560, 120), Panel, Ink, () => OnQuit?.Invoke());
        }

        void Update()
        {
            if (safe && Screen.safeArea != lastSafe) ApplySafeArea(); // phone rotated or notch changed
        }

        // ---------- what GameManager calls ----------

        public void ShowMenu(SaveData save, string message = "")
        {
            Show(menu);
            bestText.text = $"Best  {save.best}s";
            bankText.text = $"Coins  {save.coins}";
            msgText.text = message;

            for (int i = carGrid.childCount - 1; i >= 0; i--) Destroy(carGrid.GetChild(i).gameObject);
            for (int i = 0; i < Cars.All.Length; i++)
            {
                var car = Cars.All[i];
                bool own = save.owned.Contains(car.Id), selected = save.car == car.Id;
                string line2 = !own ? $"{car.Price} coins" : selected ? "selected" : $"speed {car.Speed:0} - {car.Hearts} hearts";
                var pos = new Vector2(i % 2 == 0 ? -235 : 235, i < 2 ? 90 : -90);
                var b = Btn(carGrid, $"{car.Name}\n<size=30>{line2}</size>", new Vector2(.5f, .5f), pos, new Vector2(450, 160),
                            selected ? Gold : Panel, selected ? Dark : (own ? Ink : Muted), () => OnSelectCar?.Invoke(car.Id));
                var swatch = NewRect("Colour", b.transform, false);
                swatch.gameObject.AddComponent<Image>().color = car.Color;
                Place(swatch, new Vector2(0, .5f), new Vector2(24, 0), new Vector2(22, 90));
            }
        }

        public void ShowHud() => Show(hud);

        public void UpdateHud(int hearts, int stars, float seconds, int coins)
        {
            hpText.text = $"Lives {Mathf.Max(0, hearts)}";
            starsText.text = "WANTED " + new string('*', stars) + new string('.', Cfg.MaxStars - stars);
            timeText.text = $"{(int)seconds / 60}:{(int)seconds % 60:00}";
            coinText.text = $"{coins} coins";
        }

        public void ShowOver(int seconds, int coins, int best, bool newBest, bool canRevive)
        {
            Show(over);
            overStats.text = $"{seconds}s      {coins} coins      best {best}s";
            newBestText.gameObject.SetActive(newBest);
            reviveBtn.gameObject.SetActive(canRevive);
        }

        public void ShowAd(int secondsLeft)
        {
            Show(ad);
            adText.text = secondsLeft.ToString();
        }

        public void ShowPause()
        {
            Show(pause);
            hud.SetActive(true);
        }

        // ---------- building blocks ----------

        void Show(GameObject which)
        {
            foreach (var s in new[] { hud, menu, over, ad, pause }) s.SetActive(s == which);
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

        Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box,
                   TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = NewRect("Text", parent, false);
            Place(rt, anchor, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        Button Btn(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color fg, UnityAction onClick)
        {
            var rt = NewRect("Button", parent, false);
            Place(rt, anchor, pos, size);
            rt.gameObject.AddComponent<Image>().color = bg;
            var b = rt.gameObject.AddComponent<Button>();
            b.onClick.AddListener(onClick);
            var label = Label(rt, text, 46, fg, new Vector2(.5f, .5f), Vector2.zero, size);
            label.fontStyle = FontStyle.Bold;
            return b;
        }

        void ApplySafeArea()
        {
            var r = Screen.safeArea;
            lastSafe = r;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safe.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
            safe.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }
    }
}
