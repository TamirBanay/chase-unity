using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Turns a car by Daniel Zhabotinsky (sketchfab.com/DanielZhabotinsky, CC BY 4.0) into what a phone needs: one body, wheels
    /// that turn, one texture, no makers' badges, nothing you can't see (cabin, suspension).
    /// The downloads are not in the repository. To run it again, unzip one and point to it:
    ///   CHASE_CAR=/that/folder Unity -batchmode -quit -projectPath . -executeMethod Chase.EditorTools.CarBaker.Police
    /// Surface kinds in the vertex colour's alpha are the ones in Cars/VehicleMesh.
    /// </summary>
    public static class CarBaker
    {
        const string Out = "Assets/Resources/Models/Real/", Temp = "Assets/CarBakerTemp";
        const float Paint = 1f, Rubber = .8f, Glass = .6f, Headlight = .2f, TailLight = 0f;
        const float Scale = 3.7f / 5.23f; // as in VehicleMesh

        class Part
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();

            public Mesh Save(string name, Vector3 centre)
            {
                for (int i = 0; i < v.Count; i++) v[i] -= centre;
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                m.Optimize();
                m.UploadMeshData(false);
                MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Low);
                AssetDatabase.CreateAsset(m, Out + name + ".asset");
                return m;
            }
        }

        public static void Police()
        {
            string dir = System.Environment.GetEnvironmentVariable("CHASE_CAR");
            Directory.CreateDirectory(Out);
            Directory.CreateDirectory(Temp);
            File.Copy(Directory.GetFiles(dir + "/source", "*.fbx")[0], Temp + "/car.fbx", true);
            AssetDatabase.Refresh();
            var imp = (ModelImporter)AssetImporter.GetAtPath(Temp + "/car.fbx");
            imp.isReadable = true;
            imp.SaveAndReimport();

            // one texture: the body on the left half, four smaller ones on the right
            var atlas = new Texture2D(2048, 1024, TextureFormat.RGBA32, false);
            var cells = new Dictionary<string, Rect>();
            void Cell(string material, string file, int x, int y, int size)
            {
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                src.LoadImage(File.ReadAllBytes($"{dir}/textures/{file}"));
                if (material == "Illinois90_Bodymat") CleanLivery(src);
                var px = new Color[size * size];
                int s = src.width / size;
                var from = src.GetPixels();
                for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    var sum = Color.clear;
                    for (int b = 0; b < s; b++) for (int a = 0; a < s; a++) sum += from[(j * s + b) * src.width + i * s + a];
                    sum /= s * s;
                    sum.a = 1f;
                    px[j * size + i] = sum;
                }
                atlas.SetPixels(x, y, size, size, px);
                cells[material] = new Rect((x + 2f) / 2048f, (y + 2f) / 1024f, (size - 4f) / 2048f, (size - 4f) / 1024f);
            }
            Cell("Illinois90_Bodymat", "Illinois90_Cop_Dif.jpg", 0, 0, 1024);
            Cell("UCB_Lights_and_Glass", "UCB_Lights_and_Glass_Dif.jpg", 1024, 0, 512);
            Cell("UCB_BOTTOM", "UCB_BOTTOM_DIF.jpg", 1536, 0, 512);
            Cell("RB1c_Tire_1k", "RB1c_Tire_1k_Dif.jpg", 1024, 512, 512);
            Cell("Numberplates_Misk_U", "Numberplates_Misk_U_Dif.png", 1536, 512, 512);
            File.WriteAllBytes(Out + "police.png", atlas.EncodeToPNG());
            AssetDatabase.ImportAsset(Out + "police.png");
            var tex = (TextureImporter)AssetImporter.GetAtPath(Out + "police.png");
            tex.maxTextureSize = 2048; tex.anisoLevel = 4; tex.wrapMode = TextureWrapMode.Clamp;
            tex.SaveAndReimport();

            Part body = new Part(), red = new Part(), blue = new Part();
            var wheels = new Dictionary<string, Part>();
            var turn = Quaternion.Euler(0f, 90f, 0f); // its nose points along -X, ours along +Z
            var car = AssetDatabase.LoadAssetAtPath<GameObject>(Temp + "/car.fbx");
            foreach (var f in car.GetComponentsInChildren<MeshFilter>())
            {
                string name = f.name, mat = f.GetComponent<Renderer>().sharedMaterial.name;
                if (name.Contains("Badges") || name.Contains("Interior") || name.Contains("Steering") || name.Contains("SUSPENSION")
                    || name.Contains("Trunkdoor_inner") || name.EndsWith("_Headlights") || name.Contains("Brakelights")
                    || name.Contains("Reverse") || name.Contains("Blinkers")) continue;
                bool lamp = name.Contains("Headlights_Glass"), tail = name.Contains("Taillights"), bar = name.Contains("Lightbar");
                bool glass = !lamp && !tail && mat.Contains("Transperent"), plate = mat.StartsWith("Numberplates"), wheel = name.Contains("Wheel");
                float kind = lamp ? Headlight : tail ? TailLight : glass ? Glass : mat == "Illinois90_Bodymat" ? Paint : Rubber;
                var tint = glass ? new Color(.35f, .4f, .5f) : lamp ? new Color(1f, .95f, .85f) : Color.white;
                tint.a = kind;
                var cell = cells[mat.Replace("_Transperent", "")];
                var m = f.sharedMesh;
                var toCar = f.transform.localToWorldMatrix;
                Vector3[] v = m.vertices, n = m.normals; var uv = m.uv; var t = m.triangles;
                var map = new Dictionary<(Part, int), int>();
                for (int i = 0; i < t.Length; i += 3)
                {
                    if (plate && uv[t[i]].y < .26f) continue; // the names of real states
                    var into = body;
                    if (wheel) { if (!wheels.TryGetValue(name, out into)) wheels[name] = into = new Part(); }
                    if (bar)
                    {
                        float side = (turn * toCar.MultiplyPoint3x4((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f)).x;
                        if (Mathf.Abs(side) > .12f) into = side < 0f ? red : blue;
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        int at = t[i + k];
                        if (!map.TryGetValue((into, at), out int to))
                        {
                            map[(into, at)] = to = into.v.Count;
                            into.v.Add(turn * toCar.MultiplyPoint3x4(v[at]) * Scale);
                            into.n.Add((turn * toCar.MultiplyVector(n[at])).normalized);
                            into.uv.Add(new Vector2(cell.x + Mathf.Clamp01(uv[at].x) * cell.width, cell.y + Mathf.Clamp01(uv[at].y) * cell.height));
                            into.c.Add(tint);
                        }
                        into.t.Add(to);
                    }
                }
            }

            var material = new Material(Shader.Find("Chase/World")) { enableInstancing = true };
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Out + "police.png");
            material.SetFloat("_Vehicle", 2f);
            AssetDatabase.CreateAsset(material, Out + "police.mat");
            var root = new GameObject("police");
            int triangles = 0;
            Transform Add(string name, Part part, Vector3 centre)
            {
                triangles += part.t.Count / 3;
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = centre;
                go.GetComponent<MeshFilter>().sharedMesh = part.Save("police-" + name, centre);
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
                return go.transform;
            }
            Add("Body", body, Vector3.zero);
            Add("Red", red, Vector3.zero);
            Add("Blue", blue, Vector3.zero);
            foreach (var (name, part) in wheels)
            {
                Vector3 a = part.v[0], b = part.v[0];
                foreach (var p in part.v) { a = Vector3.Min(a, p); b = Vector3.Max(b, p); }
                Add("Wheel" + name.Substring(name.Length - 2), part, (a + b) / 2f);
            }
            PrefabUtility.SaveAsPrefabAsset(root, Out + "police.prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.DeleteAsset(Temp);
            AssetDatabase.SaveAssets();
            Debug.Log($"CarBaker done: {triangles} triangles, {wheels.Count} wheels");
        }

        /// <summary>Takes the film quote and the flags off the paint. Boxes are in 1/700ths from the top left.</summary>
        static void CleanLivery(Texture2D t)
        {
            void Fill(int x0, int y0, int x1, int y1, Color c)
            {
                float s = t.width / 700f;
                for (int y = (int)(y0 * s); y < y1 * s; y++) for (int x = (int)(x0 * s); x < x1 * s; x++) t.SetPixel(x, t.height - 1 - y, c);
            }
            Fill(317, 31, 358, 43, Color.white);
            Fill(316, 449, 358, 463, Color.white);
            Fill(193, 72, 218, 91, Color.black);
            Fill(193, 403, 218, 422, Color.black);
            t.Apply();
        }
    }
}
