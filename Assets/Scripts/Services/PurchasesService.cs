using System;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// In-app purchases: today only "Remove ads" (see RemoveAds). Google Play on Android devices, a fake store in the
    /// editor, none elsewhere (iOS comes later and needs an Apple developer account).
    /// </summary>
    public interface IPurchasesService
    {
        /// <summary>True when the store is connected and can sell Remove ads now.</summary>
        bool Ready { get; }

        /// <summary>The store's local price for Remove ads (like "₪9.90"), or "" while unknown.</summary>
        string RemoveAdsPrice { get; }

        void BuyRemoveAds();

        /// <summary>Asks the store again what this account owns. A bought Remove ads comes back through OnRemoveAds.</summary>
        void Restore();

        /// <summary>Remove ads is owned: just bought, or found on the account (on start or by Restore).</summary>
        event Action OnRemoveAds;

        /// <summary>A Loc key for a short note to the player (purchase pending, failed, nothing to restore...).</summary>
        event Action<string> OnNote;
    }

    /// <summary>No store on this platform: nothing to sell, so the buttons stay hidden.</summary>
    public class NoPurchases : IPurchasesService
    {
        public bool Ready => false;
        public string RemoveAdsPrice => "";
        public void BuyRemoveAds() { }
        public void Restore() { }
        public event Action OnRemoveAds { add { } remove { } }
        public event Action<string> OnNote { add { } remove { } }
    }

    /// <summary>The editor's stand-in: buying succeeds at once, so the flow can be tried without a store.</summary>
    public class FakePurchases : MonoBehaviour, IPurchasesService
    {
        bool owned;
        public bool Ready => true;
        public string RemoveAdsPrice => "₪9.90";
        public event Action OnRemoveAds;
        public event Action<string> OnNote;

        public void BuyRemoveAds()
        {
            owned = true;
            Debug.Log("[Purchases] Fake store: Remove ads bought");
            OnRemoveAds?.Invoke();
        }

        public void Restore()
        {
            if (owned) OnRemoveAds?.Invoke();
            OnNote?.Invoke(owned ? "restored" : "nothingRestored");
        }
    }
}
