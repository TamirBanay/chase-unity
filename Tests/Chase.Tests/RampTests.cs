using Xunit;

namespace Chase.Tests
{
    public class RampTests
    {
        [Fact]
        public void ProgressGoesFromZeroToOneOverTheWarmup()
        {
            Assert.Equal(0f, Ramp.Progress(0f));
            Assert.Equal(.5f, Ramp.Progress(Ramp.WarmupSeconds / 2f), 3);
            Assert.Equal(1f, Ramp.Progress(Ramp.WarmupSeconds));
            Assert.Equal(1f, Ramp.Progress(1000f));
        }

        [Fact]
        public void PoliceAreSlowerThanTheStarterCarAtFirst()
        {
            // a police car at one star tops out at 25 * 1.06 = 26.5; the sedan does 25
            Assert.True(26.5f * Ramp.CopSpeed(0f) < 25f);
            Assert.Equal(1f, Ramp.CopSpeed(1f));
        }

        [Fact]
        public void FewerPoliceAtFirstThenTheNormalNumber()
        {
            Assert.Equal(Ramp.CopsAtStart, Ramp.MaxCops(5, 0f));
            Assert.Equal(5, Ramp.MaxCops(5, 1f));
            Assert.Equal(32, Ramp.MaxCops(32, 1f));
            for (float p = 0f; p <= 1f; p += .05f)
                Assert.True(Ramp.MaxCops(14, p) <= 14);
            Assert.Equal(1, Ramp.MaxCops(1, 0f)); // never more than the normal rule allows
        }

        [Fact]
        public void PoliceArriveLessOftenAtFirstButNeverMoreOftenThanNormal()
        {
            Assert.Equal(Ramp.SpawnEveryAtStart, Ramp.SpawnEvery(1.6f, 0f));
            Assert.Equal(1.6f, Ramp.SpawnEvery(1.6f, 1f));
            for (float p = 0f; p <= 1f; p += .05f)
                Assert.True(Ramp.SpawnEvery(1.6f, p) >= 1.6f);
        }
    }
}
