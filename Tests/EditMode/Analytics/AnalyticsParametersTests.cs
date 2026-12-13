namespace ThirdPartyService.Tests.EditMode.Analytics
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using ThirdPartyService.Core.Analytics;
    using ThirdPartyService.ServiceImplementation.Analytics.Firebase;

    // Typed events keep numbers apart from text, so a report can sum or compare them. A value that
    // lands in the wrong type is stored in another column and silently drops out of those reports.
    public class AnalyticsParametersTests
    {
        private enum Sample { A, B, C }

        [Test]
        public void WholeNumbers_AndBools_BecomeIntegers()
        {
            Assert.That(AnalyticsParameters.Normalize(7), Is.EqualTo(7L).And.TypeOf<long>());
            Assert.That(AnalyticsParameters.Normalize(7L), Is.EqualTo(7L).And.TypeOf<long>());
            Assert.That(AnalyticsParameters.Normalize((short)3), Is.TypeOf<long>());
            Assert.That(AnalyticsParameters.Normalize(true), Is.EqualTo(1L));
            Assert.That(AnalyticsParameters.Normalize(false), Is.EqualTo(0L));
            Assert.That(AnalyticsParameters.Normalize(Sample.C), Is.EqualTo(2L));
        }

        [Test]
        public void Fractions_BecomeDoubles()
        {
            Assert.That(AnalyticsParameters.Normalize(0.5f), Is.EqualTo(0.5d).And.TypeOf<double>());
            Assert.That(AnalyticsParameters.Normalize(0.25d), Is.EqualTo(0.25d).And.TypeOf<double>());
            Assert.That(AnalyticsParameters.Normalize(1.5m), Is.EqualTo(1.5d).And.TypeOf<double>());
        }

        [Test]
        public void Text_StaysText_AndNullIsEmpty()
        {
            Assert.That(AnalyticsParameters.Normalize("12"), Is.EqualTo("12").And.TypeOf<string>());
            Assert.That(AnalyticsParameters.Normalize(null), Is.EqualTo(""));
        }

        [Test]
        public void NormalizeAll_IsACopy()
        {
            var source = new Dictionary<string, object> { ["level"] = 3, ["mode"] = "campaign" };
            var copy   = AnalyticsParameters.NormalizeAll(source);
            source["level"] = 9;

            Assert.That(copy["level"], Is.EqualTo(3L));
            Assert.That(copy["mode"], Is.EqualTo("campaign"));
        }

        [Test]
        public void FromStrings_KeepsEveryValueAsText()
        {
            var typed = AnalyticsParameters.FromStrings(new Dictionary<string, string> { ["level"] = "3", ["x"] = null });

            Assert.That(typed["level"], Is.EqualTo("3").And.TypeOf<string>());
            Assert.That(typed["x"], Is.EqualTo(""));
        }

        [Test]
        public void ImpressionPlacement_IsSent_OnlyWhenKnown()
        {
            var placed = AdImpressionFirebaseParameters.Map(new AdImpression("AppLovin", "net", "rewarded", "unit", 0.01d, "USD", "extra_hint"));
            var plain  = AdImpressionFirebaseParameters.Map(new AdImpression("AppLovin", "net", "banner", "unit", 0.01d, "USD"));

            Assert.That(placed["placement"], Is.EqualTo("extra_hint"));
            Assert.That(plain.ContainsKey("placement"), Is.False);
        }
    }
}
