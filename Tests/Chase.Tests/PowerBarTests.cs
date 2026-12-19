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
        public void StartsEmptyAndFillsOnlyFromCoins()
        {
            var b = new PowerBar();
            Assert.Equal(0f, b.Level);
            Assert.False(b.CanBuy(PowerChoice.Boost));
            b.AddCoins(16);
            Assert.False(b.CanBuy(PowerChoice.Boost)); // 16 coins: not yet
            b.AddCoins(1);
            Assert.True(b.CanBuy(PowerChoice.Boost));  // 17 coins buy a boost
            Assert.False(b.CanBuy(PowerChoice.Smash));
            Assert.False(b.AddCoins(0));
            Assert.Equal(17 * PowerBar.CoinFill, b.Level);
        }

        [Fact]
        public void HeistsAndDepositsFillMoreThanACoin()
        {
            Assert.True(PowerBar.HeistFill > PowerBar.CoinFill);
            Assert.True(PowerBar.DepositFill > PowerBar.HeistFill);
            Assert.True(PowerBar.HeistFill + PowerBar.DepositFill < PowerBar.Cost(PowerChoice.Boost)); // one heist alone buys nothing
        }

        [Fact]
        public void APowerCellIsWorthAHandfulOfCoins()
        {
            Assert.True(PowerBar.CellFill > PowerBar.CoinFill * 5f);
            Assert.True(PowerBar.CellFill < PowerBar.Cost(PowerChoice.Boost)); // a cell alone buys nothing
        }

        [Fact]
        public void ShadowTakesAboutFiftyFourCoins()
        {
            var b = new PowerBar();
            b.AddCoins(53);
            Assert.False(b.CanBuy(PowerChoice.Shadow));
            b.AddCoins(1);
            Assert.True(b.CanBuy(PowerChoice.Shadow));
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
            Assert.False(b.AddCoins(5));
        }

        [Fact]
        public void BuyingSpendsTheCost()
        {
            var b = new PowerBar();
            b.Add(PowerBar.Max);
            Assert.True(b.Buy(PowerChoice.Smash));
            Assert.Equal(PowerBar.Max - PowerBar.Cost(PowerChoice.Smash), b.Level);
            Assert.False(b.Full);
            Assert.False(b.Buy(PowerChoice.Shadow)); // 60 left: not enough for 80, and nothing is spent
            Assert.Equal(PowerBar.Max - PowerBar.Cost(PowerChoice.Smash), b.Level);
            Assert.True(b.Buy(PowerChoice.Smoke));
            Assert.True(b.Buy(PowerChoice.Smoke));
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
            Assert.False(b.CanBuy(PowerChoice.Shadow));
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
