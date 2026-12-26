using UnityEngine;

namespace Chase
{
    /// <summary>
    /// A police helicopter that circles over the player and sweeps a searchlight across the street.
    /// While the light is on the player, every police car drives faster.
    /// It is slower than the player, so driving hard shakes it off for a while.
    /// </summary>
    public class Helicopter : MonoBehaviour
    {
        static readonly Color Body = Prims.Hex("#203252");
        static readonly Color Stripe = Prims.Hex("#eef0f3");
        static readonly Color Dark = Prims.Hex("#15181d");
        static readonly Color Beam = Prims.Hex("#fff3c4");

        const float Altitude = 16f, LightRadius = 5f, Speed = 21f;

        Vector2 pos, beamAt, vel;
        Transform model, rotor, tailRotor, spot;
        float orbit;

        public bool Spotting { get; private set; }

        public void Init(Vector2 start)
        {
            pos = start; beamAt = start;
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            Prims.Box(model, Vector3.zero, new Vector3(2.2f, 1.6f, 3.6f), Body);
            Prims.Box(model, new Vector3(0f, -.1f, 1.5f), new Vector3(1.8f, 1f, 1.2f), Prims.Hex("#1c2836")); // cockpit glass
            Prims.Box(model, new Vector3(0f, .1f, -.2f), new Vector3(2.24f, .3f, 2.6f), Stripe);
            Prims.Box(model, new Vector3(0f, .2f, -3.6f), new Vector3(.4f, .4f, 4f), Body);                   // tail boom
            Prims.Box(model, new Vector3(0f, .8f, -5.4f), new Vector3(.15f, 1.4f, .8f), Body);                // fin
            foreach (var x in new[] { -.9f, .9f }) Prims.Box(model, new Vector3(x, -1.1f, 0f), new Vector3(.15f, .12f, 3.4f), Dark); // skids
            Prims.Box(model, new Vector3(0f, 1f, 0f), new Vector3(.3f, .4f, .3f), Dark);
            rotor = Prims.Box(model, new Vector3(0f, 1.25f, 0f), new Vector3(9f, .06f, .4f), Dark).transform;
            tailRotor = Prims.Box(model, new Vector3(.25f, .8f, -5.4f), new Vector3(.06f, 2f, .25f), Dark).transform;
            Prims.GlowBox(model, new Vector3(0f, -.8f, 1.6f), new Vector3(.5f, .3f, .5f), Beam, 3f);
            Prims.GlowBox(model, new Vector3(0f, .9f, -5.85f), new Vector3(.2f, .2f, .2f), CarModel.RedOn, 4f);

            spot = Prims.SoftFlat(null, Vector3.zero, Vector2.one * LightRadius * 2f,
                                  Prims.SoftMat(new Color(Beam.r, Beam.g, Beam.b, .5f), Prims.SoftShape.Box, true)).transform;
            spot.SetParent(transform.parent, true);
            Apply(0f);
        }

        public void Tick(float dt, PlayerCar player)
        {
            // fly toward a point that circles the player, so the light wanders on and off them
            orbit += dt * .7f;
            var aim = player.pos + player.Dir * 6f + new Vector2(Mathf.Cos(orbit), Mathf.Sin(orbit)) * 7f;
            var want = Vector2.ClampMagnitude(aim - pos, 1f) * Speed;
            if ((aim - pos).magnitude > 1f) want = (aim - pos).normalized * Speed;
            vel = Vector2.Lerp(vel, want, 1f - Mathf.Exp(-2f * dt));
            pos += vel * dt;

            // the light trails a little behind the helicopter and swings slowly
            var lightAim = pos + new Vector2(Mathf.Sin(orbit * 1.7f), Mathf.Cos(orbit * 1.3f)) * 3f;
            beamAt = Vector2.Lerp(beamAt, lightAim, 1f - Mathf.Exp(-3f * dt));
            Spotting = Vector2.Distance(beamAt, player.pos) < LightRadius;
            Apply(dt);
        }

        void Apply(float dt)
        {
            transform.position = CityGrid.ToWorld(pos, Altitude);
            if (vel.sqrMagnitude > 1f)
            {
                float heading = Mathf.Atan2(vel.y, vel.x);
                var tilt = Quaternion.Euler(Mathf.Clamp(vel.magnitude, 0f, 20f) * .6f, 0f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, CityGrid.Rotation(heading) * tilt, 1f - Mathf.Exp(-3f * dt));
            }
            rotor.Rotate(0f, 1500f * dt, 0f, Space.Self);
            tailRotor.Rotate(1800f * dt, 0f, 0f, Space.Self);
            spot.position = CityGrid.ToWorld(beamAt, .25f);
            float pulse = Spotting ? 1.1f : 1f;
            spot.localScale = new Vector3(LightRadius * 2f * pulse, LightRadius * 2f * pulse, 1f);
        }

        void OnDestroy()
        {
            if (spot) Prims.Recycle(spot.gameObject);
        }
    }
}
