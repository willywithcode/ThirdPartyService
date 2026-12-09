#if MAX
namespace ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Banner
{
    using System;
    using GameFoundation.Scripts.Patterns.SignalBus;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Blueprints;
    using ThirdPartyService.Core.AdsService.BannerAds;
    using ThirdPartyService.Core.AdsService.Signals;
    using UnityEngine;

    public class MAXBannerAdsService : IBannerAdsService, IBannerLoadState
    {
        private readonly APPLOVINBlueprintService applovinBlueprintService;
        private readonly SignalBus                signalBus;

        public MAXBannerAdsService(
            APPLOVINBlueprintService applovinBlueprintService,
            SignalBus                signalBus
        )
        {
            this.applovinBlueprintService = applovinBlueprintService;
            this.signalBus                = signalBus;
        }

        private readonly MaxBannerVisibility visibility = new();
        private          bool                isCreated;
        private readonly string              AD_FLATFORM = "MAX";

        public event Action BannerLoadStateChanged;

        private string AdUnitId => this.applovinBlueprintService.GetBlueprint().Current.bannerAdUnitId;

        public int GetPriority() => this.applovinBlueprintService.GetBlueprint().priorityBannerAds;

        // Called by Setup once the SDK is initialized. MAX starts loading when the banner is created
        // and refreshes it by itself; the banner stays hidden until ShowBanner.
        public void Initialize()
        {
            if (this.isCreated) return;
            if (string.IsNullOrEmpty(this.AdUnitId))
            {
                Debug.LogWarning("[MAX] No banner ad unit id in APPLOVINSetting for this platform.");
                return;
            }

            var adViewConfiguration = new MaxSdkBase.AdViewConfiguration(ConvertPosition(this.applovinBlueprintService.GetBlueprint().bannerPosition));
            MaxSdk.CreateBanner(this.AdUnitId, adViewConfiguration);

            MaxSdk.SetBannerBackgroundColor(this.AdUnitId, Color.white);

            MaxSdkCallbacks.Banner.OnAdLoadedEvent      += this.OnBannerAdLoadedEvent;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent  += this.OnBannerAdLoadFailedEvent;
            MaxSdkCallbacks.Banner.OnAdClickedEvent     += this.OnBannerAdClickedEvent;
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += this.OnBannerAdRevenuePaidEvent;
            MaxSdkCallbacks.Banner.OnAdExpandedEvent    += this.OnBannerAdExpandedEvent;
            MaxSdkCallbacks.Banner.OnAdCollapsedEvent   += this.OnBannerAdCollapsedEvent;
            this.isCreated = true;
        }

        // The AdsService aggregator shows the banner only once IsBannerLoaded is true, so the ad object
        // exists here; a show without one is only remembered.
        public void ShowBanner(BannerPosition bannerPosition = BannerPosition.BottomCenter)
        {
            if (this.isCreated)
            {
                MaxSdk.UpdateBannerPosition(this.AdUnitId, ConvertPosition(bannerPosition));
                MaxSdk.ShowBanner(this.AdUnitId);
            }
            this.signalBus.Fire<OnShowBannerSignal>(new(this.AD_FLATFORM, ""));
            this.Announce(this.visibility.SetShown(true));
        }

        public void HideBanner()
        {
            if (this.isCreated) MaxSdk.HideBanner(this.AdUnitId);
            this.signalBus.Fire<OnHideBannerSignal>(new(this.AD_FLATFORM, ""));
            this.Announce(this.visibility.SetShown(false));
        }

        // In pixels, like every other banner provider; 0 while the banner is not on screen.
        public float GetBannerHeight() => this.visibility.Visible ? HeightPixels() : 0f;

        public bool IsInitialized() => this.isCreated;

        public bool IsShown() => this.visibility.Visible;

        // True from the first successful load on: MAX keeps the last ad on screen when a refresh fails.
        public bool IsBannerLoaded() => this.visibility.Loaded;

        private static float HeightPixels()
        {
            var dp  = MaxSdkUtils.GetAdaptiveBannerHeight();
            var dpi = Screen.dpi;
            return dpi > 0f ? dp * dpi / 160f : dp;
        }

        // MAX has no "banner displayed" callback, so the banner counts as on screen when it is both
        // loaded and shown. AdsGate moves the gameplay UI on this signal.
        private void Announce(bool? visible)
        {
            if (visible.HasValue) this.signalBus.Fire(new OnBannerVisibilityChangedSignal(visible.Value, visible.Value ? HeightPixels() : 0f));
        }

        #region Callbacks

        private void OnBannerAdCollapsedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
            this.signalBus.Fire<OnBannerAdCollapsedEventSignal>(new(this.AD_FLATFORM, adInfo.Placement));
        }

        private void OnBannerAdExpandedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
            this.signalBus.Fire<OnBannerAdExpandedEventSignal>(new(this.AD_FLATFORM, adInfo.Placement));
        }

        private void OnBannerAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
            this.signalBus.Fire<OnBannerAdRevenuePaidEventSignal>(new(this.AD_FLATFORM, adInfo.Placement, adInfo.Revenue, adInfo.RevenuePrecision));
        }

        private void OnBannerAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
            this.signalBus.Fire<OnBannerAdClickedEventSignal>(new(this.AD_FLATFORM, adInfo.Placement));
        }

        private void OnBannerAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo adInfo) {
            this.signalBus.Fire<OnBannerAdLoadFailedEventSignal>(new(this.AD_FLATFORM, adInfo.Message));
        }

        private void OnBannerAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
            var first = !this.visibility.Loaded;
            this.Announce(this.visibility.SetLoaded());
            this.signalBus.Fire<OnBannerAdLoadedEventSignal>(new(this.AD_FLATFORM, adInfo.Placement));
            if (first) this.BannerLoadStateChanged?.Invoke();
        }

        #endregion

        private static MaxSdkBase.AdViewPosition ConvertPosition(BannerPosition position)
        {
            return position switch
            {
                BannerPosition.TopLeft      => MaxSdkBase.AdViewPosition.TopLeft,
                BannerPosition.TopCenter    => MaxSdkBase.AdViewPosition.TopCenter,
                BannerPosition.TopRight     => MaxSdkBase.AdViewPosition.TopRight,
                BannerPosition.Centered     => MaxSdkBase.AdViewPosition.Centered,
                BannerPosition.CenterLeft   => MaxSdkBase.AdViewPosition.CenterLeft,
                BannerPosition.CenterRight  => MaxSdkBase.AdViewPosition.CenterRight,
                BannerPosition.BottomLeft   => MaxSdkBase.AdViewPosition.BottomLeft,
                BannerPosition.BottomCenter => MaxSdkBase.AdViewPosition.BottomCenter,
                BannerPosition.BottomRight  => MaxSdkBase.AdViewPosition.BottomRight,
                _                           => MaxSdkBase.AdViewPosition.BottomCenter
            };
        }
    }
}
#endif
