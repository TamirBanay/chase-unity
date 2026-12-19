using System.Collections.Generic;

namespace Chase
{
    /// <summary>One paint for the car, bought with coins.</summary>
    public class PaintDef
    {
        public readonly string Id, Hex;
        public readonly int Price;
        public PaintDef(string id, string hex, int price) { Id = id; Hex = hex; Price = price; }
    }

    /// <summary>
    /// Paints for the cars (0.2.8): something to spend coins on after the four cars and their upgrades, which also
    /// makes the x2 COINS ad worth more. A paint redraws the car's body colour (CarModel.BodySwatch); windows, tyres
    /// and lights keep theirs.
    /// One paint is worn by every car. Buying takes two taps (the first shows the price), so a stray tap doesn't
    /// spend coins.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class Paints
    {
        public const string Stock = "stock";

        public static readonly PaintDef[] All =
        {
            new PaintDef(Stock,   "#ffffff", 0),   // the car's own colours
            new PaintDef("ice",   "#3fa9ff", 150),  // sky blue
            new PaintDef("mint",  "#2fd27a", 200),  // green
            new PaintDef("rose",  "#ff4fa0", 250),  // pink
            new PaintDef("gold",  "#ffc21a", 400),  // gold
            new PaintDef("shadow", "#2a2e3a", 600), // black
        };

        public static PaintDef Get(string id)
        {
            foreach (var p in All) if (p.Id == id) return p;
            return All[0];
        }

        public static bool Owns(IList<string> owned, string id) => id == Stock || (owned != null && owned.Contains(id));

        public enum Tap { Selected, AskToBuy, Bought, TooPoor }

        /// <summary>
        /// A tap on a paint swatch. Owned: wear it. Not owned: the first tap asks (shows the price), a second tap
        /// on the same paint buys it if there are coins enough, and wears it.
        /// </summary>
        public static Tap OnTap(string id, IList<string> owned, ref int coins, ref string worn, ref string asked)
        {
            if (Owns(owned, id)) { worn = id; asked = ""; return Tap.Selected; }
            var p = Get(id);
            if (asked != id) { asked = id; return coins >= p.Price ? Tap.AskToBuy : Tap.TooPoor; }
            if (coins < p.Price) return Tap.TooPoor;
            coins -= p.Price;
            owned.Add(id);
            worn = id;
            asked = "";
            return Tap.Bought;
        }
    }
}
