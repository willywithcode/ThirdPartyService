namespace ThirdPartyService.Tests.EditMode.AppLovin
{
    using NUnit.Framework;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Banner;

    public class MaxBannerVisibilityTests
    {
        [Test]
        public void ShownBeforeLoad_BecomesVisibleOnLoad()
        {
            var banner = new MaxBannerVisibility();

            Assert.That(banner.SetShown(true), Is.Null);
            Assert.That(banner.Visible, Is.False);
            Assert.That(banner.SetLoaded(), Is.True);
            Assert.That(banner.Visible, Is.True);
        }

        [Test]
        public void LoadedThenShown_BecomesVisible_AndHideReportsGone()
        {
            var banner = new MaxBannerVisibility();

            Assert.That(banner.SetLoaded(), Is.Null);
            Assert.That(banner.SetShown(true), Is.True);
            Assert.That(banner.SetShown(false), Is.False);
            Assert.That(banner.Loaded, Is.True, "loaded stays true after a hide");
        }

        [Test]
        public void RefreshLoads_AndRepeatedShows_AreReportedOnce()
        {
            var banner = new MaxBannerVisibility();
            banner.SetLoaded();
            banner.SetShown(true);

            Assert.That(banner.SetLoaded(), Is.Null);
            Assert.That(banner.SetShown(true), Is.Null);
        }
    }
}
