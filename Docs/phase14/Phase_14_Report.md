# Phase 14: Cheese Powers and Chaos Mode

Starts from tag `phase13-approved` · 24 December 2026 · **waiting for director approval**, Phase 15 not started

## Result

- **Cheese Chaos works for two to four players** in private rooms and quick match, with exactly the four powers of the brief. Classic Race stays without powers.
- **Every counted race ended with the same table and the same power events on every copy** still in the room, also with delay, lost packets, broken connections and a host who leaves.
- **The better rider still wins** in the simulation with bots, a little less often than in Classic. No playtest with people yet.
- **"Not responding" is repaired in the emulator:** 0 of 10 instead of 12 of 12.
- **Hidden in store builds.** The switches for Cheese Chaos are off.
- **Riding alone is unchanged** in all 24 groups of tests.

**Not tested: a race on real phones and mobile data.** All copies ran on one Mac over the real internet and Photon's servers, Android only in an emulator.

**Please replace the app from this afternoon.** The first version of today had an empty page under Settings > Controls on phones. The app in this folder is repaired.

| File | Content |
|---|---|
| `Phase_14_Showcase.png` | The four powers, power button, mode selection, shield against sabotage |
| `Phase_14_Gameplay.mp4` | 1:26 min, with the game's own sound. A complete race of four separate copies through quick match, not shortened: Turbo Roll, a shield that stops a gust, a rider who hits a trap, finish, podium. Test pilots steer. The test chose level 9; quick match itself picks level 1, 2 or 3 |
| `Phase_14_Android.apk` | 107 MB, ARM64, Android 8.0 or later, development build with debug key and Google's sample ads. It stays on the Mac and is not in the repository |

## 1. The two modes

| | Classic Race | Cheese Chaos |
|---|---|---|
| Riding | As approved in Phase 13 | The same, plus powers |
| Private room | The host chooses | The host chooses |
| Quick match | Riders say Classic, Chaos or either. All search in one pool, the majority decides, a tie is drawn by luck | the same |

- The first power comes after 10 seconds, the next one 15 seconds after using the last. One at a time, used only by pressing: a button beside GO, or **E** / left Shift.
- Riders at the back draw Turbo Roll and Cheese Shield 1.5 times as often. Whoever leads never draws Wind Blast and whoever is last never draws Slippery Cheese, because they could not use them.
- Nobody gets a power while watching or after the finish.

## 2. The four powers

| Power | Effect | Protection against frustration |
|---|---|---|
| **Slippery Cheese** | A trap behind you for 8 s. Riding over it leaves 55 % of the grip for 2 s | Only where there is room to pass it. Never at jumps, landings, on narrow decks or near checkpoints. An icon floats above it |
| **Wind Blast** | A push from the side on the nearest rider ahead, up to 10 m | 0.7 s of warning. Not on narrow decks or just before a jump |
| **Cheese Shield** | 5 s of protection; the first attack uses it up | |
| **Turbo Roll** | 25 % faster for 3 s | Only on the ground. Jumps are never longer than a normal sprint jump |

- Steering and jumping always keep working. Effects do not add up. After a hit and after a respawn a rider is safe for 3 s.
- If a power cannot be used (no target, no room), the rider keeps it and is told why.

## 3. Network and fairness

Each phone calculates its own rider (Fusion Shared Mode). **The host's game is the referee** for powers: it hands them out, checks every press and writes the result, with a number for each act, so nothing counts twice. A new host takes over the powers, traps and waiting times.

**This is not cheat-proof, and not a server that decides:**
- A modified app can ignore a slip or a gust on its own rider, or pretend to be in the air.
- It can also ride faster than allowed for short stretches, or stay below about 13 m/s.
- A modified app of the host can give out any power and write any result.
- Therefore still no rankings or prizes from races.

## 4. Measured

Real Photon rooms with two or four copies of the game, all on one Mac, over the real internet. A small tool really delayed, dropped or blocked the packets. In every counted race **all copies still in the room showed the same table and the same power events.**

"Answer" is the time from pressing to the host's decision. "Shown" is the time from the decision until another copy shows it. Middle value / 95 % of cases.

| Scenario | "Go!" apart | Answer | Shown |
|---|---|---|---|
| Two players, two races | 2 ms | 283 / 285 ms | 102 / 170 ms |
| Four players, two races | 6 and 4 ms | 298 / 402 ms | 142 / 227 ms |
| 200 ms more delay | 6 ms | 752 / 752 ms | 323 / 391 ms |
| 80 ms delay, 60 ms jitter | 4 ms | 362 / 542 ms | 166 / 277 ms |
| 5 % loss | 1 ms | 316 / 316 ms | 135 / 141 ms |
| Four different bad lines | 6 ms | 418 / 951 ms | 217 / 329 ms |
| Every press sent again and again | 10 ms | 339 / 450 ms | 136 / 221 ms |
| Host leaves in the race | 10 ms | 284 / 333 ms | 140 / 191 ms |
| Host loses the line for 12 s | 3 ms | up to 11 s | 20 / 169 ms |
| All four lose the line for 12 s | 4 ms | up to 16 s | 123 / 203 ms |
| Firebase values change in the race | 7 and 6 ms | 34 / 290 ms | 108 / 291 ms |

- **A press takes about 0.3 s to count.** With a bad line up to about 1 s. A press during a broken line counts when the line is back.
- **Repeated presses** never counted twice.
- **Cheating:** a rider who asked again and again for a power not held was refused every time. A copy that overwrote the power table changed nothing for the others. A rider going 15.5 m/s was taken out of the results.

| Four riders on the Mac, level 3 | Classic | Chaos |
|---|---|---|
| Processor, 100 % = one core | 23.7 % | 24.8 % |
| Frames per second | 59.8 | 59.7 |
| Memory, as Unity counts it | 263 MB | 260 MB |

| Android in the emulator, with three Mac copies | Classic | Chaos |
|---|---|---|
| Time per frame, middle / 95 % | 33.4 / 66.4 ms | 33.4 / 66.2 ms |
| Memory, most | 466 MB | 463 MB |

Powers cost almost nothing extra. **The absolute numbers say nothing about real phones.**

**What did not go smoothly:**
- **Quick match with four riders:** in one run, one rider was still searching in another room when the race started, and then found nobody for 140 s. That left one wish for Classic and one for Chaos, and luck chose Chaos. This is the limit known from Phase 13. The repeat was right.
- **The first test with a rider going too fast** proved nothing: the rider kept falling, came last and was counted. Repeated on a straighter level.
- **"tick >= _tickSent":** Photon's library reported this internal error in one four-player race and in one room that did not start. It also appeared in Phase 12. The race was not affected; I do not know the cause.
- **Two rooms that did not start,** at the same moment, in Classic tests. Probably a short failure of the internet or the servers. Both repeats passed.

## 5. The ten levels

No level was changed. Every deck was checked for where a trap may lie and a gust may push.

| Level | Chaos race, two riders | Average pilot falls within 3 s of a gust |
|---|---|---|
| 1 First Roll | Passed | 1 % |
| 2 Little Leaps | Passed | 1 % |
| 3 Winding Woods | Passed | 2 % |
| 4 Cloud Crossing | Passed | 15 % |
| 5 Cheese Village | Passed with one pair, not with the other (see below) | 7 % |
| 6 Windmill Valley | Passed | 8 % |
| 7 Sky Steps | Passed | 4 % |
| 8 The Great Leap | Passed | 3 % |
| 9 Wobbly Heights | Passed on the second try, in the first one rider ran out of time | 22 % |
| 10 Golden Gateway | Passed | 7 % |

- Traps lay only in allowed places. Turbo Roll skipped no deck and no checkpoint.
- **Level 3, open:** the average pilot fell 7 times within 3 s of 19 Turbo Rolls, but only once without. The bends there have right angles. The skilled pilot fell once in 15.
- **Level 9** is the hardest place to be hit by the wind.
- Traps are rarely possible on level 5 (45 % of the way) and gusts rarely on levels 2 and 9 (about a quarter of the way at normal speed).
- On levels 1, 3, 4 and 6 no rider left an edge at Turbo speed, so the limit for jumps was not tried there.
- **Level 5:** in two Chaos races one test pilot missed the same bend 11 times and ran out of time. On the same line in Classic, without powers, that pilot falls there just as often. So it is the pilot, who rides 1.1 m beside the middle, not the powers.

## 6. Balance

### Simulated races (bots, not people)

200 Classic and 200 Chaos races, four bots of different skill, 20 races of each kind on every level. No network.

| | Classic | Chaos |
|---|---|---|
| The best bot wins | 94.5 % | 86.5 % |
| Falls per race, all four together | 7.3 | 7.8 |
| Bots that got home in time | 85 % | 85 % |

| Power | Received | Used | Hits | Blocked by a shield | Places gained within 5 s, on average | Won when they had it |
|---|---|---|---|---|---|---|
| Slippery Cheese | 412 | 357 | 97 | 4 | −0.10 | 35 % |
| Wind Blast | 324 | 210 | 141 | 55 | +0.10 | 5 % |
| Cheese Shield | 673 | 549 | – | – | −0.03 | 24 % |
| Turbo Roll | 649 | 592 | – | – | +0.12 | 26 % |

- **The better rider still wins,** a little less often. No power decides a race: about a tenth of a place each.
- **The last column misleads.** Leaders draw Slippery Cheese, others Wind Blast. My own limit (every power between 12 and 40 %) was missed for this reason: Wind Blast is below it.
- **About one hit per race.** 12 to 14 % of hits end in a fall within 3 s; without any power it is 8 to 10 % in the same time.
- **Changed because of this simulation:** before, leaders drew Wind Blast without a target.

### People

**No playtest with people is part of this report.** Whether the powers are fun, fair and easy to see, only people can say.

## 7. "Not responding" on Android

**Cause found and repaired in the emulator.** On a device without OpenGL ES 3.1, Unity shows a notice about the hardware on the first start. Leaving the app while it is open locks the game and Android against each other.

| Same steps on Android 16 | "Not responding" |
|---|---|
| Phase 13 app | 12 of 12 |
| Phase 14 app | 0 of 10 |

- The game now switches this notice off. The app already requires OpenGL ES 3.1, so Google Play should not offer it to such phones.
- The repair uses an internal setting of Unity and must be checked again after a Unity update. Another cause would not be covered.
- **Not confirmed on a real phone.**
- The back button after returning to the game: 5 of 5 correct.

## 8. Tests

| Test | Result |
|---|---|
| Rules of the four powers and how they act on each other, in the real build | 95 of 95 |
| Pages and power button at 1600x720, 960x720, 1280x720, 2000x900, three control types, left- and right-handed | 363 checks, no failure |
| Classic Race: 14 scenarios of Phase 13 | All passed, two on the repeat |
| Riding alone: physics, ten levels, touch, sound, layouts, saving, ads and settings | 24 of 24 groups as in Phase 13 |
| Android emulator: menu, joining by code, complete Classic and Chaos races with real taps on the power button | Passed |
| Your phone (realme, Android 11) | App installs and rides alone. **No room and no race tested by me** |

**Two faults of this phase, found by these tests and repaired:**
- On phones, Settings > Controls showed only "Back to the standard settings". Now complete again, also seen on Android.
- During the countdown all riders seemed to wear a shield. Only the picture was wrong. A new check watches for it.

**Which version was tested:** the network scenarios, the ten levels, the load, the "not responding" check and most tests for riding alone ran before these two small repairs. On the final version I repeated the walk through all pages, a Chaos race for two, the race in the video and both Android rides.

## 9. Firebase, statistics, ads

**Off in store builds:** `chaos_mode_enabled` and `chaos_quick_match_enabled` are false. Both also need the Phase 13 switches. Each power has its own switch.

18 numbers can be changed in Firebase: waiting times, durations, strengths, probabilities. Each has fixed limits, for example `turbo_speed_multiplier` 1 to 1.4. **A race keeps the values it started with,** also when Firebase changes in the middle (tested).

New statistics: `power_received`, `power_activated`, `power_hit`, `power_blocked`, `power_fall`, `race_mode_selected`, `chaos_race_completed`, `chaos_race_abandoned`. No names, no room codes.

**No ads** from entering a room until leaving it. Powers cannot be bought. All 11 new sounds and all pictures were made for this game (`ThirdPartyAudioLicenses.md`).

## 10. Open points

- **Playtest with people**, above all: is 0.3 s until a power counts acceptable, is a gust on level 9 annoying, is the trap seen in time?
- Level 3: Turbo Roll at the right-angled bends.
- **Not tested:** two real phones, mobile data, battery, heat, vibration.
- A hit counts even if the victim had just jumped on their own screen. With a slow line Turbo Roll is slightly shorter.
- If only the host has Chaos switched off in quick match, the others may read "It looks like Cheese Chaos" and still get a Classic Race.
- From Phase 13: real ads stay off until AdMob has approved the account and the European consent message appears. Before a public launch, multiplayer needs a Photon plan and an addition to the privacy page.
