# Changelog

All notable changes to this package are documented here. Versions follow [Semantic Versioning](https://semver.org).

## [Unreleased]

## [0.8.1] - 2026-12-11
### Fixed
- **MAX ad revenue no longer lost when the player closes the app during an ad.** MAX pays while its full-screen ad covers the game, and the game is paused then, so the revenue waited in an in-memory queue for the next frame. Closing the app during or right after the ad lost it, from Firebase `ad_impression`, `adskit_impression`, Adjust and the revenue tiers. On Android in Dec 2026 this cost the MAX group about 30% of its impressions and 35–50% of its revenue in Firebase (AppLovin, Unity Ads), while the AdMob group, logged natively by Google, matched its console. Paid impressions that arrive off the main thread are now written to `persistentDataPath/adskit_revenue_journal.txt` first and removed once logged; any left over are logged on the next launch, before new ones.
- **No double-counted AdMob revenue in Firebase on MAX.** When MAX serves an AdMob ad (`Google AdMob`, `Google Bidding and Google AdMob`), the Google Mobile Ads SDK already logs `ad_impression` to the linked Firebase app, so AdsKit no longer logs it again. `adskit_impression`, `Ads.RevenuePaid` (Adjust) and revenue tiers still see every impression. New `AdsAnalyticsEvents.IsAdMobNetwork`.

## [0.8.0] - 2026-12-09
### Added
- **`Attribution.TrackEvent(token, label)`.** Sends a plain Adjust event by token with no analytics event (queued until Adjust starts), for game-side rules such as once-per-player milestones and ad counters. `IAttributionProvider` gains `TrackEvent`.
- **Five more mediation networks in Install Mediation Adapters**, on both MAX and AdMob with the same SDK version: InMobi 11.4.1, DT Exchange (Fyber) 8.4.7, Moloco 4.12.0, ironSource 9.6.0, Chartboost 9.14.1 (Chartboost Maven repo added). These are the newest adapters that stay on play-services-ads 25.4.0.
- **Meta Audience Network in Install Mediation Adapters** (MAX `facebook-adapter` 6.22.0.1, AdMob `facebook` 6.22.0.1, SDK 6.22.0 on both).

### Fixed
- **Rewarded ads could finish as `open_timeout` and drop an earned reward (MAX).** MAX hands its opened / reward / closed callbacks to Unity on a frame after the app resumes, and on that first frame the 6 s open timer could run first. A show whose app paused after it began now gets another 6 s once the app is back before it counts as never opened.

## [0.7.1] - 2026-11-19
### Added
- **Google Play in-app update for AppUpdate (Android).** New `app_update_config` field `update_ui`: `"custom"` (default, the game's popup) or `"google"` (Play In-App Updates: hard = immediate, soft = flexible download installed at the next `CanShowSoft` moment). The game's popup is the fallback when Play has no update or isn't available, the flow fails, or the player cancels a hard update. `PlayInAppUpdate` JNI bridge (no Unity plugin needed) and `Editor/AdsKitAppUpdateDependencies.xml` (`com.google.android.play:app-update:2.1.0`). `app_update_prompt` gains `ui` and the choices `failed` / `unavailable` / `install`.

## [0.7.0] - 2026-11-19
### Added
- **App update prompts (`NineDTech.AdsKit.Update.AppUpdate`, Core).** Soft (dismissible) and hard (blocking) update prompts from the Remote Config JSON parameter `app_update_config`: `enabled`, `latest_version` (soft below), `min_version` (hard below), `soft_cooldown_hours`, `soft_max_shows` per latest_version, `store_url` (Android falls back to market://, iOS required), optional `soft_message` / `hard_message`. The game draws the popup through `IAppUpdatePresenter` and gates soft prompts with `AppUpdate.CanShowSoft`. Logs `app_update_prompt` (type, choice, app_version, target_version). Opening the store suppresses the next app-open ad when `Ads` is initialized. Guide: `Documentation~/APP_UPDATE.md`.
- **GameAnalytics (`NineDTech.AdsKit.GameAnalytics`, compiles only with `ADSKIT_GAMEANALYTICS`, set automatically when the GameAnalytics SDK `GameAnalyticsSDK` is installed).** Starts GameAnalytics before the first scene when `Resources/GameAnalytics/Settings` exists and forwards every AdsKit analytics event: level events as progression events (`level_0001`, Start / Complete / Fail with reason restart or quit), `ad_show` / `ad_show_fail` / `ad_clicked` / `ad_rewarded` as ad events, `iap_purchase_success` as a business event, everything else as a design event; parameters become custom fields and user properties global custom fields. The linker keeps both assemblies.
- **Adjust attribution (`NineDTech.AdsKit.Adjust`, compiles only with `ADSKIT_ADJUST`, set automatically when the Adjust Unity SDK 5.x `AdjustSdk.Scripts` is installed).** Starts Adjust after the UMP consent result (or `consentWaitSeconds`) and sends Google DMA consent (`google_dma` eea / ad_personalization / ad_user_data) before the first session and on every change. Forwards every paid MAX / AdMob impression as Adjust ad revenue (`applovin_max_sdk` / `admob_sdk`, network, unit, placement). Sends IAP revenue events (optional Adjust Purchase Verification) and the analytics events mapped in `AttributionSettings.events`. Sandbox in the Editor and development builds, Production in release (`EnvironmentMode.Auto`). In the Editor calls are only logged.
- **GameAnalytics uses the Firebase names (studio standard).** Every event is also a GA design event with its exact Firebase name, so funnels match in both tools; levels, ads and purchases additionally get GA progression / ad / business events. `level_abandon` and `level_fail` are now progression Fail too. User properties `ab_group` / `player_type` / `max_level` set GA custom dimensions 01-03 (`GameAnalyticsSink.DimensionProperties`). ANALYTICS_STANDARD.md has the full Firebase → GameAnalytics → Adjust mapping.
- GameAnalytics business events use IapKit `item_type` (vip / no_ads / currency / item) as itemType instead of a fixed "iap".
- **Adjust purchase events per the studio standard (IAP, not subscription-first).** Every purchase, VIP included, goes to `purchaseEventToken` (`purchase`). New `firstPurchaseEventToken` (`first_purchase`, once per player, PlayerPrefs flag) and `removeAdsPurchaseEventToken` (`remove_ads_purchase`, when `AttributionPurchase.RemovesAds`). Both are count-only: Adjust adds up revenue from every event, so only `purchase` carries revenue (otherwise one VIP purchase would show 3x its price in ROAS); the follow-ups get `revenue` / `currency` callback params instead. They follow the main event, and with `verifyPurchases` only when Adjust did not report the receipt as `not_verified` or `duplicate`. Each event gets its own deduplication ID (transaction ID + suffix). Callback params `product_id` and `placement` (new `AttributionPurchase.Placement`). `subscriptionEventToken` is now legacy (leave empty).
- `Attribution` facade, `AttributionSettings` asset (AdsKit/Attribution Settings) and `AttributionPurchase` in Core, so games and IapKit report purchases without referencing the SDK.
- `Ads.RevenuePaid` / `AdsService.RevenuePaid`: every paid impression with the resolved placement and currency.
- The SDK defines and generated link.xml cover Adjust (`ADSKIT_ADJUST`; `NineDTech.AdsKit.Adjust` and `AdjustSdk.Scripts` preserved).

### Fixed
- **No app-open ad while the privacy options form is open.** `Ads.ShowPrivacyOptions` now holds every resume (no Welcome Back screen, no app-open ad) until the form closes, so returning from a partner privacy page in the browser no longer shows an ad over the form. New `AdsService.BeginExternalScreen` / `EndExternalScreen` for other in-app screens that can leave the app.

## [0.6.2] - 2026-10-28
### Fixed
- **Crash before the mediation is resolved.** `AdsRuntimeConfig.GetUnitId` threw `ArgumentNullException` (key) when called while `MediationId` was still null (Remote Config fetch or A/B assignment pending); it now returns null.
## [0.6.1] - 2026-10-14
Start-up and threading safety fixes from the SDK init audit.
### Fixed
- **AdMob callbacks now run on the Unity main thread.** Load (interstitial, rewarded, app open), show (opened, clicked, failed, closed, reward) and banner/MREC (loaded, failed, clicked) callbacks used to run on the Android UI thread. There they changed the loaded-ad dictionaries and destroyed banners while the main thread read them. `OnAdPaid` stays immediate (revenue is already dispatched).
- **UMP callbacks** (consent info update, consent form, privacy options form) now run on the Unity main thread.
- **Analytics** `Event(...).Log()` from any thread hops to the main thread *before* the common-param enrichers run, because enrichers may call Unity APIs such as PlayerPrefs. The builder pool is main-thread only.
- **MAX no longer becomes "ready" before its init callback.** The `sdk_init_max_wait_sec` "load anyway" fallback now applies to AdMob only.
### Added
- `AdsKitConsentDefaultsProcessor` (Editor): writes Google Consent Mode v2 default-denied keys for Firebase Analytics into the generated Android manifest: `google_analytics_default_allow_analytics_storage`, `_ad_storage`, `_ad_user_data`, `_ad_personalization_signals` = false. `FirebaseConsentMode` grants them once UMP reports not required or granted.
## [0.6.0] - 2026-10-14
Release-checklist ads rules (cooldown, priority places, Welcome Back + app open, exit-panel MREC).
### Added
- **Priority interstitials**: `InterstitialPlacement.priority` / remote `interstitials.<id>.priority`. A priority place (win/fail, level select) shows even while any cooldown is running (session grace, after-splash, after-rewarded, global, per-placement); the session cap and audience gates still apply, and closing it restarts the cooldowns.
- **Welcome Back flow** for the app-open ad on resume: `IAdsGameHooks.ShowWelcomeBack()` / `HideWelcomeBack()` (default no-op). The screen shows at least `welcome_back_min_sec` (2) and at most `timeout_sec` (14) while the ad loads, closes at once when the load fails, and the game continues on timeout. Events `welcome_back_shown`, `welcome_back_closed` (`reason` = ad_shown | ad_failed | timeout, `shown_sec`).
- `Ads.SuppressNextResume()`: call before purchase / store / share / permission flows; the next return shows no Welcome Back or app-open ad. Banner and MREC clicks set it automatically (new `IMediationProvider.AdViewClicked`).
- **MREC** (300x250): `AdFormat.Mrec`, `MrecPlacement` (`AdsSettings.mrec`, remote block `mrec`), `Ads.PreloadMrec()`, `Ads.ShowMrec(RectTransform | Vector2)`, `Ads.HideMrec()`, `Ads.IsMrecReady`. MAX, AdMob and simulator implementations (simulator draws a clickable rectangle).
- Debug HUD buttons: **Resume** (runs the resume flow) and **MREC** (toggle at screen centre). Simulated banner/MREC are clickable (counts as an ad click).
### Changed
- The app-open ad on resume **no longer waits for the interstitial cooldown**, and closing it **restarts the interstitial cooldown** (it used to start the after-splash cooldown). A failed or timed-out app-open ad does not touch the timer.
- `KitRunner.Now` keeps counting while the app is in the background on platforms where `realtimeSinceStartup` stands still, so cooldowns run in the background.
- `IMediationProvider` gained `AdViewClicked`, `LoadMrec`, `ShowMrec`, `HideMrec`, `DestroyMrec` (custom providers must implement them).

## [0.5.0] - 2026-10-14
First release for use in other projects.
### Added
- **Tools > AdsKit > Install Mediation Adapters**: writes the version-locked adapter files for BOTH stacks (MAX: Google, Pangle, Mintegral, Liftoff, Unity Ads; AdMob: AppLovin, Pangle, Mintegral, Liftoff, Unity Ads) incl. Integration Manager labels. The lock lives in `AdsKitAdapterInstaller`.
- `AdsBannerInset` component: keeps a UI rect clear of the banner.
- Samples~/Starter: `MyGameAdsHooks` template + `AdsKitStarter` bootstrap with every placement call.
- Documentation~/QUICK_START.md.

## [0.4.5] - 2026-10-14
### Changed
- Cold start: when the mediation provider is already known (A/B group locked, or no A/B test), consent + SDK init start immediately in parallel with the Remote Config fetch instead of after it (device test: the splash window closed before init finished).
- `sdk_init_max_wait_sec` default 5 -> 3.

## [0.4.4] - 2026-10-14
### Fixed (found in the first device test, BlueStacks + real AdMob test ads)
- SDK init: AdMob only calls back after every mediation adapter started or timed out (~30 s), which cost the splash ad. New `loading.sdk_init_max_wait_sec` (default 5): ads start loading after that even if adapters are still starting; a late callback is a no-op. The old 30 s timeout no longer discards a slow-but-valid init.
- Placements sharing one ad unit id now share one cached ad (slots keyed by unit id). Before, a shown ad left the other placements wrongly "ready".
- `view_sec` measured from SDK callback times (Unity is paused under full-screen ads, so both callbacks used to arrive in the same frame).
- Banner revenue is always attributed to the `banner` placement, also while a full-screen ad is open; `ad_unit_name` resolves the readable unit key for banners.
### Changed
- `max_cached_interstitials` default 2 -> 3 so every gameplay interstitial placement is preloaded.

## [0.4.3] - 2026-10-14
### Fixed
- IL2CPP builds stripped the Firebase/MAX/AdMob provider assemblies (nothing references them; they self-register), so device builds fell back to the simulator. `AdsKitLinkerProcessor` now generates a link.xml preserving every installed AdsKit assembly (Unity ignores link.xml inside packages).

## [0.4.2] - 2026-10-14
### Fixed
- A/B mediation: when Remote Config has no `ads_mediation` value after the fetch (parameter not published yet / first launch offline), the session runs on `defaultMediation` without locking, instead of never initializing ads.

## [0.4.1] - 2026-10-14
### Fixed
- Splash ad: while the loading bar waits, a failed first load retries immediately instead of waiting out its backoff (found in the Rotate Rings editor test).

## [0.4.0] - 2026-10-14
### Added
- `NineDTech.AdsKit.Max`: AppLovin MAX provider (interstitial, rewarded, app-open, standard/adaptive banner, revenue, Mediation Debugger).
- `NineDTech.AdsKit.AdMob`: Google Mobile Ads provider (same formats, revenue in USD from micros, Ad Inspector) and the Google UMP consent provider used by both arms.
- Firebase Consent Mode v2 from the consent result.
- `Ads.PrivacyOptionsRequired` / `Ads.ShowPrivacyOptions` for the GDPR settings button.
- AdsSettings: AdMob/MAX test device ids, consent debug (force EEA, UMP test devices).
### Changed
- No ad SDK initializes until consent allows ad requests; SDK init has a 30 s timeout with retry.

## [0.3.0] - 2026-10-14
### Added
- Firebase provider assembly (`NineDTech.AdsKit.Firebase`, compiles only with `ADSKIT_FIREBASE`): Remote Config source with real-time updates, Analytics sink, user properties mirrored to Crashlytics keys, fatal uncaught exceptions.
- Editor: automatic SDK scripting defines (`Tools/AdsKit/Refresh SDK Defines`).
### Changed
- `AdsSettings.editorRemoteJson` overrides any backend, including Firebase, in the Editor.

## [0.2.0] - 2026-10-13
### Added
- Core: KitRunner (main thread, timers), SessionTracker, RemoteConfigService, MiniJson.
- Analytics: sinks with per-sink queues, Firebase name/limit validation, common params, LevelAnalytics with milestones, remote analytics_config.
- Ads: AdsService with A/B mediation lock, consent step, predictive load scheduler, gates/cooldowns, splash/app-open/interstitial/rewarded/banner flows, revenue logging and tiers.
- Simulator provider and debug HUD.
- Editor: import/export ads_config JSON, validator, reset local state.
- Docs: AI_INTEGRATION.md, ANALYTICS_EVENTS.md, example config; Claude Code plugin (adskit-integrate, adskit-update).

## [0.1.0] - 2026-10-13
### Added
- Package skeleton: `package.json`, README, changelog.
