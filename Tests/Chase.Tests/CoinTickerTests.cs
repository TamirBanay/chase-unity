using Chase;
using Xunit;

namespace Chase.Tests
{
    public class CoinTickerTests
    {
        static int Run(CoinTicker t, int target, float seconds, float dt = .016f)
        {
            int ticks = 0;
            for (float s = 0f; s < seconds; s += dt) ticks += t.Tick(dt, target);
            return ticks;
        }

        [Fact]
        public void CountsUpToTheTargetInAboutCountSeconds()
        {
            var t = new CoinTicker();
            t.Snap(10);
            t.Tick(.016f, 110);
            Assert.True(t.Counting);
            Assert.True(t.Shown < 110);
            Run(t, 110, CoinTicker.CountSeconds + .1f);
            Assert.Equal(110, t.Shown);
            Assert.False(t.Counting);
        }

        [Fact]
        public void ABigDepositCountsFasterNotSlower()
        {
            var t = new CoinTicker();
            t.Snap(0);
            Run(t, 5000, CoinTicker.CountSeconds + .1f);
            Assert.Equal(5000, t.Shown);
        }

        [Fact]
        public void SmallGainsStillMoveQuickly()
        {
            var t = new CoinTicker();
            t.Snap(0);
            Run(t, 2, .2f);
            Assert.Equal(2, t.Shown);
        }

        [Fact]
        public void WaitsWhileHeld()
        {
            var t = new CoinTicker();
            t.Snap(0);
            t.Hold(.5f);
            Assert.True(t.Busy);
            Assert.Equal(0, Run(t, 100, .4f));
            Assert.Equal(0, t.Shown);
            Run(t, 100, CoinTicker.CountSeconds + .3f);
            Assert.Equal(100, t.Shown);
            Assert.False(t.Busy);
        }

        [Fact]
        public void DropsAtOnceWhenCoinsAreSpent()
        {
            var t = new CoinTicker();
            t.Snap(200);
            Assert.Equal(0, t.Tick(.016f, 50));
            Assert.Equal(50, t.Shown);
            Assert.False(t.Counting);
        }

        [Fact]
        public void TicksAreSpacedOut()
        {
            var t = new CoinTicker();
            t.Snap(0);
            int ticks = Run(t, 1000, CoinTicker.CountSeconds + .1f, .005f);
            int most = (int)(CoinTicker.CountSeconds / CoinTicker.TickGap) + 2;
            Assert.InRange(ticks, 5, most);
        }

        [Fact]
        public void ProgressClimbsFromZeroToOne()
        {
            var t = new CoinTicker();
            t.Snap(0);
            t.Tick(.016f, 100);
            float early = t.Progress(100);
            Run(t, 100, .4f);
            float later = t.Progress(100);
            Assert.True(later > early);
            Run(t, 100, 1f);
            Assert.Equal(1f, t.Progress(100));
        }
    }
}
