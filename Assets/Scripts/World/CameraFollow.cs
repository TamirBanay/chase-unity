using UnityEngine;

namespace Chase
{
    /// <summary>
    /// The camera behind the player's car, at street level. The old view from above is still here (CameraView.Above),
    /// to compare the two.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public PlayerCar target;
        public CityBuilder city;
        public float halfView = 16f; // how many units you see on each side of the car (close enough to see the models)
        public float viewScale = 1f; // set by the game: pulls back as the wanted level rises (Pursuit.ViewScale)
        float scale = 1f;            // eases toward viewScale

        /// <summary>From above, behind the car, or from the driver's seat (Editor/LookShot can show each).</summary>
        public enum CameraView { Above, Chase, Driver }
        public static CameraView View = CameraView.Chase;
        public static bool StreetLevel => View != CameraView.Above;
        float yaw = Mathf.PI / 2f;
        float trail = ChaseDistance; // how far behind the car it is now: closer when a wall is in the way
        const float ChaseDistance = 7.4f;

        static readonly Vector3 LookDir = new Vector3(0f, -1f, .62f); // about 58 degrees down: buildings show their fronts
        Camera cam;
        float shake, punch, fovBoost;
        const float BaseFov = 45f;

        void Awake() => cam = GetComponent<Camera>();

        public void Shake(float amount) => shake = Mathf.Min(1f, shake + amount);

        /// <summary>A quick zoom-in that springs back: makes a crash land harder.</summary>
        public void Punch(float amount) => punch = Mathf.Min(1f, punch + amount);

        public void Snap()
        {
            ResetView();
            if (!StreetLevel) { transform.position = Desired(out _); return; }
            Street(0f);
        }

        /// <summary>A new run starts close in, without the last chase's pull-back.</summary>
        public void ResetView()
        {
            scale = viewScale = 1f;
            if (target) yaw = target.heading;
            trail = ChaseDistance;
        }

        void Street(float dt)
        {
            bool driver = View == CameraView.Driver;
            // turns a little after the car, so you see it lean into a corner
            yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, target.heading * Mathf.Rad2Deg, 1f - Mathf.Exp(-(driver ? 14f : 8f) * dt)) * Mathf.Deg2Rad;
            var flat = new Vector2(Mathf.Cos(yaw), Mathf.Sin(yaw));
            var dir = new Vector3(flat.x, 0f, flat.y);
            var car = CityGrid.ToWorld(target.pos);
            scale = Mathf.MoveTowards(scale, viewScale, .08f * dt);

            // never inside a building: come closer at once, move back out slowly
            float want = ChaseDistance * scale;
            float free = CityGrid.FreeDistance(target.pos, -flat, want, .7f);
            trail = free < trail ? free : Mathf.MoveTowards(trail, free, 9f * dt);
            float near = 1f - trail / want; // against a wall it rises to look over the car

            transform.position = driver ? car + dir * .15f + Vector3.up * 1.12f
                                        : car - dir * trail * (1f - .12f * punch) + Vector3.up * (3.3f + 2.2f * near);
            var look = car + dir * (driver ? 20f : 6.5f) + Vector3.up * (driver ? .6f : .1f);
            transform.rotation = Quaternion.LookRotation(look - transform.position);
            punch = Mathf.Max(0f, punch - dt * 3f);

            // speed and nitro widen the view: a feeling of speed
            float fast = Mathf.Clamp01(target.speed / 30f) * 6f + (target.nitro > 0f ? 12f : 0f);
            fovBoost = Mathf.Lerp(fovBoost, fast, 1f - Mathf.Exp(-4f * dt));
            cam.fieldOfView = (driver ? 60f : 54f) + fovBoost;
            cam.nearClipPlane = .2f;

            if (shake > 0f)
            {
                transform.position += Random.insideUnitSphere * shake * .35f; // much closer to the car than from above
                shake = Mathf.Max(0f, shake - dt * 2.5f);
            }
            if (city) city.radius = 6; // the haze hides what is further
        }

        Vector3 Desired(out float height)
        {
            // Pull the camera higher on a narrow (portrait) screen so the width you see stays the same.
            height = halfView * scale * (1f - .1f * punch) / Mathf.Tan(BaseFov * .5f * Mathf.Deg2Rad) / Mathf.Min(1f, cam.aspect);
            var focus = CityGrid.ToWorld(target.pos + target.Dir * 4f);
            var dir = LookDir.normalized;
            float distance = height / -dir.y; // back off along the view direction until we are 'height' above the street
            return focus - dir * distance;
        }

        void LateUpdate()
        {
            if (!target) return;
            // leaves in front of the car dissolve (Shaders/ChaseWorld)
            var at = CityGrid.ToWorld(target.pos) + Vector3.up * .7f;
            Shader.SetGlobalVector("_ChaseCar", new Vector4(at.x, at.y, at.z, View == CameraView.Chase ? 1f : 0f));
            if (View != CameraView.Above) { Street(Time.unscaledDeltaTime); return; }
            scale = Mathf.MoveTowards(scale, viewScale, .08f * Time.unscaledDeltaTime); // a slow, unnoticed pull back
            var want = Desired(out float height);
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            transform.rotation = Quaternion.LookRotation(LookDir);
            punch = Mathf.Max(0f, punch - Time.unscaledDeltaTime * 3f);

            // nitro widens the view a little: a feeling of speed
            fovBoost = Mathf.Lerp(fovBoost, target.nitro > 0f ? 9f : 0f, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            cam.fieldOfView = BaseFov + fovBoost;

            if (shake > 0f)
            {
                transform.position += Random.insideUnitSphere * shake * .8f;
                shake = Mathf.Max(0f, shake - Time.unscaledDeltaTime * 2.5f);
            }

            if (city) city.radius = Mathf.CeilToInt(height * 1.1f / Cfg.Cell) + 2; // the tilted view reaches further up the screen
        }
    }
}
