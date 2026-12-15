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
                m.mainTexture = Texture2D.whiteTexture;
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
                // an explicit white texture: without one, batched draws can keep the texture of the previous
                // material (the car models' colour atlas) and paint it onto plain shapes
                m.mainTexture = Texture2D.whiteTexture;
                cache[c] = m;
            }
            return m;
        }

        // ---- pooling: shapes are reused instead of created and destroyed, which avoids frame hitches ----
        static readonly Dictionary<PrimitiveType, Stack<GameObject>> pool = new Dictionary<PrimitiveType, Stack<GameObject>>();
        static readonly Dictionary<int, PrimitiveType> pooledType = new Dictionary<int, PrimitiveType>();
        static readonly List<Transform> scratch = new List<Transform>();
        static Transform poolRoot;

        public static GameObject Box(Transform parent, Vector3 localPos, Vector3 scale, Color c,
                                     PrimitiveType type = PrimitiveType.Cube)
        {
            GameObject g;
            if (pool.TryGetValue(type, out var stack) && stack.Count > 0)
            {
                g = stack.Pop();
                g.SetActive(true);
            }
            else
            {
                g = GameObject.CreatePrimitive(type);
                Object.Destroy(g.GetComponent<Collider>()); // collisions are done by CityGrid, not physics
                pooledType[g.GetInstanceID()] = type;
            }
            var t = g.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.identity;
            t.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Mat(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return g;
        }

        /// <summary>Puts every shape under 'root' back in the pool, and destroys whatever else is left.</summary>
        public static void Recycle(GameObject root)
        {
            if (root == null) return;
            if (poolRoot == null) poolRoot = new GameObject("Shape pool").transform;
            root.GetComponentsInChildren(true, scratch);
            foreach (var t in scratch)
            {
                if (!pooledType.TryGetValue(t.gameObject.GetInstanceID(), out var type)) continue;
                t.gameObject.SetActive(false);
                t.SetParent(poolRoot, false);
                if (!pool.TryGetValue(type, out var stack)) pool[type] = stack = new Stack<GameObject>();
                stack.Push(t.gameObject);
            }
            scratch.Clear();
            if (!pooledType.ContainsKey(root.GetInstanceID())) Object.Destroy(root);
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
