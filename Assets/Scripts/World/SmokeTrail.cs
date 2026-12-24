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
        class Puff { public Vector2 pos; public float age; }

        readonly List<Puff> puffs = new List<Puff>();

        public void Drop(Vector2 pos)
        {
            Effects.Cloud(CityGrid.ToWorld(pos, 1.6f), Random.Range(6f, 7.6f), Smoke.PuffSeconds); // the look; the rest is the rules
            puffs.Add(new Puff { pos = pos });
        }

        public void Tick(float dt)
        {
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.age += dt;
                if (p.age >= Smoke.PuffSeconds) puffs.RemoveAt(i);
            }
        }

        public bool Inside(Vector2 p)
        {
            foreach (var puff in puffs)
                if (puff.age < Smoke.PuffSeconds * .85f && (puff.pos - p).sqrMagnitude < Smoke.PuffRadius * Smoke.PuffRadius) return true;
            return false;
        }

        public void Clear() => puffs.Clear();
    }
}
