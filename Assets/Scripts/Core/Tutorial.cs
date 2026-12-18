namespace Chase
{
    public enum TutorialStage { Steer, Rob, Deposit, Police, Done }

    /// <summary>
    /// The first-run tutorial: three short stages, each teaching one thing, then a short police warning.
    /// 1. Steer: tap the left and right side of the screen.
    /// 2. Rob: follow the gold arrow and drive through the gold beam.
    /// 3. Deposit: follow the green arrow and drive through the green beam to bank the loot.
    /// Then: the police arrive (red arrows), and the run goes on as normal.
    /// The police stay away until the first deposit, so the player gets a first win before the chase starts.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public class Tutorial
    {
        /// <summary>Bump this when the tutorial changes, so players who saw an older one see it once more.</summary>
        public const int Version = 3;

        public const float SteerMinSeconds = 2f;   // the steer stage lasts at least this long...
        public const float SteerMaxSeconds = 10f;  // ...and at most this long, even if the player never steered both ways
        public const float PoliceSeconds = 5f;     // how long the police warning stays up

        public TutorialStage Stage { get; private set; } = TutorialStage.Done;

        /// <summary>Seconds spent in the current stage.</summary>
        public float StageTime { get; private set; }

        public bool Active => Stage != TutorialStage.Done;

        /// <summary>No police spawn, and the wanted level holds still, until the first deposit.</summary>
        public bool HoldsPolice => Stage < TutorialStage.Police;

        /// <summary>1, 2 or 3 for the three stages; 0 when no numbered stage is showing.</summary>
        public int Number => Stage <= TutorialStage.Deposit ? (int)Stage + 1 : 0;

        public const int Stages = 3;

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

        void Go(TutorialStage stage)
        {
            Stage = stage;
            StageTime = 0f;
        }
    }
}
