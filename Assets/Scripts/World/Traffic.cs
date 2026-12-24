using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// Ordinary cars driving around the city in their lane, turning at junctions. They get in everyone's way:
    /// the player loses speed hitting one, and a police car that hits one crashes. Hit cars stay as wrecks for a while.
    /// </summary>
    public class Traffic : MonoBehaviour
    {
        public class Car
        {
            public Transform t;
            public Vector2 center, dir;   // position on the road's centre line, and driving direction (an axis)
            public float speed;
            public bool wrecked, bumped;
            public float wreckAge;
            public Vector2 Pos => center + new Vector2(dir.y, -dir.x) * Lane; // keep to the right
        }

        public const float Radius = 1.2f;
        const float Lane = 1.7f;
        const float WreckSeconds = 9f;

        static readonly string[] Models = { "sedan", "suv", "van", "hatchback", "pickup", "sedan", "taxi" };
        static readonly Color[] Tints = // the colours of real traffic
        {
            Prims.Hex("#8d939b"), Prims.Hex("#1b1d21"), Prims.Hex("#d9dbdd"), Prims.Hex("#5d1a1c"), Prims.Hex("#1d2f4f"), Prims.Hex("#4b5057"), Prims.Hex("#3d4a3c"),
        };
        static readonly Color TaxiYellow = Prims.Hex("#e0a214");

        public readonly List<Car> Cars = new List<Car>();
        public float density = 1f; // the daily challenge or weather can change it

        public void Tick(float dt, Vector2 player)
        {
            int want = Mathf.RoundToInt(Cfg.TrafficCars * density);
            for (int i = Cars.Count - 1; i >= 0; i--)
            {
                var c = Cars[i];
                float d = Vector2.Distance(c.Pos, player);
                if (d > 115f || (c.wrecked && (c.wreckAge += dt) > WreckSeconds && d > 30f) || i >= want)
                {
                    Prims.Recycle(c.t.gameObject);
                    Cars.RemoveAt(i);
                    continue;
                }
                if (!c.wrecked) Drive(c, dt);
            }
            for (int tries = 0; Cars.Count < want && tries < 3; tries++) Spawn(player);
        }

        void Drive(Car c, float dt)
        {
            const float C = Cfg.Cell;
            var before = c.center;
            c.center += c.dir * c.speed * dt;

            // crossed a junction this frame? maybe turn there
            float a0 = Vector2.Dot(before, c.dir) / C, a1 = Vector2.Dot(c.center, c.dir) / C;
            if (Mathf.Floor(a0) != Mathf.Floor(a1))
            {
                var junction = CityGrid.Snap(c.center);
                float roll = Random.value;
                if (roll < .35f)
                {
                    var turned = roll < .175f ? new Vector2(-c.dir.y, c.dir.x) : new Vector2(c.dir.y, -c.dir.x);
                    float overshoot = Vector2.Distance(c.center, junction);
                    c.dir = turned;
                    c.center = junction + turned * overshoot;
                }
            }
            c.t.position = CityGrid.ToWorld(c.Pos);
            c.t.rotation = CityGrid.Rotation(Mathf.Atan2(c.dir.y, c.dir.x));
        }

        void Spawn(Vector2 player)
        {
            var p = CityGrid.RandomRoadPoint(player, 45f, 95f);
            bool horizontal = Mathf.Abs(p.y / Cfg.Cell - Mathf.Round(p.y / Cfg.Cell)) < .001f;
            var dir = horizontal ? new Vector2(Random.value < .5f ? 1f : -1f, 0f) : new Vector2(0f, Random.value < .5f ? 1f : -1f);
            foreach (var other in Cars) if (Vector2.Distance(other.center, p) < 8f) return; // no pile-ups at the spawn

            var root = new GameObject("Traffic car").transform;
            root.SetParent(transform, false);
            string model = Models[Random.Range(0, Models.Length)];
            var fit = VehicleMesh.Spawn(model, root, model == "taxi" ? TaxiYellow : Tints[Random.Range(0, Tints.Length)]);
            if (!fit.root) Prims.Box(root, new Vector3(0f, .6f, 0f), new Vector3(1.6f, .8f, 2.8f), Tints[Random.Range(0, Tints.Length)]);
            CarModel.GroundShade(root);
            // headlights on the road ahead, and red behind
            Prims.SoftFlat(root, new Vector3(0f, .07f, 6f), new Vector2(5f, 10f), Prims.SoftMat(new Color(1f, .88f, .66f, .5f), Prims.SoftShape.Disc, true));
            Prims.SoftFlat(root, new Vector3(0f, .07f, -3f), new Vector2(4f, 4.4f), Prims.SoftMat(new Color(1.3f, .06f, .04f, .6f), Prims.SoftShape.Disc, true));
            var car = new Car { t = root, center = p, dir = dir, speed = Random.Range(Cfg.TrafficSpeedMin, Cfg.TrafficSpeedMax) };
            root.position = CityGrid.ToWorld(car.Pos);
            root.rotation = CityGrid.Rotation(Mathf.Atan2(dir.y, dir.x));
            Cars.Add(car);
        }

        /// <summary>A car is hit: it stops, swings round and smokes, and stays as a wreck for a while.</summary>
        public void Wreck(Car c, Vector2 pushDir)
        {
            if (c.wrecked) return;
            c.wrecked = true;
            c.wreckAge = 0f;
            c.center += pushDir.normalized * 1.2f;
            c.t.position = CityGrid.ToWorld(c.Pos);
            c.t.rotation *= Quaternion.Euler(0f, Random.Range(35f, 70f) * (Random.value < .5f ? 1f : -1f), 0f);
            Effects.Smoke(CityGrid.ToWorld(c.Pos, 1.2f), true);
        }

        public void Clear()
        {
            foreach (var c in Cars) Prims.Recycle(c.t.gameObject);
            Cars.Clear();
        }
    }
}
