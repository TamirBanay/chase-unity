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
        static Material baseMat;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        public static Material Mat(Color c)
        {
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
