namespace ThirdPartyService.Tests.EditMode.Consent
{
    using NUnit.Framework;
    using ThirdPartyService.ServiceImplementation.ConsentService;

    public class TcfGdprConsentTests
    {
        [TestCase("1", "1111111111", true)]
        [TestCase("1", "1000000000", true)]
        [TestCase("1", "0111111111", false)]
        [TestCase("1", "", false)]
        [TestCase("1", null, false)]
        public void GdprApplies_FollowsPurpose1Only(string gdprApplies, string purposes, bool expected) =>
            Assert.That(TcfGdprConsent.FromValues(gdprApplies, purposes), Is.EqualTo(expected));

        [TestCase("0111111111")]
        [TestCase(null)]
        public void GdprDoesNotApply_IsConsent(string purposes) =>
            Assert.That(TcfGdprConsent.FromValues("0", purposes), Is.True);

        [TestCase(null)]
        [TestCase("")]
        [TestCase("2")]
        public void GdprSignalUnknown_IsNull(string gdprApplies) =>
            Assert.That(TcfGdprConsent.FromValues(gdprApplies, "1111111111"), Is.Null);
    }
}
