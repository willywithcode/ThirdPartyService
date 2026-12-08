namespace ThirdPartyService.Tests.EditMode.AppLovin
{
    #if MAX
    using NUnit.Framework;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Blueprints;
    using UnityEngine;

    public class APPLOVINSettingTests
    {
        [Test]
        public void EachPlatform_ReadsItsOwnAdUnits()
        {
            var setting = ScriptableObject.CreateInstance<APPLOVINSetting>();
            setting.android.rewardedAdUnitId = "android-rewarded";
            setting.ios.rewardedAdUnitId     = "ios-rewarded";

            Assert.That(setting.ForPlatform(ios: false).rewardedAdUnitId, Is.EqualTo("android-rewarded"));
            Assert.That(setting.ForPlatform(ios: true).rewardedAdUnitId, Is.EqualTo("ios-rewarded"));
            Assert.That(setting.Current, Is.SameAs(setting.android), "the Editor reads the Android units");
            Object.DestroyImmediate(setting);
        }

        [Test]
        public void MissingPlatform_ReadsAsEmpty_AndReleaseStartDefaultsOn()
        {
            var setting = ScriptableObject.CreateInstance<APPLOVINSetting>();
            setting.ios = null;

            Assert.That(setting.ForPlatform(ios: true).bannerAdUnitId, Is.Null.Or.Empty);
            Assert.That(setting.startSdkInReleaseBuilds, Is.True);
            Object.DestroyImmediate(setting);
        }
    }
    #endif
}
