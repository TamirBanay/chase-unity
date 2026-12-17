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
        static GameObject beams; // the night headlights, parented to the player's car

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
                    Set(.6f, "#8aa0dc", "#4a5b85", "#3a4766", "#22252f", "#1a2233", 55f, 150f);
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

        /// <summary>
        /// At night: a soft spot light that lights the road ahead and two small lamps on the front of the car.
        /// A real light, so the road itself is lit.
        /// </summary>
        static void Headlights(Transform player, bool on)
        {
            if (!beams && on && player)
            {
                beams = new GameObject("Headlights");
                beams.transform.SetParent(player, false);

                var spot = new GameObject("Beam");
                spot.transform.SetParent(beams.transform, false);
                spot.transform.localPosition = new Vector3(0f, 2.4f, 2.2f); // in front of the car, so it lights the road, not the roof
                spot.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
                headlight = spot.AddComponent<Light>();
                headlight.type = LightType.Spot;
                headlight.range = 26f;
                headlight.spotAngle = 62f;
                headlight.innerSpotAngle = 18f; // a wide soft edge instead of a hard cone
                headlight.intensity = 30f;
                headlight.color = Prims.Hex("#ffe9b8");
                headlight.shadows = LightShadows.None;

                foreach (float x in new[] { -.42f, .42f })
                    Prims.GlowBox(beams.transform, new Vector3(x, .55f, 1.95f), new Vector3(.28f, .14f, .08f), Prims.Hex("#fff4d6"), 3f);
            }
            if (beams) beams.SetActive(on);
        }
    }
}
