using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>Creates city cells around the target as it moves and removes the ones left behind.</summary>
    public class CityBuilder : MonoBehaviour
    {
        public Transform target;
        public int radius = 6; // set by CameraFollow to match what the camera can see

        static readonly Color Asphalt = Prims.Hex("#2b2e34");
        static readonly Color Line = Prims.Hex("#e0b030");
        static readonly Color Sidewalk = Prims.Hex("#6a707a");
        static readonly Color Grass = Prims.Hex("#3b7a4c");
        static readonly Color Tree = Prims.Hex("#4f9a5e");
        static readonly Color RoofDetail = Prims.Hex("#30343b");
        static readonly Color[] Buildings =
        {
            Prims.Hex("#59606c"), Prims.Hex("#6a717d"), Prims.Hex("#776d66"),
            Prims.Hex("#566878"), Prims.Hex("#6f6577"), Prims.Hex("#62705a"),
        };

        readonly Dictionary<Vector2Int, GameObject> cells = new Dictionary<Vector2Int, GameObject>();
        readonly List<Vector2Int> toRemove = new List<Vector2Int>();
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
            if (c == lastCenter && radius == lastRadius) return;
            lastCenter = c; lastRadius = radius;

            for (int i = c.x - radius; i <= c.x + radius; i++)
            for (int j = c.y - radius; j <= c.y + radius; j++)
            {
                var k = new Vector2Int(i, j);
                if (!cells.ContainsKey(k)) cells[k] = BuildCell(i, j);
            }

            toRemove.Clear();
            foreach (var k in cells.Keys)
                if (Mathf.Abs(k.x - c.x) > radius + 1 || Mathf.Abs(k.y - c.y) > radius + 1) toRemove.Add(k);
            foreach (var k in toRemove) { Destroy(cells[k]); cells.Remove(k); }
        }

        GameObject BuildCell(int i, int j)
        {
            const float C = Cfg.Cell, R = Cfg.Road;
            float s = C - 2f * R;
            var root = new GameObject($"Cell {i},{j}").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(i * C + C / 2f, 0f, j * C + C / 2f);

            // centre lines of the roads on this cell's lower and left edges
            Prims.Box(root, new Vector3(0f, .02f, -C / 2f), new Vector3(s - 1f, .02f, .25f), Line);
            Prims.Box(root, new Vector3(-C / 2f, .02f, 0f), new Vector3(.25f, .02f, s - 1f), Line);
            // pavement
            Prims.Box(root, new Vector3(0f, .1f, 0f), new Vector3(s + 1.2f, .2f, s + 1.2f), Sidewalk);

            float h = CityGrid.Hash(i, j);
            if (CityGrid.IsPark(i, j))
            {
                Prims.Box(root, new Vector3(0f, .22f, 0f), new Vector3(s, .1f, s), Grass);
                for (int k = 0; k < 5; k++)
                {
                    float tx = (CityGrid.Hash(i + k, j * 3) - .5f) * (s - 3.6f);
                    float tz = (CityGrid.Hash(i * 5, j + k) - .5f) * (s - 3.6f);
                    Prims.Box(root, new Vector3(tx, 1.6f, tz), Vector3.one * 2.6f, Tree, PrimitiveType.Sphere);
                }
            }
            else
            {
                float height = 4f + h * 14f;
                Prims.Box(root, new Vector3(0f, height / 2f, 0f), new Vector3(s, height, s),
                          Buildings[(int)(h * 977f) % Buildings.Length]);
                Prims.Box(root, new Vector3((h - .5f) * 5f, height + .5f, (CityGrid.Hash(j, i) - .5f) * 5f),
                          new Vector3(2.6f, 1f, 2f), RoofDetail);
            }
            return root.gameObject;
        }
    }
}
