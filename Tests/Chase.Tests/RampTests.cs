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

        [Fact]
        public void PoliceComeInAStaircaseWhateverTheHeat()
        {
            float step = Ramp.WarmupSeconds / (Ramp.CopsAtEnd - Ramp.CopsAtStart);
            Assert.Equal(2, Ramp.MaxCops(30, Ramp.Progress(0f)));
            Assert.Equal(2, Ramp.MaxCops(30, Ramp.Progress(step - 1f)));
            Assert.Equal(3, Ramp.MaxCops(30, Ramp.Progress(step + 1f)));
            Assert.Equal(4, Ramp.MaxCops(30, Ramp.Progress(2f * step + 1f)));
            Assert.Equal(4, Ramp.MaxCops(30, Ramp.Progress(Ramp.WarmupSeconds - 1f)));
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
        public void TheWarmupsOwnTimeDoesNotCountTowardThePolice()
        {
            // with no heists, heat pressure never runs ahead of the clock, so the warm-up ends with no extra police
            Assert.Equal(0f, Ramp.Pressure(Ramp.WarmupSeconds, Ramp.WarmupSeconds));
            Assert.Equal(0f, Ramp.Pressure(30f, 40f));
            // a heist (20 s of pressure) still counts
            Assert.Equal(20f, Ramp.Pressure(60f, 40f), 3);
            // after the warm-up the pressure grows second for second again
            Assert.Equal(40f, Ramp.Pressure(Ramp.WarmupSeconds + 40f, Ramp.WarmupSeconds + 40f), 3);
            Assert.Equal(15f, Ramp.Pressure(Ramp.WarmupSeconds + 15f, 999f), 3);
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
