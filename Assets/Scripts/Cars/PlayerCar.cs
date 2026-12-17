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
        public float nitro, shield, magnet; // seconds left on each power-up
        public CarStats Stats { get; private set; }

        /// <summary>Seconds the player has been steering hard at speed (a drift).</summary>
        public float drift;
        /// <summary>True on the frame the sport car's drift boost fires.</summary>
        public bool DriftBoostNow { get; private set; }

        Transform model, ring;
        float smokeTimer;

        static readonly float[] Probes = { .6f, -.6f }; // along the car, from its centre
        const float ProbeRadius = 1.05f;

        public Vector2 Dir => new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));

        public void Init(CarDef def, CarStats stats)
        {
            Def = def;
            Stats = stats;
            nitro = shield = magnet = 0f;
            drift = 0f;
            pos = Vector2.zero;
            heading = Mathf.PI / 2f;
            speed = 0f;
            hearts = stats.Hearts;
            invulnerable = 1.5f;
            if (model) Prims.Recycle(model.gameObject);
            model = CarModel.Build(transform, def.Color, false, CopKind.Car, def.Id).model;
            if (!ring)
            {
                // a glowing ring under the car while a shield or magnet is on
                ring = Prims.GlowBox(transform, new Vector3(0f, .05f, 0f), new Vector3(4.6f, .03f, 4.6f), PowerUps.ShieldColor, 1.6f,
                                     PrimitiveType.Cylinder).transform;
            }
            ring.gameObject.SetActive(false);
            gameObject.SetActive(true);
            Apply();
        }

        /// <param name="steer">-1 = left, +1 = right</param>
        public void Tick(float dt, float steer)
        {
            // a damaged car is slower and steers worse (see Cfg.DamagedSpeed and Cfg.DamagedTurn)
            float wear = Stats.Hearts > 1 ? Mathf.Clamp01((Stats.Hearts - hearts) / (float)(Stats.Hearts - 1)) : 0f;
            float turn = Stats.Turn * Mathf.Lerp(1f, Cfg.DamagedTurn, wear) * Weather.Grip;

            // drifting: steering hard at speed. The sport car's ability turns a drift into a short burst of nitro.
            DriftBoostNow = false;
            if (Mathf.Abs(steer) > .5f && speed > 16f) drift += dt;
            else
            {
                if (drift >= Cfg.DriftHold && Def.Id == "sport")
                {
                    nitro = Mathf.Max(nitro, Cfg.DriftBoostSeconds);
                    DriftBoostNow = true;
                }
                drift = 0f;
            }
            heading -= steer * turn * dt * Mathf.Min(1f, speed / 14f + .3f);
            float top = Stats.Speed * Mathf.Lerp(1f, Cfg.DamagedSpeed, wear) * (nitro > 0f ? Cfg.NitroSpeed : 1f);
            speed = speed > top ? Mathf.MoveTowards(speed, top, 20f * dt)
                                : Mathf.Min(top, speed + Cfg.PlayerAccel * (nitro > 0f ? 2.5f : 1f) * dt);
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

            nitro -= dt; shield -= dt; magnet -= dt;
            Effects.Skid(pos, heading, Mathf.Abs(steer) > .5f && speed > 16f);
            if (nitro > 0f) { Effects.Exhaust(pos, heading); Effects.Exhaust(pos, heading); }
            if (hearts == 1 && (smokeTimer -= dt) <= 0f)
            {
                smokeTimer = .12f; // last life: the engine smokes
                Effects.Smoke(CityGrid.ToWorld(pos + Dir * 1f, 1.2f), true);
            }
            bool ringOn = shield > 0f || magnet > 0f;
            ring.gameObject.SetActive(ringOn);
            if (ringOn)
            {
                var c = shield > 0f ? PowerUps.ShieldColor : PowerUps.MagnetColor;
                float left = shield > 0f ? shield : magnet;
                ring.GetComponent<Renderer>().sharedMaterial = Prims.Glow(c, 1.6f);
                bool blink = left < 1.5f && Mathf.FloorToInt(left * 8f) % 2 == 0; // blinks when about to run out
                float size = (shield > 0f ? 4.6f : 3.6f) * (1f + .06f * Mathf.Sin(Time.time * 10f));
                ring.localScale = blink ? Vector3.zero : new Vector3(size, .03f, size);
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
