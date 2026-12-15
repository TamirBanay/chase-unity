namespace Chase
{
    /// <summary>
    /// Decides when an interstitial ad may show between runs. Pure C# (no UnityEngine) so it is unit-tested.
    /// Rule: never in the first runs of a session, then at most once every few runs, and never after "Remove ads".
    /// </summary>
    public class AdPacing
    {
        public const int FreeRuns = 2;   // runs per session that never see an interstitial
        public const int Every = 3;      // at least this many runs between two interstitials

        int runs, sinceAd;

        public int RunsThisSession => runs;

        /// <summary>Call once each time a run ends (the player is busted and does not continue).</summary>
        public void RunFinished()
        {
            runs++;
            sinceAd++;
        }

        /// <summary>True when an interstitial should show before the next run.</summary>
        public bool InterstitialDue(bool noAds) => !noAds && runs > FreeRuns && sinceAd >= Every;

        /// <summary>Call after an interstitial was shown (or tried and failed, so a broken ad never nags).</summary>
        public void InterstitialShown() => sinceAd = 0;
    }
}
