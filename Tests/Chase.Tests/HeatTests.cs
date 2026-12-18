using Xunit;

namespace Chase.Tests
{
    public class HeatTests
    {
        const float Near = 10f, Far = 100f;

        static void Run(Heat h, float seconds, float nearest, bool spotted = false, bool carrying = false)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += .1f) h.Tick(.1f, nearest, spotted, carrying);
        }

        [Fact]
        public void SlowerGrowthTakesLongerForAStar()
        {
            var h = new Heat();
            for (int i = 0; i < 300; i++) h.Tick(.1f, Near, false, false, .5f); // 30 s at half speed
            Assert.Equal(1, h.Stars);
            Assert.Equal(15f, h.PressureSeconds, 0);
            for (int i = 0; i < 110; i++) h.Tick(.1f, Near, false, false, .5f); // 41 s in all
            Assert.Equal(2, h.Stars);
        }

        [Fact]
        public void StartsAtOneStar()
        {
            var h = new Heat();
            Assert.Equal(1, h.Stars);
            Assert.Equal(0f, h.PressureSeconds);
        }

        [Fact]
        public void GainsAStarEveryTwentySecondsLikeBefore()
        {
            var h = new Heat();
            Run(h, 20.05f, Near);
            Assert.Equal(2, h.Stars);
            Assert.Equal(20f, h.PressureSeconds, 0);
        }

        [Fact]
        public void StarsAreCappedButPressureKeepsGrowing()
        {
            var h = new Heat();
            Run(h, 200f, Near);
            Assert.Equal(Heat.MaxStars, h.Stars);
            Assert.True(h.PressureSeconds > 190f);
        }

        [Fact]
        public void CarryingLootDoublesTheGrowth()
        {
            var h = new Heat();
            Run(h, 10.05f, Near, carrying: true);
            Assert.Equal(2, h.Stars);
        }

        [Fact]
        public void AHeistAddsAStar()
        {
            var h = new Heat();
            h.AddStar();
            Assert.Equal(2, h.Stars);
        }

        [Fact]
        public void StayingClearLosesAStar()
        {
            var h = new Heat();
            h.AddStar(); h.AddStar(); // 3 stars
            bool lost = false;
            for (int i = 0; i < (int)(Heat.EscapeSeconds * 10f) + 10 && !lost; i++) lost = h.Tick(.1f, Far, false, false);
            Assert.True(lost);
            Assert.Equal(2, h.Stars);
            Assert.Equal(0f, h.Escape);
        }

        [Fact]
        public void EscapingAtFiveStarsDropsToFourEvenWithHighPressure()
        {
            var h = new Heat();
            for (int i = 0; i < 8; i++) h.AddStar();
            Run(h, Heat.EscapeSeconds + .2f, Far);
            Assert.Equal(4, h.Stars);
        }

        [Fact]
        public void APoliceCarNearbyDrainsTheEscape()
        {
            var h = new Heat();
            h.AddStar();
            Run(h, 3f, Far);
            float before = h.Escape;
            Run(h, 1f, Near);
            Assert.True(h.Escape < before);
            Assert.Equal(2, h.Stars);
        }

        [Fact]
        public void TheHelicopterLightBlocksTheEscape()
        {
            var h = new Heat();
            h.AddStar();
            Run(h, 10f, Far, spotted: true);
            Assert.Equal(0f, h.Escape);
        }

        [Fact]
        public void AShorterEscapeTimeLosesTheStarSooner()
        {
            var h = new Heat { EscapeTime = 3.5f };
            h.AddStar();
            Run(h, 3.6f, Far);
            Assert.Equal(1, h.Stars);
        }

        [Fact]
        public void NeverBelowOneStar()
        {
            var h = new Heat();
            Run(h, 30f, Far);
            // two stars at 20 s, escaped back to one star at 25 s
            Assert.Equal(1, h.Stars);
            Assert.True(h.Value >= 0f);
        }
    }
}
