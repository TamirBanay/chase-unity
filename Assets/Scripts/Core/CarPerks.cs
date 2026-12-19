namespace Chase
{
    /// <summary>
    /// Each car's signature power (0.2.8): every car has the same four power-bar buttons at the same prices, and
    /// one of them is stronger in that car, matching the car's own ability:
    ///   Sedan (getaway driver): SMOKE confuses the police for longer.
    ///   Sport (drift boost): BOOST lasts longer.
    ///   Van (battering ram): the SMASH burst lasts longer.
    ///   Turbo Taxi: its SMASH button is a SHOCKWAVE that wrecks every police car around it. Until 0.2.8 the
    ///   shockwave went off by itself every 40 seconds; now the player chooses when.
    /// The perk is a stronger effect, never a lower price: a cheaper power would be the same as a faster bar.
    /// Plain C#, unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class CarPerks
    {
        public const float SportBoostSeconds = 5f;   // others: PowerBar.BoostSeconds (3)
        public const float SedanConfuseSeconds = 3f; // others: Smoke.ConfuseSeconds (2)
        public const float VanSmashSeconds = 4f;     // others: Charge.ButtonBurstSeconds (2)

        public static PowerChoice Signature(string carId) => carId switch
        {
            "sport" => PowerChoice.Boost,
            "van" => PowerChoice.Smash,
            "turbo" => PowerChoice.Smash,
            _ => PowerChoice.Smoke, // the sedan
        };

        public static float BoostSeconds(string carId) => carId == "sport" ? SportBoostSeconds : PowerBar.BoostSeconds;
        public static float ConfuseSeconds(string carId) => carId == "sedan" ? SedanConfuseSeconds : Smoke.ConfuseSeconds;
        public static float SmashSeconds(string carId) => carId == "van" ? VanSmashSeconds : Charge.ButtonBurstSeconds;

        /// <summary>Turbo Taxi: the SMASH button fires a shockwave around the car instead of a forward burst.</summary>
        public static bool SmashIsShockwave(string carId) => carId == "turbo";
    }
}
