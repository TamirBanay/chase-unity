using UnityEngine;

namespace Chase
{
    /// <summary>A tilted top-down camera that follows the player and looks a little ahead.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public PlayerCar target;
        public CityBuilder city;
        public float halfView = 16f; // how many units you see on each side of the car (close enough to see the models)

        static readonly Vector3 LookDir = new Vector3(0f, -1f, .62f); // about 58 degrees down: buildings show their fronts
        Camera cam;
        float shake, punch, fovBoost;
        const float BaseFov = 45f;

        void Awake() => cam = GetComponent<Camera>();

        public void Shake(float amount) => shake = Mathf.Min(1f, shake + amount);

        /// <summary>A quick zoom-in that springs back: makes a crash land harder.</summary>
        public void Punch(float amount) => punch = Mathf.Min(1f, punch + amount);

        public void Snap() => transform.position = Desired(out _);

        Vector3 Desired(out float height)
        {
            // Pull the camera higher on a narrow (portrait) screen so the width you see stays the same.
            height = halfView * (1f - .1f * punch) / Mathf.Tan(BaseFov * .5f * Mathf.Deg2Rad) / Mathf.Min(1f, cam.aspect);
            var focus = CityGrid.ToWorld(target.pos + target.Dir * 4f);
            var dir = LookDir.normalized;
            float distance = height / -dir.y; // back off along the view direction until we are 'height' above the street
            return focus - dir * distance;
        }

        void LateUpdate()
        {
            if (!target) return;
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
