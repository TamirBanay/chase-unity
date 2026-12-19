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
        public float nitro, ram, magnet; // seconds left on each power-up
        /// <summary>Seconds left on a SMASH burst (see Core/Charge.cs).</summary>
        public float burst;
        /// <summary>Seconds left on the power bar's SHADOW: the police can't see you or touch you, and the car shimmers.</summary>
        public float ghost;
        /// <summary>Seconds left in the air after a ramp (see Core/Jump.cs).</summary>
        public float air;
        public bool Airborne => air > 0f;
        /// <summary>The ram power-up or a charged burst: anything the car touches is wrecked.</summary>
        public bool Smashing => ram > 0f || burst > 0f;
        /// <summary>True on the frame the car lands after a jump.</summary>
        public bool LandedNow { get; private set; }
        public bool KerbNow { get; private set; }  // just bumped up onto the pavement (GameManager shakes the camera)
        bool onPavement;
        float lift;                                // the car's height above the road: the pavement is 0.2 up
        public CarStats Stats { get; private set; }

        /// <summary>Seconds the player has been steering hard at speed (a drift).</summary>
        public float drift;
        /// <summary>True on the frame the sport car's drift boost fires.</summary>
        public bool DriftBoostNow { get; private set; }

        Transform model, ring, shadow; // shadow: a dark disc on the road while the car is in the air
        // "this is you": a soft lime disc under the car and a chevron on the road in front of it, always on, so the
        // player's car stands out among the police (0.2.9 tester: "it isn't clear who I am")
        Transform marker, markerDisc;
        // lime: no police car, siren, power or coin uses it (white was lost among the white police cars)
        public static readonly Color YouColor = Prims.Hex("#b6ff3b");
        float smokeTimer;

        static readonly float[] Probes = { .6f, -.6f }; // along the car, from its centre
        const float ProbeRadius = 1.05f;

        public Vector2 Dir => new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));

        public void Init(CarDef def, CarStats stats, string paint = null)
        {
            Def = def;
            Stats = stats;
            nitro = ram = magnet = burst = air = ghost = 0f;
            drift = 0f;
            pos = Vector2.zero;
            heading = Mathf.PI / 2f;
            speed = 0f;
            hearts = stats.Hearts;
            invulnerable = 1.5f;
            if (model) Prims.Recycle(model.gameObject);
            model = CarModel.Build(transform, def.Color, false, CopKind.Car, def.Id, paint).model;
            if (!ring)
            {
                // a glowing ring under the car while the ram or the magnet is on
                ring = Prims.GlowBox(transform, new Vector3(0f, .05f, 0f), new Vector3(4.6f, .03f, 4.6f), PowerUps.RamColor, 1.6f,
                                     PrimitiveType.Cylinder).transform;
            }
            ring.gameObject.SetActive(false);
            if (!marker)
            {
                marker = new GameObject("You marker").transform;
                marker.SetParent(transform, false);
                markerDisc = Prims.GlowBox(marker, new Vector3(0f, .07f, 0f), new Vector3(4.2f, .02f, 4.2f), YouColor, .45f,
                                           PrimitiveType.Cylinder).transform;
                // a "V" pointing the way the car is going, just past its nose
                for (int side = -1; side <= 1; side += 2)
                {
                    var arm = Prims.GlowBox(marker, new Vector3(.42f * side, .09f, 3.05f), new Vector3(.34f, .03f, 1.25f), YouColor, 1.4f).transform;
                    arm.localRotation = Quaternion.Euler(0f, -38f * side, 0f);
                }
            }
            marker.gameObject.SetActive(true);
            if (!shadow)
            {
                shadow = Prims.Box(null, Vector3.zero, new Vector3(2.4f, .02f, 3.6f), Prims.Hex("#14161b"), PrimitiveType.Cylinder).transform;
                shadow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            shadow.gameObject.SetActive(false);
            gameObject.SetActive(true);
            Apply();
        }

        /// <summary>Takes off from a ramp.</summary>
        public void StartJump() => air = Jump.AirSeconds;

        /// <param name="steer">-1 = left, +1 = right</param>
        /// <param name="charging">both sides held: the car brakes while the charged ram fills</param>
        public void Tick(float dt, float steer, bool charging = false)
        {
            LandedNow = false; KerbNow = false;
            if (Airborne)
            {
                // in the air: straight on at the take-off speed, no steering, nothing to hit
                air -= dt;
                pos += Dir * speed * dt;
                if (air <= 0f) { air = 0f; LandedNow = true; }
                nitro -= dt; ram -= dt; magnet -= dt; burst -= dt; invulnerable -= dt;
                Apply();
                return;
            }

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
            bool pave = CityGrid.OnPavement(pos);
            if (pave) top *= Cfg.PavementSpeed;      // the pavement is drivable, but slower than the road
            if (pave && !onPavement && speed > 8f) KerbNow = true;
            onPavement = pave;
            if (charging) top *= Cfg.ChargeSlow;     // braking to build the charge
            if (burst > 0f) top *= Cfg.BurstSpeed;   // the charged burst
            float slowDown = charging ? 45f : 20f;
            speed = speed > top ? Mathf.MoveTowards(speed, top, slowDown * dt)
                                : (burst > 0f ? top : Mathf.Min(top, speed + Cfg.PlayerAccel * (nitro > 0f ? 2.5f : 1f) * dt));
            pos += Dir * speed * dt;

            // The body is longer than it is wide, so test a circle near the nose and one near the tail.
            var wall = Vector2.zero;
            for (int pass = 0; pass < 2; pass++)
            foreach (float off in Probes)
            {
                var probe = pos + Dir * off;
                if (!CityGrid.Collide(ref probe, ProbeRadius, heading, out var n, kerb: false)) continue;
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

            nitro -= dt; ram -= dt; magnet -= dt; burst -= dt;
            Effects.Skid(pos, heading, (Mathf.Abs(steer) > .5f || charging) && speed > 16f);
            if (nitro > 0f || burst > 0f) { Effects.Exhaust(pos, heading); Effects.Exhaust(pos, heading); }
            if (hearts == 1 && (smokeTimer -= dt) <= 0f)
            {
                smokeTimer = .12f; // last life: the engine smokes
                Effects.Smoke(CityGrid.ToWorld(pos + Dir * 1f, 1.2f), true);
            }
            bool ringOn = Smashing || magnet > 0f || ghost > 0f;
            ring.gameObject.SetActive(ringOn);
            // the marker stays on the road: hidden in the air, and its disc gives way to a power's coloured ring
            marker.gameObject.SetActive(!Airborne);
            markerDisc.gameObject.SetActive(!ringOn);
            if (!ringOn) markerDisc.localScale = new Vector3(4.2f, .02f, 4.2f) * (1f + .05f * Mathf.Sin(Time.time * 4f));
            if (ringOn)
            {
                var c = Smashing ? PowerUps.RamColor : ghost > 0f ? UIManager.ShadowColor : PowerUps.MagnetColor;
                float left = burst > 0f ? 9f : ram > 0f ? ram : ghost > 0f ? ghost : magnet;
                ring.GetComponent<Renderer>().sharedMaterial = Prims.Glow(c, 1.6f);
                bool blink = left < 1.5f && Mathf.FloorToInt(left * 8f) % 2 == 0; // blinks when about to run out
                float size = (Smashing ? 4.6f : 3.6f) * (1f + .06f * Mathf.Sin(Time.time * 10f));
                ring.localScale = blink ? Vector3.zero : new Vector3(size, .03f, size);
            }

            invulnerable -= dt;
            bool blinkOn = invulnerable <= 0f || Mathf.FloorToInt(invulnerable * 10f) % 2 == 0;
            bool shimmerOn = ghost <= 0f || Mathf.FloorToInt(Time.time * 24f) % 3 != 0; // shadow: the car flickers, half there
            model.gameObject.SetActive(blinkOn && shimmerOn);
            Apply();
        }

        void Apply()
        {
            var p = CityGrid.ToWorld(pos);
            var r = CityGrid.Rotation(heading);
            float scale = 1f;
            lift = Mathf.MoveTowards(lift, onPavement && !Airborne ? .2f : 0f, 2.5f * Time.deltaTime);
            p.y += lift;
            if (KerbNow) r *= Quaternion.Euler(-6f, 0f, 0f); // a little nose-up jolt on the kerb
            if (shadow) shadow.gameObject.SetActive(Airborne);
            if (Airborne)
            {
                float t = 1f - air / Jump.AirSeconds;
                float h = Jump.HeightAt(t);
                // the camera looks down, so the height alone barely shows: a shadow on the road and a bigger car sell it
                shadow.position = p + Vector3.up * .06f;
                shadow.rotation = r;
                float s = 1f - .35f * h / Jump.Height;
                shadow.localScale = new Vector3(2.4f * s, .02f, 3.6f * s);
                p.y += h;
                scale = 1f + .22f * h / Jump.Height;
                r *= Quaternion.Euler(Mathf.Lerp(-12f, 10f, t), 0f, 0f); // nose up on the way up, down on the way down
            }
            transform.position = p;
            transform.rotation = r;
            transform.localScale = Vector3.one * scale;
        }
    }
}
