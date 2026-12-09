#if MAX
namespace ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Blueprints
{
    using System;
    using GameFoundation.Scripts.Addressable;
    using GameFoundation.Scripts.Blueprints.ScriptableObject.Attributes;
    using GameFoundation.Scripts.Blueprints.ScriptableObject.Services;
    using Sirenix.OdinInspector;
    using ThirdPartyService.Core.AdsService.BannerAds;
    using UnityEngine;
    [SOBlueprintAttributes(nameof(APPLOVINSetting))]
    public class APPLOVINBlueprintService : BaseSOBlueprintService<APPLOVINSetting>
    {
        public APPLOVINBlueprintService(IAssetsManager assetsManager) : base(assetsManager) { }
    }

    // The MAX ad unit ids of one platform. MAX ad units are per platform; the SDK key is not here:
    // MAX reads it from AppLovin > Integration Manager (AppLovinSettings).
    [Serializable]
    public class APPLOVINPlatformSetting
    {
        public string bannerAdUnitId;
        public string interstitialAdUnitId;
        public string rewardedAdUnitId;
        public string mrecAdUnitId;
        public string aoaAdUnitId;
    }

    [CreateAssetMenu(fileName = "APPLOVINSetting", menuName = "ThirdParty/ServiceImplementation/AdsService/AppLovin/APPLOVINSetting")]
    public class APPLOVINSetting : ScriptableObject
    {
        public APPLOVINPlatformSetting android = new();
        public APPLOVINPlatformSetting ios     = new();

        // The Editor and development builds always start the SDK; a release build only when this is
        // on, so a game can ship the code before its ad units are live.
        public bool startSdkInReleaseBuilds = true;

        public bool useInterstitialsAds;
        [HideIf("@!useInterstitialsAds")]
        public int priorityInterstitialsAds;

        public bool useRewardedAds;
        [HideIf("@!useRewardedAds")]
        public int priorityRewardedAds;

        public bool useBannerAds;
        [HideIf("@!useBannerAds")]
        public BannerPosition bannerPosition = BannerPosition.BottomCenter;
        [HideIf("@!useBannerAds")]
        public int priorityBannerAds;

        public bool useMRECAds;
        [HideIf("@!useMRECAds")]
        public int priorityMRECAds;

        public bool useAoaAds;
        [HideIf("@!useAoaAds")]
        public int priorityAoaAds;

        // The running platform's ad units: iOS on iOS, Android everywhere else (Editor included).
        public APPLOVINPlatformSetting Current => this.ForPlatform(
            #if UNITY_IOS
            true
            #else
            false
            #endif
        );

        public APPLOVINPlatformSetting ForPlatform(bool ios) => (ios ? this.ios : this.android) ?? new APPLOVINPlatformSetting();
    }
}
#endif
