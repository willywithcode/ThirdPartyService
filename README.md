# ThirdPartyService

## Scripting defines (what each game turns on)

A provider is compiled, registered and put into the build only when the game defines its symbol
(Player Settings > Other Settings > Scripting Define Symbols, per platform). The Editor always gets the Dummies.

| Define | Turns on | Without it |
|---|---|---|
| `Admob`, `MAX`, `IronSource`, `LevelPlay` | that ad network's providers. `MAX` registers the services under `AdsService/AppLovin` (see "AppLovin MAX" below); `MAX` together with `LevelPlay` or `IronSource` is a compile error | not compiled or registered |
| `FSN` (Android) | full screen natives (`FsnFullScreenNativeAds`) and the `FsnForUnity.androidlib` module | `UnavailableFullScreenNativeAds`; `FsnGradleStripper` takes the androidlib out of the Gradle project, so no FSN code, resources or `FsnActivity` ship |
| `UMP` (Android) | the UMP consent flow (`ConsentService`, `AndroidUmpBridge`) and the UMP SDK, added to Gradle by `UmpGradlePostprocessor` unless another plugin already brings it | `DummyConsentService`, and no UMP SDK from this library. A game that declares an AdMob app ID without `UMP` gets a build warning: AdMob needs consent in the EEA and UK |
| `FIREBASE_ANALYTICS`, `APPSFLYER_ANALYTICS` | those analytics providers | `NullAnalyticsService` when neither is set |
| `FIREBASE_REMOTE_CONFIG` | Firebase Remote Config | `DefaultValuesRemoteConfig` |
| `UNITY_PURCHASING` / `UNITY_PURCHASING_V5` (the latter set automatically from the IAP package version) | Unity IAP | `UnavailableIAPService` in builds: nothing can be bought. The Editor uses `DummyIAPService`, where every purchase succeeds |

## AdMob app ID (each game declares its own)

The AdMob app ID (`ca-app-pub-...~...`) belongs to the game, never to this library, which ships no
ID. A game that uses AdMob declares it in **one** place in its own repository:

1. **With the Google Mobile Ads Unity plugin** (the usual case): in the plugin settings,
   *Assets > Google Mobile Ads > Settings > Android App ID*
   (`Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`). The plugin writes it into the
   manifest; nothing else is needed.
2. **Without that plugin:** create *Create > ThirdParty > Consent Settings* at
   `Assets/Resources/ThirdPartyService/ConsentSettings.asset` in the game and fill
   `androidAdMobAppId`. `ConsentManifestPostprocessor` writes it into the manifest.

At runtime `ConsentAppIdProvider` reads the ID back from the app's manifest
(`com.google.android.gms.ads.APPLICATION_ID`). When that is empty, the consent flow skips UMP as before.

Every Android build checks the declaration in `ConsentManifestPostprocessor` and **fails**, with a message saying where to set
the ID, when:
- the Google Mobile Ads plugin is present with an empty Android App ID;
- a `ConsentSettings` asset exists with an empty ID;
- both places hold IDs that differ;
- the build carries the AdMob SDK (`play-services-ads`) but no ID is declared anywhere.

A game with neither place filled and no AdMob SDK in its build is left alone.

### Updating the submodule past this change

Before this change the library carried one game's ID in
`ServiceImplementation/ConsentService/Resources/ThirdPartyService/ConsentSettings.asset`. That asset
is gone. After updating:

1. If the game uses the Google Mobile Ads plugin, check that *Google Mobile Ads > Settings > Android
   App ID* holds **this game's** ID. That is the only place to keep it.
2. If it does not use the plugin, create `Assets/Resources/ThirdPartyService/ConsentSettings.asset`
   in the game with **this game's** ID.
3. Delete any other copy of `ConsentSettings` the game still has with a different value; the build
   fails while two different IDs exist.
4. Build for Android and check the manifest:
   `aapt2 dump xmltree --file AndroidManifest.xml app.apk | grep -A1 APPLICATION_ID` shows one entry
   with this game's ID.


## AppLovin MAX

`ServiceImplementation/AdsService/AppLovin/` is the MAX provider: `Setup`, `APPLOVINVContainer`
and one service per format (`MAXBannerAdsService`, `MAXInterstitialsAdsService`,
`MAXRewardedAdsService`), calling the MAX SDK directly. `RegisterAPPLOVINAds` registers banner,
interstitial and rewarded; App Open (`MAXAOAAdsService`) and MREC (`MAXMRECAdsService`) stay in the
library unregistered. `MAX` together with `LevelPlay` or `IronSource` is a compile error.

- **Start.** `Setup` runs at Start, waits for the consent step, sets the known privacy choices, then
  calls `MaxSdk.InitializeSdk()`, and initializes the services enabled in `APPLOVINSetting`
  (`useBannerAds`, `useInterstitialsAds`, `useRewardedAds`) once MAX reports it is initialized. The
  Editor and development builds always start it; a release build only with
  `startSdkInReleaseBuilds`. No MAX user id is set. Interstitial and rewarded never load before that.
- **Privacy.** `SetDoNotSell` from the US-states (GPP) choice, and `SetHasUserConsent` from the TCF
  answer UMP stores (`TcfGdprConsent`): where GDPR applies, consent to TCF purpose 1; outside it,
  true; unknown, not set. No vendor is checked. Both are set again after the privacy options form.
- **Revenue.** Each `OnAdRevenuePaidEvent` becomes an `ad_impression` through `IAdRevenueService`
  (`ad_platform = AppLovin`, USD). The services' own revenue signals still fire.
- **Banner.** `MAXBannerAdsService` implements `IBannerLoadState` and fires
  `OnBannerVisibilityChangedSignal` (height in pixels) once per change, when the banner is both
  loaded and shown: MAX has no "displayed" callback.
- **Development.** The Editor and development builds show a "MAX" button that opens the Mediation
  Debugger.
- **Tests.** `Tests/EditMode/AppLovin` covers the pure parts (consent-then-init order, privacy,
  impression mapping, per-platform settings, banner visibility). The services call MAX's static API,
  so loading and showing are checked on a device.

A game that turns on `MAX`:

1. Imports the AppLovin MAX Unity plugin `.unitypackage` into `Assets/MaxSdk` and installs its
   network adapters from Integration Manager (each lands in `Assets/MaxSdk/Mediation/<Network>`).
   Keep one External Dependency Manager in `Assets/ExternalDependencyManager`: skip the plugin's
   bundled copy if the game already has a newer one. This module references the asmdef
   `MaxSdk.Scripts`.
2. Enters the SDK key, and for the Google adapter the AdMob App IDs, in AppLovin > Integration Manager
   (`Assets/MaxSdk/Resources/AppLovinSettings.asset`).
3. Creates *Create > ThirdParty > ServiceImplementation > AdsService > AppLovin > APPLOVINSetting*,
   fills the per-platform ad unit ids (`android`, `ios`), turns on the formats it uses with their
   priorities, and makes it Addressable at the address `APPLOVINSetting`.
4. For consent on Android with `UMP`, declares the AdMob App ID in `ConsentSettings` as well (the
   game has no Google Mobile Ads plugin; see "AdMob app ID" above). MAX's own Terms and Privacy
   Policy Flow stays off on Android.

Custom SDK networks such as AdSurge need only their native adapter, declared by the game in an EDM
`Dependencies.xml`.


## Full screen native ads (FSN)

An AdMob native ad shown full screen, closable after a countdown.

- `Plugins/Android/FsnForUnity.androidlib`: the Android library, a copy of
  `FsnForUnity~/FsnForUnity/fsnlib/src/main/{java,res}`. The `~` keeps Unity from
  importing the Android Studio project; copy the sources again after changing it.
- `IFullScreenNativeAdsService`: `Load`, `IsReady` and `Show` by placement name.
  In the Editor it is `DummyFullScreenNativeAds`, always ready. An Android build with the
  define `FSN` gets `FsnFullScreenNativeAds`; any other build gets
  `UnavailableFullScreenNativeAds`, which never has an ad.
- `FsnSettings`: an Addressable ScriptableObject at the address `FsnSettings` listing each
  placement's ad units, tried in order.

A game that defines `FSN` must also (without `FSN` the androidlib is stripped from the build):

1. put `com.google.android.gms:play-services-ads` in the Android build (the library only
   compiles against it), with the Google Mobile Ads Unity plugin or an androidlib of its own;
2. declare its AdMob app ID in its own repository (see "AdMob app ID" below);
3. skip `Show` after Remove Ads; the service does not check it.
