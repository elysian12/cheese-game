# Phase 13: Competitive Racing and Quick Match

Starts from tag `phase12-approved` · 24 December 2026 · **waiting for director approval**, Phase 14 not started

## Result

- **Two to four players race on the existing levels,** with live places, a 30-second finish window, watching after the finish, a podium and a vote for another race.
- **Quick match** finds other players without a code and starts from two riders. No invented opponents: an empty queue says "Nobody is here right now".
- **Every race ended with the same table on every copy** that was still in the room, also with delay, lost packets, broken connections and a host who leaves. Finish times differed by 0 ms.
- **Riders from Android now move smoothly on the Mac:** 0 jumps instead of 13 in the same test as in Phase 12.
- **Hidden in store builds.** The switches for multiplayer, races and quick match are off.
- **The single-player game is unchanged** in all 24 groups of tests.

**Not tested: real phones and mobile data.** All copies ran on one Mac over the real internet and Photon's servers, Android only in an emulator.

| File | Content |
|---|---|
| `Phase_13_Showcase.png` | Finding a race, live places, watching, podium, vote for another race |
| `Phase_13_Gameplay.mp4` | 1:20 min. A complete quick match with four separate copies, each filming its own screen: search, race, podium, vote, next race. Test pilots steer. No sound |
| `Phase_13_Android.apk` | 107 MB, ARM64, Android 8.0 or later, development build with debug key and Google's sample ads. It stays on the Mac and is not in the repository |

## 1. The race

| Part | How |
|---|---|
| Live place | From checked checkpoints plus metres along the course, on the server's clock. Not from the drawn positions |
| Finish | The time comes from the common clock. The first finisher opens a window of 30 seconds (10 to 120, set in Firebase) |
| Not finished | "Time ran out", "Left" or "Not counted" in the table, without a place |
| Nobody finishes | The race closes after 15 minutes |
| After the finish | Watch the others and switch between them |
| After the race | 20 seconds to vote. Those who want to, race again; or back to the room, a new match, or leave |
| Lost connection | The rider returns to the same race and the same row in the table |

No collisions, the same physics for all, no help for weaker riders, no stars, coins or rankings from races.

## 2. Quick match

- **Start:** 8 seconds after two riders are ready, 15 at the latest, at once with four. Level 1, 2 or 3 at random.
- **Alone:** every 8 to 14 seconds the game looks in another room, so two lonely searchers find each other. After 30 seconds it says that nobody is there.
- **Names** are made by the game from 400 friendly pairs. Typed names are never shown to strangers. **Repaired in this phase:** two riders got the same name in one test; now every name in a room is different.
- **Limit:** players meet only within the same Photon region. With few players at the start, searches will often stay empty.
- **Limit:** a race that has started takes nobody in. In one test three riders started while the fourth was just changing rooms and then found nobody.
- Full servers, no internet and different versions have their own messages. A full server could not be tested for real, only its message.

## 3. Fairness: what is checked and what is not

Each phone calculates its own rider (Fusion Shared Mode). The host's game is the referee: it checks speed, checkpoints, jumps in position, the way to the finish and the finish time.

| Test | Result |
|---|---|
| Finish reported too early, or twice | Not counted |
| Jump across the course, too fast | Not counted, or no finish |
| Checkpoint left out, false state | Not counted, or no finish |

**This is not cheat-proof:**
- A modified app that stays below about 13 m/s and passes every checkpoint gets through. Riders normally do 6 m/s.
- A modified app of the host can write any table.
- Therefore no ranked matches, world rankings or valuable prizes on this basis. Those need a server that calculates the race.

## 4. Measured

22 scenarios in real Photon rooms, two or four copies. A small tool between game and internet really delayed, dropped or blocked the packets.

| Scenario | "Go!" apart | Same table | Others shown behind by | Visible jumps |
|---|---|---|---|---|
| Two players | 4 ms | yes | 255 / 267 ms | 0 |
| Four players, two races | 17 and 5 ms | yes | 238 to 273 ms | 0 |
| 200 ms delay, 30 ms jitter | 4 ms | yes | 443 / 449 ms | 0 |
| 5 % loss | 0 ms | yes | 255 ms | 0 |
| Four different bad lines | 17 ms | yes | 266 to 409 ms | 0 |
| 8 s without a line | 2 ms | yes | 249 / 253 ms | 1 |
| 16 s without a line | 1 ms | yes | 253 / 262 ms | 0 |
| Host loses the line for 12 s | 3 ms | yes | 252 / 258 ms | 0 |
| Host leaves in the race | 7 ms | yes, 3 copies | 231 to 255 ms | 0 |
| Host leaves right after the first finish | 9 ms | yes, 3 copies | 247 to 255 ms | 0 |
| One leaves, one loses the line for good | 3 ms | yes, 2 copies | 259 / 261 ms | 0 |
| Level 6 with moving decks | 12 and 6 ms | yes | 276 / 301 ms | 0 |
| Quick match, two and four players | 2 to 17 ms | yes | 236 to 255 ms | 0 |

- **Finish window:** 30.7 and 30.8 s with a setting of 30, 6.8 s with 6.
- **Live places** differed between two copies in up to 7 % of the time, at most 1 s, because the news takes a moment. During a broken line for up to 6.2 s. The final table is not affected.
- **Quick match found riders** after 4 to 27 s, all copies searching at the same time.

| Load on one copy, same level (Mac) | Alone | Two riders | Four riders |
|---|---|---|---|
| Processor, 100 % = one core | 20.7 % | 25.4 % | 29.9 % |
| Memory, as Unity counts it | 237 MB | 264 MB | 262 MB |
| Frames per second | 59.6 | 59.7 | 59.6 |

This was open in Phase 12. The differences say something about the extra work, the numbers themselves nothing about phones.

**Which version was tested:** all 22 scenarios ran before the last changes to pages and names. On the final version I repeated two, four and "same moment" quick matches, 5 % loss, riding without a race, level 6 and a four-player race on level 3.

**What did not go smoothly:**
- **The four-player quick match failed twice** because the same test pilot never finished level 3. I swapped the lanes: whoever rode on the left failed, leaving a bend at a slant. So it was the pilot, not the level or the network. The pilot was corrected and all four finish.
- **One ride without a race:** for about 5 seconds both copies heard nothing from each other, and the other rider stood still, up to 21 m behind. Later in the ride everything was right again. The repeat was clean (24 cm at worst). I do not know the cause.

## 5. Problems left over from Phase 12

| Problem | State |
|---|---|
| Android back button after returning to the game | **Cause found:** a fault in Unity 6000.6.7 when "run in background" is on. It is off now. 4 of 4 correct on the final app. Split screen is not tested |
| Other riders jerky (Android seen from the Mac) | **Repaired:** 0 jumps instead of 13, 2.3 % guessed frames instead of 11 %, 59.7 frames per second. One run |
| Riders on moving decks | **Repaired:** they could be up to 0.4 s away from the deck's real position |
| "Not responding" | **Not repaired.** On its first start in the emulator, Unity shows its own notice about the hardware. Leaving the app while it is open blocks it. Please watch for this on a real phone |

**Correction to Phase 12:** one check there ("same as before" for eight single-player rides) compared with a file that no longer existed, so it proved nothing. The new check compares all eight with the approved reference. They are the same.

## 6. Tests

| Test | Result |
|---|---|
| Rules of the referee, without network | 27 of 27 |
| New pages at 1600x720, 960x720, 1280x720, 2000x900 | 249 checks, no failure |
| Single player: physics, ten levels, touch, sound, layouts, saving, ads and settings | 24 of 24 groups as in Phase 12 |
| Android: menu, joining by code, shared ride with a Mac copy | Passed, "ride together". A race was not run on Android |

## 7. Sound, ads and Firebase

- **Nine new sounds** for countdown, start, place won and lost, a rival at the finish, last seconds, rider found, victory and defeat. All made for this game, nothing bought or downloaded. Listed in `ThirdPartyAudioLicenses.md`.
- **No ads** from entering a room until leaving it.

| Value | Set to | Meaning |
|---|---|---|
| `multiplayer_enabled` | false | Shows "Ride together" in store builds |
| `private_rooms_enabled` | true | Counts only while the first is true |
| `competitive_racing_enabled` | false | Races with places |
| `quick_match_enabled` | false | Needs the first and the third |
| `multiplayer_max_players` | 4 | |
| `race_finish_timeout_seconds` | 30 | |

New statistics: `quick_match_started`, `quick_match_found`, `quick_match_cancelled`, `quick_match_failed`, `race_started`, `race_finished`, `race_abandoned`. They contain no names and no room codes.

**Real AdMob ids** are entered, but the switch for real ads in store builds is off. I tested them in a separate app on the emulator:

| | Google's sample ids | Your ids |
|---|---|---|
| European consent message | Appears | **Does not appear yet** |
| Ad loads, plays, unlocks the look | Yes | **Not yet:** "no fill" |

The request reaches Google, which recognises the emulator as a test device. AdMob says "Your account isn't approved yet", typically up to 24 hours. That probably explains the ad. The message is published; why it does not arrive yet I do not know. **Real ads must stay off until this test passes with your ids,** otherwise players in Europe would see ads without being asked.

## 8. Before multiplayer goes public

1. Try races on real phones, on Wi-Fi and mobile data.
2. Choose a Photon plan. The development plan allows 20 players at once and no public launch.
3. Add to the privacy page: races with strangers, generated names, race results, and that Photon receives the IP address.
4. Then switch on the three values in Firebase.

## 9. Open points

- Races were tested on levels 1, 2, 3 and 6. The other levels can be chosen but were not raced.
- **Pending on real phones:** everything above, plus battery, heat, vibration and changing between Wi-Fi and mobile data.
- Repeat the ad test when AdMob has approved the account.
- Before the store build: Fusion's release libraries instead of the debug ones.
