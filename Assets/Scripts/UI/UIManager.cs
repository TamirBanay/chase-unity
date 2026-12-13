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
    /// Builds every screen in code (HUD, menu + garage, game over, ad, pause) so the project needs no scene setup.
    /// Laid out for a landscape phone. Rounded shapes are drawn into small textures at start-up.
    /// Text is English for now: Unity's built-in text does not lay out Hebrew right-to-left (see README).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public event Action OnStart, OnRevive, OnAgain, OnGarage, OnPause, OnResume, OnQuit;
        public event Action<string> OnSelectCar;

        static readonly Color Gold = Prims.Hex("#ffc533"), Ink = Prims.Hex("#f4f5f7"), Muted = Prims.Hex("#a9b1bd");
        static readonly Color Red = Prims.Hex("#ff4d57"), Blue = Prims.Hex("#3d8bff");
        static readonly Color Card = Prims.Hex("#232833"), CardHi = Prims.Hex("#2e3442"), Dark = Prims.Hex("#15181d");
        static readonly Color Pill = new Color(.08f, .09f, .12f, .72f);
        static readonly Color Shade = new Color(.05f, .06f, .09f, .78f);
        static readonly Color Dim = new Color(1f, 1f, 1f, .18f);

        Font font;
        Sprite rounded, circle;
        RectTransform safe, carGrid;
        GameObject hud, menu, over, ad, pause;
        Text timeText, coinText, bestText, bankText, msgText, overStats, newBestText, adText;
        readonly List<Image> hearts = new List<Image>(), stars = new List<Image>();
        RectTransform heartRow;
        Button reviveBtn;
        Rect lastSafe;

        public void Build()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Avenir Next", "Helvetica Neue", "Arial" }, 64);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded = MakeRoundedSprite(32, 72);
            circle = MakeRoundedSprite(32, 64);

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

            // ---- Menu + garage: title on the left, cars and the drive button on the right ----
            menu = Screen_("Menu", true);
            var left = new Vector2(.27f, .5f);
            var title = Label(menu.transform, "CHASE", 200, Gold, left, new Vector2(0, 170), new Vector2(800, 230));
            title.fontStyle = FontStyle.Bold;
            AddShadow(title, 8);
            Label(menu.transform, "Survive. Make the cops crash.", 44, Muted, left, new Vector2(0, 30), new Vector2(800, 70));
            var bestPill = Box(menu.transform, rounded, Pill, left, new Vector2(-150, -110), new Vector2(270, 96), 48);
            bestText = Label(bestPill, "", 40, Ink, c, Vector2.zero, new Vector2(270, 96));
            var bankPill = Box(menu.transform, rounded, Pill, left, new Vector2(150, -110), new Vector2(270, 96), 48);
            bankText = Label(bankPill, "", 40, Gold, c, Vector2.zero, new Vector2(270, 96));
            msgText = Label(menu.transform, "", 36, Red, left, new Vector2(0, -220), new Vector2(800, 60));

            var right = new Vector2(.7f, .5f);
            Label(menu.transform, "GARAGE", 36, Muted, right, new Vector2(0, 330), new Vector2(800, 60)).fontStyle = FontStyle.Bold;
            carGrid = NewRect("Cars", menu.transform, false);
            Place(carGrid, right, new Vector2(0, 110), new Vector2(820, 380));
            Btn(menu.transform, "DRIVE", right, new Vector2(0, -230), new Vector2(560, 150), Gold, Dark, () => OnStart?.Invoke(), 64);

            // ---- Game over ----
            over = Screen_("Game over", true);
            var busted = Label(over.transform, "BUSTED!", 170, Red, c, new Vector2(0, 300), new Vector2(1200, 200));
            busted.fontStyle = FontStyle.Bold;
            AddShadow(busted, 8);
            overStats = Label(over.transform, "", 50, Ink, c, new Vector2(0, 170), new Vector2(1400, 80));
            newBestText = Label(over.transform, "NEW BEST!", 46, Gold, c, new Vector2(0, 100), new Vector2(1000, 70));
            newBestText.fontStyle = FontStyle.Bold;
            reviveBtn = Btn(over.transform, "CONTINUE  ·  watch ad", c, new Vector2(0, -40), new Vector2(780, 140), Gold, Dark,
                            () => OnRevive?.Invoke());
            Btn(over.transform, "New run", c, new Vector2(-200, -210), new Vector2(380, 120), CardHi, Ink, () => OnAgain?.Invoke());
            Btn(over.transform, "Garage", c, new Vector2(200, -210), new Vector2(380, 120), CardHi, Ink, () => OnGarage?.Invoke());

            // ---- Simulated ad ----
            ad = Screen_("Ad", true);
            Label(ad.transform, "A rewarded ad plays here (simulated)", 44, Muted, c, new Vector2(0, 150), new Vector2(1400, 70));
            var ring = Box(ad.transform, circle, CardHi, c, new Vector2(0, -40), new Vector2(260, 260), 0);
            adText = Label(ring, "3", 150, Ink, c, Vector2.zero, new Vector2(260, 260));
            adText.fontStyle = FontStyle.Bold;

            // ---- Pause ----
            pause = Screen_("Pause", true);
            var paused = Label(pause.transform, "PAUSED", 150, Ink, c, new Vector2(0, 220), new Vector2(1000, 180));
            paused.fontStyle = FontStyle.Bold;
            AddShadow(paused, 6);
            Btn(pause.transform, "Resume", c, new Vector2(0, 30), new Vector2(560, 140), Gold, Dark, () => OnResume?.Invoke());
            Btn(pause.transform, "Quit to garage", c, new Vector2(0, -140), new Vector2(560, 120), CardHi, Ink, () => OnQuit?.Invoke());
        }

        void BuildHud()
        {
            hud = Screen_("HUD", false);
            var tl = new Vector2(0, 1); var tc = new Vector2(.5f, 1); var tr = new Vector2(1, 1);

            Btn(hud.transform, "II", tl, new Vector2(30, -30), new Vector2(110, 110), Pill, Ink, () => OnPause?.Invoke(), 48);

            // lives: a row of red dots in a pill
            heartRow = Box(hud.transform, rounded, Pill, tl, new Vector2(160, -38), new Vector2(260, 94), 47);
            for (int i = 0; i < 6; i++)
            {
                var dot = Box(heartRow, circle, Red, new Vector2(0, .5f), new Vector2(24 + i * 52, 0), new Vector2(40, 40), 0);
                hearts.Add(dot.GetComponent<Image>());
            }

            // wanted level: five diamonds
            var wanted = Box(hud.transform, rounded, Pill, tc, new Vector2(0, -38), new Vector2(470, 94), 47);
            var wl = Label(wanted, "WANTED", 30, Muted, new Vector2(0, .5f), new Vector2(26, 0), new Vector2(150, 60), TextAnchor.MiddleLeft);
            wl.fontStyle = FontStyle.Bold;
            for (int i = 0; i < Cfg.MaxStars; i++)
            {
                var star = Box(wanted, rounded, Gold, new Vector2(0, .5f), new Vector2(205 + i * 54, 0), new Vector2(30, 30), 6);
                star.localRotation = Quaternion.Euler(0, 0, 45);
                stars.Add(star.GetComponent<Image>());
            }

            // time and coins
            var timePill = Box(hud.transform, rounded, Pill, tr, new Vector2(-30, -38), new Vector2(200, 94), 47);
            timeText = Label(timePill, "0:00", 50, Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(200, 94));
            timeText.fontStyle = FontStyle.Bold;
            var coinPill = Box(hud.transform, rounded, Pill, tr, new Vector2(-250, -38), new Vector2(230, 94), 47);
            Box(coinPill, circle, Gold, new Vector2(0, .5f), new Vector2(26, 0), new Vector2(46, 46), 0);
            coinText = Label(coinPill, "0", 46, Gold, new Vector2(0, .5f), new Vector2(92, 0), new Vector2(130, 94), TextAnchor.MiddleLeft);
            coinText.fontStyle = FontStyle.Bold;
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
            bankText.text = $"{save.coins} coins";
            msgText.text = message;

            for (int i = carGrid.childCount - 1; i >= 0; i--) Destroy(carGrid.GetChild(i).gameObject);
            for (int i = 0; i < Cars.All.Length; i++)
            {
                var car = Cars.All[i];
                bool own = save.owned.Contains(car.Id), selected = save.car == car.Id;
                string line2 = !own ? $"{car.Price} coins" : selected ? "SELECTED" : $"speed {car.Speed:0} · {car.Hearts} lives";
                var pos = new Vector2(i % 2 == 0 ? -205 : 205, i < 2 ? 95 : -95);
                var b = Btn(carGrid, "", new Vector2(.5f, .5f), pos, new Vector2(390, 170), selected ? CardHi : Card, Ink,
                            () => OnSelectCar?.Invoke(car.Id));
                if (selected) Outline(b.gameObject, Gold, 5);

                var swatch = Box(b.transform, rounded, car.Color, new Vector2(0, .5f), new Vector2(28, 0), new Vector2(64, 110), 18);
                if (!own) swatch.GetComponent<Image>().color = Color.Lerp(car.Color, Card, .55f);
                var name = Label(b.transform, car.Name, 44, own ? Ink : Muted, new Vector2(0, .5f), new Vector2(120, 26),
                                 new Vector2(260, 60), TextAnchor.MiddleLeft);
                name.fontStyle = FontStyle.Bold;
                Label(b.transform, line2, 30, selected ? Gold : !own ? Gold : Muted, new Vector2(0, .5f), new Vector2(120, -30),
                      new Vector2(260, 50), TextAnchor.MiddleLeft);
            }
        }

        public void ShowHud() => Show(hud);

        public void UpdateHud(int hp, int wanted, float seconds, int coins)
        {
            int shown = Mathf.Clamp(hp, 0, hearts.Count);
            for (int i = 0; i < hearts.Count; i++) hearts[i].gameObject.SetActive(i < Mathf.Max(shown, 1));
            for (int i = 0; i < hearts.Count; i++) hearts[i].color = i < shown ? Red : Dim;
            heartRow.sizeDelta = new Vector2(Mathf.Max(shown, 1) * 52 + 36, 94);
            for (int i = 0; i < stars.Count; i++) stars[i].color = i < wanted ? Gold : Dim;
            timeText.text = $"{(int)seconds / 60}:{(int)seconds % 60:00}";
            coinText.text = coins.ToString();
        }

        public void ShowOver(int seconds, int coins, int best, bool newBest, bool canRevive)
        {
            Show(over);
            overStats.text = $"{seconds}s survived      {coins} coins      best {best}s";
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
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        Button Btn(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color fg, UnityAction onClick,
                   int fontSize = 46)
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
            colors.fadeDuration = .06f;
            b.colors = colors;
            b.onClick.AddListener(onClick);
            if (!string.IsNullOrEmpty(text))
            {
                var label = Label(rt, text, fontSize, fg, new Vector2(.5f, .5f), Vector2.zero, size);
                label.fontStyle = FontStyle.Bold;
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
