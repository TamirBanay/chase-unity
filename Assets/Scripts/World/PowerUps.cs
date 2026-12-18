using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    public enum PowerKind { Nitro, Ram, Magnet }

    /// <summary>
    /// Glowing pick-ups on the road: nitro (speed), ram (a few seconds of ramming: every police car you touch is
    /// wrecked and pays, and nothing hurts you; it was the shield before 0.2.2), magnet (pulls coins in).
    /// The first pick-up of every run is a ram, so new players find out they can fight back.
    /// </summary>
    public class PowerUps : MonoBehaviour
    {
        public static readonly Color NitroColor = Prims.Hex("#38d6ff");
        public static readonly Color RamColor = Prims.Hex("#ff7a2e");
        public static readonly Color ShockColor = Prims.Hex("#4dff9a"); // the turbo taxi's shockwave
        public static readonly Color MagnetColor = Prims.Hex("#c77dff");

        public static Color ColorOf(PowerKind k) => k == PowerKind.Nitro ? NitroColor : k == PowerKind.Ram ? RamColor : MagnetColor;

        class Item { public Transform t, spin; public PowerKind kind; public Vector2 pos; }
        readonly List<Item> items = new List<Item>();
        bool firstIsRam = true; // the next pick-up placed is a ram (set again at the start of every run)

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
            var kind = firstIsRam ? PowerKind.Ram : (PowerKind)Random.Range(0, 3);
            firstIsRam = false;
            var c = ColorOf(kind);
            var root = new GameObject("Power-up " + kind).transform;
            root.SetParent(transform, false);
            root.position = CityGrid.ToWorld(p);
            Prims.GlowBox(root, new Vector3(0f, .06f, 0f), new Vector3(3.2f, .04f, 3.2f), c, .9f, PrimitiveType.Cylinder); // glow on the road
            var spin = new GameObject("Spin").transform;
            spin.SetParent(root, false);
            switch (kind)
            {
                case PowerKind.Nitro: // a canister
                    Prims.GlowBox(spin, Vector3.zero, new Vector3(.9f, .7f, .9f), c, 2.4f, PrimitiveType.Cylinder);
                    Prims.Box(spin, new Vector3(0f, .8f, 0f), new Vector3(.4f, .2f, .4f), Prims.Hex("#d8e2ea"), PrimitiveType.Cylinder);
                    break;
                case PowerKind.Ram: // a gem
                    Prims.GlowBox(spin, Vector3.zero, new Vector3(1.1f, 1.1f, 1.1f), c, 2.2f).transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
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
            firstIsRam = true;
        }
    }
}
