using Xunit;

namespace Chase.Tests
{
    public class AdPacingTests
    {
        static bool FinishAndCheck(AdPacing p, bool noAds = false)
        {
            p.RunFinished();
            return p.InterstitialDue(noAds);
        }

        [Fact]
        public void NoAdBeforeAnyRun() => Assert.False(new AdPacing().InterstitialDue(false));

        [Fact]
        public void FirstTwoRunsNeverShowAnAd()
        {
            var p = new AdPacing();
            Assert.False(FinishAndCheck(p));
            Assert.False(FinishAndCheck(p));
        }

        [Fact]
        public void ThirdRunShowsTheFirstAd()
        {
            var p = new AdPacing();
            FinishAndCheck(p);
            FinishAndCheck(p);
            Assert.True(FinishAndCheck(p));
        }

        [Fact]
        public void AtMostOneAdEveryThreeRuns()
        {
            var p = new AdPacing();
            for (int i = 0; i < 3; i++) p.RunFinished();
            Assert.True(p.InterstitialDue(false));
            p.InterstitialShown();

            Assert.False(FinishAndCheck(p)); // 1 run since the ad
            Assert.False(FinishAndCheck(p)); // 2 runs
            Assert.True(FinishAndCheck(p));  // 3 runs
        }

        [Fact]
        public void DueAdWaitsUntilShown()
        {
            var p = new AdPacing();
            for (int i = 0; i < 5; i++) p.RunFinished();
            Assert.True(p.InterstitialDue(false));
            Assert.True(p.InterstitialDue(false)); // asking twice does not use it up
        }

        [Fact]
        public void RemoveAdsMeansNoInterstitialEver()
        {
            var p = new AdPacing();
            for (int i = 0; i < 20; i++) Assert.False(FinishAndCheck(p, noAds: true));
        }

        [Fact]
        public void CountsRunsThisSession()
        {
            var p = new AdPacing();
            p.RunFinished();
            p.RunFinished();
            Assert.Equal(2, p.RunsThisSession);
        }
    }
}
