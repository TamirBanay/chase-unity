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

        public enum SoftShape { Disc, Ring, Beam, Puff, Box, Wash }
        static Material softMat;
        static readonly Dictionary<(Color, SoftShape, bool), Material> softCache = new Dictionary<(Color, SoftShape, bool), Material>();

        /// <summary>
        /// A see-through material with soft edges (Shaders/ChaseSoft). 'adds' makes it light: it brightens what is
        /// behind it; otherwise it covers it, with the colour's alpha as its strength.
        /// </summary>
        public static Material SoftMat(Color c, SoftShape shape, bool adds)
        {
            if (softCache.TryGetValue((c, shape, adds), out var m)) return m;
            if (softMat == null) softMat = Resources.Load<Material>("ChaseSoft");
            m = new Material(softMat) { enableInstancing = true };
            m.SetColor("_Color", c);
            m.SetFloat("_Shape", (float)shape);
            m.SetFloat("_Dst", (float)(adds ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            return softCache[(c, shape, adds)] = m;
        }

        /// <summary>A soft shape lying flat on the ground: 'size' is its width (X) and length (Z).</summary>
        public static GameObject SoftFlat(Transform parent, Vector3 localPos, Vector2 size, Material soft)
        {
            var g = Box(parent, localPos, new Vector3(size.x, size.y, 1f), Color.white, PrimitiveType.Quad);
            g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = soft;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        static readonly Dictionary<(string, Color, float, float), Material> surfaces = new Dictionary<(string, Color, float, float), Material>();

        /// <summary>
        /// A photo texture (Resources/World) laid out in world units, 'tile' units per copy, so boxes of any size show it
        /// unstretched. 'joints' draws paving joints that far apart.
        /// </summary>
        public static Material Surface(string texture, Color tint, float tile, float smoothness = .15f, float joints = 0f)
        {
            if (surfaces.TryGetValue((texture, tint, tile, joints), out var m)) return m;
            m = new Material(Mat(tint)) { enableInstancing = true, mainTexture = Resources.Load<Texture2D>("World/" + texture) };
            m.SetFloat("_WorldTile", tile);
            m.SetFloat("_Joints", joints);
            m.SetFloat("_Smoothness", smoothness);
            return surfaces[(texture, tint, tile, joints)] = m;
        }

        /// <summary>A box with a given material.</summary>
        public static GameObject Solid(Transform parent, Vector3 pos, Vector3 size, Material m, PrimitiveType type = PrimitiveType.Cube)
        {
            var g = Box(parent, pos, size, Color.white, type);
            g.GetComponent<Renderer>().sharedMaterial = m;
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
