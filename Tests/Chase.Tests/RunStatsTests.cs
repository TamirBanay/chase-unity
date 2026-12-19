using System.Collections.Generic;
using Chase;
using Xunit;

namespace Chase.Tests
{
    public class RunStatsTests
    {
        [Fact]
        public void CountsARun()
        {
            var r = new RunStats();
            r.Coins(10); r.Coins(-3); r.Heist(); r.Deposit();
            r.Cops(4); r.Cops(9); r.Cops(2);
            r.Bought(PowerChoice.Boost, 30f);
            r.Bought(PowerChoice.Smash, 50f);
            r.Died("side", 120f);
            Assert.Equal(10, r.coins);
            Assert.Equal(9, r.peakCops);
            Assert.Equal(30f, r.firstPowerAt);   // the first one, not the last
            Assert.Equal(2, r.PowersBought);
            Assert.Equal(5f, r.CoinsPerMinute, 3);
            Assert.Contains("ended by side", r.Summary());
        }

        [Fact]
        public void NoPowerBoughtReadsAsNone()
        {
            var r = new RunStats();
            r.Died("spikes", 40f);
            Assert.Equal(-1f, r.firstPowerAt);
            Assert.Contains("first power none", r.Summary());
            Assert.Equal(0f, new RunStats().CoinsPerMinute); // no division by zero
        }

        [Fact]
        public void TheLogKeepsTheLastRuns()
        {
            var log = new List<RunStats>();
            for (int i = 0; i < RunStats.Keep + 5; i++) { var r = new RunStats(); r.Died("side", i); RunStats.Add(log, r); }
            Assert.Equal(RunStats.Keep, log.Count);
            Assert.Equal(5f, log[0].seconds); // the oldest five dropped
        }

        [Fact]
        public void AveragesTheLog()
        {
            var log = new List<RunStats>();
            Assert.Equal("no runs yet", RunStats.Averages(log));
            var a = new RunStats(); a.Coins(30); a.Bought(PowerChoice.Boost, 20f); a.Died("side", 60f);
            var b = new RunStats(); b.Coins(10); b.Died("roadblock", 60f);
            RunStats.Add(log, a); RunStats.Add(log, b);
            string s = RunStats.Averages(log);
            Assert.Contains("20.0 coins/min", s);
            Assert.Contains("first power 20s in 1 runs", s);
            Assert.Contains("side 1", s);
            Assert.Contains("roadblock 1", s);
        }
    }
}
