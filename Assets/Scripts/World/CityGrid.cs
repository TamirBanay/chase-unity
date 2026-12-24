using UnityEngine;

namespace Chase
{
    /// <summary>
    /// The endless city is a grid. Cell (i,j) spans [i*Cell, (i+1)*Cell] on X and Z.
    /// Roads run along the cell edges (x = i*Cell and z = j*Cell); a block sits in the middle.
    /// Positions in game logic are Vector2(x, z).
    /// </summary>
    public static class CityGrid
    {
        public static float Hash(int i, int j)
        {
            double x = System.Math.Sin(i * 127.1 + j * 311.7) * 43758.5453;
            return (float)(x - System.Math.Floor(x));
        }

        public static bool IsPark(int i, int j) => Hash(i, j) < .14f;

        /// <summary>How far the pavement reaches past the block edge into the road (CityBuilder draws it).</summary>
        public const float Kerb = .6f;

        // The ground each built building really covers, per cell (CityBuilder fills it as it builds the city).
        // Many models are narrower than their block, so the pavement beside them is open ground.
        static readonly System.Collections.Generic.Dictionary<Vector2Int, Rect> footprints =
            new System.Collections.Generic.Dictionary<Vector2Int, Rect>();

        /// <summary>How far one can go from 'from' along 'dir' (up to 'max') before coming within 'margin' of a building.</summary>
        public static float FreeDistance(Vector2 from, Vector2 dir, float max, float margin)
        {
            const float Step = .4f;
            for (float d = Step; d < max; d += Step)
            {
                var p = from + dir * d;
                var cell = new Vector2Int(Mathf.FloorToInt(p.x / Cfg.Cell), Mathf.FloorToInt(p.y / Cfg.Cell));
                if (footprints.TryGetValue(cell, out var r) && p.x > r.xMin - margin && p.x < r.xMax + margin
                    && p.y > r.yMin - margin && p.y < r.yMax + margin) return Mathf.Max(1.6f, d - Step);
            }
            return max;
        }

        public static void SetFootprint(Vector2Int cell, Rect r) => footprints[cell] = r;
        public static void ClearFootprint(Vector2Int cell) => footprints.Remove(cell);

        /// <summary>True on a block's pavement or a park's grass: the player can drive there, but slower.</summary>
        public static bool OnPavement(Vector2 p)
        {
            const float C = Cfg.Cell, R = Cfg.Road;
            float x = p.x - Mathf.Floor(p.x / C) * C, y = p.y - Mathf.Floor(p.y / C) * C;
            return x > R - Kerb && x < C - R + Kerb && y > R - Kerb && y < C - R + Kerb;
        }

        /// <summary>
        /// Pushes a circle out of any building it overlaps. Returns true and the wall normal if it hit.
        /// kerb: true (the police) treats the whole block, pavement edge included, as a wall, so they keep to
        /// the road; false (the player) only stops at the building itself, so the pavement is drivable.
        /// </summary>
        public static bool Collide(ref Vector2 p, float r, float heading, out Vector2 normal, bool kerb = true)
        {
            const float C = Cfg.Cell, R = Cfg.Road;
            normal = Vector2.zero;
            bool hit = false;
            int ci = Mathf.FloorToInt(p.x / C), cj = Mathf.FloorToInt(p.y / C);

            for (int i = ci - 1; i <= ci + 1; i++)
            for (int j = cj - 1; j <= cj + 1; j++)
            {
                if (IsPark(i, j)) continue;
                float x0 = i * C + R, y0 = j * C + R, x1 = i * C + C - R, y1 = j * C + C - R;
                if (!kerb && footprints.TryGetValue(new Vector2Int(i, j), out var f))
                {
                    x0 = f.xMin; y0 = f.yMin; x1 = f.xMax; y1 = f.yMax;
                }
                var closest = new Vector2(Mathf.Clamp(p.x, x0, x1), Mathf.Clamp(p.y, y0, y1));
                var d = p - closest;
                float dist = d.magnitude;
                if (dist >= r) continue;
                Vector2 n;
                if (dist < 1e-4f)
                {
                    // The centre is inside the block: leave through the nearest wall, not backwards,
                    // so a deep overlap can never trap the car.
                    float l = p.x - x0, rt = x1 - p.x, b = p.y - y0, t = y1 - p.y;
                    float m = Mathf.Min(Mathf.Min(l, rt), Mathf.Min(b, t));
                    if (m == l) { n = Vector2.left; closest = new Vector2(x0, p.y); }
                    else if (m == rt) { n = Vector2.right; closest = new Vector2(x1, p.y); }
                    else if (m == b) { n = Vector2.down; closest = new Vector2(p.x, y0); }
                    else { n = Vector2.up; closest = new Vector2(p.x, y1); }
                }
                else n = d / dist;
                p = closest + n * r;
                normal = n;
                hit = true;
            }
            return hit;
        }

        /// <summary>A random point on a road, between min and max distance from 'around'.</summary>
        public static Vector2 RandomRoadPoint(Vector2 around, float min, float max)
        {
            float a = Random.value * Mathf.PI * 2f, d = Random.Range(min, max);
            var p = around + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
            if (Random.value < .5f) p.y = Mathf.Round(p.y / Cfg.Cell) * Cfg.Cell;
            else p.x = Mathf.Round(p.x / Cfg.Cell) * Cfg.Cell;
            return p;
        }

        /// <summary>The intersection nearest to p.</summary>
        public static Vector2 Snap(Vector2 p) =>
            new Vector2(Mathf.Round(p.x / Cfg.Cell) * Cfg.Cell, Mathf.Round(p.y / Cfg.Cell) * Cfg.Cell);

        public static Vector3 ToWorld(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);

        /// <summary>Unity rotation for a heading angle (radians, 0 = +X, PI/2 = +Z).</summary>
        public static Quaternion Rotation(float heading) => Quaternion.Euler(0f, 90f - heading * Mathf.Rad2Deg, 0f);
    }
}
