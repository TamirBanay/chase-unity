using UnityEngine;

namespace Chase
{
    public enum WeatherKind { Clear, Rain, Night }

    /// <summary>
    /// Each run gets its weather. Rain makes the roads slippery (the player steers less sharply, police crash
    /// into walls more easily). Night is dark: the player's headlights and the police lights stand out.
    /// </summary>
    public static class Weather
    {
        public static WeatherKind Current { get; private set; }

        /// <summary>Police crash into walls above this share of their normal crash speed.</summary>
        public static float CopCrashFactor => Current == WeatherKind.Rain ? .8f : 1f;

        /// <summary>The player's steering in this weather, relative to dry roads.</summary>
        public static float Grip => Current == WeatherKind.Rain ? .88f : 1f;

        static bool saved;
        static Light sun;
        static float sunIntensity;
        static Color sunColor, sky, equator, ground, fog;
        static float fogStart, fogEnd;
        static Light headlight;
        static GameObject beams;

        public static WeatherKind Roll()
        {
            float r = Random.value;
            return r < .55f ? WeatherKind.Clear : r < .8f ? WeatherKind.Rain : WeatherKind.Night;
        }

        /// <summary>Sets the light for a weather. Clear puts back the look from Look.Apply.</summary>
        public static void Apply(WeatherKind kind, Transform player = null)
        {
            Save();
            Current = kind;
            switch (kind)
            {
                case WeatherKind.Rain:
                    Set(.85f, "#cfd8e6", "#8c9bb0", "#7d8595", "#3f4048", "#8a95a6", 40f, 135f);
                    break;
                case WeatherKind.Night:
                    Set(.5f, "#8aa0dc", "#3d4d72", "#2f3a54", "#1c1e27", "#1a2233", 55f, 150f);
                    break;
                default:
                    if (sun) { sun.intensity = sunIntensity; sun.color = sunColor; }
                    RenderSettings.ambientSkyColor = sky;
                    RenderSettings.ambientEquatorColor = equator;
                    RenderSettings.ambientGroundColor = ground;
                    RenderSettings.fogColor = fog;
                    RenderSettings.fogStartDistance = fogStart;
                    RenderSettings.fogEndDistance = fogEnd;
                    break;
            }
            Headlights(player, kind == WeatherKind.Night);
        }

        static void Save()
        {
            if (saved) return;
            saved = true;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun) { sunIntensity = sun.intensity; sunColor = sun.color; }
            sky = RenderSettings.ambientSkyColor;
            equator = RenderSettings.ambientEquatorColor;
            ground = RenderSettings.ambientGroundColor;
            fog = RenderSettings.fogColor;
            fogStart = RenderSettings.fogStartDistance;
            fogEnd = RenderSettings.fogEndDistance;
        }

        static void Set(float intensity, string sunHex, string skyHex, string equatorHex, string groundHex, string fogHex, float start, float end)
        {
            if (sun) { sun.intensity = intensity; sun.color = Prims.Hex(sunHex); }
            RenderSettings.ambientSkyColor = Prims.Hex(skyHex);
            RenderSettings.ambientEquatorColor = Prims.Hex(equatorHex);
            RenderSettings.ambientGroundColor = Prims.Hex(groundHex);
            RenderSettings.fogColor = Prims.Hex(fogHex);
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
        }

        /// <summary>A spot light in front of the player's car, on at night.</summary>
        static void Headlights(Transform player, bool on)
        {
            if (!headlight && on && player)
            {
                var go = new GameObject("Headlights");
                go.transform.SetParent(player, false);
                go.transform.localPosition = new Vector3(0f, 2.2f, 1.2f);
                go.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
                headlight = go.AddComponent<Light>();
                headlight.type = LightType.Spot;
                headlight.range = 34f;
                headlight.spotAngle = 75f;
                headlight.intensity = 9f;
                headlight.color = Prims.Hex("#fff1c8");
                headlight.shadows = LightShadows.None;
            }
            if (headlight) headlight.enabled = on;

            // the spot light is faint on mobile settings, so two soft glowing beams on the road show the way too
            if (!beams && on && player)
            {
                beams = new GameObject("Headlight beams");
                beams.transform.SetParent(player, false);
                // each beam is three pieces, dimmer and wider further out, so it fades into the dark
                string[] shades = { "#5a5238", "#403b2a", "#2a271d" };
                foreach (float x in new[] { -1f, 1f })
                    for (int k = 0; k < 3; k++)
                    {
                        float z = 2.6f + k * 2.6f, w = .7f + k * .35f;
                        Prims.GlowBox(beams.transform, new Vector3(x * (.55f + k * .3f), .05f, z), new Vector3(w, .02f, 2.6f), Prims.Hex(shades[k]), 1f);
                    }
                Prims.GlowBox(beams.transform, new Vector3(0f, .04f, 0f), new Vector3(3.4f, .02f, 3.4f), Prims.Hex("#4a5a80"), .9f, PrimitiveType.Cylinder);
            }
            if (beams) beams.SetActive(on);
        }
    }
}
