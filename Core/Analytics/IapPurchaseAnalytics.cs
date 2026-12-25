namespace ThirdPartyService.Core.Analytics
{
    using System.Collections.Generic;

    // Reports a paid order the moment the store confirms it and its reward is granted. It lives here
    // so every IAP backend (Dummy, Unity IAP v4/v5) spells the event the same way, and the "iap_purchase"
    // name is written once. Previously the game fired this, which missed in-session shop buys; firing it
    // at the IAP layer covers both in-session and recovered purchases.
    public static class IapPurchaseAnalytics
    {
        public const string EventName = "iap_purchase";

        public static void SendPurchase(IReadOnlyList<IAnalyticsService> analyticsServices, string productId)
        {
            if (analyticsServices == null || string.IsNullOrEmpty(productId)) return;

            var eventParams = new Dictionary<string, string> { ["product_id"] = productId };
            foreach (var service in analyticsServices)
            {
                service?.SendEvent(EventName, eventParams);
            }
        }
    }
}
