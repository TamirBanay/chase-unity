using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// Loads the low-poly models in Resources/Models (Kenney kits, CC0) and fits them to a size.
    /// Every caller keeps its box-shape fallback: Spawn returns null when a model is missing.
    /// </summary>
    public static class ModelLibrary
    {
        /// <summary>Kenney car models already face +Z, like the game's cars.</summary>
        public const float KenneyYaw = 0f;

        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        static readonly Dictionary<(string, Color), Material> materials = new Dictionary<(string, Color), Material>();
        static readonly List<MeshFilter> filters = new List<MeshFilter>();

        /// <summary>Which size of the model is matched to the size asked for.</summary>
        public enum FitBy { Length, Footprint, Height }

        public struct Fitted
        {
            public Transform root;
            public float height; // top of the model above the ground, in parent units
        }

        /// <summary>
        /// Puts a copy of the model at 'path' (under Resources) into 'parent', scaled so its length along Z is 'length',
        /// (or its footprint or height, see fitBy) centred, and standing on y = 0. Returns a null root if the model is missing.
        /// </summary>
        public static Fitted Spawn(string path, Transform parent, float length, Color? tint = null, float yaw = KenneyYaw,
                                   FitBy fitBy = FitBy.Length)
        {
            if (!prefabs.TryGetValue(path, out var prefab))
                prefabs[path] = prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return default;

            var go = Object.Instantiate(prefab, parent, false);
            go.name = "Model";
            var t = go.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale = Vector3.one;

            var mat = Atlas(path, tint ?? Color.white);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            // bounds in the parent's space, from the meshes (works without readable meshes)
            var b = new Bounds();
            bool any = false;
            go.GetComponentsInChildren(true, filters);
            foreach (var f in filters)
            {
                if (!f.sharedMesh) continue;
                var mb = f.sharedMesh.bounds;
                var toParent = parent.worldToLocalMatrix * f.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = toParent.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            filters.Clear();
            if (!any || b.size.z <= 0f) return new Fitted { root = t, height = 1f };

            float basis = fitBy == FitBy.Height ? b.size.y : fitBy == FitBy.Footprint ? Mathf.Max(b.size.x, b.size.z) : b.size.z;
            float s = length / Mathf.Max(basis, 1e-4f);
            t.localScale = Vector3.one * s;
            t.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
            return new Fitted { root = t, height = b.size.y * s };
        }

        const string CarsKit = "Models/Cars";
        static Texture2D carsAtlas;
        static readonly Dictionary<(Mesh, int, int), Mesh> paintedMeshes = new Dictionary<(Mesh, int, int), Mesh>();

        /// <summary>
        /// The car kit's colour atlas with the paints (Core/Paints.cs) added in its unused black corner: paint k
        /// (1 and up) is the 32-pixel column 5 + k of the top row, shaded like the sedan's body swatch. Every car
        /// material uses this one texture: with a separate texture per paint, cars drew with each other's texture.
        /// Made from Textures/colormap-paint.png, a readable uncompressed copy of the atlas.
        /// </summary>
        static Texture2D CarsAtlas()
        {
            if (carsAtlas) return carsAtlas;
            var src = Resources.Load<Texture2D>(CarsKit + "/Textures/colormap-paint");
            if (!src || !src.isReadable) return null;
            int w = src.width, h = src.height, bw = w / 16, bh = h / 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, name = "colormap + paints" };
            tex.SetPixels(src.GetPixels());
            var shading = src.GetPixels(13 * bw, h / 2, bw, bh); // the sedan's body swatch
            float max = 1e-4f;
            foreach (var c in shading) max = Mathf.Max(max, c.grayscale);
            for (int k = 1; k < Paints.All.Length && 5 + k < 16; k++)
            {
                var paint = Prims.Hex(Paints.All[k].Hex);
                var px = new Color[shading.Length];
                for (int i = 0; i < px.Length; i++)
                {
                    float shade = shading[i].grayscale / max; // 1 on the lit side, less towards the shadow
                    px[i] = new Color(paint.r * shade, paint.g * shade, paint.b * shade, 1f);
                }
                tex.SetPixels((5 + k) * bw, h - bh, bw, bh, px);
            }
            tex.Apply(false, true); // no longer readable: frees the CPU copy
            return carsAtlas = tex;
        }

        /// <summary>
        /// Repaints a spawned car: the parts of its meshes that use the body swatch (column 'swatch' of the row
        /// v = .5 to .75 of the atlas) are pointed at the paint's column instead, so only the body changes colour;
        /// windows, tyres and lights stay. Needs the car models imported as readable. One mesh copy per paint.
        /// </summary>
        public static void Paint(Transform root, int swatch, string paintId)
        {
            int k = System.Array.FindIndex(Paints.All, p => p.Id == paintId);
            if (k <= 0 || 5 + k >= 16 || !CarsAtlas()) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = f.sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                if (!paintedMeshes.TryGetValue((mesh, swatch, k), out var copy))
                {
                    copy = Object.Instantiate(mesh);
                    copy.name = mesh.name + " " + paintId;
                    var uv = new List<Vector2>();
                    copy.GetUVs(0, uv);
                    for (int i = 0; i < uv.Count; i++)
                    {
                        var u = uv[i];
                        if (Mathf.FloorToInt(u.x * 16f) == swatch && u.y >= .5f && u.y < .75f)
                            uv[i] = new Vector2(u.x + (5 + k - swatch) / 16f, u.y + .25f);
                    }
                    copy.SetUVs(0, uv);
                    paintedMeshes[(mesh, swatch, k)] = copy;
                }
                f.sharedMesh = copy;
            }
        }

        /// <summary>One shared material per kit and tint, using the kit's colour atlas.</summary>
        static Material Atlas(string path, Color tint)
        {
            string folder = path.Substring(0, path.LastIndexOf('/'));
            if (materials.TryGetValue((folder, tint), out var m)) return m;
            m = new Material(Prims.Mat(Color.white)) { color = tint, enableInstancing = true };
            m.SetFloat("_Smoothness", folder == CarsKit ? .72f : .12f);          // shiny car paint, matt walls
            m.SetFloat("_Car", folder == CarsKit ? 1f : 0f);
            m.SetFloat("_Building", folder == "Models/City" ? 1f : 0f);          // street shading, lit windows (ChaseWorld.shader)
            var tex = folder == CarsKit && CarsAtlas() ? CarsAtlas() : Resources.Load<Texture2D>(folder + "/Textures/colormap");
            if (tex)
            {
                tex.filterMode = FilterMode.Point; // flat colour blocks; no bleeding between them
                m.mainTexture = tex;
            }
            materials[(folder, tint)] = m;
            return m;
        }
    }
}
