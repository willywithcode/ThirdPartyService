namespace ThirdPartyService.Core.Analytics
{
    using System.Collections.Generic;
    using System.Globalization;

    // Reports monetisation revenue under one event name, so IAP and ad revenue land in the same place.
    // It lives here so every caller (the IAP backends and the ad-revenue bridge) spells the "revenue"
    // event and its params the same way. "type" is "iap" (a pack's default price) or "ads" (an ad
    // impression's reported revenue); "price" is that value as a plain invariant-culture number. No
    // currency is sent: callers report a single USD-equivalent value.
    public static class RevenueAnalytics
    {
        public const string EventName = "revenue";
        public const string IapType   = "iap";
        public const string AdsType   = "ads";

        public static void Send(IReadOnlyList<IAnalyticsService> analyticsServices, string type, double price)
        {
            // A non-positive price carries no revenue (an unpriced pack, or an impression the SDK
            // reported as zero), so it is dropped rather than sent as "0".
            if (analyticsServices == null || string.IsNullOrEmpty(type) || price <= 0d) return;

            var eventParams = new Dictionary<string, string>
            {
                ["type"]  = type,
                ["price"] = price.ToString(CultureInfo.InvariantCulture),
            };
            foreach (var service in analyticsServices)
            {
                service?.SendEvent(EventName, eventParams);
            }
        }
    }
}
