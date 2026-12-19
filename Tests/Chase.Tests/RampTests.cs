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
            // a police car at one star tops out at 25 * 1.08 = 27; the sedan does 25
            Assert.True(27f * Ramp.CopSpeed(0f) < 25f);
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

        [Fact]
        public void PoliceComeInAStaircaseWhateverTheHeat()
        {
            float step = Ramp.WarmupSeconds / (Ramp.CopsAtEnd - Ramp.CopsAtStart);
            Assert.Equal(3, Ramp.MaxCops(30, Ramp.Progress(0f)));
            Assert.Equal(3, Ramp.MaxCops(30, Ramp.Progress(step - 1f)));
            Assert.Equal(4, Ramp.MaxCops(30, Ramp.Progress(step + 1f)));
            Assert.Equal(5, Ramp.MaxCops(30, Ramp.Progress(2f * step + 1f)));
            Assert.Equal(6, Ramp.MaxCops(30, Ramp.Progress(Ramp.WarmupSeconds - 1f)));
            Assert.Equal(30, Ramp.MaxCops(30, Ramp.Progress(Ramp.WarmupSeconds)));
            Assert.Equal(3, Ramp.MaxCops(3, Ramp.Progress(Ramp.WarmupSeconds - 1f))); // never more than the normal rule
        }

        [Fact]
        public void PoliceShowUpQuickly()
        {
            // 0.2.2's two-minute warm-up left a tester alone for two minutes
            Assert.True(Ramp.WarmupSeconds <= 60f);
            Assert.True(Ramp.FirstCopAfter <= 3f);
        }

        [Fact]
        public void HalfOfTheWarmupsTimeCountsTowardThePolice()
        {
            float half = Ramp.WarmupShare * Ramp.WarmupSeconds;
            // during the warm-up only half its time adds pressure
            Assert.Equal(Ramp.WarmupSeconds - half, Ramp.Pressure(Ramp.WarmupSeconds, Ramp.WarmupSeconds), 3);
            Assert.Equal(40f - Ramp.WarmupShare * 40f, Ramp.Pressure(40f, 40f), 3);
            // a heist (20 s of pressure) counts in full
            Assert.Equal(20f + 40f - Ramp.WarmupShare * 40f, Ramp.Pressure(60f, 40f), 3);
            // after the warm-up the pressure grows second for second again
            Assert.Equal(Ramp.WarmupSeconds + 40f - half, Ramp.Pressure(Ramp.WarmupSeconds + 40f, Ramp.WarmupSeconds + 40f), 3);
            Assert.Equal(0f, Ramp.Pressure(0f, 999f));
        }

        [Fact]
        public void TheWantedLevelClimbsSlowerAtFirst()
        {
            Assert.Equal(Ramp.HeatRateAtStart, Ramp.HeatRate(0f), 3);
            Assert.True(Ramp.HeatRate(0f) < 1f);
            Assert.Equal(1f, Ramp.HeatRate(1f), 3);
        }
    }
}
