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
        public const float PavementSpeed = .8f;      // top speed on the pavement or a park, as a share of the road's
        public const float CopAccel = 26f;
        public const float CopTrafficSlowdown = .35f; // a police car that hits a civilian car keeps this share of its speed
        public const float CopCrashSpeed = 17f;    // a cop hitting a wall faster than this explodes (was 15: too many crashed on their own)
        public const float CopHitDistance = 2.2f;  // cop vs cop
        public const float PlayerHitDistance = 2.4f;
        public const float CoinPickupDistance = 2.4f;
        public const int CoinsOnMap = 16;
        public const int MaxStars = 5;

        // Difficulty over time: more police, arriving faster, the longer you survive.
        public const int CopsAtStart = 7;            // police allowed on the map at the start of a run (was 5: too easy)
        public const float SecondsPerExtraCop = 3f;  // one more police car allowed every this many seconds (was 4)
        public const int MaxCops = 32;               // never more than this at once
        public const float SpawnEveryAtStart = 1.2f;  // seconds between new police cars at the start (was 1.6)
        public const float SpawnEveryMin = .5f;     // ...shrinking to this (was .25: at the peak a new police car every quarter second read as chaos to 0.2.9 testers; the cap on how many is unchanged)
        public const float SpawnSpeedUp = .02f;      // seconds taken off the gap for every second survived

        // Special police
        public const int BikeFromStars = 2;          // motorbikes join at this wanted level
        public const int SwatFromStars = 3;          // armoured vans
        public const int MaxSwat = 3;
        public const int HelicopterFromStars = 4;    // the helicopter arrives at this wanted level and leaves two stars lower
        public const float SpottedCopBoost = 1.15f;  // police speed while the helicopter's light is on you
        public const int RoadblockFromStars = 2;
        public const float RoadblockEvery = 11f;

        // Power-ups
        public const int PowerUpsOnMap = 2;
        public const float CellShare = .65f;         // share of road pick-ups that are power cells (the rest are magnets)
        public const float PowerUpPickupDistance = 2.8f;
        public const float NitroSeconds = 4f, NitroSpeed = 1.45f;
        public const float ChargeSlow = .45f;     // top speed while charging the ram (both sides held)
        public const float BurstSpeed = 1.7f;     // top speed during a charged burst
        public const float RampChance = .6f;      // share of roadblocks that get a ramp in front; the rest have a gap
        public const float RoadblockGapOffset = 3.4f; // a gap roadblock's two cars sit this far each side of the centre line
        public const float HintSeconds = 6f;      // how long a first-time hint card stays up
        public const float RamSeconds = 6f;        // the ram power-up (see GameManager.Rammed)
        public const float MagnetSeconds = 8f, MagnetRange = 24f;

        // Style points
        public const float NearMissDistance = 4.2f;  // a cop passing this close without touching you...
        public const int NearMissReward = 2;         // ...pays this many coins
        // Crash rewards and combos live in Core/CrashPay.cs (unit-tested).

        // Heists and repairs (heat and escaping live in Core/Heat.cs, unit-tested)
        public const int HeistBase = 30, HeistPerStar = 10;  // loot = base + per star at the moment you grab it
        public const float HitGraceSeconds = 2f;             // after a hit the car blinks and can't be hit again
        public const int RepairPrice = 25;                   // run coins for one life at the workshop
        public const float DamagedSpeed = .85f;              // top speed with one life left, relative to full health
        public const float DamagedTurn = .8f;                // steering with one life left

        // Traffic
        public const int TrafficCars = 12;
        public const float TrafficSpeedMin = 9f, TrafficSpeedMax = 15f;
        public const float TrafficSlowdown = .45f;           // the player keeps this share of their speed hitting a car

        // Boss and spike strips (at high wanted levels)
        public const float BossFirstAt = 20f, BossEvery = 60f; // seconds at five stars before the first boss, and between bosses
        public const int BossHp = 3, BossReward = 100;
        public const int SpikesFromStars = 3;
        public const float SpikesEvery = 13f;

        // Car abilities (one per garage car, always on)
        public const float SedanEscapeSeconds = 6f;          // sedan: loses a star faster (was 3.5, with 5 for the others)
        public const float DriftHold = .8f, DriftBoostSeconds = 1.3f; // sport: a drift this long gives a burst of nitro
        public const float ShockwaveRadius = 16f; // Turbo Taxi's SMASH: wrecks the police within this distance

        // Style moves
        public const float StyleDriftDistance = 8f;          // drifting this close to a police car
        public const float ThreadDistance = 5f;              // two police cars this close, one on each side

        // Garage upgrades: price of the next level
        public static readonly int[] UpgradePrice = { 60, 140, 260 };
        public const int MaxUpgrade = 3, MaxArmor = 2;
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

    public struct CarStats
    {
        public float Speed, Turn;
        public int Hearts;
    }

    public static class Cars
    {
        public static readonly CarDef[] All =
        {
            new CarDef("sedan", "Sedan",      new Color(.86f, .3f, .27f),  25f,   2.9f, 3, 0),
            new CarDef("sport", "Sport",      new Color(1f, .42f, .17f), 29.5f, 3.4f, 2, 120),
            new CarDef("van",   "Van",        new Color(.27f, .45f, .86f), 23.5f, 2.6f, 5, 250),
            new CarDef("turbo", "Turbo Taxi", new Color(.96f, .74f, .2f), 29f,   3.2f, 4, 500),
        };

        /// <summary>A car's numbers after its garage upgrades.</summary>
        public static CarStats Stats(CarDef def, CarUpgrades up) => new CarStats
        {
            Speed = def.Speed * (1f + .05f * up.speed),
            Turn = def.Turn * (1f + .07f * up.handling),
            Hearts = def.Hearts + up.armor,
        };

        public static CarDef Get(string id)
        {
            foreach (var c in All) if (c.Id == id) return c;
            return All[0];
        }
    }
}
