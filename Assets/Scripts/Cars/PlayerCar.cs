using UnityEngine;

namespace Chase
{
    /// <summary>The player's car: always drives forward, the player only steers.</summary>
    public class PlayerCar : MonoBehaviour
    {
        public CarDef Def { get; private set; }
        public Vector2 pos;
        public float heading = Mathf.PI / 2f; // radians, PI/2 = facing +Z (up the screen)
        public float speed;
        public int hearts;
        public float invulnerable;

        Transform model;

        static readonly float[] Probes = { .6f, -.6f }; // along the car, from its centre
        const float ProbeRadius = 1.05f;

        public Vector2 Dir => new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));

        public void Init(CarDef def)
        {
            Def = def;
            pos = Vector2.zero;
            heading = Mathf.PI / 2f;
            speed = 0f;
            hearts = def.Hearts;
            invulnerable = 1.5f;
            if (model) Destroy(model.gameObject);
            model = CarModel.Build(transform, def.Color, false).model;
            gameObject.SetActive(true);
            Apply();
        }

        /// <param name="steer">-1 = left, +1 = right</param>
        public void Tick(float dt, float steer)
        {
            heading -= steer * Def.Turn * dt * Mathf.Min(1f, speed / 14f + .3f);
            speed = Mathf.Min(Def.Speed, speed + Cfg.PlayerAccel * dt);
            pos += Dir * speed * dt;

            // The body is longer than it is wide, so test a circle near the nose and one near the tail.
            var wall = Vector2.zero;
            for (int pass = 0; pass < 2; pass++)
            foreach (float off in Probes)
            {
                var probe = pos + Dir * off;
                if (!CityGrid.Collide(ref probe, ProbeRadius, heading, out var n)) continue;
                pos = probe - Dir * off;
                wall += n;
            }

            if (wall != Vector2.zero)
            {
                var n = wall.normalized;
                float into = -Vector2.Dot(Dir, n);
                if (into > 0f)
                {
                    speed *= 1f - .6f * into; // scraping a wall slows you down

                    // Turn to slide along the wall instead of pushing into it, so the car never gets stuck.
                    var along = new Vector2(-n.y, n.x);
                    if (Vector2.Dot(along, Dir) < 0f) along = -along;
                    float want = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                    heading = Mathf.MoveTowardsAngle(heading * Mathf.Rad2Deg, want, 600f * into * dt) * Mathf.Deg2Rad;
                }
            }

            invulnerable -= dt;
            model.gameObject.SetActive(invulnerable <= 0f || Mathf.FloorToInt(invulnerable * 10f) % 2 == 0);
            Apply();
        }

        void Apply()
        {
            transform.position = CityGrid.ToWorld(pos);
            transform.rotation = CityGrid.Rotation(heading);
        }
    }
}
