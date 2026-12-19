using Chase;
using Xunit;

namespace Chase.Tests
{
    public class CarPerksTests
    {
        static readonly string[] Cars = { "sedan", "sport", "van", "turbo" };

        [Fact]
        public void EachCarHasItsSignature()
        {
            Assert.Equal(PowerChoice.Smoke, CarPerks.Signature("sedan"));
            Assert.Equal(PowerChoice.Boost, CarPerks.Signature("sport"));
            Assert.Equal(PowerChoice.Smash, CarPerks.Signature("van"));
            Assert.Equal(PowerChoice.Smash, CarPerks.Signature("turbo"));
        }

        [Fact]
        public void TheSignatureIsStrongerOnlyInItsCar()
        {
            Assert.True(CarPerks.BoostSeconds("sport") > CarPerks.BoostSeconds("sedan"));
            Assert.True(CarPerks.ConfuseSeconds("sedan") > CarPerks.ConfuseSeconds("van"));
            Assert.True(CarPerks.SmashSeconds("van") > CarPerks.SmashSeconds("sport"));
            Assert.Equal(PowerBar.BoostSeconds, CarPerks.BoostSeconds("van"));
            Assert.Equal(Smoke.ConfuseSeconds, CarPerks.ConfuseSeconds("turbo"));
            Assert.Equal(Charge.ButtonBurstSeconds, CarPerks.SmashSeconds("sedan"));
        }

        [Fact]
        public void OnlyTheTaxiShocks()
        {
            foreach (var c in Cars) Assert.Equal(c == "turbo", CarPerks.SmashIsShockwave(c));
        }

        [Fact]
        public void PricesAreTheSameForEveryCar()
        {
            // the perk is a stronger effect, never a cheaper power (a cheaper power = a faster bar)
            Assert.Equal(25f, PowerBar.Cost(PowerChoice.Boost));
            Assert.Equal(80f, PowerBar.Cost(PowerChoice.Shadow));
        }
    }
}
