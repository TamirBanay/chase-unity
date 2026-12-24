using UnityEngine;

namespace Chase
{
    public enum HeistEvent { None, Grabbed, Delivered }

    /// <summary>
    /// Goals on the map, as tall glowing beams you drive through (the car never stops):
    /// a heist target (grab the loot), then a drop-off (deliver it), and a workshop that repairs the car.
    /// GameManager decides what each one pays or costs.
    /// </summary>
    public class Objectives : MonoBehaviour
    {
        public static readonly Color HeistColor = Prims.Hex("#ffc533");
        public static readonly Color DropColor = Prims.Hex("#4dff9a");
        public static readonly Color ShopColor = Prims.Hex("#3aa0ff");

        const float Reach = 3.6f;        // drive this close to a beam to use it
        const float FirstHeistDelay = 6f, NextHeistDelay = 4f;
        const float TooFar = 220f;       // a target left this far behind moves closer
        const float ShopTooFar = 170f;

        enum Stage { Waiting, Target, Carrying }
        Stage stage;
        float wait;
        Vector2 heistPos, dropPos, shopPos;
        Transform heistMark, dropMark, shopMark;
        bool atShop;

        /// <summary>Coins the player is carrying, paid on delivery.</summary>
        public int Loot { get; private set; }
        public bool Carrying => stage == Stage.Carrying;

        /// <summary>Where the current heist goal is (target or drop-off), if there is one.</summary>
        public Vector2? Goal => stage == Stage.Target ? heistPos : stage == Stage.Carrying ? dropPos : (Vector2?)null;
        public Color GoalColor => stage == Stage.Carrying ? DropColor : HeistColor;
        public Vector2 Shop => shopPos;

        /// <summary>The first-run tutorial: targets close by, so the first heist is a quick win.</summary>
        public bool Near { get; set; }

        /// <param name="holdFirst">wait for ShowHeistNow before placing the first heist (the tutorial teaches steering first)</param>
        public void Begin(Vector2 player, bool holdFirst = false)
        {
            Clear();
            stage = Stage.Waiting;
            wait = holdFirst ? float.MaxValue : FirstHeistDelay;
            PlaceShop(player);
        }

        /// <summary>Places the next heist target on the next tick, if none is up yet.</summary>
        public void ShowHeistNow()
        {
            if (stage == Stage.Waiting) wait = 0f;
        }

        Vector2 HeistSpot(Vector2 player) => Near ? CityGrid.RandomRoadPoint(player, 35f, 60f) : CityGrid.RandomRoadPoint(player, 90f, 140f);

        /// <param name="lootValue">what the loot is worth if grabbed this frame</param>
        public HeistEvent TickHeist(float dt, Vector2 player, int lootValue)
        {
            Spin(heistMark); Spin(dropMark); Spin(shopMark);
            switch (stage)
            {
                case Stage.Waiting:
                    if ((wait -= dt) > 0f) return HeistEvent.None;
                    heistPos = HeistSpot(player);
                    heistMark = Beam("Heist", heistPos, HeistColor);
                    stage = Stage.Target;
                    return HeistEvent.None;

                case Stage.Target:
                    float d = Vector2.Distance(player, heistPos);
                    if (d > TooFar)
                    {
                        heistPos = HeistSpot(player);
                        heistMark.position = CityGrid.ToWorld(heistPos);
                        return HeistEvent.None;
                    }
                    if (d > Reach) return HeistEvent.None;
                    Remove(ref heistMark);
                    Loot = lootValue;
                    dropPos = Near ? CityGrid.RandomRoadPoint(player, 55f, 90f) : CityGrid.RandomRoadPoint(player, 140f, 200f);
                    dropMark = Beam("Drop-off", dropPos, DropColor);
                    stage = Stage.Carrying;
                    return HeistEvent.Grabbed;

                default: // carrying
                    if (Vector2.Distance(player, dropPos) > Reach) return HeistEvent.None;
                    Remove(ref dropMark);
                    stage = Stage.Waiting;
                    wait = NextHeistDelay;
                    return HeistEvent.Delivered; // Loot still holds the delivered amount this frame
            }
        }

        /// <returns>true on the frame the player drives into the workshop</returns>
        public bool TickShop(Vector2 player)
        {
            float d = Vector2.Distance(player, shopPos);
            if (d > ShopTooFar) { PlaceShop(player); return false; }
            bool inside = d < Reach;
            bool entered = inside && !atShop;
            atShop = inside;
            return entered;
        }

        /// <summary>After a repair, the workshop moves somewhere else so it can't be used twice in a row.</summary>
        public void MoveShop(Vector2 player) => PlaceShop(player);

        void PlaceShop(Vector2 player)
        {
            shopPos = CityGrid.RandomRoadPoint(player, 60f, 110f);
            atShop = false;
            if (!shopMark) shopMark = Beam("Workshop", shopPos, ShopColor);
            else shopMark.position = CityGrid.ToWorld(shopPos);
        }

        Transform Beam(string name, Vector2 p, Color c)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            root.position = CityGrid.ToWorld(p);
            var bright = new Color(c.r * 1.8f, c.g * 1.8f, c.b * 1.8f, .9f);
            Prims.SoftFlat(root, new Vector3(0f, .07f, 0f), Vector2.one * 15f, Prims.SoftMat(bright, Prims.SoftShape.Disc, true));  // light on the road
            Prims.SoftFlat(root, new Vector3(0f, .1f, 0f), Vector2.one * 8.4f, Prims.SoftMat(bright, Prims.SoftShape.Ring, false)); // the spot to drive through
            // the beam: two upright sheets, crossed, so it is seen from every street
            foreach (float yaw in new[] { 0f, 90f })
            foreach (var (width, k) in new[] { (5f, .45f), (1.8f, 1.2f) })
                Prims.SoftFlat(root, new Vector3(0f, 9f, 0f), new Vector2(width, 18f), Prims.SoftMat(new Color(c.r * k, c.g * k, c.b * k, .85f), Prims.SoftShape.Beam, true))
                     .transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var spin = new GameObject("Spin").transform;
            spin.SetParent(root, false);
            spin.localPosition = new Vector3(0f, 2.2f, 0f);
            Prims.GlowBox(spin, Vector3.zero, new Vector3(2.4f, .5f, 2.4f), c, 2.6f).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            return root;
        }

        static void Spin(Transform mark)
        {
            if (!mark) return;
            var spin = mark.Find("Spin");
            spin.localRotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
            spin.localPosition = new Vector3(0f, 2.2f + Mathf.Sin(Time.time * 3f) * .3f, 0f);
        }

        static void Remove(ref Transform mark)
        {
            if (mark) Prims.Recycle(mark.gameObject);
            mark = null;
        }

        public void Clear()
        {
            Remove(ref heistMark); Remove(ref dropMark); Remove(ref shopMark);
            stage = Stage.Waiting;
            Loot = 0;
            atShop = false;
        }
    }
}
