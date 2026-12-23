# Phase 11: AdMob Monetization and Firebase Remote Configuration

Starts from tag `phase10-approved` · 24 December 2026 · **waiting for director approval**, Phase 12 not started

## Result

- **Wardrobe:** three new scarves and two new cheeses. Each is unlocked for good by one optional video ad. They change nothing about the ride.
- **Ads between levels:** built and tested, switched off. They can be switched on from Firebase without a new app.
- **Emergency switch:** one value in Firebase stops every ad. A running game usually hears of it within seconds, otherwise at the first safe moment after 5 minutes.
- **Statistics:** the events you asked for arrive in Firebase. Nothing is sent before the consent question is settled.
- **Real ads are impossible in this build.** It uses Google's official test ads only. A store build shows no ads until you have set up AdMob and approved it.

**No AdMob account exists yet, so there is no real ad, no real revenue and no real consent form.** Everything on Android was tested in the emulator, not on a real phone.

| File | Content |
|---|---|
| `Phase_11_Showcase.png` | Wardrobe, test ads, consent, Firebase |
| `Phase_11_Gameplay.mp4` | 75 seconds. Real recordings of the emulator with Google's test ads. The pictures of the Firebase console in between show the same values from an earlier publication the same night. No sound: Android's recorder does not capture it. The rider is simulated |
| `Phase_11_Android.apk` | 101.2 MB, ARM64, Android 8.0 or later, debug key, test ads. It stays on the Mac and is not in the repository |

## Done, and still pending

| Part | Status |
|---|---|
| Firebase project "Cheese Rider", free plan, Android app registered | Done |
| Remote Config, live and at start, with the nine values of the brief | Done, tested with the real console |
| Analytics | Done, events seen in Firebase's DebugView. The normal dashboard was still empty, which is usual for a new project |
| Rewarded and interstitial ads | Done with Google's test ads |
| Consent form | Works with Google's sample form. **Your own form is pending**, it needs AdMob |
| AdMob account, ad units, app-ads.txt, payment details | **Pending, only you can do this** (section 7) |
| Audience, privacy policy, Data Safety form | **Pending, your decision** (section 6) |
| Real phones, ad sound and heat on them | **Pending** |

## 1. How it is built

All in `Assets/Scripts/Money/`:

| Service | Job |
|---|---|
| `MonetizationConfig` | The nine values, checked one by one |
| `RemoteConfigService` | Loads, keeps and applies them |
| `IAdService`, `AdMobService` | The only code that knows Google's ads library. Tests replace it |
| `AdPlacementManager` | Where and when ads load and show, retries, app in the background |
| `AdFrequencyController` | Interval, cooldown, session limit, first levels, share of players |
| `RewardService` | One reward per watched ad |
| `ConsentService` | Google's consent forms |
| `AnalyticsService` | Events, held back until consent is settled |
| `AdBuild` | Ad unit IDs and your approval, one file: `Assets/Resources/AdBuild.asset` |

No server was added. What a player owns is saved on the phone.

| Library | Version |
|---|---|
| Unity | 6000.6.7f1, Android 8.0 (API 26) to API 37 |
| Google Mobile Ads for Unity | 11.8.0 (Android 25.6.0) |
| User Messaging Platform | 4.0.0 |
| Firebase App, Analytics, Remote Config for Unity | 14.3.0 (Android 23.0.0, 24.0.0, 24.0.2) |

Google's packages and the Firebase settings file are not in the public repository. After cloning, run `Tools/get_sdks.sh` once and put your `google-services.json` into `UnityCheese/Assets/`.

## 2. Remote Config

| Value | Published now | Allowed | Meaning |
|---|---|---|---|
| `ads_enabled` | true | true, false | Emergency switch for all ads |
| `rewarded_ads_enabled` | true | true, false | Ads in the wardrobe |
| `interstitial_ads_enabled` | false | true, false | Ads between levels |
| `multiplayer_ads_enabled` | false | true, false | Reserved. The game shows no ads in multiplayer whatever this says |
| `interstitial_level_interval` | 3 | 1 to 50 | Finished levels between two ads |
| `interstitial_cooldown_seconds` | 180 | 30 to 86400 | Least time between two ads, rewarded ones included |
| `interstitial_min_level` | 4 | 1 to 100 | No ad after an earlier level |
| `interstitial_max_per_session` | 3 | 0 to 20 | Most ads in one session |
| `interstitial_rollout_percentage` | 0 | 0 to 100 | Share of players who can get them |

- The game never waits for the network. It starts with the last good values, or with the ones above.
- New values count from the next safe moment: a level start, the change to the next level, or opening the wardrobe. Never in the middle of a ride.
- An unreadable switch counts as off. One unreadable number turns ads between levels off.
- For the share, each phone draws a number from 0 to 99 once. It stays on the phone.
- No value can override consent.

**Interstitials need two values:** `interstitial_ads_enabled` true and `interstitial_rollout_percentage` above 0.

## 3. Statistics

| Event | Details sent |
|---|---|
| `level_started`, `level_completed`, `level_abandoned` | level, falls, seconds, stars, how it was left |
| `play_session` | seconds |
| `rewarded_ad_offered`, `_accepted`, `_completed`, `reward_granted` | item |
| `ad_load_failed`, `ad_shown`, `ad_paid` | kind of ad, reason, value, currency |
| `cosmetic_unlocked`, `cosmetic_equipped` | item |

| Figure | Where it comes from |
|---|---|
| Return after 1, 7 and 30 days, daily and monthly players | Firebase, automatically |
| Session length | `play_session`, and Firebase's own engagement time |
| Interest in rewarded ads | accepted ÷ offered, completed ÷ accepted |
| Ad income per daily player | sum of `ad_paid` ÷ daily players. Test ads always report 0 |

No name, account, contact or advertising ID is collected. Players can switch statistics off under Settings, Privacy. For reports by level or item, register `level`, `item` and `format` once as custom dimensions in Google Analytics. Firebase A/B tests can use the nine values as they are.

## 4. Tests

**In the Android emulator, with Google's real test ads and the real Firebase project:**

| Test | Result |
|---|---|
| Rewarded ad watched to the end | One reward, worn at once, still there after a restart |
| Left early (Home button, then the app icon) | No reward, the page says why, next ad can be watched at once |
| Offline | Menu, wardrobe, a whole ride and the next level work. "No ad right now" |
| Interstitials with the launch values | None |
| Switched on in the console, app not rebuilt | None after levels 1, 2 and 3, one after level 4 |
| Emergency switch published during level 7 | Received during the ride, ready ad thrown away, none after level 7 |
| Cooldown of 5 seconds published (not allowed) | Noticed, interstitials off |
| Launch values published again | Received during level 8, none after it |
| Live connection lost | Happened once in a long session: the emergency switch was missed and one more test ad came. Now the game also asks by itself after 5 minutes: seen working, with nothing published in between |
| Europe: consent refused | No statistics |
| Consent changed in the settings | Counts at once, remembered at the next start |
| Before the consent question is answered | No ad loaded, no event sent |
| Events in Firebase | 63 arrived within 30 minutes |

Google's short test videos have no close button before the reward, so "left early" was tested by leaving the app.

**With a pretend ad network on the Mac:** 83 of 83 checks passed. This covers double and late callbacks, ads that never open, library crashes, no ad available, every frequency rule, 0, 50 and 100 % rollout, missing and broken values, and no ads in multiplayer.

**Everything from before:**

| Test | Result |
|---|---|
| Ride physics | Identical to the last digit, with and without the new looks |
| Balancing rules | 31 of 31 in all eight settings |
| All ten levels, simulated riders | Same results as Phase 10 |
| Game flow, touch, effects, audio | 25, 43, 16 and 26 checks, all passed |
| Interface | Three screen shapes 89 of 89 each, both walks through every page 61 and 6, all passed |
| Respawn and comfort | 13 of 13 |
| Real multi-touch in the emulator | 41 of 41. The vibration check failed at first because Android's list was full. The check was corrected and passed |
| Offline and interruptions | 9 of 9 |

## 5. Cost in size and speed

| | Phase 10 | Phase 11 |
|---|---|---|
| APK | 95.4 MB | 101.2 MB (+5.9) |
| Start, emulator | 2.2 to 2.3 s | 2.2 s |
| Frames per second, 60 wanted, emulator | 58.5 to 59.9 | 59.8 to 60.0 |
| Work per frame at 60, main and render thread | 2.2 to 2.5 and 3.2 to 4.2 ms | 2.0 to 2.3 and 2.6 to 3.8 ms |
| Memory while riding, before any ad library is loaded | 228 to 232 MB | 228 to 231 MB |
| Memory in the menu, whole app as Android counts it | 295 to 303 MB | **350 to 357 MB** with the online services, **404 to 418 MB** once the wardrobe has loaded an ad |
| Mac, all three quality levels | 97 to 100 frames per second | 99 to 100 |

**Memory is the real cost:** about 55 MB in the menu and about 115 MB once an ad is loaded. That stays after closing the wardrobe. Ads load only when a player opens the wardrobe, so everyone else is spared the second part. On phones with 2 or 3 GB this needs a test.

One speed run fell to 49 frames per second while the Mac was encoding the video at the same time. Repeated on a quiet Mac, it reached 60.0.

The online services start only once the menu is on screen, so they cannot delay the start. A ride needs nothing from them. The emulator runs on a fast Mac: it shows that nothing got slower, not how a weak phone behaves.

## 6. Privacy and audience

**What the app asks Android for:** internet, network state, keeping awake, foreground service, install referrer. The advertising ID and Android's ad tracking permissions were removed.

**Draft for the Play Store's Data Safety form.** Based on Google's published pages for these libraries. Check it against the final build and Google's current text before you submit it:

| Data | Collected | Shared | Why |
|---|---|---|---|
| Approximate location (from the IP address) | Yes | Yes, by the ads library | Ads, statistics, fraud prevention |
| App interactions (levels, ads, looks) | Yes | Yes, by the ads library | Statistics, ads |
| Crash logs and diagnostics | Yes | Yes, by the ads library | Statistics, ads |
| Device or other IDs (app set ID, Firebase installation ID) | Yes | Yes, by the ads library | Ads, statistics, settings |
| Name, email, contacts, photos, precise location | No | No | |

Data is encrypted on the way. Firebase creates its installation ID as soon as it fetches the settings, before the consent question. Your privacy policy should say so.

**Audience.** The game looks attractive to children, so Google may treat it as made for them.

| Choice | What follows |
|---|---|
| **13 and older (recommended for the launch)** | Simplest. The store page and pictures must not address children |
| Children and older | A neutral age question first, which is **not built**. Children may only get ads from libraries on Google's families list, never personalised, no advertising ID |
| Children only | The same rules for everyone. Set `childDirected` in `AdBuild` |

I could not confirm that this AdMob version is on Google's families list. Check it before choosing one of the last two. This is a technical assessment, not legal advice.

## 7. What you need to do

**Firebase, whenever you want to change something**
1. Open the project "Cheese Rider" at console.firebase.google.com and choose Remote Config.
2. Press the pencil next to a value, change it, save, then press "Publish changes".
3. To stop all ads: `ads_enabled` to false.
4. To start ads between levels carefully: `interstitial_ads_enabled` to true and `interstitial_rollout_percentage` to 5. Watch the return rates for a week before raising it.
5. To go back: open the version history and roll back, or publish `Tools/remote_config.json` with "Publish from a file".

**AdMob, once, before real ads**
1. Create an account at admob.google.com, with your payment and tax details.
2. Add the Android app `com.cheeserider.game`.
3. Create one rewarded and one interstitial ad unit.
4. Under Privacy and messaging, create the European consent form, and the one for US states if you publish there.
5. Link AdMob with the Firebase project.
6. Put your developer website into the Play Store listing. Upload `app-ads.txt` to its top level with the line AdMob shows you, like `google.com, pub-0000000000000000, DIRECT, f08c47fec0942fa0`. Google can take 24 hours or more to check it.
7. Decide on the audience, publish a privacy policy and fill in the Data Safety form.
8. Send me the app ID and both ad unit IDs. They go into `AdBuild`, together with the tick `approved`. Without all of them, a store build shows no ads.

Never tap your own real ads, not even to test. Google can close the account for it. Register your phone as a test device first.

## 8. Open points

- The consent form, ads and frame rate on real phones, how loud ads are there, and the extra memory on weak ones.
- Whether live updates of the settings stay connected for long sessions. The drop seen once came from inside Google's library and its cause is unknown. The 5-minute check covers it.
- Whether Google's library adds a noticeable delay on weak phones when it starts for the first time.
- Looks are saved on the phone only. Deleting the app loses them.
- A player who changes the phone's saved files could unlock looks. Without a server this cannot be prevented, and it harms nobody.
- Name, logo and star goals are still yours to decide.
