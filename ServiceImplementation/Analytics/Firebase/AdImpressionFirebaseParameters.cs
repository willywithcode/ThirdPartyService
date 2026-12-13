namespace ThirdPartyService.ServiceImplementation.Analytics.Firebase
{
    using System.Collections.Generic;
    using ThirdPartyService.Core.Analytics;

    public static class AdImpressionFirebaseParameters
    {
        public static Dictionary<string, object> Map(AdImpression impression)
        {
            var parameters = new Dictionary<string, object>
            {
                ["ad_platform"] = impression.AdPlatform ?? "",
                ["ad_source"] = impression.AdNetwork ?? "",
                ["ad_format"] = impression.AdFormat ?? "",
                ["ad_unit_name"] = impression.AdUnitName ?? "",
                ["currency"] = impression.Currency ?? "",
            };
            if (impression.Revenue.HasValue) parameters["value"] = impression.Revenue.Value;
            if (!string.IsNullOrEmpty(impression.Placement)) parameters["placement"] = impression.Placement;
            return parameters;
        }
    }
}
