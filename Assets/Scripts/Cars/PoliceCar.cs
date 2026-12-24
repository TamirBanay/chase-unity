using UnityEngine;

namespace Chase
{
    /// <summary>
    /// A police vehicle. Far away it drives from intersection to intersection toward the player, or, for an
    /// interceptor or flanker, toward a junction ahead of the player (see Core/PoliceTactics.cs);
    /// close by, or on the same road, it goes straight for them. Hitting a wall too fast makes it crash.
    /// Kinds: a car; a motorbike (fast, nimble, fragile); a SWAT van (heavy, never crashes into walls,
    /// knocks other police aside and costs two lives). Parked cars form roadblocks.
    /// </summary>
    public class PoliceCar : MonoBehaviour
    {
        public Vector2 pos;
        public float heading, speed, maxSpeed, turn;
        public float confused;  // seconds left lost in the smoke screen: slows down and drives straight on
        public bool dead, parked;
        public float bornAt;    // run time when it arrived (its edge arrow blinks for a moment, see Core/ArrowGroups.cs)
        public CopKind kind;
        public CopRole role;     // chaser, interceptor or flanker (see Core/PoliceTactics.cs)
        public bool closeCall;   // came near the player without touching (for the near-miss bonus)
        public bool paidCloseCall;
        // Pursuit (see Core/Pursuit.cs): only a few police press at once; the rest hold back outside the screen
        public bool pressing = true;
        public float lastDist = -1f; // distance to the player last frame (how fast it is closing in)
        public int hp = 1;          // the boss takes several hits
        float hitCooldown;

        bool hasTarget, hasGoal;
        Vector2 target, goal;
        CarParts parts;
        float flashTimer;
        bool flash;
        Transform threatRing; // a red ring under it while it is about to reach you (Pursuit.Threats)
        Renderer halo; // at night: the sirens' red/blue light on the road under the car, so police are easy to see
        static readonly Color HaloRed = new Color(.75f, .1f, .16f), HaloBlue = new Color(.14f, .32f, .95f);

        public Vector2 Dir => new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
        public float Radius => kind == CopKind.Bike ? .7f : kind == CopKind.Swat ? 1.5f : kind == CopKind.Boss ? 1.7f : Cfg.CarRadius;
        public int Damage => kind == CopKind.Swat || kind == CopKind.Boss ? 2 : 1;
        public bool Heavy => kind == CopKind.Swat || kind == CopKind.Boss;

        /// <summary>False just after a hit: the boss can't lose two hit points in quick succession.</summary>
        public bool CanBeHit => hitCooldown <= 0f;

        /// <summary>The boss loses one of its hit points (it can't lose two in quick succession). Returns true when it is beaten.</summary>
        public bool HitBoss()
        {
            if (hitCooldown > 0f) return false;
            hitCooldown = .8f;
            hp--;
            speed *= .3f;
            return hp <= 0;
        }

        public void Init(Vector2 p, float facing, float max, float turnRate, CopKind k = CopKind.Car, bool isParked = false,
                         CopRole r = CopRole.Chaser)
        {
            pos = p; heading = facing; maxSpeed = max; turn = turnRate; kind = k; parked = isParked; role = r;
            hasTarget = hasGoal = false; confused = 0f;
            hp = k == CopKind.Boss ? Cfg.BossHp : 1;
            hitCooldown = 0f;
            dead = closeCall = paidCloseCall = false;
            speed = parked ? 0f : 12f;
            parts = CarModel.Build(transform, Color.white, true, k);
            flashTimer = Random.value * .16f;
            halo = null;
            threatRing = null;
            pressing = true; lastDist = -1f;
            Apply();
        }

        /// <returns>true if the car crashed into a building this frame</returns>
        public bool Tick(float dt, PlayerCar player, float boost)
        {
            Flash(dt);
            hitCooldown -= dt;
            if (parked) return false;

            const float C = Cfg.Cell, R = Cfg.Road;
            Vector2 aim;
            var toPlayer = player.pos - pos;
            float dist = toPlayer.magnitude;
            // on the same road: lined up with you AND driving on that road, not on the parallel street behind a block
            // (a flanker beside you on the next street is lined up across the buildings, and would drive into them)
            bool onNS = Mathf.Abs(pos.x - Mathf.Round(pos.x / C) * C) < R, onEW = Mathf.Abs(pos.y - Mathf.Round(pos.y / C) * C) < R;
            bool sameRoad = (Mathf.Abs(toPlayer.x) < R * .8f && onNS) || (Mathf.Abs(toPlayer.y) < R * .8f && onEW);

            // Straight at you only when it is close on the same road (or right on top of you). Aiming straight
            // across a corner sent most police into a building on their own, so few ever reached you.
            if (confused > 0f)
            {
                confused -= dt;
                aim = pos + Dir * 10f; // can't see you: straight on through the smoke
                hasTarget = false;
            }
            else if (dist < 6f || (pressing && dist < 32f && sameRoad))
            {
                aim = player.pos + player.Dir * player.speed * .25f; // aim a little ahead of the player
                hasTarget = false;
            }
            else
            {
                // where it is heading for: you (a chaser), or a junction ahead of you (an interceptor or flanker),
                // picked again once it gets there or you have driven past it
                Vector2 dest = player.pos;
                if (role != CopRole.Chaser && pressing) // a holding car just trails you, it doesn't cut you off
                {
                    var pd = player.Dir;
                    // got to its junction: from there it hunts you like any other police car
                    if (hasGoal && (goal - pos).magnitude < PoliceTactics.RetargetDistance) role = CopRole.Chaser;
                    else if (!hasGoal || PoliceTactics.Behind(goal.x, goal.y, player.pos.x, player.pos.y, pd.x, pd.y))
                    {
                        PoliceTactics.Goal(role, player.pos.x, player.pos.y, pd.x, pd.y, pos.x, pos.y, C, out float gx, out float gy);
                        goal = new Vector2(gx, gy);
                        hasGoal = true;
                    }
                    if (role != CopRole.Chaser && pressing) dest = goal;
                }
                if (!hasTarget) { target = CityGrid.Snap(pos); hasTarget = true; }
                else if ((target - pos).magnitude < 4.5f)
                {
                    int ti = Mathf.RoundToInt(target.x / C), tj = Mathf.RoundToInt(target.y / C);
                    int di = Mathf.RoundToInt(dest.x / C) - ti, dj = Mathf.RoundToInt(dest.y / C) - tj;
                    if (di == 0 && dj == 0) target = dest;
                    else if (Mathf.Abs(di) > Mathf.Abs(dj) || (Mathf.Abs(di) == Mathf.Abs(dj) && Random.value < .5f))
                        target = new Vector2((ti + System.Math.Sign(di)) * C, tj * C);
                    else
                        target = new Vector2(ti * C, (tj + System.Math.Sign(dj)) * C);
                }
                aim = target;
            }

            float wanted = Mathf.Atan2(aim.y - pos.y, aim.x - pos.x) * Mathf.Rad2Deg;
            float da = Mathf.DeltaAngle(heading * Mathf.Rad2Deg, wanted) * Mathf.Deg2Rad;
            heading += Mathf.Clamp(da * 2f, -1f, 1f) * turn * dt;
            float top = maxSpeed * boost;
            float wantSpeed = Mathf.Abs(da) > .5f ? top * .5f : top; // brake for corners
            // following the roads: slow down into each junction so the turn there doesn't end in a building
            if (hasTarget) wantSpeed = Mathf.Min(wantSpeed, 12f + (target - pos).magnitude);
            if (confused > 0f) wantSpeed = Mathf.Min(wantSpeed, top * .55f);
            // holding back: slower than you the nearer it gets, so it trails at about HoldDistance until it gets a slot
            if (!pressing && dist < Pursuit.HoldDistance) wantSpeed = Mathf.Min(wantSpeed, player.speed * .9f * dist / Pursuit.HoldDistance);
            speed = Mathf.MoveTowards(speed, wantSpeed, Cfg.CopAccel * dt);
            pos += Dir * speed * dt;

            bool crashed = false;
            if (CityGrid.Collide(ref pos, Radius, heading, out var n))
            {
                float into = -Vector2.Dot(Dir, n);
                float crashSpeed = (kind == CopKind.Bike ? Cfg.CopCrashSpeed * .75f : Cfg.CopCrashSpeed) * Weather.CopCrashFactor;
                // only a near head-on hit wrecks it (was into > .5): scraping a corner slows it down instead
                if (kind == CopKind.Boss && into > .7f && speed > crashSpeed) crashed = HitBoss();
                else if (kind != CopKind.Swat && kind != CopKind.Boss && into > .7f && speed > crashSpeed) crashed = true;
                else if (into > 0f) speed *= 1f - .6f * into;
            }

            Apply();
            return crashed;
        }

        /// <summary>Shows or hides the red "about to hit you" ring under the car (it pulses while on).</summary>
        public void SetThreat(bool on)
        {
            if (on && !threatRing)
                threatRing = Prims.SoftFlat(parts.model, new Vector3(0f, .12f, 0f), Vector2.one * 6f,
                                            Prims.SoftMat(ThreatColor * 1.7f + new Color(0f, 0f, 0f, 1f), Prims.SoftShape.Ring, false)).transform;
            if (!threatRing) return;
            threatRing.gameObject.SetActive(on);
            if (on) threatRing.localScale = new Vector3(6f, 6f, 1f) * (1f + .12f * Mathf.Sin(Time.time * 12f));
        }
        public static readonly Color ThreatColor = new Color(1f, .18f, .22f);

        void Flash(float dt)
        {
            flashTimer -= dt;
            if (flashTimer > 0f) return;
            flashTimer = .16f;
            flash = !flash;
            parts.red.sharedMaterial = CarModel.LightMat(CarModel.RedOn, CarModel.RedOff, flash);
            parts.blue.sharedMaterial = CarModel.LightMat(CarModel.BlueOn, CarModel.BlueOff, !flash);
            // the siren lights up the road around the car: faint by day, strong at night
            if (!halo)
                halo = Prims.SoftFlat(parts.model, new Vector3(0f, .06f, 0f), Vector2.one * 13f, HaloMat(true)).GetComponent<Renderer>();
            halo.sharedMaterial = HaloMat(flash);
            halo.transform.localPosition = new Vector3(flash ? -1.2f : 1.2f, .06f, 0f);
        }

        static Material HaloMat(bool red)
        {
            var kind = Weather.Current;
            float k = kind == WeatherKind.Night ? 2.2f : kind == WeatherKind.Rain ? 1.1f : .5f;
            var c = (red ? HaloRed : HaloBlue) * k;
            c.a = .6f;
            return Prims.SoftMat(c, Prims.SoftShape.Disc, true);
        }

        void Apply()
        {
            transform.position = CityGrid.ToWorld(pos);
            transform.rotation = CityGrid.Rotation(heading);
        }
    }
}
