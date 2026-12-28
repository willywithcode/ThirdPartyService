namespace ThirdPartyService.Core.Analytics
{
    using System.Collections.Generic;
    using System.Globalization;

    // Reports a paid order the moment the store confirms it and its reward is granted. It lives here
    // so every IAP backend (Dummy, Unity IAP v4/v5) spells the event the same way, and the "iap_purchase"
    // name is written once. Previously the game fired this, which missed in-session shop buys; firing it
    // at the IAP layer covers both in-session and recovered purchases.
    public static class IapPurchaseAnalytics
    {
        public const string EventName = "iap_purchase";

        // A purchase recovered on app start or by Restore has no in-session buy context, so no caller
        // supplied a placement; it is reported with this value in place of where the player bought.
        public const string RestoredPlacement = "restored";

        // product_id is always sent. price (invariant-culture decimal) and currency (ISO code) come
        // from the store product's metadata; placement is where the player bought (e.g. "shop", "home",
        // or RestoredPlacement for a recovered order). Each optional field is omitted when unknown
        // rather than sent empty, so the Editor Dummy (no real price) reports product_id and placement.
        public static void SendPurchase(
            IReadOnlyList<IAnalyticsService> analyticsServices,
            string                           productId,
            decimal                          price     = 0m,
            string                           currency  = null,
            string                           placement = null)
        {
            if (analyticsServices == null || string.IsNullOrEmpty(productId)) return;

            var eventParams = new Dictionary<string, string> { ["product_id"] = productId };
            if (price > 0m) eventParams["price"] = price.ToString(CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(currency)) eventParams["currency"] = currency;
            if (!string.IsNullOrEmpty(placement)) eventParams["placement"] = placement;

            foreach (var service in analyticsServices)
            {
                service?.SendEvent(EventName, eventParams);
            }
        }
    }
}
