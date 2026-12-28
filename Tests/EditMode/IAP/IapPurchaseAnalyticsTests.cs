namespace ThirdPartyService.Tests.EditMode.IAP
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using NUnit.Framework;
    using ThirdPartyService.Core.Analytics;
    using ThirdPartyService.ServiceImplementation.IAPService.DummyIAP;

    public sealed class IapPurchaseAnalyticsTests
    {
        private sealed class CapturingAnalytics : IAnalyticsService
        {
            public int                        Count;
            public string                     LastEvent;
            public Dictionary<string, string> LastParams;

            public void SendEvent(string eventName, Dictionary<string, string> eventParams)
            {
                this.Count++;
                this.LastEvent  = eventName;
                this.LastParams = eventParams;
            }
        }

        [Test]
        public void SendPurchase_WithAllFields_WritesEveryParam()
        {
            var capture = new CapturingAnalytics();

            IapPurchaseAnalytics.SendPurchase(new[] { capture }, "coin_pack_m", 4.99m, "USD", IAPPlacement_Shop);

            Assert.AreEqual(1, capture.Count);
            Assert.AreEqual(IapPurchaseAnalytics.EventName, capture.LastEvent);
            Assert.AreEqual("coin_pack_m", capture.LastParams["product_id"]);
            Assert.AreEqual("4.99", capture.LastParams["price"]);
            Assert.AreEqual("USD", capture.LastParams["currency"]);
            Assert.AreEqual("shop", capture.LastParams["placement"]);
        }

        // The event carries product_id even when nothing else is known (the Editor Dummy has no store
        // metadata), and unknown fields are left out rather than sent empty.
        [Test]
        public void SendPurchase_WithoutOptionalFields_SendsOnlyProductId()
        {
            var capture = new CapturingAnalytics();

            IapPurchaseAnalytics.SendPurchase(new[] { capture }, "coin_pack_m");

            Assert.AreEqual("coin_pack_m", capture.LastParams["product_id"]);
            Assert.IsFalse(capture.LastParams.ContainsKey("price"));
            Assert.IsFalse(capture.LastParams.ContainsKey("currency"));
            Assert.IsFalse(capture.LastParams.ContainsKey("placement"));
        }

        // price must read the same for every player regardless of their device locale.
        [Test]
        public void SendPurchase_FormatsPriceInvariant_UnderCommaDecimalCulture()
        {
            var capture   = new CapturingAnalytics();
            var original  = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); // decimal comma

            try
            {
                IapPurchaseAnalytics.SendPurchase(new[] { capture }, "coin_pack_m", 1234.50m, "EUR");
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }

            Assert.AreEqual("1234.50", capture.LastParams["price"]);
        }

        [Test]
        public void SendPurchase_WithNullServices_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => IapPurchaseAnalytics.SendPurchase(null, "coin_pack_m", 4.99m, "USD", "shop"));
        }

        // The Editor Dummy has no store, so it reports the purchase with the caller's placement and no
        // price or currency; this is the path EditMode and store-less builds exercise.
        [Test]
        public void DummyBuy_ReportsPurchase_WithPlacementAndNoPrice()
        {
            var capture = new CapturingAnalytics();
            var dummy   = new DummyIAPService(new[] { capture });

            dummy.BuyProductID("no_ads", placement: "home");

            Assert.AreEqual(1, capture.Count);
            Assert.AreEqual(IapPurchaseAnalytics.EventName, capture.LastEvent);
            Assert.AreEqual("no_ads", capture.LastParams["product_id"]);
            Assert.AreEqual("home", capture.LastParams["placement"]);
            Assert.IsFalse(capture.LastParams.ContainsKey("price"));
        }

        private const string IAPPlacement_Shop = "shop";
    }
}
