# Phase 15: Coins, Looks, Daily Challenges and Achievements

Starts from tag `phase14-approved` · 24 December 2026 · **waiting for director approval**, Phase 16 not started

## Result

- **There is now a reason to come back:** riding alone brings Cheese Coins, coins unlock looks, three challenges a day and twelve achievements give goals.
- **25 looks to unlock**, all tried on the moving mouse before paying. They change nothing about the ride: a fully dressed mouse rides exactly the same line as an undressed one.
- **No real money, no loot boxes, no punished breaks.** Ads are only ever a choice.
- **Coins cannot be paid twice** in any test: restarts, repeated ad callbacks, broken saves, changed clocks.
- **Phase 14 faults:** Turbo Roll on level 3, the wind on level 9, late presses, wrong announcements and stranded riders are repaired (section 7). Photon's own error message remains.
- **Riding alone is unchanged** in all groups of tests.

**Open for you:** a regular player has everything after about a month (section 4). **Not tested:** real phones, mobile data, people.

| File | Content |
|---|---|
| `Phase_15_Showcase.png` | Main menu, wardrobe and shop, unlocking, daily challenges, achievements, rewards |
| `Phase_15_Gameplay.mp4` | 1:30 min, with the game's own sound, nothing cut out: first start, a complete ride, its coins, a challenge, the achievements, a hat bought with those coins, the next ride with it. A test pilot steers. The date was chosen so that a finished challenge is among the three |
| `Phase_15_Android.apk` | 113 MB, ARM64, Android 8.0 or later, development build with debug key and Google's sample ads. It stays on the Mac and is not in the repository |

## 1. Coins

| Source | Coins |
|---|---|
| First finish of a level | 50 |
| Finishing it again | 10, up to 10 times a day |
| Each new star | 15 |
| Daily challenge | 75 |
| Rewarded ad, by choice | 50, up to 5 times a day |

- All numbers and limits can be changed in Firebase.
- **Nothing comes from multiplayer,** and nothing from restarting.
- **Players from before Phase 15** are paid once for the levels and stars they already have.
- The two daily limits are my addition, against endless repeating.

## 2. Wardrobe and shop

| | Free | Common 150 | Rare 400 | Epic 800 |
|---|---|---|---|---|
| Looks | 4 | 12 | 9 | 4 |

- New: 6 scarves, 6 cheeses, 4 hats, 4 trails, all made for this game. Everything unlocked earlier stays unlocked.
- Nine Common looks can also be unlocked with one rewarded ad: 4 scarves, 3 cheeses, the straw hat and the blossom trail.
- The dialog shows the price and what will be left before anything is spent.
- Others see your look in shared rides and races.

## 3. Daily challenges and achievements

- **Three challenges a day** out of eight kinds, the same all day. Only those are offered that the player's open levels allow. They work offline.
- **A missed day costs nothing.** What was finished but not collected is paid when the day changes.
- **Achievements:** First Roll, Perfect Balance, Sky Explorer, Jump Master, Cheese Collector, Star Collector, Speed Rider, No Falls, Fashion Rider, Village Explorer, Golden Rider, Sky Meadows Champion. They stay for good and bring no coins.
- **Changed from the brief:** Cheese Village has no shortcut to find, so Village Explorer asks for three stars there.

## 4. Economy, simulated

**Made-up players, not people.** Three kinds of player calculated for 1, 7 and 30 days with the game's own rules, always buying the cheapest look first.

| | Casual | Regular | Eager |
|---|---|---|---|
| Assumed | every second day, 4 rides, no ads | 9 of 10 days, 8 rides, up to 1 ad | daily, 20 rides, up to 5 ads |
| Coins after 1 / 7 / 30 days | 285 / 1,303 / 3,499 | 677 / 2,817 / 9,529 | 1,339 / 4,945 / 18,163 |
| Looks after 1 / 7 / 30 days, of 25 | 1 / 8 / 16 | 4 / 14 / 25 | 8 / 19 / 25 |
| First Rare look | day 17 | day 6 | day 3 |
| First Epic look | not within 30 days | day 19 | day 10 |

- **The first look comes on the first or second day.**
- **Everything together costs 8,600 coins.** Regular and eager players then have nothing left to buy. Prices can be raised in Firebase, but new looks from time to time would be the better answer.

## 5. Ads

- Only rewarded ads: for coins and for the nine looks. The big ads between levels are off.
- Never during a ride, and never from entering a room until leaving it.
- Watched, closed early, failed, offline, answered five times over: each case tested with a simulated ad network. The reward comes once, or not at all, and the game never gets stuck.
- The whole game can be played and every look unlocked without ads.
- **Real ads stay off** until AdMob has approved the account and the European consent message appears.

## 6. Saving and its limits

- Coins, their history, looks, challenges and achievements are in one file with a version number, a checksum and a backup of the last state. A look and its price are saved together or not at all.
- Tested: writing broken off at different points, damaged files, saves from before Phase 15.
- **Not protected against cheating.** Whoever can change files on the phone can give themselves coins.
- **Only on this device.** Uninstalling can delete everything. There is no account and no transfer to another phone.
- **The clock:** setting it ahead gives new challenges early, but each date pays only once. A wrong clock can hold a player on the same challenges for up to two days.

## 7. Faults from Phase 14

| Fault | Now |
|---|---|
| Turbo Roll in the sharp bends of level 3 | It slows itself before a bend. Average test pilot: 0 falls in 32 uses, before 7 in 19. It is weaker there: less than half of the extra speed is left |
| Wind Blast on level 9 | Softer where there is little room. Average pilot: 16 % fall within 3 s of a gust, 13 % without any gust. Before 24 % |
| A press during a broken line counted later | A press older than the limit is refused and the power stays |
| Pressing felt slow | Sound, vibration and a movement of the mouse come in the same moment. The effect itself still waits for the host's game, about 0.3 s |
| Quick match announced the wrong kind of race | It is announced only 1.5 s before the start, when it is settled, and only the host's game decides |
| Riders stranded in quick match | A stuck room is left after a while and all meet again in a new one. Tested by blocking the start on purpose: three stuck riders met again and raced |
| Photon's message `tick >= _tickSent` | **Not solved.** It appeared again in one of this phase's races, without any effect on it. As far as I can see the check exists only in Photon's debug library. I recommend Photon's release library for the store build; that is not tested |

## 8. Tests

| Test | Result |
|---|---|
| Coins, saving, challenges, achievements, ads for coins | 105 of 105 |
| Ads, shop, settings, statistics | 95 of 95 |
| Rules of the powers | 110 of 110 |
| Powers on all ten levels, 20 rides each | No failure |
| Layout at 960x720, 1280x720, 1600x720 with four kinds of cutout | 312 of 312 |
| Riding alone: physics, ten levels, touch, sound, saving, all pages | As in Phase 14 |
| Two fully dressed rides | Identical to the approved ride in every recorded number |
| Multiplayer over the internet, 2 to 4 copies on one Mac | 36 of 36 scenarios passed, two of them on the repeat. 13 more were left out, see below |
| Four riders with four different looks | Every copy showed the right looks |
| Android emulator: a complete Chaos race with real taps against three Mac copies | Passed. 33 / 66 ms per frame (middle / 95 %), 467 MB, as in Phase 14 |
| Android emulator: new pages, save file, coins for earlier progress | Correct |
| Dressed against undressed on the Mac, two rides each | No measurable cost: 9.7 and 9.9 ms processor, 1.5 ms graphics, same memory. One longer frame (60 to 70 ms) in each dressed ride |

**Found by these tests and repaired:**
- The Close button of the new wardrobe overlapped the Trails tab, and its banner reached into a camera cutout at the top.
- The unlock button was red, the colour for ending something. Now green.

**Shortened at the director's request.** The full multiplayer round of 49 scenarios took too long, so during the round the director asked me to cut it down. All scenarios for two players had already run. Of those for three and four players I kept the ones that concern the changes of this phase.

Not repeated on the final version: 
- Chaos with four riders: normal line, four different bad lines, a cheating rider, repeated presses, two mixes of wishes
- Classic with four riders: normal line, four different bad lines, a cheating rider, the host leaves, another rider leaves
- Quick match: two of the three stuck starts, for three riders. Both passed on an earlier version of this phase
- Riding alone on Android and a Classic race on Android

The simulation of 400 races from Phase 14 was not repeated either. So the share of races the better rider wins is not measured again with the new Turbo Roll and the softer wind.

**Two failures that passed on the repeat:** level 2 only reported Photon's message above, its result was right. On level 5 in Classic a test pilot ran out of time at the bend already known from Phase 14.

**Which version was tested:** multiplayer, coins, powers, layouts, video, pictures and Android ran on the final version. Most tests for riding alone ran just before the layout of the wardrobe was repaired; only positions on that one page changed afterwards.

## 9. Firebase and statistics

- 15 new values: coins, limits, prices, and a switch each for coins, shop, challenges, ads for coins and ads for looks. They are in `Tools/remote_config.json` and **not yet published in the Firebase console.** Until then the app uses the same values built in.
- New statistics: `coins_earned`, `coins_spent`, `cosmetic_unlocked`, `cosmetic_equipped`, `challenge_completed`, `challenge_claimed`, `achievement_unlocked`, and for ads offered, accepted and completed. No names.
- **Real ads, multiplayer and Cheese Chaos stay switched off** in store builds.

## 10. Open points

- **No playtest with people.** Whether prices, goals and rewards feel right, only people can say.
- **Nobody has listened to the seven new sounds yet.** They were only measured.
- Not tested: real phones, mobile data, battery, heat.
- Real test ads were not repeated with the new coin button; the tests use a simulated network.
- **For the store (found while setting up Play Console):** the game needs a link to the privacy policy inside the app, and a signed store build made for Android 16. The website advertises playing with friends, which is switched off in the store version.
- Before a public launch, multiplayer needs a Photon plan and an addition to the privacy page.
