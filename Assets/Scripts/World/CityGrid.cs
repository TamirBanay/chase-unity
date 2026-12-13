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

        /// <summary>Pushes a circle out of any building it overlaps. Returns true and the wall normal if it hit.</summary>
        public static bool Collide(ref Vector2 p, float r, float heading, out Vector2 normal)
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
