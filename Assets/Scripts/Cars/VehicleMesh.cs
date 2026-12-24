using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// The cars (Resources/Models/Vehicles, by Rgsdev, CC0). Each file has a body and four wheels in up to ten materials;
    /// here they become one mesh with the colours in its vertices, so a car is a single draw call.
    /// The vertex colour's alpha says what the surface is (read by Shaders/ChaseWorld).
    /// </summary>
    public static class VehicleMesh
    {
        const float Paint = 1f, Rubber = .8f, Glass = .6f, Chrome = .4f, Headlight = .2f, TailLight = 0f;
        const float Scale = 3.7f / 5.23f; // the sedan is 3.7 units long; the others keep their true size next to it

        static readonly Dictionary<(string, Color), Mesh> cache = new Dictionary<(string, Color), Mesh>();
        static Material material;

        static Material Mat
        {
            get
            {
                if (material) return material;
                material = new Material(Prims.Mat(Color.white)) { name = "Vehicles", enableInstancing = true };
                material.SetFloat("_Vehicle", 1f);
                return material;
            }
        }

        /// <summary>Adds the car to 'parent', front along +Z, standing on y = 0. A null root if the model is missing.</summary>
        public static ModelLibrary.Fitted Spawn(string model, Transform parent, Color paint, float size = 1f)
        {
            if (!cache.TryGetValue((model, paint), out var mesh)) cache[(model, paint)] = mesh = Build(model, paint);
            if (!mesh) return default;
            var go = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat;
            return new ModelLibrary.Fitted { root = go.transform, height = mesh.bounds.max.y * size };
        }

        static Mesh Build(string model, Color paint)
        {
            var prefab = Resources.Load<GameObject>("Models/Vehicles/" + model);
            if (!prefab) return null;
            var verts = new List<Vector3>(); var normals = new List<Vector3>(); var colors = new List<Color>(); var tris = new List<int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = f.sharedMesh;
                if (!mesh || !mesh.isReadable) return null;
                mesh.GetVertices(v); mesh.GetNormals(n);
                var m = prefab.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var mats = f.GetComponent<Renderer>().sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var c = Surface(mats[sub].name, paint);
                    mesh.GetTriangles(t, sub);
                    foreach (int i in t) // flat copies: a vertex can be in two colours
                    {
                        tris.Add(verts.Count);
                        verts.Add(m.MultiplyPoint3x4(v[i]) * Scale);
                        normals.Add(m.MultiplyVector(n[i]).normalized);
                        colors.Add(c);
                    }
                }
            }
            Round(verts, normals);
            var result = new Mesh { name = model };
            result.SetVertices(verts); result.SetNormals(normals); result.SetColors(colors); result.SetTriangles(tris, 0);
            result.RecalculateBounds();
            // centre it and put the wheels on the ground
            var b = result.bounds;
            for (int i = 0; i < verts.Count; i++) verts[i] -= new Vector3(b.center.x, b.min.y, b.center.z);
            result.SetVertices(verts);
            result.RecalculateBounds();
            result.Optimize();
            return result;
        }

        /// <summary>Softens gentle bends in the body, so light runs over it as over sheet metal; real edges stay sharp.</summary>
        static void Round(List<Vector3> verts, List<Vector3> normals)
        {
            var at = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < verts.Count; i++)
            {
                var key = Vector3Int.RoundToInt(verts[i] * 500f);
                if (!at.TryGetValue(key, out var list)) at[key] = list = new List<int>();
                list.Add(i);
            }
            var flat = normals.ToArray();
            foreach (var list in at.Values)
                foreach (int i in list)
                {
                    var sum = Vector3.zero;
                    foreach (int j in list) if (Vector3.Dot(flat[i], flat[j]) > .72f) sum += flat[j]; // up to 44 degrees apart
                    normals[i] = sum.normalized;
                }
        }

        static Color Surface(string name, Color paint)
        {
            Color c; float kind;
            if (name.StartsWith("windows")) (c, kind) = (new Color(.02f, .025f, .035f), Glass);
            else if (name.StartsWith("tires")) (c, kind) = (new Color(.03f, .03f, .035f), Rubber);
            else if (name.StartsWith("wheels")) (c, kind) = (new Color(.5f, .52f, .56f), Chrome);
            else if (name.StartsWith("headlights")) (c, kind) = (new Color(1f, .93f, .8f), Headlight);
            else if (name.StartsWith("rear")) (c, kind) = (new Color(1f, .06f, .05f), TailLight);
            else if (name.StartsWith("flashers")) (c, kind) = (new Color(.05f, .05f, .06f), Glass); // the game adds its own flashing bar
            else if (name.StartsWith("body black")) (c, kind) = (new Color(.02f, .02f, .025f), Paint);
            else if (name.StartsWith("body white")) (c, kind) = (new Color(.85f, .86f, .88f), Paint);
            else if (name.StartsWith("body beige")) (c, kind) = (new Color(.5f, .4f, .28f), Rubber);
            else (c, kind) = (paint, Paint);
            c = c.linear;
            c.a = kind;
            return c;
        }
    }
}
