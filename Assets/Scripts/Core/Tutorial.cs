namespace Chase
{
    public enum TutorialStage { Steer, Rob, Deposit, Police, Charge, Power, Escape, Done }

    /// <summary>
    /// The first-run tutorial: three short stages, each teaching one thing, then a short police warning.
    /// 1. Steer: tap the left and right side of the screen.
    /// 2. Rob: follow the gold arrow and drive through the gold beam.
    /// 3. Deposit: follow the green arrow and drive through the green beam to bank the loot.
    /// Then: the police arrive (red arrows) and a card explains hits (head-on wrecks them, side and rear cost you).
    /// 4. Charge: hold both sides until the meter is full and let go (or wait ChargeMaxSeconds).
    /// 5. Power: the power bar is filled enough for a first power; buy any one (or wait PowerMaxSeconds).
    ///    The card names the prices, slow-mo and shadow included.
    /// Last, a card on the ways out (ramps, gaps, SMASH, SMOKE) and the NEW RECORD moment.
    /// The police stay away until the first deposit, so the player gets a first win before the chase starts.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class Tutorial
    {
        /// <summary>Bump this when the tutorial changes, so players who saw an older one see it once more.</summary>
        public const int Version = 6; // 6: the power bar step and the NEW RECORD line (0.2.7)

        public const float SteerMinSeconds = 2f;   // the steer stage lasts at least this long...
        public const float SteerMaxSeconds = 10f;  // ...and at most this long, even if the player never steered both ways
        public const float PoliceSeconds = 6f;     // how long the police warning stays up
        public const float ChargeMaxSeconds = 15f; // the charge step moves on after this even without a burst
        public const float PowerMaxSeconds = 15f;  // the power step moves on after this even if nothing was bought
        public const float EscapeSeconds = 9f;     // how long the ways-out card stays up

        public TutorialStage Stage { get; private set; } = TutorialStage.Done;

        /// <summary>Seconds spent in the current stage.</summary>
        public float StageTime { get; private set; }

        public bool Active => Stage != TutorialStage.Done;

        /// <summary>No police spawn, and the wanted level holds still, until the first deposit.</summary>
        public bool HoldsPolice => Stage < TutorialStage.Police;

        /// <summary>1 to 5 for the five steps; 0 for the cards in between.</summary>
        public int Number => Stage <= TutorialStage.Deposit ? (int)Stage + 1
                           : Stage == TutorialStage.Charge ? 4 : Stage == TutorialStage.Power ? 5 : 0;

        public const int Stages = 5;

        bool steeredLeft, steeredRight;

        public void Start()
        {
            Go(TutorialStage.Steer);
            steeredLeft = steeredRight = false;
        }

        /// <summary>Ends the tutorial at once (the Skip button).</summary>
        public void Skip() => Go(TutorialStage.Done);

        /// <param name="steer">-1 left, 1 right, 0 none</param>
        /// <returns>true if the stage changed this tick</returns>
        public bool Tick(float dt, float steer)
        {
            if (!Active) return false;
            StageTime += dt;
            switch (Stage)
            {
                case TutorialStage.Steer:
                    if (steer < 0f) steeredLeft = true;
                    if (steer > 0f) steeredRight = true;
                    if ((steeredLeft && steeredRight && StageTime >= SteerMinSeconds) || StageTime >= SteerMaxSeconds)
                    {
                        Go(TutorialStage.Rob);
                        return true;
                    }
                    return false;
                case TutorialStage.Police:
                    if (StageTime < PoliceSeconds) return false;
                    Go(TutorialStage.Charge);
                    return true;
                case TutorialStage.Charge:
                    if (StageTime < ChargeMaxSeconds) return false;
                    Go(TutorialStage.Power);
                    return true;
                case TutorialStage.Power:
                    if (StageTime < PowerMaxSeconds) return false;
                    Go(TutorialStage.Escape);
                    return true;
                case TutorialStage.Escape:
                    if (StageTime < EscapeSeconds) return false;
                    Go(TutorialStage.Done);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The player drove through the heist beam.</summary>
        /// <returns>true if this moved the tutorial on</returns>
        public bool Grabbed()
        {
            // a grab during the steer stage still counts: the player found it on their own
            if (Stage != TutorialStage.Steer && Stage != TutorialStage.Rob) return false;
            Go(TutorialStage.Deposit);
            return true;
        }

        /// <summary>The player delivered the loot to the drop-off.</summary>
        /// <returns>true if this moved the tutorial on</returns>
        public bool Delivered()
        {
            if (Stage > TutorialStage.Deposit) return false;
            Go(TutorialStage.Police);
            return true;
        }

        /// <summary>The player let go of a full charge.</summary>
        /// <returns>true if this moved the tutorial on</returns>
        public bool Burst()
        {
            if (Stage != TutorialStage.Charge) return false;
            Go(TutorialStage.Power);
            return true;
        }

        /// <summary>The player bought a power from the power bar.</summary>
        /// <returns>true if this moved the tutorial on</returns>
        public bool BoughtPower()
        {
            if (Stage != TutorialStage.Power) return false;
            Go(TutorialStage.Escape);
            return true;
        }

        void Go(TutorialStage stage)
        {
            Stage = stage;
            StageTime = 0f;
        }
    }
}
