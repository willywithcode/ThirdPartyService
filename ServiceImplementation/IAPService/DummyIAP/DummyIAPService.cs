namespace ThirdPartyService.ServiceImplementation.IAPService.DummyIAP
{
    using System;
    using System.Collections.Generic;
    using ThirdPartyService.Core.Analytics;
    using ThirdPartyService.Core.IAPService;

    public class DummyIAPService : IIAPService
    {
        private readonly IReadOnlyList<IAnalyticsService> analyticsServices;
        private Dictionary<string, IAPModel>              iapPacks;

        public DummyIAPService(IReadOnlyList<IAnalyticsService> analyticsServices = null)
        {
            this.analyticsServices = analyticsServices;
        }

        public bool IsInitialized => true;

        public void InitIapServices(Dictionary<string, IAPModel> iapPack, string environment = "production")
        {
            // Keep the catalog so a simulated purchase can report the pack's authored price as revenue.
            this.iapPacks = iapPack;
        }

        public void BuyProductID(string productId, Action<string> onComplete = null, Action<string> onFailed = null, string placement = null)
        {
            // Simulate a successful purchase: grant the reward, then report it. There is no real store
            // metadata here, so no price or currency is sent; the caller's placement still carries through.
            onComplete?.Invoke(productId);
            IapPurchaseAnalytics.SendPurchase(this.analyticsServices, productId, placement: placement);

            // Report the pack's authored price as revenue, matching the real backends.
            if (this.iapPacks != null && this.iapPacks.TryGetValue(productId, out var pack))
                RevenueAnalytics.Send(this.analyticsServices, RevenueAnalytics.IapType, pack.DefaultPrice);
        }

        public string GetPriceById(string productId, string defaultPrice)
        {
            // Return a dummy price
            return defaultPrice;
        }

        public void RestorePurchases(Action onComplete)
        {
            // Simulate restoring purchases
            onComplete?.Invoke();
        }

        public bool IsProductOwned(string productId)
        {
            // Simulate that no products are owned
            return false;
        }

        public bool IsProductAvailable(string productId)
        {
            // Simulate that all products are available
            return true;
        }

        public ProductData GetProductData(string productId)
        {
            // Return dummy product data
            return new()
            {
                Id           = productId,
                Price        = 0.0m,
                CurrencyCode = "USD"
            };
        }
    }
}