using Xunit;

namespace Chase.Tests
{
    public class RemoveAdsTests
    {
        [Fact]
        public void ProductIdMatchesPlayConsole() => Assert.Equal("remove_ads", RemoveAds.ProductId);

        [Fact]
        public void OwnsWhenTheStoreReportsIt() => Assert.True(RemoveAds.Owns(new[] { "other", "remove_ads" }));

        [Fact]
        public void DoesNotOwnOtherProducts() => Assert.False(RemoveAds.Owns(new[] { "coins_100" }));

        [Fact]
        public void DoesNotOwnWithNoPurchases()
        {
            Assert.False(RemoveAds.Owns(new string[0]));
            Assert.False(RemoveAds.Owns(null));
        }

        [Fact]
        public void BuyLabelShowsThePrice() => Assert.Equal("REMOVE ADS  ₪9.90", RemoveAds.BuyLabel("REMOVE ADS", "₪9.90"));

        [Fact]
        public void BuyLabelWithoutAPrice() => Assert.Equal("REMOVE ADS", RemoveAds.BuyLabel("REMOVE ADS", ""));

        [Fact]
        public void OfferedWhenTheStoreCanSell() => Assert.True(new RemoveAdsOffer().ShouldOffer(false, true));

        [Fact]
        public void NeverOfferedToOwners() => Assert.False(new RemoveAdsOffer().ShouldOffer(true, true));

        [Fact]
        public void NotOfferedWhenTheStoreIsNotReady() => Assert.False(new RemoveAdsOffer().ShouldOffer(false, false));

        [Fact]
        public void OfferedOncePerSession()
        {
            var offer = new RemoveAdsOffer();
            offer.Offered();
            Assert.False(offer.ShouldOffer(false, true));
        }
    }
}
