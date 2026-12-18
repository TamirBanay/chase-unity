using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// Police spike strips laid across the road ahead. Driving over one costs a life and most of your speed
    /// (the ram power-up protects you). Police cars that run over one crash. A strip that took your tyres is gone.
    /// </summary>
    public class Spikes : MonoBehaviour
    {
        class Strip { public Transform t; public Vector2 pos, axis; }

        static readonly Color Base = Prims.Hex("#22252b"), Metal = Prims.Hex("#b9c0ca"), Warn = Prims.Hex("#ff4d57");
        const float HalfDepth = .9f; // along the road

        readonly List<Strip> strips = new List<Strip>();

        /// <summary>Lays a strip across the road at 'pos'; 'axis' is the road's direction.</summary>
        public void Place(Vector2 pos, Vector2 axis)
        {
            var root = new GameObject("Spike strip").transform;
            root.SetParent(transform, false);
            root.position = CityGrid.ToWorld(pos);
            root.rotation = CityGrid.Rotation(Mathf.Atan2(axis.y, axis.x)); // local +Z along the road, X across it
            float w = Cfg.Road * 2f;
            Prims.Box(root, new Vector3(0f, .05f, 0f), new Vector3(w, .08f, 1f), Base);
            Prims.GlowBox(root, new Vector3(0f, .07f, .55f), new Vector3(w, .03f, .12f), Warn, 1.4f);
            Prims.GlowBox(root, new Vector3(0f, .07f, -.55f), new Vector3(w, .03f, .12f), Warn, 1.4f);
            for (float x = -w / 2f + .4f; x < w / 2f; x += .55f)
                Prims.Box(root, new Vector3(x, .22f, 0f), new Vector3(.2f, .3f, .2f), Metal).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            strips.Add(new Strip { t = root, pos = pos, axis = axis });
        }

        /// <summary>True if a point is on a strip. With 'remove', that strip is taken away.</summary>
        public bool Hit(Vector2 p, float radius, bool remove)
        {
            for (int i = 0; i < strips.Count; i++)
            {
                var s = strips[i];
                var d = p - s.pos;
                float along = Mathf.Abs(Vector2.Dot(d, s.axis)), across = Mathf.Abs(Vector2.Dot(d, new Vector2(-s.axis.y, s.axis.x)));
                if (along > HalfDepth + radius * .5f || across > Cfg.Road) continue;
                if (remove)
                {
                    Prims.Recycle(s.t.gameObject);
                    strips.RemoveAt(i);
                }
                return true;
            }
            return false;
        }

        public void Tick(Vector2 player)
        {
            for (int i = strips.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(strips[i].pos, player) < 120f) continue;
                Prims.Recycle(strips[i].t.gameObject);
                strips.RemoveAt(i);
            }
        }

        public void Clear()
        {
            foreach (var s in strips) Prims.Recycle(s.t.gameObject);
            strips.Clear();
        }
    }
}
