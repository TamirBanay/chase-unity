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
        static readonly Color Sidewalk = new Color(.38f, .385f, .4f);
        static readonly Color KerbStone = new Color(.55f, .55f, .56f);
        static readonly Color Soil = Prims.Hex("#4a3a2e");
        static readonly Color HydrantRed = Prims.Hex("#8c1f1a");
        static readonly Color Grass = new Color(.55f, .6f, .5f);
        static readonly Color Path = new Color(.6f, .6f, .62f);
        static readonly Color Trunk = new Color(.3f, .27f, .25f);
        static readonly Color RimGrey = new Color(.5f, .5f, .52f), RoofGrey = new Color(.3f, .31f, .33f), MetalGrey = new Color(.62f, .64f, .67f);
        static readonly Color FanBlack = Prims.Hex("#101216"), SkylightGlow = Prims.Hex("#7a5228");
        static readonly Color Metal = new Color(.3f, .31f, .34f);
        static readonly Color[] NeonColors = { Prims.Hex("#ff2a5e"), Prims.Hex("#22c8ff"), Prims.Hex("#ff8a1e"), Prims.Hex("#a04bff") };
        static readonly Color LampPole = Prims.Hex("#2a2e35");
        static readonly Color LampLight = Prims.Hex("#ffe0a0");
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
        const float RoadTile = Cfg.Cell * 2f, GroundSize = RoadTile * 16f; // even: a tile's edge sits at the quad's centre

        void Start()
        {
            // one big quad with the road texture (made by Editor/RoadBaker): lanes, crossings and wear for the whole city
            ground = Prims.SoftFlat(transform, Vector3.zero, Vector2.one * GroundSize, Prims.Mat(Asphalt)).transform;
            Shader.SetGlobalTexture("_ChaseAsphalt", Resources.Load<Texture2D>("World/Asphalt")); // close-up grain of the road
            Shader.SetGlobalTexture("_ChaseSigns", Resources.Load<Texture2D>("World/Signs"));     // shop names
            var road = Resources.Load<Material>("ChaseRoad");
            if (!road) return;
            Shader.SetGlobalTexture("_ChaseAsphaltNormal", Resources.Load<Texture2D>("World/AsphaltNormal"));
            road = new Material(road) { renderQueue = 2510, mainTextureScale = Vector2.one * (GroundSize / RoadTile) };
            ground.GetComponent<Renderer>().sharedMaterial = road;
        }

        void LateUpdate()
        {
            if (!target) return;
            var tp = target.position;
            // it follows the car in whole tiles, so the texture stays put on the streets
            ground.position = new Vector3(Mathf.Round(tp.x / RoadTile) * RoadTile, 0f, Mathf.Round(tp.z / RoadTile) * RoadTile);

            var c = new Vector2Int(Mathf.FloorToInt(tp.x / Cfg.Cell), Mathf.FloorToInt(tp.z / Cfg.Cell));
            if (!CameraFollow.StreetLevel) LowerBuildingsInFront(tp, c);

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

            // pavement and a street lamp on its corner
            Flat(root, new Vector3(0f, .08f, 0f), new Vector3(s + 1.5f, .16f, s + 1.5f), KerbStone).GetComponent<Renderer>().sharedMaterial = Prims.Surface("Concrete", KerbStone, 6f);
            Flat(root, new Vector3(0f, .1f, 0f), new Vector3(s + 1.15f, .2f, s + 1.15f), Sidewalk).GetComponent<Renderer>().sharedMaterial = Prims.Surface("Concrete", Sidewalk, 9f, .3f, 1.25f);
            var lampAt = new Vector3(-s / 2f - .2f, 0f, -s / 2f - .2f);
            var lamp = new GameObject("Lamp").transform;
            lamp.SetParent(root, false);
            lamp.localPosition = lampAt;
            var lampModel = ModelLibrary.Spawn("Models/Roads/light-square", lamp, 5f, Metal, 225f, ModelLibrary.FitBy.Height);
            if (lampModel.root)
                Prims.GlowBox(lamp, new Vector3(-1.2f, lampModel.height - .4f, -1.2f), new Vector3(.5f, .1f, .5f), LampLight, 6f);
            else
            {
                Prims.Box(lamp, new Vector3(0f, 1.6f, 0f), new Vector3(.16f, 3.2f, .16f), LampPole);
                Prims.GlowBox(lamp, new Vector3(0f, 3.25f, 0f), new Vector3(.55f, .2f, .55f), LampLight, 3f);
            }

            // a traffic light on the opposite corner
            Prop(root, "Models/Roads/traffic-light", new Vector3(s / 2f + .25f, .2f, s / 2f + .25f), 3.6f, 45f);

            float h = CityGrid.Hash(i, j), h2 = CityGrid.Hash(j * 7 + 3, i * 13 + 1);
            if (CityGrid.IsPark(i, j)) BuildPark(root, i, j, s);
            else
            {
                var key = new Vector2Int(i, j);
                BuildBuilding(root, key, s, h, h2);
                var house = RecordFootprint(key);
                // the house's own shade on the pavement around it
                Prims.SoftFlat(root, new Vector3(house.center.x - root.position.x, .215f, house.center.y - root.position.z), house.size + Vector2.one * 2.4f,
                               Prims.SoftMat(new Color(.01f, .01f, .02f, .7f), Prims.SoftShape.Box, false));
                Signs(root, house, h, h2);
                Dress(root, i, j, s);
            }
            return root.gameObject;
        }

        void BuildPark(Transform root, int i, int j, float s)
        {
            Flat(root, new Vector3(0f, .22f, 0f), new Vector3(s, .1f, s), Grass).GetComponent<Renderer>().sharedMaterial = Prims.Surface("Grass", Grass, 7f, .1f);
            foreach (var size in new[] { new Vector3(s, .04f, 1.4f), new Vector3(1.4f, .05f, s) })
                Flat(root, new Vector3(0f, .28f, 0f), size, Path).GetComponent<Renderer>().sharedMaterial = Prims.Surface("Stones", Path, 4f, .35f);
            Flat(root, new Vector3(0f, .32f, 0f), new Vector3(3.4f, .06f, 3.4f), KerbStone);
            Tree(root, new Vector3(0f, .35f, 0f), 3.2f, i + j);
            for (int k = 0; k < 4; k++)
            {
                // one tree in each quarter, away from the paths
                float tx = (k % 2 == 0 ? -1f : 1f) * (2.2f + CityGrid.Hash(i + k, j * 3) * 1.8f);
                float tz = (k < 2 ? -1f : 1f) * (2.2f + CityGrid.Hash(i * 5, j + k) * 1.8f);
                float size = 2.4f + CityGrid.Hash(i * 3 + k, j) * 1.2f;
                Tree(root, new Vector3(tx, .25f, tz), 3.4f + size, i * 7 + j * 3 + k);
            }
        }

        static Mesh[] crowns;
        static Material leaves, bark;

        /// <summary>Three tree crowns: a ball of small cards, each with a picture of a leafy twig, shaded as one round shape.</summary>
        static void MakeCrowns()
        {
            crowns = new Mesh[3];
            var random = new System.Random(5);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            for (int m = 0; m < crowns.Length; m++)
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                for (int c = 0; c < 46; c++)
                {
                    var d = new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)).normalized;
                    var at = Vector3.Scale(d, new Vector3(.40f, .36f, .40f)) * R(.55f, 1f);
                    var turn = Quaternion.LookRotation(d + new Vector3(R(-.7f, .7f), R(-.7f, .7f), R(-.7f, .7f))) * Quaternion.Euler(0f, 0f, R(0f, 360f));
                    float half = R(.17f, .25f);
                    int first = v.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        var corner = new Vector2(k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f);
                        v.Add(at + turn * (Vector3)(corner * half));
                        n.Add((v[v.Count - 1] + Vector3.up * .12f).normalized); // round shading, not card by card
                        uv.Add(corner * .5f + Vector2.one * .5f);
                    }
                    t.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
                crowns[m] = new Mesh { name = "Crown " + m };
                crowns[m].SetVertices(v); crowns[m].SetNormals(n); crowns[m].SetUVs(0, uv); crowns[m].SetTriangles(t, 0);
                crowns[m].RecalculateBounds();
            }
            leaves = Resources.Load<Material>("ChaseLeaves");
            // a copy of the leaves' material, so the trunk dissolves in front of the car too
            bark = new Material(leaves) { name = "Bark", mainTexture = Resources.Load<Texture2D>("World/Bricks"), color = Trunk };
            bark.SetFloat("_WorldTile", 2f);
        }

        /// <summary>A tree: a trunk and a crown of leaves.</summary>
        static void Tree(Transform root, Vector3 at, float height, int seed)
        {
            if (crowns == null) MakeCrowns();
            seed = Mathf.Abs(seed);
            Prims.Solid(root, at + Vector3.up * height * .32f, new Vector3(.26f, height * .32f, .26f), bark, PrimitiveType.Cylinder);
            var crown = new GameObject("Crown", typeof(MeshFilter), typeof(MeshRenderer));
            crown.transform.SetParent(root, false);
            crown.transform.localPosition = at + Vector3.up * height * .82f;
            crown.transform.localRotation = Quaternion.Euler(0f, seed * 67f, 0f);
            crown.transform.localScale = new Vector3(height * .8f, height * .72f, height * .8f);
            crown.GetComponent<MeshFilter>().sharedMesh = crowns[seed % crowns.Length];
            crown.GetComponent<MeshRenderer>().sharedMaterial = leaves;
        }

        /// <summary>A small model by the road, for looks only: cars drive past it as if it wasn't there.</summary>
        static void Prop(Transform root, string path, Vector3 at, float height, float yaw)
        {
            var holder = new GameObject("Prop").transform;
            holder.SetParent(root, false);
            holder.localPosition = at;
            ModelLibrary.Spawn(path, holder, height, Metal, yaw, ModelLibrary.FitBy.Height);
        }

        /// <summary>
        /// Street trees at the edge of the pavement and a fire hydrant. They hang on the cell, not on the building, so
        /// they are never squashed with it or counted as its walls.
        /// </summary>
        void Dress(Transform root, int i, int j, float s)
        {
            float edge = s / 2f + .2f;
            for (int k = 0; k < 2; k++)
            {
                float roll = CityGrid.Hash(i * 11 + k, j * 7 + 5);
                if (roll > .62f) continue;
                float along = (roll / .62f - .5f) * 6f;
                var at = k == 0 ? new Vector3(edge, .2f, along) : new Vector3(along, .2f, edge); // the sides away from the camera
                Flat(root, at + Vector3.up * .01f, new Vector3(1f, .03f, 1f), Soil);
                Tree(root, at, 3f + roll, (int)(roll * 900f));
            }
            if (CityGrid.Hash(i * 3 + 9, j * 5 + 2) > .55f) return;
            var hydrant = new Vector3(-edge, .2f, 2.6f);
            Prims.Box(root, hydrant + Vector3.up * .32f, new Vector3(.3f, .32f, .3f), HydrantRed, PrimitiveType.Cylinder);
            Prims.Box(root, hydrant + Vector3.up * .66f, new Vector3(.34f, .26f, .34f), HydrantRed, PrimitiveType.Sphere);
            Prims.Box(root, hydrant + Vector3.up * .42f, new Vector3(.56f, .14f, .14f), KerbStone);
        }

        /// <summary>The photo facades (Resources/World/Facade1-5): window columns and rows, and a tile's size in world units.</summary>
        static readonly Vector4[] FacadeLayout =
        {
            new Vector4(16, 12, 26, 27), new Vector4(12, 12, 27, 27), new Vector4(16, 8, 28, 22), new Vector4(8, 12, 25, 27), new Vector4(12, 12, 27, 27),
        };
        static readonly Color[] WallTints = { new Color(1f, 1f, 1f), new Color(1.35f, 1.2f, 1.05f), new Color(.8f, .85f, .95f) };
        static readonly Dictionary<(int, int), Material> facades = new Dictionary<(int, int), Material>();

        static Material Facade(int kind, int tint)
        {
            if (facades.TryGetValue((kind, tint), out var m)) return m;
            m = new Material(Prims.Surface("Facade" + (kind + 1), WallTints[tint], 0f)) { enableInstancing = true };
            m.SetVector("_Facade", FacadeLayout[kind]);
            return facades[(kind, tint)] = m;
        }

        /// <summary>A block of flats, an office or a tower: photo walls, a parapet, and a roof with machines and skylights.</summary>
        void BuildBuilding(Transform root, Vector2Int key, float s, float h, float h2)
        {
            bool tower = h2 > .8f;
            float a = CityGrid.Hash(key.x * 3 + 1, key.y * 5 + 2), b = CityGrid.Hash(key.x * 7 + 4, key.y * 2 + 9);
            float height = tower ? 19f + h * 11f : 7f + h * 9f;
            float x = s - .4f, z = s - .4f;
            if (!tower) { if (a > .5f) x -= b * 3.2f; else z -= b * 3.2f; } // leaves some pavement to drive on

            var pivot = new GameObject("Building").transform; // scaled in Y to keep the car in view
            pivot.SetParent(root, false);
            buildings[key] = (pivot, height);

            var wall = Facade(tower ? (a < .6f ? 2 : 3) : (int)(a * 97f) % 5, (int)(b * 31f) % WallTints.Length);
            var rim = Prims.Surface("Concrete", RimGrey, 5f);
            var roof = Prims.Surface("Concrete", RoofGrey, 11f, .35f);
            var metal = Prims.Surface("Concrete", MetalGrey, 3f, .5f);

            float baseTop = tower && b > .35f ? height * .62f : height; // some towers step in near the top
            Block(pivot, 0f, baseTop, x, z, wall, rim, roof);
            float tx = x, tz = z;
            if (baseTop < height) { tx = x * .72f; tz = z * .72f; Block(pivot, baseTop, height, tx, tz, wall, rim, roof); }

            if (CameraFollow.StreetLevel && !tower) return; // nobody sees these roofs from the street
            float y = height + .06f;
            float px = (a - .5f) * tx * .4f, pz = (b - .5f) * tz * .35f;
            Prims.Solid(pivot, new Vector3(px, y + .8f, tz * .22f), new Vector3(2.4f, 1.6f, 2f), rim);                         // stair house
            for (int k = 0; k < 3; k++)
            {
                var at = new Vector3(tx * (-.3f + .22f * k), y + .35f, -tz * .28f + pz * .3f);
                Prims.Solid(pivot, at, new Vector3(1.3f, .7f, 1.3f), metal);                                                    // air conditioners
                Prims.Solid(pivot, at + Vector3.up * .37f, new Vector3(.95f, .02f, .95f), Prims.Mat(FanBlack), PrimitiveType.Cylinder);
            }
            Prims.Solid(pivot, new Vector3(-tx * .34f, y + .12f, tz * .1f), new Vector3(.35f, .24f, tz * .55f), metal);        // a duct
            if (h > .6f) // a skylight with the light on below
                for (int k = 0; k < 6; k++)
                    Prims.GlowBox(pivot, new Vector3(tx * .3f + (k % 2 - .5f) * .8f, y + .1f, -tz * .05f + (k / 2) * .8f), new Vector3(.7f, .2f, .7f), SkylightGlow, .22f);
            if (tower)
            {
                Prims.Solid(pivot, new Vector3(tx * .3f, y + 1.8f, tz * .32f), new Vector3(.12f, 3.6f, .12f), metal);          // mast with a red light
                Prims.GlowBox(pivot, new Vector3(tx * .3f, y + 3.6f, tz * .32f), Vector3.one * .28f, CarModel.RedOn, 7f);
            }
        }

        static void Wash(Transform root, Vector3 at, float width, float yaw, Material m) =>
            Prims.SoftFlat(root, at, new Vector2(width, 5f), m).transform.localRotation = Quaternion.Euler(90f, yaw, 0f);

        static void Block(Transform pivot, float from, float to, float x, float z, Material wall, Material rim, Material roof)
        {
            Prims.Solid(pivot, new Vector3(0f, (from + to) / 2f, 0f), new Vector3(x, to - from, z), wall);
            Prims.Solid(pivot, new Vector3(0f, to + .02f, 0f), new Vector3(x - .3f, .06f, z - .3f), roof);
            foreach (float side in new[] { -.5f, .5f })
            {
                Prims.Solid(pivot, new Vector3(side * (x - .3f), to + .22f, 0f), new Vector3(.34f, .5f, z + .04f), rim);
                Prims.Solid(pivot, new Vector3(0f, to + .22f, side * (z - .3f)), new Vector3(x + .04f, .5f, .34f), rim);
            }
        }

        /// <summary>The glow of the shop windows on the pavement, and an upright neon sign on some corners.</summary>
        static void Signs(Transform root, Rect house, float h, float h2)
        {
            var c = new Vector3(house.center.x, 0f, house.center.y) - root.position;
            c.y = 0f;
            var warm = Prims.SoftMat(new Color(1f, .66f, .36f, .3f), Prims.SoftShape.Wash, true);
            Wash(root, c + new Vector3(0f, .24f, -house.height / 2f - 2.5f), house.width, 180f, warm);
            Wash(root, c + new Vector3(-house.width / 2f - 2.5f, .24f, 0f), house.height, -90f, warm);
            Wash(root, c + new Vector3(house.width / 2f + 2.5f, .24f, 0f), house.height, 90f, warm);
            if (h2 > .5f && h2 < .8f || h > .85f)
            {
                var neon = NeonColors[(int)(h * 991f) % NeonColors.Length];
                float side = h2 > .65f ? 1f : -1f;
                var at = c + new Vector3(side * (house.width / 2f - .5f), 4.6f, -house.height / 2f - .4f);
                Prims.Solid(root, at, new Vector3(.8f, 2.6f, .16f), Prims.Mat(FanBlack));
                for (int k = 0; k < 4; k++) // letters
                    Prims.GlowBox(root, at + new Vector3(0f, .9f - k * .6f, -.1f), new Vector3(.44f, .1f + .3f * ((k * 7 + (int)(h * 50f)) % 3) / 2f, .04f), neon, 3.5f);
                var light = new Color(neon.r * 1.6f, neon.g * 1.6f, neon.b * 1.6f, .6f);
                Prims.SoftFlat(root, new Vector3(at.x, .25f, at.z - 3f), new Vector2(5f, 10f), Prims.SoftMat(light, Prims.SoftShape.Disc, true));
            }
        }

        /// <summary>
        /// Tells CityGrid how much of the block the building really covers, so the player can drive on the
        /// pavement beside it. Never more than the block, so a wall is never further out than it used to be.
        /// </summary>
        Rect RecordFootprint(Vector2Int key)
        {
            if (!buildings.TryGetValue(key, out var b)) return default;
            bool any = false;
            var box = new Bounds();
            foreach (var r in b.pivot.GetComponentsInChildren<Renderer>())
            {
                if (r.bounds.max.y < .5f) continue; // flat paint on the ground is not a wall
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            const float C = Cfg.Cell, R = Cfg.Road;
            float x0 = key.x * C + R, z0 = key.y * C + R, x1 = key.x * C + C - R, z1 = key.y * C + C - R;
            var rect = any ? Rect.MinMaxRect(Mathf.Max(x0, box.min.x), Mathf.Max(z0, box.min.z), Mathf.Min(x1, box.max.x), Mathf.Min(z1, box.max.z))
                           : Rect.MinMaxRect(x0, z0, x1, z1);
            CityGrid.SetFootprint(key, rect);
            return rect;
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
