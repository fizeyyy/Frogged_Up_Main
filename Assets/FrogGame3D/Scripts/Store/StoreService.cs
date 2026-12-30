using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

namespace FroggedUp
{
    /// <summary>
    /// The only way the game sells something for real money, through Google Play or the App Store. Lives through scene changes.
    /// A purchase counts as delivered only after the save was written. Until then the store keeps it and hands it out again,
    /// also after a crash.
    /// </summary>
    public class StoreService : MonoBehaviour
    {
        private static StoreService instance;

        private readonly List<PendingOrder> waiting = new List<PendingOrder>();
        private List<OfferData> offers;
        private PurchasingController controller;
        private PlayerAccount account;
        private string store;
        private bool connecting, connected, fetching;

        /// <summary>Whether this platform has a store. Elsewhere the package would fall back to a fake one that costs nothing.</summary>
        public bool IsSupported => controller != null;
        public bool IsBuying { get; private set; }
        /// <summary>Counts up whenever prices or the state of a purchase change.</summary>
        public int Version { get; private set; }

        /// <summary>Paid and saved.</summary>
        public event Action<OfferData> Delivered;
        /// <summary>Paid, but somebody has to approve it first, such as a parent.</summary>
        public event Action Deferred;
        public event Action<string> Failed;

        public static StoreService Get(ProgressionConfig config)
        {
            if (instance != null) return instance;
            instance = new GameObject("Store").AddComponent<StoreService>();
            DontDestroyOnLoad(instance.gameObject);
            instance.offers = config.offers.FindAll(offer => offer.IsPurchase);
#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS
            if (instance.offers.Count > 0) instance.Prepare();
#endif
            return instance;
        }

        private void Prepare()
        {
            store = UnityIAPServices.GetDefaultStore();
            controller = new PurchasingController(store);
            controller.OnStoreConnected += _ =>
            {
                connecting = false;
                connected = true;
                Fetch();
            };
            controller.OnStoreDisconnected += (_, failure) =>
            {
                connecting = connected = fetching = IsBuying = false;
                Version++;
                Debug.LogWarning($"No connection to the store: {failure.Message}");
            };
            controller.OnProductsFetched += (_, products) =>
            {
                fetching = false;
                Version++;
                // Purchases that were paid but never delivered.
                controller.FetchPurchases(store);
            };
            controller.OnProductsFetchFailed += (_, failure) =>
            {
                fetching = false;
                Version++;
                Debug.LogWarning($"The store does not know these products: {string.Join(", ", failure.FailedFetchProducts.Select(item => item.id))}. {failure.FailureReason}");
            };
            controller.OnPurchasesFetched += (_, orders) => { };
            controller.OnPurchasesFetchFailed += (_, failure) => Debug.LogWarning($"Earlier purchases could not be read: {failure.Message}");
            controller.OnPurchasePending += (_, order) =>
            {
                Finish();
                waiting.Add(order);
                Deliver();
            };
            controller.OnPurchaseConfirmed += (_, order) =>
            {
                // The store will offer it again, and the account knows that it was delivered.
                if (order is FailedOrder failed) Debug.LogWarning($"A purchase could not be confirmed: {failed.FailureReason} {failed.Details}");
            };
            controller.OnPurchaseDeferred += (_, order) =>
            {
                Finish();
                Deferred?.Invoke();
            };
            controller.OnPurchaseFailed += (_, order) =>
            {
                Finish();
                if (order.FailureReason == PurchaseFailureReason.UserCancelled) return;
                Debug.LogWarning($"Purchase failed: {order.FailureReason} {order.Details}");
                Failed?.Invoke(order.FailureReason == PurchaseFailureReason.PaymentDeclined ? "The payment was declined" : "The purchase did not go through");
            };
            Refresh();
        }

        /// <summary>Tries again to reach the store if that did not work before.</summary>
        public void Refresh()
        {
            if (!IsSupported || connecting || fetching) return;
            if (!connected) Connect();
            else if (offers.Exists(offer => Find(offer) == null)) Fetch();
        }

        private async void Connect()
        {
            connecting = true;
            try
            {
                await controller.Connect(store);
            }
            catch (Exception error)
            {
                connecting = false;
                Debug.LogWarning($"No connection to the store: {error.Message}");
            }
        }

        private void Fetch()
        {
            fetching = true;
            controller.FetchProducts(offers.ConvertAll(offer => new ProductDefinition(offer.productId, ProductType.Consumable)), store);
        }

        private Product Find(OfferData offer)
        {
            Product product = connected ? controller.GetProductById(offer.productId, store) : null;
            return product != null && product.availableToPurchase ? product : null;
        }

        /// <summary>The price in the player's currency, or null while it cannot be bought.</summary>
        public string GetPrice(OfferData offer)
        {
            Product product = IsSupported ? Find(offer) : null;
            if (product == null) return null;
#if UNITY_EDITOR
            // The fake store asks one cent for everything.
            return offer.testPrice;
#else
            // Fonts for games rarely have the special spaces that stores like to use.
            return product.metadata.localizedPriceString.Replace('\u00A0', ' ').Replace('\u202F', ' ');
#endif
        }

        /// <summary>The same price without a currency symbol, for fonts that do not have it.</summary>
        public string GetPlainPrice(OfferData offer)
        {
            Product product = IsSupported ? Find(offer) : null;
            return product == null ? null : $"{product.metadata.isoCurrencyCode} {product.metadata.localizedPrice:0.##}";
        }

        /// <summary>Opens the payment window of the store.</summary>
        public void Buy(OfferData offer)
        {
            Product product = IsSupported && !IsBuying ? Find(offer) : null;
            if (product == null) return;
            IsBuying = true;
            Version++;
            controller.PurchaseProduct(product);
        }

        /// <summary>
        /// Purchases are paid into this account. Null during a battle, which works with a copy of its own: whatever arrives meanwhile
        /// waits for the menu.
        /// </summary>
        public void Attach(PlayerAccount playerAccount)
        {
            account = playerAccount;
            Deliver();
        }

        private void Finish()
        {
            IsBuying = false;
            Version++;
        }

        private void Deliver()
        {
            if (account == null) return;
            foreach (PendingOrder order in waiting.ToArray())
            {
                string id = order.CartOrdered.Items().FirstOrDefault()?.Product.definition.id;
                OfferData offer = offers.Find(item => item.productId == id);
                if (offer == null)
                {
                    // Not confirmed, so a later version that knows it can still deliver it.
                    waiting.Remove(order);
                    Debug.LogWarning($"A purchase of the unknown product {id} is waiting.");
                    continue;
                }
                PurchaseResult result = account.Deliver(offer, order.Info.TransactionID);
                if (result == PurchaseResult.Unavailable)
                {
                    Failed?.Invoke("Saving failed. Your purchase is safe, please restart the game.");
                    continue;
                }
                waiting.Remove(order);
                controller.ConfirmPurchase(order);
                if (result == PurchaseResult.Done) Delivered?.Invoke(offer);
            }
        }
    }
}
