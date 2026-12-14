#if MAX
namespace ThirdPartyService.ServiceImplementation.AdsService.AppLovin
{
    using System;
    using Cysharp.Threading.Tasks;
    using ThirdPartyService.Core.Analytics;
    using ThirdPartyService.Core.ConsentService;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Banner;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Blueprints;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Interstitials;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Rewarded;
    using ThirdPartyService.ServiceImplementation.ConsentService;
    using UnityEngine;
    using VContainer.Unity;

    // Starts MAX once the consent step is done, then initializes the enabled ad services. Runs at
    // Start, after the blueprint services' Initialize has loaded APPLOVINSetting.
    //
    // The Editor and development builds always start the SDK; a release build only when
    // APPLOVINSetting.startSdkInReleaseBuilds is on. When it is not started the services never load,
    // and every show fails through its own failure callback. MAX reads its SDK key from
    // AppLovin > Integration Manager. No MAX user id is set.
    public class Setup : IStartable, IDisposable
    {
        // The ad_impression platform name; MAX reports revenue in USD.
        public const string AdPlatform = "AppLovin";

        public static bool IsEditorOrDevelopmentBuild =>
            #if DEVELOPMENT_BUILD || UNITY_EDITOR
            true;
            #else
            false;
            #endif

        public static bool ShouldStartSdk(bool editorOrDevelopmentBuild, bool startSdkInReleaseBuilds) =>
            editorOrDevelopmentBuild || startSdkInReleaseBuilds;

        // Waits for the consent step, sets every privacy choice that is known, then starts the SDK.
        // AdSurge (a MAX custom network) needs do-not-sell and has-user-consent before init.
        public static async UniTask StartAfterConsentAsync(
            IConsentService    consent,
            ICcpaConsentReader ccpa,
            IGdprConsentReader gdpr,
            Action<bool>       setDoNotSell,
            Action<bool>       setHasUserConsent,
            Action             initializeSdk
        )
        {
            await consent.GatherConsentAsync();
            ApplyKnownPrivacyChoices(ccpa, gdpr, setDoNotSell, setHasUserConsent);
            initializeSdk();
        }

        public static void ApplyKnownPrivacyChoices(ICcpaConsentReader ccpa, IGdprConsentReader gdpr, Action<bool> setDoNotSell, Action<bool> setHasUserConsent)
        {
            var optedOut = ccpa.ReadOptOut();
            if (optedOut.HasValue) setDoNotSell(optedOut.Value);
            var consented = gdpr.ReadHasConsent();
            if (consented.HasValue) setHasUserConsent(consented.Value);
        }

        public static AdImpression ToImpression(string format, string adUnitId, string networkName, double revenue, string placement = null) =>
            new(AdPlatform, networkName, format, adUnitId, revenue, "USD", string.IsNullOrEmpty(placement) ? null : placement);

        private readonly MAXBannerAdsService        bannerAdsService;
        private readonly MAXInterstitialsAdsService interstitialsAdsService;
        private readonly MAXRewardedAdsService      rewardedAdsService;
        private readonly APPLOVINBlueprintService   applovinBlueprintService;
        private readonly IConsentService            consent;
        private readonly ICcpaConsentReader         ccpa;
        private readonly IGdprConsentReader         gdpr;
        private readonly IAdRevenueService          analytics;

        public Setup(
            MAXBannerAdsService        bannerAdsService,
            MAXInterstitialsAdsService interstitialsAdsService,
            MAXRewardedAdsService      rewardedAdsService,
            APPLOVINBlueprintService   applovinBlueprintService,
            IConsentService            consent,
            ICcpaConsentReader         ccpa,
            IGdprConsentReader         gdpr,
            IAdRevenueService          analytics
        )
        {
            this.bannerAdsService         = bannerAdsService;
            this.interstitialsAdsService  = interstitialsAdsService;
            this.rewardedAdsService       = rewardedAdsService;
            this.applovinBlueprintService = applovinBlueprintService;
            this.consent                  = consent;
            this.ccpa                     = ccpa;
            this.gdpr                     = gdpr;
            this.analytics                = analytics;
        }

        public void Start()
        {
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent       += this.OnBannerRevenue;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += this.OnInterstitialRevenue;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent     += this.OnRewardedRevenue;
            if (this.consent is IConsentUpdates updates) updates.PrivacyOptionsCompleted += this.OnPrivacyOptionsCompleted;

            var settings = this.applovinBlueprintService.GetBlueprint();
            if (settings == null)
            {
                Debug.LogWarning("[MAX] APPLOVINSetting not loaded; the SDK is not started.");
                return;
            }
            if (!ShouldStartSdk(IsEditorOrDevelopmentBuild, settings.startSdkInReleaseBuilds)) return;

            StartAfterConsentAsync(this.consent, this.ccpa, this.gdpr, MaxSdk.SetDoNotSell, MaxSdk.SetHasUserConsent, this.InitializeSdk).Forget();
        }

        private void InitializeSdk()
        {
            if (MaxSdk.IsInitialized())
            {
                this.InitializeAdServices();
                return;
            }
            MaxSdkCallbacks.OnSdkInitializedEvent += this.OnSdkInitialized;
            MaxSdk.InitializeSdk();
        }

        // MAX raises this once and serves ads afterwards whatever IsSuccessfullyInitialized says.
        private void OnSdkInitialized(MaxSdkBase.SdkConfiguration configuration)
        {
            MaxSdkCallbacks.OnSdkInitializedEvent -= this.OnSdkInitialized;
            if (configuration != null && !configuration.IsSuccessfullyInitialized)
                Debug.LogWarning("[MAX] SDK initialized without success; ads load once MAX recovers.");
            this.InitializeAdServices();
        }

        private void InitializeAdServices()
        {
            var settings = this.applovinBlueprintService.GetBlueprint();
            if (settings.useBannerAds) this.bannerAdsService.Initialize();
            if (settings.useInterstitialsAds) this.interstitialsAdsService.Initialize();
            if (settings.useRewardedAds) this.rewardedAdsService.Initialize();
        }

        private void OnPrivacyOptionsCompleted() =>
            ApplyKnownPrivacyChoices(this.ccpa, this.gdpr, MaxSdk.SetDoNotSell, MaxSdk.SetHasUserConsent);

        private void OnBannerRevenue(string adUnitId, MaxSdkBase.AdInfo info)       => this.Impression("banner", adUnitId, info);
        private void OnInterstitialRevenue(string adUnitId, MaxSdkBase.AdInfo info) => this.Impression("interstitial", adUnitId, info);
        private void OnRewardedRevenue(string adUnitId, MaxSdkBase.AdInfo info)     => this.Impression("rewarded", adUnitId, info);

        private void Impression(string format, string adUnitId, MaxSdkBase.AdInfo info)
        {
            if (info == null) return;
            this.analytics.SendAdImpression(ToImpression(format, adUnitId, info.NetworkName, info.Revenue, info.Placement));
        }

        public void Dispose()
        {
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent       -= this.OnBannerRevenue;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent -= this.OnInterstitialRevenue;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent     -= this.OnRewardedRevenue;
            MaxSdkCallbacks.OnSdkInitializedEvent             -= this.OnSdkInitialized;
            if (this.consent is IConsentUpdates updates) updates.PrivacyOptionsCompleted -= this.OnPrivacyOptionsCompleted;
        }
    }
}
#endif
