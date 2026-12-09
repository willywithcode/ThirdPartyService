#if MAX && (LevelPlay || IronSource)
#error The MAX scripting define is set together with LevelPlay or IronSource. A build carries one mediation SDK: remove the other define.
#endif
#if MAX
namespace ThirdPartyService.ServiceImplementation.AdsService.AppLovin.DI
{
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Banner;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Interstitials;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Rewarded;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin;
    #if DEVELOPMENT_BUILD || UNITY_EDITOR
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Dev;
    #endif
    using VContainer;
    using VContainer.Unity;

    public static class APPLOVINVContainer
    {
        // Banner, interstitial and rewarded. The App Open (MAXAOAAdsService) and MREC
        // (MAXMRECAdsService) services stay in the library but are not registered, so those formats
        // have no MAX provider. APPLOVINBlueprintService is not registered here: GDK's
        // RegisterSOBlueprint registers every BaseSOBlueprintService it finds.
        public static void RegisterAPPLOVINAds(this IContainerBuilder builder)
        {
            builder.Register<MAXBannerAdsService>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<MAXInterstitialsAdsService>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<MAXRewardedAdsService>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.RegisterEntryPoint<Setup>();
            #if DEVELOPMENT_BUILD || UNITY_EDITOR
            builder.RegisterEntryPoint<MAXDevPanelInstaller>();
            #endif
        }
    }
}
#endif
