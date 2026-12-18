#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Chase
{
    /// <summary>
    /// Google Play Billing through Unity IAP v5 (PurchasingController). Sells the one non-consumable product
    /// RemoveAds.ProductId. On connect it fetches the product, then the account's purchases, so a player who bought
    /// Remove ads gets it back by itself after a reinstall or on a new phone; Restore asks again by hand.
    /// The purchase is granted before it is confirmed (acknowledged), so it is never lost in between: Google
    /// refunds a purchase that stays unacknowledged for three days.
    /// </summary>
    public class GooglePlayPurchases : MonoBehaviour, IPurchasesService
    {
        PurchasingController store;
        string storeName;
        Product product;
        bool restoring;

        public bool Ready => product != null && product.availableToPurchase;
        public string RemoveAdsPrice => product?.metadata?.localizedPriceString ?? "";
        public event Action OnRemoveAds;
        public event Action<string> OnNote;

        async void Start()
        {
            storeName = UnityIAPServices.GetDefaultStore();
            store = new PurchasingController(storeName);

            // every event is subscribed before Connect
            store.OnStoreConnected += s => store.FetchProducts(
                new List<ProductDefinition> { new ProductDefinition(RemoveAds.ProductId, ProductType.NonConsumable) }, s);
            store.OnStoreDisconnected += (s, failure) => Debug.LogWarning($"[Purchases] {s} disconnected: {failure.Message}");
            store.OnProductsFetched += (s, products) =>
            {
                product = store.GetProductById(RemoveAds.ProductId, s);
                store.FetchPurchases(s);
            };
            store.OnProductsFetchFailed += (s, failure) => Debug.LogWarning($"[Purchases] products not fetched: {failure.FailureReason}");
            store.OnPurchasesFetched += (s, orders) => PurchasesFetched(orders);
            store.OnPurchasesFetchFailed += (s, failure) =>
            {
                Debug.LogWarning($"[Purchases] purchases not fetched: {failure.Message}");
                if (restoring) { restoring = false; OnNote?.Invoke("restoreFailed"); }
            };
            store.OnPurchasePending += (s, order) =>
            {
                if (Contains(order)) OnRemoveAds?.Invoke(); // grant (the game saves it), then confirm
                store.ConfirmPurchase(order);
            };
            store.OnPurchaseConfirmed += (s, order) =>
            {
                if (order is FailedOrder failed) Debug.LogWarning($"[Purchases] confirm failed: {failed.FailureReason} {failed.Details}");
            };
            store.OnPurchaseFailed += (s, failed) =>
            {
                Debug.LogWarning($"[Purchases] purchase failed: {failed.FailureReason} {failed.Details}");
                if (failed.FailureReason != PurchaseFailureReason.UserCancelled) OnNote?.Invoke("buyFailed");
            };
            store.OnPurchaseDeferred += (s, deferred) => OnNote?.Invoke("buyPending");

            await store.Connect();
        }

        void PurchasesFetched(Orders orders)
        {
            bool owned = false;
            foreach (var order in orders.ConfirmedOrders) owned |= Contains(order);
            if (owned) OnRemoveAds?.Invoke();
            if (restoring)
            {
                restoring = false;
                OnNote?.Invoke(owned ? "restored" : "nothingRestored");
            }
        }

        static bool Contains(Order order)
        {
            var ids = new List<string>();
            foreach (var item in order.CartOrdered.Items())
                if (item.Product?.definition != null) ids.Add(item.Product.definition.id);
            return RemoveAds.Owns(ids);
        }

        public void BuyRemoveAds()
        {
            if (Ready) store.PurchaseProduct(product);
            else OnNote?.Invoke("storeNotReady");
        }

        public void Restore()
        {
            if (store == null) { OnNote?.Invoke("storeNotReady"); return; }
            restoring = true;
            store.FetchPurchases(storeName);
        }
    }
}
#endif
