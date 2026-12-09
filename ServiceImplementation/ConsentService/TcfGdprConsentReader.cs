namespace ThirdPartyService.ServiceImplementation.ConsentService
{
    #if UNITY_ANDROID && !UNITY_EDITOR
    using System;
    using UnityEngine;
    #endif

    public static class TcfGdprConsent
    {
        // IAB TCF v2 values that Google UMP writes in the app's default preferences:
        // IABTCF_gdprApplies is 1 when GDPR applies and 0 when it does not; IABTCF_PurposeConsents
        // is a '0'/'1' string where position N (1-based) is purpose N.
        //
        // GDPR applies: consent is purpose 1 (store and access information on a device); a missing
        // string counts as no consent. GDPR does not apply: true. Any other value: null (unknown).
        // No vendor is checked: each network that reads the TCF string checks its own vendor.
        public static bool? FromValues(string gdprApplies, string purposeConsents)
        {
            if (gdprApplies == "0") return true;
            if (gdprApplies != "1") return null;
            return !string.IsNullOrEmpty(purposeConsents) && purposeConsents[0] == '1';
        }
    }

    #if UNITY_ANDROID && !UNITY_EDITOR
    public sealed class AndroidTcfGdprConsentReader : IGdprConsentReader
    {
        private readonly ConsentService consent;

        public AndroidTcfGdprConsentReader(ConsentService consent) => this.consent = consent;

        public bool? ReadHasConsent()
        {
            if (!this.consent.HasCurrentConsent) return null;
            try
            {
                using var activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
                using var preferences = new AndroidJavaClass("android.preference.PreferenceManager")
                    .CallStatic<AndroidJavaObject>("getDefaultSharedPreferences", activity);
                using var values = preferences.Call<AndroidJavaObject>("getAll");
                string Read(string key)
                {
                    using var value = values.Call<AndroidJavaObject>("get", key);
                    return value?.Call<string>("toString");
                }
                return TcfGdprConsent.FromValues(Read("IABTCF_gdprApplies"), Read("IABTCF_PurposeConsents"));
            }
            catch (Exception error)
            {
                Debug.LogWarning($"TCF choice unavailable: {error.Message}");
                return null;
            }
        }
    }
    #endif
}
