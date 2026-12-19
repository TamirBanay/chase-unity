using Chase;
using Xunit;

namespace Chase.Tests
{
    public class GarageStatsTests
    {
        [Fact]
        public void UpgradesShowAsAGoldBonus()
        {
            var r = GarageStats.Row(25f, 28.75f, 33.9f, false);
            Assert.Equal(85, r.Value);
            Assert.Equal(85 - 74, r.Bonus);
            Assert.True(r.Fill > r.BaseFill);
        }

        [Fact]
        public void LivesAreACount()
        {
            var r = GarageStats.Row(3f, 5f, 7f, true);
            Assert.Equal(5, r.Value);
            Assert.Equal(2, r.Bonus);
            Assert.Equal(3f / 7f, r.BaseFill, 3);
        }

        [Fact]
        public void TheBestCarFullyUpgradedFillsTheBar()
        {
            var r = GarageStats.Row(29.5f, 33.9f, 33.9f, false);
            Assert.Equal(100, r.Value);
            Assert.Equal(1f, r.Fill);
        }

        [Fact]
        public void NoUpgradesNoBonus()
        {
            var r = GarageStats.Row(23.5f, 23.5f, 33.9f, false);
            Assert.Equal(0, r.Bonus);
            Assert.Equal(r.BaseFill, r.Fill);
        }
    }
}
