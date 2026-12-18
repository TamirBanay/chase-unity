using System.Collections.Generic;

namespace Chase
{
    /// <summary>
    /// The one thing the game sells: "Remove ads", a one-time (non-consumable) purchase.
    /// Owning it turns off the interstitials between runs; the rewarded "continue" ad stays, because the player
    /// chooses it. Pure C# (no UnityEngine) so it is unit-tested.
    /// </summary>
    public static class RemoveAds
    {
        /// <summary>The product id. It must match the in-app product created in Play Console.</summary>
        public const string ProductId = "remove_ads";

        /// <summary>True when the product ids a store reports as bought include Remove ads.</summary>
        public static bool Owns(IEnumerable<string> productIds)
        {
            if (productIds == null) return false;
            foreach (var id in productIds)
                if (id == ProductId) return true;
            return false;
        }

        /// <summary>Text for the buy button: the store's local price when known, else the label alone.</summary>
        public static string BuyLabel(string label, string price) =>
            string.IsNullOrEmpty(price) ? label : label + "  " + price;
    }

    /// <summary>
    /// When to offer Remove ads after an interstitial: at most once per session, never to someone who owns it,
    /// and only when the store can sell it right now. A gentle reminder, not a nag.
    /// </summary>
    public class RemoveAdsOffer
    {
        bool offered;

        public bool ShouldOffer(bool noAds, bool storeReady) => !offered && !noAds && storeReady;

        /// <summary>Call when the offer was shown.</summary>
        public void Offered() => offered = true;
    }
}
