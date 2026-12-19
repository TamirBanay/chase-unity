using System.Collections.Generic;
using Chase;
using Xunit;

namespace Chase.Tests
{
    public class PaintsTests
    {
        [Fact]
        public void StockIsFreeAndAlwaysOwned()
        {
            Assert.Equal(0, Paints.Get(Paints.Stock).Price);
            Assert.True(Paints.Owns(new List<string>(), Paints.Stock));
            Assert.True(Paints.Owns(null, Paints.Stock));
            Assert.Equal(Paints.Stock, Paints.Get("nope").Id); // an unknown id falls back to stock
        }

        [Fact]
        public void BuyingTakesTwoTaps()
        {
            var owned = new List<string>();
            int coins = 500; string worn = Paints.Stock, asked = "";
            Assert.Equal(Paints.Tap.AskToBuy, Paints.OnTap("gold", owned, ref coins, ref worn, ref asked));
            Assert.Equal(500, coins);                    // nothing spent yet
            Assert.Equal(Paints.Tap.Bought, Paints.OnTap("gold", owned, ref coins, ref worn, ref asked));
            Assert.Equal(100, coins);
            Assert.Equal("gold", worn);
            Assert.Contains("gold", owned);
        }

        [Fact]
        public void TappingAnotherPaintStartsOver()
        {
            var owned = new List<string>();
            int coins = 1000; string worn = Paints.Stock, asked = "";
            Paints.OnTap("gold", owned, ref coins, ref worn, ref asked);
            Assert.Equal(Paints.Tap.AskToBuy, Paints.OnTap("mint", owned, ref coins, ref worn, ref asked));
            Assert.Equal(1000, coins);
        }

        [Fact]
        public void TooPoorSpendsNothing()
        {
            var owned = new List<string>();
            int coins = 50; string worn = Paints.Stock, asked = "";
            Assert.Equal(Paints.Tap.TooPoor, Paints.OnTap("shadow", owned, ref coins, ref worn, ref asked));
            Assert.Equal(Paints.Tap.TooPoor, Paints.OnTap("shadow", owned, ref coins, ref worn, ref asked));
            Assert.Equal(50, coins);
            Assert.Empty(owned);
            Assert.Equal(Paints.Stock, worn);
        }

        [Fact]
        public void AnOwnedPaintIsWornAtOnce()
        {
            var owned = new List<string> { "ice" };
            int coins = 0; string worn = Paints.Stock, asked = "";
            Assert.Equal(Paints.Tap.Selected, Paints.OnTap("ice", owned, ref coins, ref worn, ref asked));
            Assert.Equal("ice", worn);
            Assert.Equal(Paints.Tap.Selected, Paints.OnTap(Paints.Stock, owned, ref coins, ref worn, ref asked));
            Assert.Equal(Paints.Stock, worn);
        }

        [Fact]
        public void PricesClimb()
        {
            for (int i = 1; i < Paints.All.Length; i++) Assert.True(Paints.All[i].Price > Paints.All[i - 1].Price);
        }
    }
}
