using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// Ramps on the road in front of some roadblocks (see Core/Jump.cs). A yellow-and-black wedge with glowing
    /// arrows; the game checks Over() each frame and decides whether the player takes off.
    /// </summary>
    public class Ramps : MonoBehaviour
    {
        class Ramp { public Transform t; public Vector2 pos, axis; }

        static readonly Color Deck = Prims.Hex("#8a6424"), Stripe = Prims.Hex("#1d1f24"), Glow = Prims.Hex("#ffd166");
        const float HalfLength = 2.4f, HalfWidth = 2.2f;

        readonly List<Ramp> ramps = new List<Ramp>();

        /// <summary>Puts a ramp at 'pos', rising in the direction 'axis'.</summary>
        public void Place(Vector2 pos, Vector2 axis)
        {
            var root = new GameObject("Ramp").transform;
            root.SetParent(transform, false);
            root.position = CityGrid.ToWorld(pos);
            root.rotation = CityGrid.Rotation(Mathf.Atan2(axis.y, axis.x)); // local +Z along the road
            const float tilt = 14f;
            float rise = HalfLength * Mathf.Sin(tilt * Mathf.Deg2Rad);
            var deck = Prims.Box(root, new Vector3(0f, rise + .05f, 0f), new Vector3(HalfWidth * 2f, .2f, HalfLength * 2f), Deck);
            deck.transform.localRotation = Quaternion.Euler(-tilt, 0f, 0f);
            for (int i = -1; i <= 1; i += 2) // dark side walls
            {
                var side = Prims.Box(root, new Vector3(i * (HalfWidth + .05f), rise * .6f, 0f), new Vector3(.18f, rise * 1.2f, HalfLength * 2f), Stripe);
                side.transform.localRotation = Quaternion.Euler(-tilt, 0f, 0f);
            }
            for (int k = 0; k < 3; k++) // glowing chevrons up the deck
            {
                float z = -1.4f + k * 1.3f;
                float y = rise + .18f + z * Mathf.Tan(tilt * Mathf.Deg2Rad);
                foreach (int s in new[] { -1, 1 })
                {
                    var c = Prims.GlowBox(root, new Vector3(s * .45f, y, z), new Vector3(1.1f, .04f, .22f), Glow, 1.1f);
                    c.transform.localRotation = Quaternion.Euler(-tilt, s * -35f, 0f);
                }
            }
            ramps.Add(new Ramp { t = root, pos = pos, axis = axis });
        }

        /// <summary>True if 'p' is on a ramp; 'axis' is that ramp's direction.</summary>
        public bool Over(Vector2 p, out Vector2 axis)
        {
            foreach (var r in ramps)
            {
                var d = p - r.pos;
                if (Mathf.Abs(Vector2.Dot(d, r.axis)) > HalfLength || Mathf.Abs(Vector2.Dot(d, new Vector2(-r.axis.y, r.axis.x))) > HalfWidth) continue;
                axis = r.axis;
                return true;
            }
            axis = Vector2.zero;
            return false;
        }

        public void Tick(Vector2 player)
        {
            for (int i = ramps.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(ramps[i].pos, player) < 120f) continue;
                Prims.Recycle(ramps[i].t.gameObject);
                ramps.RemoveAt(i);
            }
        }

        public void Clear()
        {
            foreach (var r in ramps) Prims.Recycle(r.t.gameObject);
            ramps.Clear();
        }
    }
}
