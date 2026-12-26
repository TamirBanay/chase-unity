using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>Tyre marks on the road, and puffs of smoke or flame. The marks are reused and the puffs are particles, so nothing is created during a run.</summary>
    public class Effects : MonoBehaviour
    {
        static Effects I;

        static readonly Color Rubber = new Color(.03f, .03f, .04f, .6f);
        static readonly Color SmokeColor = new Color(.55f, .58f, .63f, .55f);
        static readonly Color DarkSmoke = new Color(.12f, .12f, .14f, .7f);
        static readonly Color CloudColor = new Color(.74f, .77f, .82f, .62f);
        static readonly Color Flame = Prims.Hex("#ff8a2b");
        static readonly Color FlameHot = Prims.Hex("#ffd04d");

        const int MaxMarks = 260;
        readonly Transform[] marks = new Transform[MaxMarks];
        int nextMark;
        float markTimer;

        ParticleSystem smoke, fire; // soft puffs that fade: smoke covers, fire adds light

        class Emitter { public Vector3 at; public float time; }
        readonly List<Emitter> burning = new List<Emitter>();

        public static void Create()
        {
            I = new GameObject("Effects").AddComponent<Effects>();
            I.smoke = I.Puffs("Smoke puffs", Prims.SoftShape.Puff, false);
            I.fire = I.Puffs("Fire puffs", Prims.SoftShape.Disc, true);
        }

        ParticleSystem Puffs(string name, Prims.SoftShape shape, bool adds)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            main.playOnAwake = false;
            var emission = ps.emission; emission.enabled = false; // only what Spawn asks for
            var shapeModule = ps.shape; shapeModule.enabled = false;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = 0f; drag.drag = 1.5f;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, adds ? new AnimationCurve(new Keyframe(0, .7f), new Keyframe(.25f, 1f), new Keyframe(1, .3f))
                                                                : new AnimationCurve(new Keyframe(0, .35f), new Keyframe(.3f, .75f), new Keyframe(1, 1f)));
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(adds ? 1f : .2f, 0f), new GradientAlphaKey(1f, .12f), new GradientAlphaKey(.7f, .55f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var mat = new Material(Prims.SoftMat(adds ? new Color(2.2f, 2.2f, 2.2f, 1f) : Color.white, shape, adds));
            mat.SetFloat("_Particle", 1f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>Lays rubber behind the rear wheels while the car turns hard.</summary>
        public static void Skid(Vector2 pos, float heading, bool on)
        {
            if (!I) return;
            I.markTimer -= Time.deltaTime;
            if (!on || I.markTimer > 0f) return;
            I.markTimer = .03f;
            var dir = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
            var side = new Vector2(-dir.y, dir.x);
            foreach (float s in new[] { -.8f, .8f })
            {
                var p = pos - dir * .95f + side * s;
                var m = I.marks[I.nextMark];
                if (m == null)
                {
                    m = Prims.SoftFlat(I.transform, Vector3.zero, new Vector2(.5f, 1.3f), Prims.SoftMat(Rubber, Prims.SoftShape.Box, false)).transform;
                    I.marks[I.nextMark] = m;
                }
                m.position = CityGrid.ToWorld(p, .035f);
                m.rotation = CityGrid.Rotation(heading) * Quaternion.Euler(90f, 0f, 0f);
                I.nextMark = (I.nextMark + 1) % MaxMarks;
            }
        }

        /// <summary>A wreck that smokes for a while.</summary>
        public static void Wreck(Vector3 at)
        {
            if (!I) return;
            I.burning.Add(new Emitter { at = at, time = 1.6f });
        }

        public static void Smoke(Vector3 at, bool dark = false)
        {
            if (!I) return;
            I.Spawn(at + new Vector3(Random.Range(-.4f, .4f), 0f, Random.Range(-.4f, .4f)),
                    new Vector3(Random.Range(-.6f, .6f), Random.Range(2.5f, 4f), Random.Range(-.6f, .6f)),
                    Random.Range(.9f, 1.5f), Random.Range(2.2f, 3.4f), dark ? DarkSmoke : SmokeColor, false);
        }

        /// <summary>A short burst of flame out of the exhaust (nitro).</summary>
        public static void Exhaust(Vector2 pos, float heading)
        {
            if (!I) return;
            var dir = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
            var p = CityGrid.ToWorld(pos - dir * 1.6f, .55f);
            var back = -CityGrid.ToWorld(dir) * Random.Range(4f, 8f);
            bool hot = Random.value < .5f;
            I.Spawn(p, back + Vector3.up * .5f, Random.Range(.18f, .32f), Random.Range(1f, 1.7f), hot ? FlameHot : Flame, true);
        }

        /// <summary>One puff of the smoke screen (see World/SmokeTrail.cs).</summary>
        public static void Cloud(Vector3 at, float size, float life)
        {
            if (!I) return;
            for (int i = 0; i < 2; i++)
                I.Spawn(at + new Vector3(Random.Range(-.8f, .8f), 0f, Random.Range(-.8f, .8f)), Vector3.up * .5f, life, size, CloudColor, false);
        }

        /// <summary>A fireball with a flash on the road and black smoke after it.</summary>
        public static void Blast(Vector3 at, float power = 1f)
        {
            if (!I) return;
            I.Spawn(at + Vector3.up * .5f, Vector3.zero, .22f, 15f * power, FlameHot, true);
            for (int i = 0; i < 9; i++)
                I.Spawn(at + Random.insideUnitSphere, Random.insideUnitSphere * 7f + Vector3.up * 3f, Random.Range(.35f, .7f), Random.Range(2.5f, 4.5f) * power,
                        i % 3 == 0 ? FlameHot : Flame, true);
            for (int i = 0; i < 5; i++)
                I.Spawn(at + Random.insideUnitSphere, Random.insideUnitSphere * 3f + Vector3.up * 4f, Random.Range(1f, 1.7f), Random.Range(3f, 4.8f) * power, DarkSmoke, false);
        }

        void Spawn(Vector3 at, Vector3 vel, float life, float size, Color color, bool burning)
        {
            var e = new ParticleSystem.EmitParams
            {
                position = at, velocity = vel, startLifetime = life, startSize = size, startColor = color, rotation = Random.Range(0f, 360f),
            };
            (burning ? fire : smoke).Emit(e, 1);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = burning.Count - 1; i >= 0; i--)
            {
                var e = burning[i];
                e.time -= dt;
                if (Random.value < dt * 14f) Smoke(e.at + Vector3.up, e.time > 1f);
                if (e.time <= 0f) burning.RemoveAt(i);
            }
        }

        public static void Clear()
        {
            if (!I) return;
            I.burning.Clear();
            I.smoke.Clear(); I.fire.Clear();
            foreach (var m in I.marks) if (m) m.position = new Vector3(0f, -50f, 0f);
        }
    }
}
