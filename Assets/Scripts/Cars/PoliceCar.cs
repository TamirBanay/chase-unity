using UnityEngine;

namespace Chase
{
    /// <summary>
    /// A police car. Far away it drives from intersection to intersection toward the player;
    /// close by, or on the same road, it goes straight for them.
    /// Hitting a wall too fast makes it crash.
    /// </summary>
    public class PoliceCar : MonoBehaviour
    {
        public Vector2 pos;
        public float heading, speed, maxSpeed, turn;
        public bool dead;

        bool hasTarget;
        Vector2 target;
        CarParts parts;
        float flashTimer;
        bool flash;

        public Vector2 Dir => new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));

        public void Init(Vector2 p, float facing, float max, float turnRate)
        {
            pos = p; heading = facing; maxSpeed = max; turn = turnRate; speed = 12f;
            parts = CarModel.Build(transform, Color.white, true);
            Apply();
        }

        /// <returns>true if the car crashed into a building this frame</returns>
        public bool Tick(float dt, PlayerCar player)
        {
            const float C = Cfg.Cell, R = Cfg.Road;
            Vector2 aim;
            var toPlayer = player.pos - pos;
            float dist = toPlayer.magnitude;
            bool sameRoad = Mathf.Abs(toPlayer.x) < R * .8f || Mathf.Abs(toPlayer.y) < R * .8f;

            if (dist < 11f || (dist < 32f && sameRoad))
            {
                aim = player.pos + player.Dir * player.speed * .25f; // aim a little ahead of the player
                hasTarget = false;
            }
            else
            {
                if (!hasTarget) { target = CityGrid.Snap(pos); hasTarget = true; }
                else if ((target - pos).magnitude < 4.5f)
                {
                    int ti = Mathf.RoundToInt(target.x / C), tj = Mathf.RoundToInt(target.y / C);
                    int di = Mathf.RoundToInt(player.pos.x / C) - ti, dj = Mathf.RoundToInt(player.pos.y / C) - tj;
                    if (di == 0 && dj == 0) target = player.pos;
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
            float wantSpeed = Mathf.Abs(da) > .5f ? maxSpeed * .5f : maxSpeed; // brake for corners
            speed = Mathf.MoveTowards(speed, wantSpeed, Cfg.CopAccel * dt);
            pos += Dir * speed * dt;

            bool crashed = false;
            if (CityGrid.Collide(ref pos, Cfg.CarRadius, heading, out var n))
            {
                float into = -Vector2.Dot(Dir, n);
                if (into > .5f && speed > Cfg.CopCrashSpeed) crashed = true;
                else if (into > 0f) speed *= 1f - .6f * into;
            }

            flashTimer -= dt;
            if (flashTimer <= 0f)
            {
                flashTimer = .16f;
                flash = !flash;
                parts.red.sharedMaterial = CarModel.LightMat(CarModel.RedOn, CarModel.RedOff, flash);
                parts.blue.sharedMaterial = CarModel.LightMat(CarModel.BlueOn, CarModel.BlueOff, !flash);
            }

            Apply();
            return crashed;
        }

        void Apply()
        {
            transform.position = CityGrid.ToWorld(pos);
            transform.rotation = CityGrid.Rotation(heading);
        }
    }
}
