using UnityEngine;

namespace Chase
{
    /// <summary>Rolls a car's wheels by how far it moved, and points the front ones where it is turning.</summary>
    public class Wheels : MonoBehaviour
    {
        readonly Transform[] wheels = new Transform[4]; // front left, front right, rear left, rear right
        float radius, rolled, steer, lastYaw;
        Vector3 last;

        public void Init()
        {
            string[] names = { "WheelFL", "WheelFR", "WheelRL", "WheelRR" };
            for (int i = 0; i < 4; i++) wheels[i] = transform.Find(names[i]);
            radius = Mathf.Max(.05f, wheels[0].localPosition.y); // it stands on y = 0
        }

        void OnEnable() { last = transform.position; lastYaw = transform.eulerAngles.y; }

        void LateUpdate()
        {
            if (!wheels[0] || Time.deltaTime <= 0f) return;
            float moved = Vector3.Dot(transform.position - last, transform.forward), yaw = transform.eulerAngles.y;
            float turning = Mathf.DeltaAngle(lastYaw, yaw) / Time.deltaTime;
            last = transform.position; lastYaw = yaw;
            if (Mathf.Abs(moved) > 5f) return; // it was moved, not driven
            rolled = Mathf.Repeat(rolled + moved / (radius * transform.lossyScale.y) * Mathf.Rad2Deg, 360f);
            steer = Mathf.Lerp(steer, Mathf.Clamp(turning * .22f, -28f, 28f), 1f - Mathf.Exp(-12f * Time.deltaTime));
            var roll = Quaternion.Euler(rolled, 0f, 0f);
            for (int i = 0; i < 4; i++) wheels[i].localRotation = i < 2 ? Quaternion.Euler(0f, steer, 0f) * roll : roll;
        }
    }
}
