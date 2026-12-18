using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// The smoke screen's trail (see Core/Smoke.cs): grey puffs the car leaves behind. Each puff swells, drifts
    /// up and fades away over Smoke.PuffSeconds. The game asks Inside() for each police car.
    /// </summary>
    public class SmokeTrail : MonoBehaviour
    {
        class Puff { public Transform t; public Vector2 pos; public float age, size; }

        static readonly Color Grey = Prims.Hex("#b4bac3");
        readonly List<Puff> puffs = new List<Puff>();

        public void Drop(Vector2 pos)
        {
            var g = Prims.Box(transform, CityGrid.ToWorld(pos, 1.2f), Vector3.one * 2f, Grey, PrimitiveType.Sphere);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            puffs.Add(new Puff { t = g.transform, pos = pos, size = Random.Range(5.2f, 6.8f) });
        }

        public void Tick(float dt)
        {
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.age += dt;
                float k = p.age / Smoke.PuffSeconds;
                if (k >= 1f) { Prims.Recycle(p.t.gameObject); puffs.RemoveAt(i); continue; }
                float s = Mathf.Lerp(2f, p.size, Mathf.Min(1f, k * 4f)) * (k > .8f ? (1f - k) / .2f : 1f);
                p.t.localScale = new Vector3(s, s * .7f, s);
                p.t.position = CityGrid.ToWorld(p.pos, 1.2f + k * 1.5f);
            }
        }

        public bool Inside(Vector2 p)
        {
            foreach (var puff in puffs)
                if (puff.age < Smoke.PuffSeconds * .85f && (puff.pos - p).sqrMagnitude < Smoke.PuffRadius * Smoke.PuffRadius) return true;
            return false;
        }

        public void Clear()
        {
            foreach (var p in puffs) Prims.Recycle(p.t.gameObject);
            puffs.Clear();
        }
    }
}
