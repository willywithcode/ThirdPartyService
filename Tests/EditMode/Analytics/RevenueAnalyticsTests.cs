namespace ThirdPartyService.Tests.EditMode.Analytics
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using GameFoundation.Scripts.Patterns.SignalBus;
    using NUnit.Framework;
    using ThirdPartyService.Core.AdsService.Signals;
    using ThirdPartyService.Core.Analytics;
    using ThirdPartyService.Core.IAPService;
    using ThirdPartyService.ServiceImplementation.AdsService;
    using ThirdPartyService.ServiceImplementation.IAPService.DummyIAP;

    public sealed class RevenueAnalyticsTests
    {
        private sealed class CapturingAnalytics : IAnalyticsService
        {
            public readonly List<(string name, Dictionary<string, string> p)> Events = new();

            public void SendEvent(string eventName, Dictionary<string, string> eventParams) =>
                this.Events.Add((eventName, eventParams));
        }

        [Test]
        public void Send_WritesTypeAndPrice()
        {
            var capture = new CapturingAnalytics();

            RevenueAnalytics.Send(new[] { capture }, RevenueAnalytics.AdsType, 0.0123d);

            Assert.AreEqual(1, capture.Events.Count);
            Assert.AreEqual(RevenueAnalytics.EventName, capture.Events[0].name);
            Assert.AreEqual("ads", capture.Events[0].p["type"]);
            Assert.AreEqual("0.0123", capture.Events[0].p["price"]);
        }

        // A non-positive price carries no revenue, so nothing is sent.
        [Test]
        public void Send_SkipsZeroOrNegativePrice()
        {
            var capture = new CapturingAnalytics();

            RevenueAnalytics.Send(new[] { capture }, RevenueAnalytics.IapType, 0d);
            RevenueAnalytics.Send(new[] { capture }, RevenueAnalytics.IapType, -1d);

            Assert.AreEqual(0, capture.Events.Count);
        }

        // price must read the same for every player regardless of their device locale.
        [Test]
        public void Send_FormatsPriceInvariant_UnderCommaDecimalCulture()
        {
            var capture  = new CapturingAnalytics();
            var original = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); // decimal comma

            try
            {
                RevenueAnalytics.Send(new[] { capture }, RevenueAnalytics.IapType, 4.99d);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }

            Assert.AreEqual("4.99", capture.Events[0].p["price"]);
        }

        [Test]
        public void Send_WithNullServices_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => RevenueAnalytics.Send(null, RevenueAnalytics.AdsType, 1d));
        }

        // A simulated IAP buy reports the pack's authored default price as revenue.
        [Test]
        public void DummyBuy_ReportsIapRevenue_FromCatalogDefaultPrice()
        {
            var capture = new CapturingAnalytics();
            var dummy   = new DummyIAPService(new[] { capture });
            dummy.InitIapServices(new Dictionary<string, IAPModel>
            {
                ["coins_s"] = new IAPModel("coins_s", ProductType.Consumable, 1.99d),
            });

            dummy.BuyProductID("coins_s");

            var revenue = capture.Events.Find(e => e.name == RevenueAnalytics.EventName);
            Assert.AreEqual(RevenueAnalytics.EventName, revenue.name);
            Assert.AreEqual("iap", revenue.p["type"]);
            Assert.AreEqual("1.99", revenue.p["price"]);
        }

        // Every per-format ad-revenue signal becomes one revenue{type:ads} event.
        [Test]
        public void AdBridge_FiresAdsRevenue_OnEachPaidSignal()
        {
            var capture   = new CapturingAnalytics();
            var signalBus = new SignalBus();
            var bridge    = new AdRevenueAnalyticsBridge(signalBus, new[] { capture });
            bridge.Start();

            signalBus.Fire(new OnRewardedAdRevenuePaidEventSignal("AppLovin", "rewarded", 0.0125d, "USD"));
            signalBus.Fire(new OnInterstitialAdRevenuePaidEventSignal("AppLovin", "inter", 0.02d, "USD", "unit"));

            Assert.AreEqual(2, capture.Events.Count);
            Assert.AreEqual(RevenueAnalytics.EventName, capture.Events[0].name);
            Assert.AreEqual("ads", capture.Events[0].p["type"]);
            Assert.AreEqual("0.0125", capture.Events[0].p["price"]);
            Assert.AreEqual("0.02", capture.Events[1].p["price"]);

            bridge.Dispose();
            signalBus.Fire(new OnRewardedAdRevenuePaidEventSignal("AppLovin", "rewarded", 0.03d, "USD"));
            Assert.AreEqual(2, capture.Events.Count, "No events after dispose unsubscribes.");
        }
    }
}
