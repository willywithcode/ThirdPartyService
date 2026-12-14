namespace ThirdPartyService.Tests.EditMode.AppLovin
{
    #if MAX
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Cysharp.Threading.Tasks;
    using NUnit.Framework;
    using ThirdPartyService.Core.ConsentService;
    using ThirdPartyService.ServiceImplementation.AdsService.AppLovin;
    using ThirdPartyService.ServiceImplementation.ConsentService;

    public class MaxSetupTests
    {
        private sealed class Consent : IConsentService
        {
            private readonly UniTaskCompletionSource completion = new();
            public bool IsGathered { get; private set; }
            public bool IsPrivacyOptionsRequired => false;
            public UniTask GatherConsentAsync() => this.completion.Task;
            public UniTask ShowPrivacyOptionsAsync() => UniTask.CompletedTask;
            public void Complete() { this.IsGathered = true; this.completion.TrySetResult(); }
        }

        private sealed class Privacy : ICcpaConsentReader, IGdprConsentReader
        {
            public bool? OptOut;
            public bool? HasConsent;
            public bool? ReadOptOut() => this.OptOut;
            public bool? ReadHasConsent() => this.HasConsent;
        }

        private static (List<string> calls, Task run) Start(Consent consent, Privacy privacy)
        {
            var calls = new List<string>();
            var run = Setup.StartAfterConsentAsync(consent, privacy, privacy,
                value => calls.Add($"DoNotSell:{value}"),
                value => calls.Add($"HasUserConsent:{value}"),
                () => calls.Add("Init")).AsTask();
            return (calls, run);
        }

        [Test]
        public async Task Init_WaitsForConsent_ThenSetsKnownPrivacy_ThenStartsTheSdk()
        {
            var consent = new Consent();
            var (calls, run) = Start(consent, new Privacy { OptOut = true, HasConsent = false });

            Assert.That(calls, Is.Empty, "nothing reaches MAX before the consent step ends");
            consent.Complete();
            await run;

            Assert.That(calls, Is.EqualTo(new[] { "DoNotSell:True", "HasUserConsent:False", "Init" }));
        }

        [Test]
        public async Task UnknownPrivacyChoices_AreNotSet_AndTheSdkStillStarts()
        {
            var consent = new Consent();
            var (calls, run) = Start(consent, new Privacy());
            consent.Complete();
            await run;

            Assert.That(calls, Is.EqualTo(new[] { "Init" }));
        }

        [Test]
        public void PrivacyOptionsChange_SetsTheNewKnownChoices()
        {
            var calls = new List<string>();
            Setup.ApplyKnownPrivacyChoices(new Privacy { OptOut = false }, new Privacy { HasConsent = true },
                value => calls.Add($"DoNotSell:{value}"), value => calls.Add($"HasUserConsent:{value}"));

            Assert.That(calls, Is.EqualTo(new[] { "DoNotSell:False", "HasUserConsent:True" }));
        }

        [TestCase(true, false, true)]
        [TestCase(true, true, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, false)]
        public void SdkStarts_InEditorOrDevelopment_OrWhenReleaseStartIsOn(bool editorOrDevelopment, bool startInRelease, bool expected) =>
            Assert.That(Setup.ShouldStartSdk(editorOrDevelopment, startInRelease), Is.EqualTo(expected));

        [Test]
        public void Impression_IsAppLovinInUsd_WithTheNetworkFormatAndUnit()
        {
            var impression = Setup.ToImpression("rewarded", "unit-1", "AdSurge ADN", 0.0125d);

            Assert.That(impression.AdPlatform, Is.EqualTo("AppLovin"));
            Assert.That(impression.AdNetwork, Is.EqualTo("AdSurge ADN"));
            Assert.That(impression.AdFormat, Is.EqualTo("rewarded"));
            Assert.That(impression.AdUnitName, Is.EqualTo("unit-1"));
            Assert.That(impression.Revenue, Is.EqualTo(0.0125d));
            Assert.That(impression.Currency, Is.EqualTo("USD"));
        }

        [Test]
        public void Impression_CarriesThePlacement_WhenMaxReportsOne()
        {
            Assert.That(Setup.ToImpression("interstitial", "unit-1", "net", 0.01d, "level_win").Placement, Is.EqualTo("level_win"));
            Assert.That(Setup.ToImpression("banner", "unit-1", "net", 0.01d, "").Placement, Is.Null);
            Assert.That(Setup.ToImpression("banner", "unit-1", "net", 0.01d).Placement, Is.Null);
        }
    }
    #endif
}
