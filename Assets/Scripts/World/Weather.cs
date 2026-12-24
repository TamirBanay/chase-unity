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
        static Material lampPool; // the light under every street lamp: one material, so the weather can turn them all on
        static Light headlight;
        static GameObject beams; // the night headlights, parented to the player's car

        public static WeatherKind Roll()
        {
            float r = Random.value;
            return r < .55f ? WeatherKind.Clear : r < .8f ? WeatherKind.Rain : WeatherKind.Night;
        }

        /// <summary>The pool of light on the road under a street lamp. Off by day, faint in rain, bright at night.</summary>
        public static Material LampPool
        {
            get
            {
                if (!lampPool) lampPool = new Material(Prims.SoftMat(Color.clear, Prims.SoftShape.Disc, true)) { name = "Lamp pool" };
                return lampPool;
            }
        }

        /// <summary>Sets the light, the haze, the mirrored sky and the wetness for a weather.</summary>
        public static void Apply(WeatherKind kind, Transform player = null)
        {
            Current = kind;
            switch (kind)
            {
                case WeatherKind.Rain: // a cold storm; the roads are mirrors
                    Set(.8f, "#bcd2ee", "#6d88ab", "#56667f", "#2c303c", "#5a6b82", 58f, 150f, "#4f6886", "#9fb6cf", wet: 1f, night: .6f, lamp: 1f);
                    break;
                case WeatherKind.Night: // deep blue, lit by windows, lamps and sirens
                    Set(.5f, "#7f9cff", "#33467e", "#2b3560", "#1b1c33", "#141b3a", 50f, 140f, "#1c2756", "#4a4a8c", wet: .35f, night: 1f, lamp: 1.5f);
                    break;
                default: // a golden late afternoon with cool shadows
                    Set(2f, "#ffdcae", "#86b0ee", "#8d98b8", "#66564c", "#c4cad6", 70f, 175f, "#5f9be0", "#f3dcc0", wet: 0f, night: 0f, lamp: 0f);
                    break;
            }
            Headlights(player, kind == WeatherKind.Night);
        }

        static void Set(float intensity, string sunHex, string skyHex, string equatorHex, string groundHex, string fogHex, float start, float end,
                        string mirrorTop, string mirrorLow, float wet, float night, float lamp)
        {
            if (!sun)
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun) { sun.intensity = intensity; sun.color = Prims.Hex(sunHex); }
            RenderSettings.ambientSkyColor = Prims.Hex(skyHex);
            RenderSettings.ambientEquatorColor = Prims.Hex(equatorHex);
            RenderSettings.ambientGroundColor = Prims.Hex(groundHex);
            RenderSettings.fogColor = Prims.Hex(fogHex);
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
            // read by Shaders/ChaseWorld
            Shader.SetGlobalColor("_ChaseSkyTop", Prims.Hex(mirrorTop).linear);
            Shader.SetGlobalColor("_ChaseSkyLow", Prims.Hex(mirrorLow).linear);
            Shader.SetGlobalFloat("_ChaseWet", wet);
            Shader.SetGlobalFloat("_ChaseNight", night);
            var warm = Prims.Hex("#ffb45e") * lamp;
            warm.a = lamp > 0f ? .6f : 0f;
            LampPool.SetColor("_Color", warm);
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
