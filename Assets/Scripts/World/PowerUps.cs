using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>Nitro and Ram are only timers now (BOOST and the HUD); the road has Cell and Magnet pick-ups.</summary>
    public enum PowerKind { Nitro, Ram, Magnet, Cell }

    /// <summary>
    /// Glowing pick-ups on the road: a power cell (fills the power bar by PowerBar.CellFill) and the magnet (pulls
    /// coins in for a few seconds). Until 0.2.8 there were nitro and ram pick-ups too, which did the same as the
    /// power bar's BOOST and SMASH; they became the power cell, so there is one way to each power.
    /// </summary>
    public class PowerUps : MonoBehaviour
    {
        public static readonly Color NitroColor = Prims.Hex("#38d6ff");
        public static readonly Color RamColor = Prims.Hex("#ff7a2e");
        public static readonly Color ShockColor = Prims.Hex("#4dff9a"); // the turbo taxi's shockwave
        public static readonly Color MagnetColor = Prims.Hex("#c77dff");
        public static readonly Color CellColor = Prims.Hex("#ffd23f"); // the power bar's gold

        public static Color ColorOf(PowerKind k) => k == PowerKind.Nitro ? NitroColor : k == PowerKind.Ram ? RamColor : k == PowerKind.Cell ? CellColor : MagnetColor;

        class Item { public Transform t, spin; public PowerKind kind; public Vector2 pos; }
        readonly List<Item> items = new List<Item>();

        /// <summary>Keeps a few pick-ups near the player. Returns the kind picked up this frame, if any.</summary>
        public PowerKind? Tick(Vector2 player)
        {
            PowerKind? got = null;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                float d = Vector2.Distance(it.pos, player);
                if (d < Cfg.PowerUpPickupDistance) got = it.kind;
                if (d < Cfg.PowerUpPickupDistance || d > 110f)
                {
                    Prims.Recycle(it.t.gameObject);
                    items.RemoveAt(i);
                }
            }
            while (items.Count < Cfg.PowerUpsOnMap) Add(CityGrid.RandomRoadPoint(player, 35f, 90f));

            float bob = Mathf.Sin(Time.time * 3f) * .25f;
            foreach (var it in items)
            {
                it.spin.localRotation = Quaternion.Euler(0f, Time.time * 140f, 0f);
                it.spin.localPosition = new Vector3(0f, 1.6f + bob, 0f);
            }
            return got;
        }

        void Add(Vector2 p)
        {
            var kind = Random.value < Cfg.CellShare ? PowerKind.Cell : PowerKind.Magnet;
            var c = ColorOf(kind);
            var root = new GameObject("Power-up " + kind).transform;
            root.SetParent(transform, false);
            root.position = CityGrid.ToWorld(p);
            var bright = new Color(c.r * 1.6f, c.g * 1.6f, c.b * 1.6f, .9f);
            Prims.SoftFlat(root, new Vector3(0f, .07f, 0f), Vector2.one * 9f, Prims.SoftMat(bright, Prims.SoftShape.Disc, true)); // light on the road
            Prims.SoftFlat(root, new Vector3(0f, .1f, 0f), Vector2.one * 4.6f, Prims.SoftMat(bright, Prims.SoftShape.Ring, false));
            var spin = new GameObject("Spin").transform;
            spin.SetParent(root, false);
            switch (kind)
            {
                case PowerKind.Cell: // a battery: a gold cell with a light cap
                    Prims.GlowBox(spin, Vector3.zero, new Vector3(.8f, .7f, .8f), c, 2.4f, PrimitiveType.Cylinder);
                    Prims.Box(spin, new Vector3(0f, .78f, 0f), new Vector3(.36f, .16f, .36f), Prims.Hex("#fff6d0"), PrimitiveType.Cylinder);
                    break;
                default: // a horseshoe magnet
                    Prims.GlowBox(spin, new Vector3(-.4f, 0f, 0f), new Vector3(.32f, 1.2f, .32f), c, 2.2f);
                    Prims.GlowBox(spin, new Vector3(.4f, 0f, 0f), new Vector3(.32f, 1.2f, .32f), c, 2.2f);
                    Prims.GlowBox(spin, new Vector3(0f, -.55f, 0f), new Vector3(1.12f, .32f, .32f), c, 2.2f);
                    Prims.Box(spin, new Vector3(-.4f, .7f, 0f), new Vector3(.34f, .25f, .34f), Prims.Hex("#eef0f3"));
                    Prims.Box(spin, new Vector3(.4f, .7f, 0f), new Vector3(.34f, .25f, .34f), Prims.Hex("#eef0f3"));
                    break;
            }
            items.Add(new Item { t = root, spin = spin, kind = kind, pos = p });
        }

        public void Clear()
        {
            foreach (var it in items) Prims.Recycle(it.t.gameObject);
            items.Clear();
        }
    }
}
