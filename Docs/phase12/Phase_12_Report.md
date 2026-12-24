# Phase 12: Multiplayer Networking and Private Rooms

Starts from tag `phase11-approved` · 24 December 2026 · **waiting for director approval**, Phase 13 not started

## Result

- **Friends can ride together.** Two to four players meet in a private room with a six-character code, choose a level and ride it at the same time.
- **"Go!" comes at the same moment for everybody:** within 17 ms in every ride measured with the final clock, with two and with four players.
- **Lost connections are repaired:** the game looks for the room by itself and the rider returns to the same ride. If the host leaves, somebody else becomes the host and the ride goes on.
- **Hidden in store builds.** Development builds show it. `multiplayer_enabled` in Firebase is published as `false`.
- **The single-player game is unchanged,** works offline and never starts the network.

**Not tested: real phones and mobile data.** All clients ran on one Mac, over the real internet and Photon's servers, and the Android build only in an emulator (section 5). That is the most important open test.

| File | Content |
|---|---|
| `Phase_12_Showcase.png` | Menu, opening and joining a room, lobby, shared ride, lost connection |
| `Phase_12_Gameplay.mp4` | 2:14 min. Four separate copies of the game in one room, each filming its own screen: two rides, one real connection loss, the host leaving, the return to the same ride. Test pilots steer. No sound |
| `Phase_12_Android.apk` | 106 MB (5 MB more than Phase 11), ARM64, Android 8.0 or later, development build with debug key and test ads. It stays on the Mac and is not in the repository |

## 1. Network mode: Fusion 2, Shared Mode

| | Shared Mode (chosen) | Host Mode |
|---|---|---|
| Own rider | Runs on the player's phone with the unchanged single-player code. No delay, no corrections | Every input goes to the host first. The phone predicts and is corrected |
| Our physics | Fits as it is | The balance, jumps and moving decks of all riders would have to be computed again and again on one phone |
| Host leaves | The room lives on at Photon | The ride stops and has to move to another phone |
| Weak point | A modified app could cheat with its own position | The host could cheat |

For friends without rankings, Shared Mode is the better choice. **If Phase 13 brings rankings or rewards, results need an extra check,** because each phone reports its own.

- **SDK:** Photon Fusion 2.1.4 Stable, build 2500, from Photon's own site.
- **Region:** the host's phone measures all available regions and takes the quickest. The code contains the region, so friends always land in the right one.
- **No server of our own,** no registration, no chat, no matchmaking.

## 2. How the shared ride works

| Part | How |
|---|---|
| Start | The host starts when all are ready. When every phone has loaded the level, the host sets one moment for "Go!". After 25 seconds the others stop waiting for a slow phone |
| Clock | Taken from the server's ticks. Moving decks, sails and lifts follow it on every phone |
| Own rider | Reads only the local controls and is never moved by the network |
| Other riders | Position, direction, lean, speed, wheel, jumps, landings, falls, checkpoints and finish arrive 32 times a second. They are shown slightly in the past, so that movement stays smooth. The delay adapts to the line |
| No collisions | Riders pass through each other |
| Same rules | Same physics for all. The help for players who fall often is off. Scarves and cheeses change only the look |
| Rights | Photon lets only the owner change a rider, and only the host change the room |
| Results | Times are shown in the order of the seats, without places or prizes. They do not count for stars or best times |

## 3. Rooms

- **Host:** chooses 2 to 4 seats and the level, starts the ride and can end it for all.
- **Guests:** type or paste the code, press Ready, see the level but cannot change it.
- **Lobby:** name, scarf, connection time and status of every player. "Copy" copies the code, "Share" opens Android's share sheet.
- **Codes** avoid letters that look alike.
- **Messages:** no such room, room full, different versions, no internet, could not connect, connection lost (with "Try again").
- **The host's phone goes quiet** for 6 seconds: another player becomes the host.
- **A connection breaks:** the game looks for the room for 25 seconds. If the rider's own game is still running, the ride goes on meanwhile.

## 4. Measurements

All figures come from the clients' own logs, not from estimates. Two separate installations, each with its own connection to Photon in the region Asia. A small tool between the game and the internet really delayed, dropped or blocked their packets. **The line here already has about 125 to 130 ms, so 50 ms could not be measured.** Fusion's figure includes its own processing time.

Two players, level 1, one run each unless stated. The figures give both directions.

| Added to the line | "Go!" apart | Fusion's round trip | Others shown behind by | Off the path: median / 95 % / worst | Visible jumps | Frames per second |
|---|---|---|---|---|---|---|
| nothing | 6 ms | 127 / 132 ms | 252 / 254 ms | 0.1 / 1.1 / 42 cm | 0 | 59.5 to 59.9 in all runs |
| 50 ms | 1 ms | 182 / 177 ms | 303 / 299 ms | 0.1 / 0.8 / 17 cm | 0 | |
| 100 ms | 3 ms | 228 / 231 ms | 361 / 360 ms | 0.1 / 1.2 / 39 cm | 0 | |
| 200 ms | 8 ms | 326 / 336 ms | 459 / 451 ms | 0.1 / 1.3 / 24 cm | 0 | |
| 30 ms jitter | 3 ms | 149 / 159 ms | 291 / 283 ms | 0.1 / 1.3 / 30 cm | 0 | |
| 1 % loss | 1 ms | 130 / 134 ms | 261 / 261 ms | 0.1 / 1.3 / 24 cm | 0 | |
| 3 % loss | 4 ms | 128 / 128 ms | 252 / 254 ms | 0.1 / 0.8 / 26 cm | 0 | |
| 5 % loss | 1 ms | 145 / 155 ms | 295 / 300 ms | 0.1 / 2.4 / 96 cm | 0 | |
| 100 ms + 30 ms jitter + 3 % loss | 0 and 6 ms | 226 / 224 ms | 350 ms | 0.1 / 1.8 / 29 cm | 0 | |

- **One bad run:** the first run of the last row stalled on both copies at once (57.9 frames per second, 8 jumps, 95 % at 160 cm). Two repeats were clean; the table shows those. I think the Mac was busy, but did not prove it.
- **Corrections:** a rider's shown position was being corrected in 0 to 0.7 % of the frames, 1.8 % at 5 % loss.
- **Frame pacing:** median 16.7 ms, 99 % of the frames within 17.6 ms.
- **Level 6 with moving decks:** 95 % within 34 to 60 cm, worst 96 cm in two repeats, 261 cm in the first run. A rider is drawn on the deck where the deck is now, so it stands correctly but not exactly where it was.
- These runs were made before the last two repairs below. Those change only what happens after a return and when the host changes.

"Off the path" compares where a rider was shown with where it really was at that moment of its ride, so the delay itself is not counted. Because of the delay, others appear about 1.6 to 2.9 m behind their real place.

**Four players, level 1:** "Go!" within 7 ms. In all twelve views: median 0.1 cm, 95 % within 1.1 cm, worst 33 cm, no jumps, 59.7 to 59.9 frames per second.

| Rooms | Time |
|---|---|
| Opening, including the search for the nearest region | 1.6 to 8.0 s, mostly 4 to 6 s. One earlier attempt gave up after 25 s |
| Joining | 1.8 to 4.1 s |
| Ten rooms opened and left in a row | 10 of 10, median 1.7 s, slowest 4.2 s, 1 MB more memory at the end |

| Load per player | Two in the room | Four in the room |
|---|---|---|
| Received | 1.3 to 1.5 kB/s | 3.3 to 3.4 kB/s |
| Sent | 1.2 to 1.4 kB/s | 1.3 to 1.4 kB/s |
| Packets each way | 32 a second | 32 a second |
| Memory, as Unity counts it | 222 to 258 MB | 224 to 249 MB |

**The extra processor load compared with riding alone was not measured.** Four copies with graphics together used 1.2 to 2.2 processor cores of the Mac, including the filming.

| Break | Result |
|---|---|
| 3 s without a line | The ride goes on, 3 visible jumps, both finish |
| 8 s | 1 jump, both finish |
| 18 s in the middle of a ride | Back in the same ride, both see each other again and finish |
| 20 s, rider finishes meanwhile | Back in the room 3 s after the line returned |
| Longer than the search | "Connection lost". If the room has closed meanwhile, "Try again" says "No such room" |
| Host leaves during the ride | The others ride on and finish; somebody else is the host |
| Host's game frozen for 8 s, as when an app goes to the background | The other player rides on, the host continues, both finish |
| Four players: one loses the line, then the host leaves | The lost player returns to the same ride and all three finish |

**Found and fixed while measuring:** in the first version, the ride clock followed Photon's own time. If one player had a slower line, their "Go!" came 233 ms apart, and a bad moment on the line pushed the clocks up to a second ahead. The clock now uses the server's ticks. The same test gives 1 ms.

**Two more faults, found by the four-player ride and repaired:**
- A player who came back during a ride was invisible to the others and frozen.
- When the host left, nobody looked after the seats any more, so a returning player was missing from the list at the finish.

## 5. Tests

| Test | Result |
|---|---|
| Four players: two rides, lobby again, one line cut, host leaves | All four copies passed |
| Page by page with two players, 1600x720 and 960x720, 1280x720 and 2000x900 | Passed. On the final version the first pair was repeated |
| Wrong code, full room, lost line, "Try again", host leaves in the lobby | Passed |
| A guest writes to the room and to another rider by force | Nothing arrives |
| Statistics contain no code and no name; no ads in a room, allowed again outside | Passed |
| Single player: physics, rules, flow, touch, sound, layouts, ads and settings, all ten levels | Same results as Phase 11. Run before the last repairs, which changed only room code and one Android setting |
| **Android emulator** (Android 16): touch and pages | 29 of 29 in the last run, see below |
| Life cycle: background, screen off, killed by the system, no network | 9 of 9 |
| Speed riding alone | 59.4 to 60.0 frames per second, 235 to 237 MB, start 2.2 s |
| **Android build and Mac copy in one room** | Joined by typing the code, ready, rode level 1, both finished |

**What you should know about the Android tests:**

- **Back button:** after leaving a ride with the home button and coming back, the back button did not close the pause page in three runs. Photon's installer had switched on "run in background"; it is off again. The final build failed once more and then passed five times in a row. **I have not fully explained it, so please try it on a real phone.** The Resume button worked in the one run where I tried it.
- **"Not responding"** appeared once on the emulator, right after I had wiped the app's data. It did not come back.
- **Less smooth than between Mac copies:** the Mac saw the emulator's rider jump 13 times in 31 seconds, and 11 % of the frames were guessed. An emulator on a busy Mac is a poor judge of this. Real phones have to show it.
- **For about ten minutes neither the Mac nor Android could reach Photon.** The game showed "Could not connect". Then it worked again without a change. I do not know the cause.

## 6. Firebase and ads

| Value | Published now | Meaning |
|---|---|---|
| `multiplayer_enabled` | false | Shows "Ride together" in store builds |
| `private_rooms_enabled` | true | Counts only while the first is true |
| `multiplayer_max_players` | 4 | Seats in a room, 2 to 4 |
| `quick_match_enabled` | false | Reserved for Phase 13, does nothing yet |

An unreadable switch counts as off. Development builds show multiplayer whatever Firebase says; a store build cannot do that.

| Event | Details sent |
|---|---|
| `room_created` | seats |
| `room_joined` | players |
| `room_join_failed` | reason |
| `multiplayer_session_started` | level, players |
| `multiplayer_session_completed` | level, seconds, falls |
| `player_disconnected` | reason, in the lobby or in the ride |

**Room codes and names are never sent to the statistics.** This is checked in every test run.

**Ads:** from entering a room until leaving it, no ad is loaded or shown, whatever Firebase says. The wardrobe with its optional ads works as before, outside a room.

## 7. Photon: cost and limits

Prices from Photon's website, 24 December 2026. CCU means players online in a room at the same moment.

| Plan | Players at once | Price | Traffic included |
|---|---|---|---|
| Development (in use now) | 20 | free, **not for a public launch** | 60 GB a month |
| Free | 100 | free, once per account, one app, launch allowed | 300 GB |
| Basic | 200 | $8 a month | 600 GB |
| Live | 500, 1,000 or 2,000 | $125, $250 or $500 a month | 3 GB per player at once |
| Premium | more | $0.50 per player at once, at least $1,000 a month | |

- More traffic costs $0.05 per GB in the EU, Canada and the USA, $0.10 in most of Asia.
- **Development and Free have a hard limit:** more players than that cannot join. The game says "Too many riders".
- Measured: about 10 MB an hour per player with two in a room, 17 MB with four. 300 GB are enough for about 17,000 player hours a month.
- Development, Free and Basic use three regions: USA, EU and Asia. A server in India is not included. It would be nearer for Indian players.

## 8. What you need to do

**Nothing for more tests.** Before a public launch with multiplayer:

1. Sign in at dashboard.photonengine.com and open the app "Cheese Rider".
2. Choose a plan for it. "Free" with 100 players at once is enough for a careful start. No payment details are stored, and I have not activated any plan.
3. Try it on real phones, on Wi-Fi and mobile data.
4. In Firebase, set `multiplayer_enabled` to true and publish.
5. **To switch it off again:** set it to false. Running rides are not interrupted; the entry disappears at the next safe moment.

Players can choose any name, and friends see it. Your privacy policy and the Data Safety form should mention that names and the IP address go to Photon.

For another computer: README, "Run it", step 4. The Photon SDK and the App ID are not in the public repository.

## 9. Open points

- **Pending:** real phones, mobile data, the processor load compared with riding alone, changing between Wi-Fi and mobile data, battery and heat.
- Names are cleaned of odd characters but not checked for rude words. In rooms for friends this is acceptable, in public matches it is not.
- A modified app can report a false position or time (section 1).
- Before the store build, Fusion's debug libraries must be switched to its release libraries. This makes them faster.
- Name, logo and star goals are still yours to decide.
