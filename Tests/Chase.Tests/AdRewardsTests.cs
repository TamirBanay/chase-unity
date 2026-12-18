using Xunit;

namespace Chase.Tests
{
    public class AdRewardsTests
    {
        [Fact]
        public void TwoContinuesPerRun()
        {
            Assert.True(AdRewards.CanContinue(0, true));
            Assert.True(AdRewards.CanContinue(1, true));
            Assert.False(AdRewards.CanContinue(2, true));
        }

        [Fact]
        public void NoContinueWithoutAnAd() => Assert.False(AdRewards.CanContinue(0, false));

        [Fact]
        public void SecondContinueIsTheLast()
        {
            Assert.False(AdRewards.IsLastContinue(0));
            Assert.True(AdRewards.IsLastContinue(1));
        }

        [Fact]
        public void DoubleOncePerRun()
        {
            Assert.True(AdRewards.CanDouble(false, 50, true));
            Assert.False(AdRewards.CanDouble(true, 50, true));
        }

        [Fact]
        public void NoDoubleForARunWithoutCoins() => Assert.False(AdRewards.CanDouble(false, 0, true));

        [Fact]
        public void NoDoubleWithoutAnAd() => Assert.False(AdRewards.CanDouble(false, 50, false));

        [Fact]
        public void DoubleAddsTheRunCoinsAgain()
        {
            Assert.Equal(50, AdRewards.DoubleBonus(50));
            Assert.Equal(0, AdRewards.DoubleBonus(-3));
        }
    }
}
