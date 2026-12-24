using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Turns the cars by Daniel Zhabotinsky (sketchfab.com/DanielZhabotinsky, CC BY 4.0) into what a phone needs: one body, wheels
    /// that turn, one texture, no makers' badges, nothing you can't see (cabin, suspension).
    /// The downloads are not in the repository. To run it again, unzip each into its own folder and point to them all:
    ///   CHASE_CARS=/that/folder Unity -batchmode -quit -projectPath . -executeMethod Chase.EditorTools.CarBaker.Bake
    /// The vertex colour's alpha says what the surface is (read by Shaders/ChaseWorld).
    /// </summary>
    public static class CarBaker
    {
        const string Out = "Assets/Resources/Models/Real/", Temp = "Assets/CarBakerTemp";
        const float Paint = 1f, Rubber = .8f, Glass = .6f, Headlight = .2f, TailLight = 0f;
        const float Scale = 3.7f / 5.23f; // the sedan is 3.7 units long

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

        /// <summary>A car: our name for it, its download, its body texture, and how much bigger than life it is.</summary>
        struct Source
        {
            public string name, folder, body;
            public float size, gain;
            public bool plain;     // one colour all over, so the lamps get the sharp part of the texture instead
            public bool innerLamps; // its lamp glass has no picture on it, so show the lamps behind it
        }

        static readonly Source[] Cars =
        {
            new Source { name = "police", folder = "illinois-90-police", body = "Illinois90_Cop_Dif", size = 1f, gain = 1f },
            new Source { name = "sedan", folder = "illinois-90-low", body = "Generic_bodymat_dif", size = 1f, gain = 1f, plain = true },
            new Source { name = "taxi", folder = "illinois-90-taxi", body = "Illinois90_Taxi_Dif", size = 1f, gain = 1f },
            new Source { name = "sport", folder = "sigil-07", body = "Generic_bodymat_dif", size = 1.12f, gain = 1f, plain = true, innerLamps = true },
            new Source { name = "van", folder = "shvan-92", body = "Generic_bodymat_dif", size = 1.05f, gain = 1f, plain = true },
            new Source { name = "swat", folder = "md-84", body = "MD84Armored_Body_A_Dif", size = .95f, gain = 2.2f },
            new Source { name = "suv", folder = "urban-10", body = "Urban10_Cop_Body_Dif", size = 1.25f, gain = 1f, innerLamps = true },
        };

        public static void Bake()
        {
            string all = System.Environment.GetEnvironmentVariable("CHASE_CARS");
            Directory.CreateDirectory(Out);
            foreach (var c in Cars) Bake(c, Directory.GetDirectories(all, c.folder + "*")[0]);
            AssetDatabase.DeleteAsset(Temp);
            AssetDatabase.SaveAssets();
        }

        static void Bake(Source source, string dir)
        {
            string id = source.name;
            float scale = Scale * source.size;
            Directory.CreateDirectory(Temp);
            File.Copy(Directory.GetFiles(dir + "/source", "*.fbx")[0], Temp + "/" + id + ".fbx", true);
            AssetDatabase.Refresh();
            var imp = (ModelImporter)AssetImporter.GetAtPath(Temp + "/" + id + ".fbx");
            imp.isReadable = true;
            imp.SaveAndReimport();

            // one texture: the body (or the lamps) on the left half, four smaller ones on the right
            var atlas = new Texture2D(2048, 1024, TextureFormat.RGBA32, false);
            var cells = new Dictionary<string, Rect>();
            void Cell(string material, string file, int x, int y, int size)
            {
                file = Path.GetFileName(Directory.GetFiles(dir + "/textures", file + ".*")[0]);
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                src.LoadImage(File.ReadAllBytes($"{dir}/textures/{file}"));
                if (id == "police") { if (material == "body") CleanLivery(src); }
                else if (id == "suv" && material == "body") CleanSuv(src);
                var px = new Color[size * size];
                int s = src.width / size;
                var from = src.GetPixels();
                for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    var sum = Color.clear;
                    for (int b = 0; b < s; b++) for (int a = 0; a < s; a++) sum += from[(j * s + b) * src.width + i * s + a];
                    sum /= s * s;
                    if (material == "body")
                    {
                        if (id == "taxi") sum = Color.white * Mathf.Clamp01(Mathf.Max(sum.r / .855f, sum.g / .6f)); // the yellow comes from the paint
                        sum *= source.gain;
                    }
                    sum.a = 1f;
                    px[j * size + i] = sum;
                }
                atlas.SetPixels(x, y, size, size, px);
                cells[material] = new Rect((x + 2f) / 2048f, (y + 2f) / 1024f, (size - 4f) / 2048f, (size - 4f) / 1024f);
            }
            bool light = Directory.GetFiles(dir + "/textures", "UCB_BOTTOM_LT_DIF.*").Length > 0, offRoad = Directory.GetFiles(dir + "/textures", "RO1a_Tire_dif.*").Length > 0;
            Cell("body", source.body, source.plain ? 1024 : 0, 0, source.plain ? 512 : 1024);
            Cell("lamps", "UCB_Lights_and_Glass_Dif", source.plain ? 0 : 1024, 0, source.plain ? 1024 : 512);
            Cell("trim", light ? "UCB_BOTTOM_LT_DIF" : "UCB_BOTTOM_DIF", 1536, 0, 512);
            Cell("tyre", offRoad ? "RO1a_Tire_dif" : "RB1c_Tire_1k_Dif", 1024, 512, 512);
            Cell("plate", "Numberplates_Misk_U_Dif", 1536, 512, 512);
            File.WriteAllBytes(Out + id + ".png", atlas.EncodeToPNG());
            AssetDatabase.ImportAsset(Out + id + ".png");
            var tex = (TextureImporter)AssetImporter.GetAtPath(Out + id + ".png");
            tex.maxTextureSize = 2048; tex.anisoLevel = 4; tex.wrapMode = TextureWrapMode.Clamp;
            tex.SaveAndReimport();

            Part body = new Part(), red = new Part(), blue = new Part();
            var wheels = new Dictionary<string, Part>();
            bool tailGlass = false;
            var turn = Quaternion.Euler(0f, 90f, 0f); // its nose points along -X, ours along +Z
            var car = AssetDatabase.LoadAssetAtPath<GameObject>(Temp + "/" + id + ".fbx");
            foreach (var f in car.GetComponentsInChildren<MeshFilter>()) tailGlass |= f.name.ToLower().Contains("taillights_glass");
            foreach (var f in car.GetComponentsInChildren<MeshFilter>())
            {
                string name = f.name.ToLower(), mat = f.GetComponent<Renderer>().sharedMaterial.name;
                bool Is(string word) => name.Contains(word);
                if (Is("badges") || Is("interior") || Is("steering") || Is("suspension") || Is("caliper") || Is("trunkdoor_inner") || Is("reardoor_inner")) continue;
                bool frontGlass = Is("headlight") && Is("glass"), frontInner = Is("headlight") && !Is("glass");
                if (source.innerLamps ? frontGlass : frontInner) continue;
                if (Is("blinkers") && !source.innerLamps) continue;
                if (tailGlass && (Is("brakelights") || Is("reverse"))) continue;
                bool lamp = frontGlass || frontInner || Is("beacon"), tail = Is("taillights") || Is("brakelights") || Is("reverse") || Is("blinkers"), bar = Is("lightbar");
                bool glass = !lamp && !tail && mat.Contains("Transperent"), plate = mat.StartsWith("Numberplates"), wheel = Is("wheel"), paint = mat.ToLower().EndsWith("bodymat");
                float kind = lamp ? Headlight : tail ? TailLight : glass ? Glass : paint ? Paint : Rubber;
                var tint = glass ? new Color(.35f, .4f, .5f) : Is("beacon") ? new Color(1f, .7f, .25f) : lamp ? new Color(1f, .95f, .85f) : Color.white;
                tint.a = kind;
                var cell = cells[paint ? "body" : mat.StartsWith("UCB_Lights") ? "lamps" : plate ? "plate" : mat.Contains("Tire") ? "tyre" : "trim"];
                var m = f.sharedMesh;
                var toCar = f.transform.localToWorldMatrix;
                Vector3[] v = m.vertices, n = m.normals; var uv = m.uv; var t = m.triangles;
                var map = new Dictionary<(Part, int, Vector2), int>();
                for (int i = 0; i < t.Length; i += 3)
                {
                    if (plate && uv[t[i]].y < .26f) continue; // the names of real states
                    var tile = Vector2.Min(uv[t[i]], Vector2.Min(uv[t[i + 1]], uv[t[i + 2]])); // some trim repeats its texture
                    tile = new Vector2(Mathf.Floor(tile.x + .001f), Mathf.Floor(tile.y + .001f));
                    if (paint || !mat.StartsWith("UCB_BOTTOM")) tile = Vector2.zero;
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
                        if (!map.TryGetValue((into, at, tile), out int to))
                        {
                            map[(into, at, tile)] = to = into.v.Count;
                            into.v.Add(turn * toCar.MultiplyPoint3x4(v[at]) * scale);
                            into.n.Add((turn * toCar.MultiplyVector(n[at])).normalized);
                            into.uv.Add(new Vector2(cell.x + Mathf.Clamp01(uv[at].x - tile.x) * cell.width, cell.y + Mathf.Clamp01(uv[at].y - tile.y) * cell.height));
                            into.c.Add(tint);
                        }
                        into.t.Add(to);
                    }
                }
            }

            var material = new Material(Shader.Find("Chase/World")) { enableInstancing = true };
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Out + id + ".png");
            material.SetFloat("_Vehicle", 2f);
            AssetDatabase.CreateAsset(material, Out + id + ".mat");
            var root = new GameObject(id);
            int triangles = 0;
            Transform Add(string name, Part part, Vector3 centre)
            {
                triangles += part.t.Count / 3;
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = centre;
                go.GetComponent<MeshFilter>().sharedMesh = part.Save(id + "-" + name, centre);
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
                return go.transform;
            }
            Add("Body", body, Vector3.zero);
            if (red.t.Count > 0) { Add("Red", red, Vector3.zero); Add("Blue", blue, Vector3.zero); }
            foreach (var (name, part) in wheels)
            {
                Vector3 a = part.v[0], b = part.v[0];
                foreach (var p in part.v) { a = Vector3.Min(a, p); b = Vector3.Max(b, p); }
                var centre = (a + b) / 2f;
                Add("Wheel" + (centre.z > 0f ? "F" : "R") + (centre.x < 0f ? "L" : "R"), part, centre);
            }
            PrefabUtility.SaveAsPrefabAsset(root, Out + id + ".prefab");
            Object.DestroyImmediate(root);
            Debug.Log($"CarBaker done {id}: {triangles} triangles, {wheels.Count} wheels");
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

        /// <summary>The boss's SUV is unmarked: only its two colours stay.</summary>
        static void CleanSuv(Texture2D t)
        {
            var px = t.GetPixels();
            int w = t.width;
            for (int y = 0; y < w; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = 1f - y / (float)w;
                bool doors = u > .355f && u < .47f && (v > .03f && v < .125f || v > .615f && v < .68f);
                bool rear = u > .72f && u < .80f && (v > .12f && v < .165f || v > .55f && v < .58f);
                if (doors) px[y * w + x] = Color.white;
                if (rear) px[y * w + x] = Color.black;
            }
            t.SetPixels(px);
            t.Apply();
        }
    }
}
