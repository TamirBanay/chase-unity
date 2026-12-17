using System;
using System.Collections.Generic;
using Xunit;

namespace Chase.Tests
{
    public class StyleTests
    {
        [Fact]
        public void MovesRaiseTheMultiplierUpToTheCap()
        {
            var s = new Style();
            Assert.Equal(1, s.Multiplier);
            for (int i = 0; i < 10; i++) s.Move();
            Assert.Equal(Style.Max, s.Multiplier);
            Assert.Equal(5 * Style.Max, s.Apply(5));
        }

        [Fact]
        public void TheMultiplierFallsBackWithoutAnotherMove()
        {
            var s = new Style();
            s.Move();
            s.Tick(Style.Window - .1f);
            Assert.Equal(2, s.Multiplier);
            s.Tick(.2f);
            Assert.Equal(1, s.Multiplier);
        }

        [Fact]
        public void AMoveRefreshesTheWindow()
        {
            var s = new Style();
            s.Move();
            s.Tick(Style.Window - .5f);
            s.Move();
            s.Tick(Style.Window - .5f);
            Assert.Equal(3, s.Multiplier);
        }
    }

    public class RanksTests
    {
        [Theory]
        [InlineData(0, 1)]
        [InlineData(99, 1)]
        [InlineData(100, 2)]
        [InlineData(299, 2)]
        [InlineData(300, 3)]
        [InlineData(1000, 5)]
        [InlineData(100000, 45)]
        public void RankFromXp(int xp, int rank) => Assert.Equal(rank, Ranks.RankOf(xp));

        [Fact]
        public void NamesStopAtTheLastOne()
        {
            Assert.Equal("ROOKIE", Ranks.NameOf(1));
            Assert.Equal("LEGEND", Ranks.NameOf(6));
            Assert.Equal("LEGEND", Ranks.NameOf(40));
        }

        [Fact]
        public void CarsNeedRisingRanks()
        {
            Assert.Equal(1, Ranks.CarRank("sedan"));
            Assert.True(Ranks.CarRank("sport") < Ranks.CarRank("van"));
            Assert.True(Ranks.CarRank("van") < Ranks.CarRank("turbo"));
        }

        [Fact]
        public void RunXpAddsEverything()
        {
            Assert.Equal(60 + 2 * Ranks.XpPerCrash + Ranks.XpPerHeist + Ranks.XpPerEscape + Ranks.XpPerBoss, Ranks.RunXp(60, 2, 1, 1, 1));
            Assert.Equal(0, Ranks.RunXp(-5, 0, 0, 0, 0));
        }

        [Fact]
        public void SkippingRanksPaysEachOne()
        {
            Assert.Equal(0, Ranks.RankUpReward(3, 3));
            Assert.Equal(Ranks.RewardPerRank * (2 + 3), Ranks.RankUpReward(1, 3));
        }
    }

    public class DailyTests
    {
        [Fact]
        public void SameDateSameChallenge()
        {
            var d = new DateTime(2026, 12, 17, 9, 0, 0);
            var a = Daily.For(d);
            var b = Daily.For(d.AddHours(10));
            Assert.Equal(a.Rule, b.Rule);
            Assert.Equal(a.Target, b.Target);
        }

        [Fact]
        public void ConsecutiveDaysDifferAndAllRulesComeUp()
        {
            var seen = new HashSet<DailyRule>();
            var day = new DateTime(2026, 12, 1);
            for (int i = 0; i < Daily.Count; i++)
            {
                Assert.NotEqual(Daily.For(day.AddDays(i)).Rule, Daily.For(day.AddDays(i + 1)).Rule);
                seen.Add(Daily.For(day.AddDays(i)).Rule);
            }
            Assert.Equal(Daily.Count, seen.Count);
        }

        [Fact]
        public void WorksForDatesBeforeTheEpoch()
        {
            var c = Daily.For(new DateTime(2025, 6, 1));
            Assert.True(c.Target > 0);
        }

        [Fact]
        public void ProgressFollowsTheGoal()
        {
            var survive = new Daily.Challenge { Goal = DailyGoal.Survive, Target = 60 };
            var heists = new Daily.Challenge { Goal = DailyGoal.Heists, Target = 3 };
            var crashes = new Daily.Challenge { Goal = DailyGoal.Crashes, Target = 15 };
            Assert.Equal(70, Daily.Progress(survive, 70, 1, 2));
            Assert.Equal(1, Daily.Progress(heists, 70, 1, 2));
            Assert.Equal(2, Daily.Progress(crashes, 70, 1, 2));
        }
    }
}
