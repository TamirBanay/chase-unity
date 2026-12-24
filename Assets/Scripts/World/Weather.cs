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

        static Light sun;
        static Light headlight;
        static GameObject beams; // the night headlights, parented to the player's car

        public static WeatherKind Roll()
        {
            float r = Random.value;
            return r < .55f ? WeatherKind.Clear : r < .8f ? WeatherKind.Rain : WeatherKind.Night;
        }

        /// <summary>Sets the light, the haze, the mirrored sky and the wetness for a weather. It is always evening here.</summary>
        public static void Apply(WeatherKind kind, Transform player = null)
        {
            Current = kind;
            switch (kind)
            {
                case WeatherKind.Rain: // a storm at night: black mirrors for roads
                    Set(.9f, "#a9bfe0", "#5a6d8c", "#46566f", "#262b35", "#27344a", 45f, 130f, "#2a3a52", "#7f6a58", wet: 1f, night: 1f, lamp: "#ffb469", 7f);
                    break;
                case WeatherKind.Night: // clear and deep blue
                    Set(1.1f, "#8fabf0", "#4a5f96", "#3a4a78", "#20263c", "#182242", 55f, 150f, "#16224a", "#6a4a50", wet: .55f, night: 1f, lamp: "#ffa85a", 7f);
                    break;
                default: // the last light after sunset: orange low in the sky, blue above
                    Set(1.7f, "#ffb98c", "#6f86b8", "#6d6c8a", "#3b3638", "#5d5a6e", 60f, 165f, "#4a6698", "#b89a90", wet: .35f, night: .75f, lamp: "#ffb870", 4.5f);
                    break;
            }
            Headlights(player, true);
            CityReflection.Refresh();
        }

        static void Set(float intensity, string sunHex, string skyHex, string equatorHex, string groundHex, string fogHex, float start, float end,
                        string mirrorTop, string mirrorLow, float wet, float night, string lamp, float lampPower)
        {
            if (!sun)
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun) { sun.intensity = intensity; sun.color = Prims.Hex(sunHex); }
            RenderSettings.ambientSkyColor = Prims.Hex(skyHex);
            RenderSettings.ambientEquatorColor = Prims.Hex(equatorHex);
            RenderSettings.ambientGroundColor = Prims.Hex(groundHex);
            RenderSettings.fogColor = Prims.Hex(fogHex);
            bool street = CameraFollow.StreetLevel;
            RenderSettings.fogStartDistance = street ? 25f : start;
            RenderSettings.fogEndDistance = street ? 118f : end; // hides where the city ends
            if (Camera.main) Camera.main.backgroundColor = Prims.Hex(fogHex);
            // read by Shaders/ChaseWorld and ChaseSky
            Shader.SetGlobalColor("_ChaseHaze", Prims.Hex(fogHex).linear);
            Shader.SetGlobalColor("_ChaseSkyTop", Prims.Hex(mirrorTop).linear);
            Shader.SetGlobalColor("_ChaseSkyLow", Prims.Hex(mirrorLow).linear);
            Shader.SetGlobalColor("_ChaseLamp", Prims.Hex(lamp).linear * lampPower);
            Shader.SetGlobalFloat("_ChaseWet", wet);
            Shader.SetGlobalFloat("_ChaseNight", night);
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

                // the beam on the road, seen from above
                Prims.SoftFlat(beams.transform, new Vector3(0f, .08f, 7.6f), new Vector2(8f, 14f), Prims.SoftMat(new Color(1.3f, 1.12f, .8f, .6f), Prims.SoftShape.Disc, true));
                foreach (float x in new[] { -.42f, .42f })
                    Prims.GlowBox(beams.transform, new Vector3(x, .55f, 1.95f), new Vector3(.28f, .14f, .08f), Prims.Hex("#fff4d6"), 3f);
            }
            if (beams) beams.SetActive(on);
        }
    }
}
