using UnityEngine;

namespace Chase
{
    /// <summary>All tuning numbers in one place. 1 Unity unit = 10 pixels of the web prototype.</summary>
    public static class Cfg
    {
        public const float Cell = 20f;             // one block + one road
        public const float Road = 4f;              // half the road width: blocks are inset by this much
        public const float CarRadius = 1.1f;       // cars collide with buildings as circles
        public const float PlayerAccel = 24f;
        public const float CopAccel = 26f;
        public const float CopCrashSpeed = 15f;    // a cop hitting a wall faster than this explodes
        public const float CopHitDistance = 2.2f;  // cop vs cop
        public const float PlayerHitDistance = 2.4f;
        public const float CoinPickupDistance = 2.4f;
        public const int CoinsOnMap = 16;
        public const int CrashReward = 5;
        public const float SecondsPerStar = 20f;
        public const int MaxStars = 5;
    }

    public class CarDef
    {
        public readonly string Id, Name;
        public readonly Color Color;
        public readonly float Speed, Turn;
        public readonly int Hearts, Price;

        public CarDef(string id, string name, Color color, float speed, float turn, int hearts, int price)
        {
            Id = id; Name = name; Color = color; Speed = speed; Turn = turn; Hearts = hearts; Price = price;
        }
    }

    public static class Cars
    {
        public static readonly CarDef[] All =
        {
            new CarDef("sedan", "Sedan",      new Color(1f, .77f, .2f),  25f,   2.9f, 3, 0),
            new CarDef("sport", "Sport",      new Color(1f, .42f, .17f), 29.5f, 3.4f, 2, 120),
            new CarDef("van",   "Van",        new Color(.25f, .75f, .5f), 23.5f, 2.6f, 5, 250),
            new CarDef("turbo", "Turbo Taxi", new Color(.79f, .65f, 1f), 29f,   3.2f, 4, 500),
        };

        public static CarDef Get(string id)
        {
            foreach (var c in All) if (c.Id == id) return c;
            return All[0];
        }
    }
}
