using Chase;
using Xunit;

namespace Chase.Tests
{
    public class PowerBarTests
    {
        [Fact]
        public void StrongerPowersCostMore()
        {
            for (int i = 1; i < PowerBar.Count; i++)
                Assert.True(PowerBar.Cost((PowerChoice)i) > PowerBar.Cost((PowerChoice)(i - 1)));
            Assert.True(PowerBar.Cost(PowerChoice.Shadow) <= PowerBar.Max); // every power can be bought with a full bar
        }

        [Fact]
        public void StartsEmptyAndFillsOverTime()
        {
            var b = new PowerBar();
            Assert.Equal(0f, b.Level);
            Assert.False(b.CanBuy(PowerChoice.Boost));
            for (int i = 0; i < 130; i++) b.Tick(.1f, 1); // 13 s at one star
            Assert.True(b.CanBuy(PowerChoice.Boost));
            Assert.False(b.CanBuy(PowerChoice.Smash));
        }

        [Fact]
        public void FillsFasterAtHigherWantedLevels()
        {
            Assert.True(PowerBar.Rate(3) > PowerBar.Rate(1));
            Assert.Equal(PowerBar.Rate(1), PowerBar.Rate(0)); // never slower than at one star
        }

        [Fact]
        public void TellsOnceWhenItIsFull()
        {
            var b = new PowerBar();
            Assert.False(b.Add(PowerBar.Max - 1f));
            Assert.True(b.Add(5f));
            Assert.True(b.Full);
            Assert.Equal(PowerBar.Max, b.Level); // never over the top
            Assert.False(b.Add(5f));
            Assert.False(b.Tick(1f, 5));
        }

        [Fact]
        public void BuyingSpendsTheCost()
        {
            var b = new PowerBar();
            b.Add(PowerBar.Max);
            Assert.True(b.Buy(PowerChoice.SlowMo));
            Assert.Equal(PowerBar.Max - PowerBar.Cost(PowerChoice.SlowMo), b.Level);
            Assert.False(b.Full);
            Assert.False(b.Buy(PowerChoice.Shadow)); // 40 left: not enough for 80, and nothing is spent
            Assert.Equal(PowerBar.Max - PowerBar.Cost(PowerChoice.SlowMo), b.Level);
            Assert.True(b.Buy(PowerChoice.Smash));
            Assert.Equal(0f, b.Level, 3);
        }

        [Fact]
        public void TheTutorialGiftBuysTheCheapPowers()
        {
            var b = new PowerBar();
            b.FillTo(PowerBar.TutorialGift);
            Assert.True(b.CanBuy(PowerChoice.Boost));
            Assert.True(b.CanBuy(PowerChoice.Smoke));
            Assert.True(b.CanBuy(PowerChoice.Smash));
            Assert.False(b.CanBuy(PowerChoice.SlowMo));
            b.Add(30f);
            b.FillTo(PowerBar.TutorialGift); // never takes anything away
            Assert.Equal(PowerBar.TutorialGift + 30f, b.Level);
        }

        [Fact]
        public void ResetEmptiesIt()
        {
            var b = new PowerBar();
            b.Add(70f);
            b.Reset();
            Assert.Equal(0f, b.Level);
        }
    }
}
