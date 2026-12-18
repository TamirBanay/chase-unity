using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>Creates city cells around the target as it moves and removes the ones left behind.</summary>
    public class CityBuilder : MonoBehaviour
    {
        public Transform target;
        public int radius = 6; // set by CameraFollow to match what the camera can see

        static readonly Color Asphalt = Prims.Hex("#363a42");
        static readonly Color Paint = Prims.Hex("#f1ede4");
        static readonly Color Sidewalk = Prims.Hex("#bdb5a8");
        static readonly Color Grass = Prims.Hex("#78c467");
        static readonly Color Path = Prims.Hex("#e4d3a6");
        static readonly Color Trunk = Prims.Hex("#7a5a3c");
        static readonly Color[] Leaves = { Prims.Hex("#3f9e4f"), Prims.Hex("#5dbb5c"), Prims.Hex("#2f8a55") };
        static readonly Color Window = Prims.Hex("#34465e");
        static readonly Color RoofGear = Prims.Hex("#8c939e");
        static readonly Color LampPole = Prims.Hex("#2a2e35");
        static readonly Color LampLight = Prims.Hex("#ffe0a0");
        static readonly Color[] Buildings =
        {
            Prims.Hex("#e9d6b8"), Prims.Hex("#c7d6e2"), Prims.Hex("#f2b98a"), Prims.Hex("#a9c6b6"),
            Prims.Hex("#d9a9a6"), Prims.Hex("#bcc1ef"), Prims.Hex("#f4efe4"), Prims.Hex("#9fb2c9"),
        };
        static readonly Color[] Awnings =
        {
            Prims.Hex("#e45b4f"), Prims.Hex("#2fa7a0"), Prims.Hex("#f2b33d"), Prims.Hex("#4a78d6"),
        };

        readonly Dictionary<Vector2Int, GameObject> cells = new Dictionary<Vector2Int, GameObject>();
        readonly Dictionary<Vector2Int, (Transform pivot, float height)> buildings =
            new Dictionary<Vector2Int, (Transform, float)>();
        Camera cam;
        readonly List<Vector2Int> toRemove = new List<Vector2Int>();
        readonly List<Vector2Int> missing = new List<Vector2Int>();
        const int CellsPerFrame = 3;
        Vector2Int lastCenter = new Vector2Int(int.MinValue, int.MinValue);
        int lastRadius;
        Transform ground;

        void Start()
        {
            ground = Prims.Box(transform, Vector3.zero, new Vector3(600f, .1f, 600f), Asphalt).transform;
        }

        void LateUpdate()
        {
            if (!target) return;
            var tp = target.position;
            ground.position = new Vector3(tp.x, -.05f, tp.z);

            var c = new Vector2Int(Mathf.FloorToInt(tp.x / Cfg.Cell), Mathf.FloorToInt(tp.z / Cfg.Cell));
            LowerBuildingsInFront(tp, c);

            if (c != lastCenter || radius != lastRadius)
            {
                lastCenter = c; lastRadius = radius;

                toRemove.Clear();
                foreach (var k in cells.Keys)
                    if (Mathf.Abs(k.x - c.x) > radius + 1 || Mathf.Abs(k.y - c.y) > radius + 1) toRemove.Add(k);
                foreach (var k in toRemove) { Prims.Recycle(cells[k]); cells.Remove(k); buildings.Remove(k); CityGrid.ClearFootprint(k); }

                // queue the missing cells, nearest first
                missing.Clear();
                for (int i = c.x - radius; i <= c.x + radius; i++)
                for (int j = c.y - radius; j <= c.y + radius; j++)
                {
                    var k = new Vector2Int(i, j);
                    if (!cells.ContainsKey(k)) missing.Add(k);
                }
                missing.Sort((a, b) => (a - c).sqrMagnitude.CompareTo((b - c).sqrMagnitude));
            }

            // Build a few cells per frame instead of a whole row at once, so the frame rate stays smooth.
            // After a jump (start of a run) more than a couple of rows are missing: build them all at once.
            int budget = missing.Count > (2 * radius + 1) * 2 ? int.MaxValue : CellsPerFrame;
            while (budget > 0 && missing.Count > 0)
            {
                var k = missing[0];
                missing.RemoveAt(0);
                if (cells.ContainsKey(k)) continue;
                cells[k] = BuildCell(k.x, k.y);
                budget--;
            }
        }

        /// <summary>
        /// Squashes any building that stands between the camera and the car, so the car is never hidden.
        /// Buildings grow back smoothly once the car has passed.
        /// </summary>
        void LowerBuildingsInFront(Vector3 car, Vector2Int c)
        {
            if (!cam) cam = Camera.main;
            if (!cam) return;
            const float C = Cfg.Cell, R = Cfg.Road, MinHeight = 1.2f;
            var from = new Vector3(car.x, 1.6f, car.z); // roof of the car
            var to = cam.transform.position;
            float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);

            for (int i = c.x - 2; i <= c.x + 2; i++)
            for (int j = c.y - 2; j <= c.y + 2; j++)
            {
                if (!buildings.TryGetValue(new Vector2Int(i, j), out var b)) continue;
                float top = b.height + 1f; // include the roof detail
                float allowed = SegmentHeightOverRect(from, to, i * C + R, j * C + R, i * C + C - R, j * C + C - R);
                float want = Mathf.Clamp(allowed - .4f, MinHeight, top) / top;
                var s = b.pivot.localScale;
                s.y = Mathf.Lerp(s.y, want, k);
                b.pivot.localScale = s;
            }
        }

        /// <summary>Height of segment a-b where it first enters the XZ rectangle, or +inf if it never does.</summary>
        static float SegmentHeightOverRect(Vector3 a, Vector3 b, float x0, float z0, float x1, float z1)
        {
            float tMin = 0f, tMax = 1f;
            if (!Slab(a.x, b.x - a.x, x0, x1, ref tMin, ref tMax)) return float.PositiveInfinity;
            if (!Slab(a.z, b.z - a.z, z0, z1, ref tMin, ref tMax)) return float.PositiveInfinity;
            return a.y + (b.y - a.y) * tMin;
        }

        static bool Slab(float o, float d, float lo, float hi, ref float tMin, ref float tMax)
        {
            if (Mathf.Abs(d) < 1e-6f) return o >= lo && o <= hi;
            float t0 = (lo - o) / d, t1 = (hi - o) / d;
            if (t0 > t1) (t0, t1) = (t1, t0);
            tMin = Mathf.Max(tMin, t0);
            tMax = Mathf.Min(tMax, t1);
            return tMin <= tMax;
        }

        GameObject BuildCell(int i, int j)
        {
            const float C = Cfg.Cell, R = Cfg.Road;
            float s = C - 2f * R, half = C / 2f;
            var root = new GameObject($"Cell {i},{j}").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(i * C + half, 0f, j * C + half);

            // dashed centre lines on this cell's lower and left roads, and zebra crossings by the junction
            foreach (float a in new[] { -2f, 1f, 4f })
            {
                Flat(root, new Vector3(a, .02f, -half), new Vector3(1.8f, .02f, .22f), Paint);
                Flat(root, new Vector3(-half, .02f, a), new Vector3(.22f, .02f, 1.8f), Paint);
            }
            foreach (float b in new[] { -2.7f, -.9f, .9f, 2.7f })
            {
                Flat(root, new Vector3(-half + R + .9f, .02f, -half + b), new Vector3(1.4f, .02f, .7f), Paint);
                Flat(root, new Vector3(-half + b, .02f, -half + R + .9f), new Vector3(.7f, .02f, 1.4f), Paint);
            }

            // pavement and a street lamp on its corner
            Flat(root, new Vector3(0f, .1f, 0f), new Vector3(s + 1.2f, .2f, s + 1.2f), Sidewalk);
            var lampAt = new Vector3(-s / 2f - .2f, 0f, -s / 2f - .2f);
            var lamp = new GameObject("Lamp").transform;
            lamp.SetParent(root, false);
            lamp.localPosition = lampAt;
            var lampModel = ModelLibrary.Spawn("Models/Roads/light-square", lamp, 5f, null, 225f, ModelLibrary.FitBy.Height);
            if (lampModel.root)
                Prims.GlowBox(lamp, new Vector3(0f, lampModel.height - .35f, 0f), new Vector3(.5f, .14f, .5f), LampLight, 3f);
            else
            {
                Prims.Box(lamp, new Vector3(0f, 1.6f, 0f), new Vector3(.16f, 3.2f, .16f), LampPole);
                Prims.GlowBox(lamp, new Vector3(0f, 3.25f, 0f), new Vector3(.55f, .2f, .55f), LampLight, 3f);
            }

            float h = CityGrid.Hash(i, j), h2 = CityGrid.Hash(j * 7 + 3, i * 13 + 1);
            if (CityGrid.IsPark(i, j)) BuildPark(root, i, j, s);
            else
            {
                var key = new Vector2Int(i, j);
                BuildBuilding(root, key, s, h, h2);
                RecordFootprint(key);
            }
            return root.gameObject;
        }

        void BuildPark(Transform root, int i, int j, float s)
        {
            Flat(root, new Vector3(0f, .22f, 0f), new Vector3(s, .1f, s), Grass);
            Flat(root, new Vector3(0f, .28f, 0f), new Vector3(s, .04f, 1.4f), Path);
            Flat(root, new Vector3(0f, .28f, 0f), new Vector3(1.4f, .04f, s), Path);
            for (int k = 0; k < 4; k++)
            {
                // one tree in each quarter, away from the paths
                float tx = (k % 2 == 0 ? -1f : 1f) * (2.2f + CityGrid.Hash(i + k, j * 3) * 1.8f);
                float tz = (k < 2 ? -1f : 1f) * (2.2f + CityGrid.Hash(i * 5, j + k) * 1.8f);
                float size = 2.4f + CityGrid.Hash(i * 3 + k, j) * 1.2f;
                var holder = new GameObject("Tree").transform;
                holder.SetParent(root, false);
                holder.localPosition = new Vector3(tx, .25f, tz);
                string kind = CityGrid.Hash(i + k * 5, j * 2) > .4f ? "tree-large" : "tree-small";
                if (ModelLibrary.Spawn("Models/Suburban/" + kind, holder, 3.2f + size, null, CityGrid.Hash(i, j + k) * 360f,
                                       ModelLibrary.FitBy.Height).root) continue;
                Object.Destroy(holder.gameObject);
                Prims.Box(root, new Vector3(tx, .9f, tz), new Vector3(.45f, 1.4f, .45f), Trunk, PrimitiveType.Cylinder);
                Prims.Box(root, new Vector3(tx, 1.6f + size * .45f, tz), Vector3.one * size, Leaves[k % Leaves.Length],
                          PrimitiveType.Sphere);
            }
        }

        void BuildBuilding(Transform root, Vector2Int key, float s, float h, float h2)
        {
            float height = 4f + h * 14f;
            var wall = Buildings[(int)(h * 977f) % Buildings.Length];
            var trim = Color.Lerp(wall, Color.white, .35f);
            var roof = Color.Lerp(wall, Prims.Hex("#4a4f5a"), .45f);

            var pivot = new GameObject("Building").transform; // scaled in Y to keep the car in view
            pivot.SetParent(root, false);

            if (BuildModelBuilding(pivot, key, s, h, h2, wall)) return;
            buildings[key] = (pivot, height);

            Prims.Box(pivot, new Vector3(0f, height / 2f, 0f), new Vector3(s, height, s), wall);
            Prims.Box(pivot, new Vector3(0f, height + .18f, 0f), new Vector3(s + .3f, .36f, s + .3f), trim); // parapet
            Flat(pivot, new Vector3(0f, height + .38f, 0f), new Vector3(s - 1.2f, .06f, s - 1.2f), roof);   // roof inside the rim

            // rows of windows on the side the camera sees, and a shop awning at street level
            for (float y = 3.4f; y < height - 1f; y += 3.2f)
                Flat(pivot, new Vector3(0f, y, -s / 2f - .04f), new Vector3(s - 1.6f, 1.1f, .08f), Window);
            Prims.Box(pivot, new Vector3(0f, 1.7f, -s / 2f - .35f), new Vector3(s - 2f, .22f, .7f),
                      Awnings[(int)(h2 * 97f) % Awnings.Length]);

            // roof gear: an air-con box, and a water tank on some buildings
            Prims.Box(pivot, new Vector3((h - .5f) * 5f, height + .9f, (h2 - .5f) * 5f), new Vector3(2.4f, 1f, 1.8f), RoofGear);
            if (h2 > .45f)
                Prims.Box(pivot, new Vector3((.5f - h2) * 6f, height + 1.2f, (h - .5f) * 4f), new Vector3(1.6f, .8f, 1.6f),
                          RoofGear, PrimitiveType.Cylinder);
        }

        const float MaxBuildingHeight = 30f; // taller towers are squashed a little so the street stays in view

        // bright facade colours; the atlas walls are light grey, so the tint goes a little over 1 to stay vivid
        static readonly Color[] Facades =
        {
            new Color(1.25f, 1.02f, .78f), new Color(.82f, 1.05f, 1.3f), new Color(1.3f, .86f, .8f), new Color(.86f, 1.22f, .94f),
            new Color(1.1f, .92f, 1.3f), new Color(1.28f, 1.2f, .82f), new Color(.8f, 1.18f, 1.18f), new Color(1.3f, 1.3f, 1.3f),
        };

        static readonly string[] Shops =
        {
            "building-a", "building-b", "building-c", "building-d", "building-e", "building-f", "building-g",
            "building-h", "building-i", "building-j", "building-k", "building-l", "building-m", "building-n",
        };
        static readonly string[] Towers =
        {
            "building-skyscraper-a", "building-skyscraper-b", "building-skyscraper-c", "building-skyscraper-d", "building-skyscraper-e",
        };

        /// <summary>A Kenney building tinted in a city colour; false if the models are missing.</summary>
        bool BuildModelBuilding(Transform pivot, Vector2Int key, float s, float h, float h2, Color wall)
        {
            bool tower = h2 > .82f;
            var list = tower ? Towers : Shops;
            string name = list[(int)(h * 9973f) % list.Length];
            var tint = Facades[(int)(h2 * 7919f) % Facades.Length];
            // shop fronts face the street the camera looks along (-Z); some turn to a side street
            float yaw = 180f + (CityGrid.Hash(key.x * 3 + 1, key.y * 5 + 2) > .7f ? 90f : 0f);
            var fit = ModelLibrary.Spawn("Models/City/" + name, pivot, s - .3f, tint, yaw, ModelLibrary.FitBy.Footprint);
            if (!fit.root) return false;

            float height = fit.height;
            if (height > MaxBuildingHeight)
            {
                var sc = fit.root.localScale;
                fit.root.localScale = new Vector3(sc.x, sc.y * MaxBuildingHeight / height, sc.z);
                var lp = fit.root.localPosition;
                fit.root.localPosition = new Vector3(lp.x, lp.y * MaxBuildingHeight / height, lp.z);
                height = MaxBuildingHeight;
            }
            buildings[key] = (pivot, height);
            return true;
        }

        /// <summary>
        /// Tells CityGrid how much of the block the building really covers, so the player can drive on the
        /// pavement beside it. Never more than the block, so a wall is never further out than it used to be.
        /// </summary>
        void RecordFootprint(Vector2Int key)
        {
            if (!buildings.TryGetValue(key, out var b)) return;
            bool any = false;
            var box = new Bounds();
            foreach (var r in b.pivot.GetComponentsInChildren<Renderer>())
            {
                if (r.bounds.max.y < .5f) continue; // flat paint on the ground is not a wall
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            const float C = Cfg.Cell, R = Cfg.Road;
            float x0 = key.x * C + R, z0 = key.y * C + R, x1 = key.x * C + C - R, z1 = key.y * C + C - R;
            if (!any) { CityGrid.SetFootprint(key, Rect.MinMaxRect(x0, z0, x1, z1)); return; }
            CityGrid.SetFootprint(key, Rect.MinMaxRect(Mathf.Max(x0, box.min.x), Mathf.Max(z0, box.min.z),
                                                       Mathf.Min(x1, box.max.x), Mathf.Min(z1, box.max.z)));
        }

        /// <summary>A flat or thin piece that should not cast a shadow (paint, pavement, windows).</summary>
        static GameObject Flat(Transform parent, Vector3 pos, Vector3 size, Color c)
        {
            var g = Prims.Box(parent, pos, size, c);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
    }
}
