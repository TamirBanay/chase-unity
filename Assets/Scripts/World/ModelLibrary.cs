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

        /// <summary>One shared material per kit and tint, using the kit's colour atlas.</summary>
        static Material Atlas(string path, Color tint)
        {
            string folder = path.Substring(0, path.LastIndexOf('/'));
            if (materials.TryGetValue((folder, tint), out var m)) return m;
            m = new Material(Prims.Mat(Color.white)) { color = tint, enableInstancing = true };
            var tex = Resources.Load<Texture2D>(folder + "/Textures/colormap");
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
