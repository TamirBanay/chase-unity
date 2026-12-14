using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>Tyre marks on the road, and puffs of smoke or flame. Everything here is reused, never destroyed.</summary>
    public class Effects : MonoBehaviour
    {
        static Effects I;

        static readonly Color Rubber = Prims.Hex("#1d1f24");
        static readonly Color SmokeColor = Prims.Hex("#7c838d");
        static readonly Color DarkSmoke = Prims.Hex("#3c4048");
        static readonly Color Flame = Prims.Hex("#ff8a2b");
        static readonly Color FlameHot = Prims.Hex("#ffd04d");

        const int MaxMarks = 260;
        readonly Transform[] marks = new Transform[MaxMarks];
        int nextMark;
        float markTimer;

        class Puff
        {
            public Transform t;
            public Vector3 vel;
            public float life, maxLife, size, grow;
        }
        readonly List<Puff> live = new List<Puff>();
        readonly Stack<Puff> spare = new Stack<Puff>();

        class Emitter { public Vector3 at; public float time; }
        readonly List<Emitter> burning = new List<Emitter>();

        public static void Create() => I = new GameObject("Effects").AddComponent<Effects>();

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
                    m = Prims.Box(I.transform, Vector3.zero, new Vector3(.32f, .01f, .7f), Rubber).transform;
                    m.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    I.marks[I.nextMark] = m;
                }
                m.position = CityGrid.ToWorld(p, .035f);
                m.rotation = CityGrid.Rotation(heading);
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
                    Random.Range(.7f, 1.1f), Random.Range(.6f, 1f), 1.8f, dark ? DarkSmoke : SmokeColor, 0f);
        }

        /// <summary>A short burst of flame out of the exhaust (nitro).</summary>
        public static void Exhaust(Vector2 pos, float heading)
        {
            if (!I) return;
            var dir = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
            var p = CityGrid.ToWorld(pos - dir * 1.6f, .55f);
            var back = -CityGrid.ToWorld(dir) * Random.Range(4f, 8f);
            bool hot = Random.value < .5f;
            I.Spawn(p, back + Vector3.up * .5f, Random.Range(.18f, .3f), Random.Range(.35f, .55f), -1f,
                    hot ? FlameHot : Flame, hot ? 4f : 3f);
        }

        void Spawn(Vector3 at, Vector3 vel, float life, float size, float grow, Color color, float glow)
        {
            var p = spare.Count > 0 ? spare.Pop() : new Puff();
            p.t = glow > 0f ? Prims.GlowBox(transform, at, Vector3.one * size, color, glow).transform
                            : Prims.Box(transform, at, Vector3.one * size, color).transform;
            p.t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.t.rotation = Random.rotation;
            p.vel = vel; p.life = p.maxLife = life; p.size = size; p.grow = grow;
            live.Add(p);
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

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.life -= dt;
                if (p.life <= 0f)
                {
                    Prims.Recycle(p.t.gameObject);
                    live.RemoveAt(i);
                    spare.Push(p);
                    continue;
                }
                float age = 1f - p.life / p.maxLife;
                p.vel *= 1f - 1.5f * dt;
                p.t.position += p.vel * dt;
                // grow, then shrink away (opaque shapes cannot fade)
                float s = p.size * (1f + p.grow * age) * Mathf.Min(1f, (1f - age) * 3f);
                p.t.localScale = Vector3.one * Mathf.Max(.01f, s);
            }
        }

        public static void Clear()
        {
            if (!I) return;
            I.burning.Clear();
            foreach (var m in I.marks) if (m) m.position = new Vector3(0f, -50f, 0f);
        }
    }
}
