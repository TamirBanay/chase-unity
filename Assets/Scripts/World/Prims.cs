using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// Builds simple coloured shapes from Unity's primitives, so the game runs with no art assets.
    /// Swap these for real low-poly models later.
    /// </summary>
    public static class Prims
    {
        static Material baseMat, glowMat;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> glowCache = new Dictionary<Color, Material>();

        /// <summary>A material that lights itself (lamps, police lights, coins); bloom makes it glow.</summary>
        public static Material Glow(Color c, float intensity = 2.5f)
        {
            if (glowMat == null) glowMat = Resources.Load<Material>("ChaseGlow");
            if (glowMat == null) return Mat(c);
            var key = new Color(c.r, c.g, c.b, intensity); // intensity is part of the cache key
            if (!glowCache.TryGetValue(key, out var m))
            {
                m = new Material(glowMat) { color = c, enableInstancing = true };
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * intensity);
                glowCache[key] = m;
            }
            return m;
        }

        /// <summary>A box that glows.</summary>
        public static GameObject GlowBox(Transform parent, Vector3 localPos, Vector3 scale, Color c, float intensity = 2.5f,
                                         PrimitiveType type = PrimitiveType.Cube)
        {
            var g = Box(parent, localPos, scale, c, type);
            g.GetComponent<Renderer>().sharedMaterial = Glow(c, intensity);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        public static Material Mat(Color c)
        {
            if (baseMat == null)
                baseMat = Resources.Load<Material>("ChaseBase"); // URP Lit; ships its shader in device builds
            if (baseMat == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baseMat = tmp.GetComponent<Renderer>().sharedMaterial; // the pipeline's default material
                Object.Destroy(tmp);
            }
            if (!cache.TryGetValue(c, out var m))
            {
                m = new Material(baseMat) { color = c, enableInstancing = true };
                cache[c] = m;
            }
            return m;
        }

        public static GameObject Box(Transform parent, Vector3 localPos, Vector3 scale, Color c,
                                     PrimitiveType type = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.Destroy(g.GetComponent<Collider>()); // collisions are done by CityGrid, not physics
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = Mat(c);
            return g;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
