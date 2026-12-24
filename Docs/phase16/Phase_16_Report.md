# Phase 16: Analytics, Crash Reports and Release Preparation

Starts from tag `phase15-approved` · 24 December 2026 · **waiting for director approval**

## Result

- **Crash reports, statistics and remote settings work** and were seen live in the Firebase console.
- **The store version is built and tested on an emulator.** Nothing has been published.
- **It cannot be released yet.** Section 1 lists what is missing. Most of it only you can do.
- The game itself is unchanged: no new mechanics, same physics, same ten levels.

| File | Content |
|---|---|
| `Phase_16_Showcase.png` | Pictures from Firebase, AdMob and the emulator, and the checks of the store file |
| `Phase_16_Android.apk` | 114 MB. The **test version**, "Cheese Rider Test", with Google's test ads and multiplayer to try out. It can be installed next to the store version |
| `Phase_16_Release.aab` | 139 MB. The **store version**, signed with a throwaway key, so for checking only. APK and AAB stay on this Mac and are not in the repository |

How sure each result is: **verified** = seen in the real service or on the emulator, **simulated** = with a stand-in, **open** = not done or not testable yet.

## 1. What blocks a release

| Blocker | Who |
|---|---|
| **Upload key.** Run `Tools/make_upload_key.sh`, choose a password, keep a copy of key and password outside this Mac. Then `Tools/build_store.sh` makes the file for Google Play. The `.aab` here is signed with a throwaway key and **must not be uploaded** | You |
| **Website.** The home page promises rides with friends, room codes and looks for video ads. The first version has none of them. The privacy policy does not mention crash reports, the consent check at every start, or coins. Texts are ready to paste, in section 5 of `Docs/landing/Privacy_and_Website_Texts.md` on this Mac | You |
| **Analytics shares data with Google.** In Google Analytics, Account details, "Google products & services" is switched on. While it is, "no data is shared" would be a doubtful answer in the Data safety form. The setting belongs to your whole Analytics account, so I left it alone | You |
| **Play Console answers.** The drafts say "contains ads: yes" and list data shared for advertising. For this version both are wrong (section 6) | You, I can prepare it |
| **A real phone.** Everything on Android was tested in an emulator only | You, or together |
| **Legal look** at privacy policy and target age. I do not claim that the game complies with any law | A lawyer |

**Not blocking, since they stay off:** ads, multiplayer, Cheese Chaos.

## 2. Crash reports

| Check | Result |
|---|---|
| Native crash, C# error, handled error, app not responding for too long | Verified: all four caused on purpose, all four in the Firebase console |
| Readable function names after uploading the symbols | Verified: the crash before the upload shows none, the one after it does |
| Included with each report | Version, phone model, build type, level, graphics preset, graphics interface, frame rate, controls, connection state |
| Connection problems in multiplayer | Built in: reason and state go into the report, never room codes or Photon's own texts, which can contain our App ID. Not seen in the console yet |
| Test crashes in the store version | Gone. Started with the crash command, the store version ignores it |
| Player says no | Verified: nothing is sent |

After each store build run `Tools/upload_symbols.sh store` once, otherwise its reports stay unreadable. This was tested with the test build only.

## 3. Statistics

Verified live: about 77 events from the emulator within half an hour. On a first start with one finished ride, each step was sent once. **There are no players yet, so there are no numbers for retention, revenue or active users.**

New in this phase: tutorial from start to finish, falls and time for given-up levels, ads closed early or failed, what an ad was for, repeated searches in quick match.

### Event dictionary

| Event | Details sent | Tells you |
|---|---|---|
| `tutorial_begin` · `tutorial_step` · `tutorial_complete` | controls · step | Where beginners stop |
| `level_started` | level | |
| `level_completed` | level, falls, seconds, stars | Difficulty |
| `level_abandoned` | level, falls, seconds, how | Failure: riders can't lose a level, they can only give up |
| `play_session` | seconds | Length of the previous visit, sent at the next start |
| `coins_earned` | source, amount, balance | Coins coming in |
| `coins_spent` | item, amount, balance | Coins going out |
| `cosmetic_unlocked` · `cosmetic_equipped` | item, how (coins or ad) | Popular looks |
| `challenge_completed` · `challenge_claimed` · `achievement_unlocked` | id | Goals reached |
| `rewarded_ad_offered` → `rewarded_ad_accepted` → `rewarded_ad_completed` or `rewarded_ad_missed` | item, for; how | Interest in ads |
| `reward_granted` | item, for | Rewards paid |
| `ad_shown` · `ad_load_failed` · `ad_paid` | format; reason; value, currency, precision, for | Ad income for each ad shown |
| `quick_match_started` → `quick_match_found`, `_cancelled`, `_failed` or `_retried` | seconds, players, mode, reason | Success and waiting time |
| `room_created` · `room_joined` · `room_join_failed` · `player_disconnected` | seats, players, reason, where | Rooms |
| `race_mode_selected` · `race_started` · `race_finished` · `race_abandoned` · `rematch` | level, players, mode, place | Races |
| `multiplayer_session_started` · `multiplayer_session_completed` | level, players; seconds, falls | Shared rides |
| `chaos_race_completed` · `chaos_race_abandoned` and one event per power | level, place, power, hits | Balance of the powers |

- Firebase adds its own: first start, visits, screens, time spent, crashes. **Active users per day and month and D1/D7/D30 retention come from these**, no event of ours is needed.
- `ad_reward` and similar may also appear, sent by Google's ad library. **Use `ad_paid` for income and don't add the two together.**
- Never sent: names, room codes, player names, advertising ID.

### Reports to set up in Google Analytics

1. **Retention:** ready-made, D1, D7, D30.
2. **First steps (funnel):** `first_open` → `tutorial_begin` → `level_started` → `tutorial_complete`.
3. **Levels:** `level_started`, `level_completed` and `level_abandoned` by `level`, with average falls and seconds.
4. **Coins:** sum of `amount` for `coins_earned` by `source` against `coins_spent` by `item`.
5. **Ads (funnel):** offered → accepted → completed, plus the sum of `ad_paid`.
6. **Quick match (funnel):** started → found, with average seconds.

**Before release, open:** in Google Analytics, Custom definitions, register `level`, `source`, `item`, `for`, `how`, `reason`, `mode`, `step` as dimensions and `falls`, `seconds`, `amount`, `value` as metrics. Only data sent after that can be broken down by them.

## 4. Remote settings

Version 11 is published and has 55 values. The test version and the store version both received it.

| Setting | Store version | Test version |
|---|---|---|
| Ads | **Off** | On, only Google's test ads |
| Big ads between levels | **Off** | **Off** |
| Multiplayer, races, quick match, Cheese Chaos | **Off** | Can be tried without the switch |
| Each power | On, has no effect while Chaos is off | |
| Coins, shop, daily challenges, prices | On, as approved in Phase 15 | |

- **Emergency switches:** `ads_enabled`, `rewarded_ads_enabled`, `interstitial_ads_enabled`, `multiplayer_enabled`, `quick_match_enabled`, `competitive_racing_enabled`, `chaos_mode_enabled`, one per power, `economy_enabled`, `coin_shop_enabled`, `daily_challenges_enabled`.
- Verified: the ads switch gives test and store versions different values. **I did not flip the other switches one by one in Firebase in this phase.**
- **Without internet:** the last values received, or built-in safe ones on the very first start. Verified on the emulator.

## 5. Ads

You told me your AdMob account is approved. In AdMob, the payment profile is indeed complete. **The app itself still says "Requires review, limited ad serving"**, because Google reviews it only once it is linked to a store page. So live ads stay off, and I have not turned anything on.

All with Google's own test ads on the emulator, no live ad was shown or clicked:

| Case | Result |
|---|---|
| Ad for coins | Verified: 50 coins, once |
| Ad for a look | Verified: unlocked once, still once after a restart |
| Pressing the button three times quickly | Verified: one ad |
| Leaving the ad early | Verified: no reward, a second try works |
| The ad network answers several times | Simulated in Phase 15, code unchanged since |
| No ad available | Simulated in Phase 15 |
| No internet | Verified: friendly message, everything else works |
| Consent refused in Europe | Verified: no statistics, no crash reports, only limited ads |
| Consent given | Verified: both on |
| Your own AdMob IDs and your European message | Verified in a special test build: the message says "Cheese Rider asks for your consent" with your logo, your ad unit delivers an ad marked "Test Ad", one reward |

**Found and repaired:** if Google wrongly answered "no question needed" for a phone in Europe, statistics would have started without asking. Now nothing is collected in that case.

## 6. Privacy

- **In the settings:** two switches, "Share play statistics" and "Send crash reports", and a link to the privacy policy. Verified in the store version: the link opens the browser on the right address.
- **Repaired:** Android no longer copies progress to the player's Google account, so "only on your device" is true. Unity's own statistics are off.
- **Checked in your Analytics account:** Google signals off, event data kept 2 months, **user data 14 months**. The privacy policy only says 2 months.

**Data safety form, for this version:**

| Data | Collected | Optional | Why |
|---|---|---|---|
| Approximate location (from the internet address) | Yes | No | Statistics, consent check |
| What is done in the game | Yes | Yes | Statistics |
| Crash reports, diagnostics | Yes | Yes | Repairs |
| Device or app IDs | Yes | No | Function, statistics, consent check |
| Anything else | No | | |

Encrypted: yes. Account: none. Ads: **no**. Advertising ID: **no**. Shared: **no, once the Analytics setting from section 1 is off**. With ads, all of this must be answered again.

**Target age:** 13 and over, as decided. The cartoon mouse may lead Google to see the game as appealing to children. I rate this risk as medium to high. If Google decides so, ads and statistics need stricter rules. The store texts I propose have a slightly older tone.

## 7. Photon

**The message `tick >= _tickSent` is understood, but not solved.**

- **Cause, measured:** if a game freezes for about 2 seconds, Photon's clock runs up to a second ahead and is then set back. Photon then refuses to send older moments. The other player sees that rider stand still for about **0.9 seconds**. Seen in both of the two cases we could provoke.
- **Effect:** both races ended with the same places and times on both copies. In one of them, power events were missed, but that run also had a very bad line.
- It is inside Photon's library, probably a fault of theirs. No newer version exists. I found nothing in our code that causes it. It is worth reporting to Photon.
- **Photon's release library does not show the message, but it hides the fault rather than repairing it.** The same short standstill is to be expected.

| Two players on one Mac | Development library | Release library |
|---|---|---|
| Races | 12 | 11 |
| Forced freezes | 13 | 30 |
| Clock set back after a freeze | 2 | 0 |
| Messages | 9 | 0 |
| Same result on both copies | Always | Always |

0 of 30 against 2 of 13 can be chance. The store build uses the release library, development keeps the other one. **Before multiplayer is switched on:** a race with four players on real phones, with the release library.

**Security limits.** Each phone calculates its own rider, and the host's phone is the referee. Impossible speeds and skipped checkpoints are refused, but a rider slightly too fast is not, and a cheating host can decide the result. There are no accounts, so nobody can be banned reliably. The App ID can be extracted from the app and used by others at our expense. Traffic is not additionally encrypted. Coins can be changed on the phone. This is acceptable for races without prizes, and only for those.

**Costs, estimated.** Prices from Photon's page on 24 December 2026, before tax. Assumed: half the daily players ride online for 15 minutes, 8 kB per second each.

| Players a day | At the same time | Traffic a month | Cost a month |
|---|---|---|---|
| 1,000 | about 16 | 110 GB | $0, plan "Free 100" |
| 10,000 | about 160 | 1,100 GB | $125 |
| 50,000 | about 780 | 5,400 GB | $370 to $490, up to $1,250 by Photon's own rule of thumb |

Today's development plan may not be used for a published game. As long as multiplayer is off, Photon costs nothing.

## 8. Android release

| Check of the store file | Result |
|---|---|
| Name and version | `com.cheeserider.game`, 1.0.0, code 1 |
| Android | 8.0 or later, API level 36 as Google Play asks today, 64-bit ARM only |
| 16 KB memory pages | All 17 libraries fit, checked in the file. Not run on such a phone |
| Permissions | Internet and technical ones. No advertising ID, no location, no storage |
| Test pilot, benchmark, test crashes | Not in it. Launch options are ignored: tried with a crash command, a pilot and level 9 |
| Photon | Release library |
| Password and key | Outside the project. The build script takes the password from the Mac's keychain |
| Google's own bundle check | Passed |

- **Test and store are now two apps** with their own names, Firebase entries and settings. Test crashes and test events no longer mix with those of players.
- The game has its own icon now, before it was Unity's.
- One leftover: a small Firebase file in the store version also names the test app. It contains no secret and has no effect.

## 9. Tests

Only what changed and the most important paths were tested, as you asked in the brief.

- **Physics:** the riding code is unchanged except for how test options are read. All ten levels have the same objects with the same values as in Phase 15. The approved ride was not measured again.
- **Store version on the emulator, by touch:** first start, choosing controls, riding, falling and coming back, pausing by leaving the app, wardrobe, settings, policy link. No multiplayer button and no ad offers. No crash. 408 MB memory.
- **Not tested:** real phones, a complete level by hand in the store version, updating from one store version to the next, a download through Google Play.

## 10. Next

1. You: upload key, website, the Analytics setting, a real phone.
2. Then: the final signed file, a closed test on Google Play. The rule with 12 testers for 14 days does not apply to your organisation account.
3. After the store page exists: link the app in AdMob, wait for its review, then decide about ads.

Dates from Google to keep in mind: 16 KB memory pages from 1 February 2027 (done), memory limits for games from 15 February 2027.
