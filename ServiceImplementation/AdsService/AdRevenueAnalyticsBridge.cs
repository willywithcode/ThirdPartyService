namespace ThirdPartyService.ServiceImplementation.AdsService
{
    using System;
    using System.Collections.Generic;
    using GameFoundation.Scripts.Patterns.SignalBus;
    using ThirdPartyService.Core.Analytics;
    using ThirdPartyService.Core.AdsService.Signals;
    using VContainer.Unity;

    // Fires the shared "revenue" event for every paid ad impression. Each mediation provider raises a
    // per-format On*AdRevenuePaidEventSignal carrying that impression's revenue; this bridges all of
    // them to the analytics services as revenue{type:"ads", price:<revenue>}, alongside the existing
    // ad_impression event. One subscriber covers every format and provider that raises the signals.
    public sealed class AdRevenueAnalyticsBridge : IStartable, IDisposable
    {
        private readonly SignalBus                        signalBus;
        private readonly IReadOnlyList<IAnalyticsService> analyticsServices;

        public AdRevenueAnalyticsBridge(SignalBus signalBus, IReadOnlyList<IAnalyticsService> analyticsServices = null)
        {
            this.signalBus         = signalBus;
            this.analyticsServices = analyticsServices;
        }

        public void Start()
        {
            this.signalBus.Subscribe<OnBannerAdRevenuePaidEventSignal>(this.OnBanner);
            this.signalBus.Subscribe<OnMRECAdRevenuePaidEventSignal>(this.OnMrec);
            this.signalBus.Subscribe<OnInterstitialAdRevenuePaidEventSignal>(this.OnInterstitial);
            this.signalBus.Subscribe<OnRewardedAdRevenuePaidEventSignal>(this.OnRewarded);
            this.signalBus.Subscribe<OnNativeAdRevenuePaidEventSignal>(this.OnNative);
            this.signalBus.Subscribe<OnAOAAdRevenuePaidEventSignal>(this.OnAoa);
        }

        private void OnBanner(OnBannerAdRevenuePaidEventSignal signal)             => this.Report(signal.Revenue);
        private void OnMrec(OnMRECAdRevenuePaidEventSignal signal)                 => this.Report(signal.Revenue);
        private void OnInterstitial(OnInterstitialAdRevenuePaidEventSignal signal) => this.Report(signal.Revenue);
        private void OnRewarded(OnRewardedAdRevenuePaidEventSignal signal)         => this.Report(signal.Revenue);
        private void OnNative(OnNativeAdRevenuePaidEventSignal signal)             => this.Report(signal.Revenue);
        private void OnAoa(OnAOAAdRevenuePaidEventSignal signal)                   => this.Report(signal.Revenue);

        private void Report(double revenue) =>
            RevenueAnalytics.Send(this.analyticsServices, RevenueAnalytics.AdsType, revenue);

        public void Dispose()
        {
            this.signalBus.Unsubscribe<OnBannerAdRevenuePaidEventSignal>(this.OnBanner);
            this.signalBus.Unsubscribe<OnMRECAdRevenuePaidEventSignal>(this.OnMrec);
            this.signalBus.Unsubscribe<OnInterstitialAdRevenuePaidEventSignal>(this.OnInterstitial);
            this.signalBus.Unsubscribe<OnRewardedAdRevenuePaidEventSignal>(this.OnRewarded);
            this.signalBus.Unsubscribe<OnNativeAdRevenuePaidEventSignal>(this.OnNative);
            this.signalBus.Unsubscribe<OnAOAAdRevenuePaidEventSignal>(this.OnAoa);
        }
    }
}
