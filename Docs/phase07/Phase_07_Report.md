# Phase 07: Mobile Controls and Touch Gameplay

Starts from tag `phase06.1-approved` · 23 December 2026 · waiting for director approval, Phase 08 not started

## Result

All ten levels can now be played on Android with touch buttons, a joystick or tilt. The approved ride is unchanged, down to the byte. An installable test APK is included.

**No person has played this, and it has not run on a real phone.** Results come from test bots, simulated thumbs and an Android emulator that was sent real multi-finger touches. **Device testing is pending.** So is human playtesting; a test sheet is at the end.

- `Phase_07_Controls.png`: the three layouts at the same spot in level 4.
- `Phase_07_Gameplay.mp4`: 74 s, automated and marked so on screen. Pale rings show the simulated fingers. Recorded on a Mac in a phone shape at a fixed 60 fps, so it does not show live speed.
- `Phase_07_Android.apk`: 92.5 MB, ARM64, Android 8.0 or later, signed with a debug key. Not for the store.

Music in the video and game: "Carpe Diem", "Glitter Blast" and "Umbrella Pants" by Kevin MacLeod (incompetech.com), licensed under Creative Commons: By Attribution 4.0, <http://creativecommons.org/licenses/by/4.0/>, shortened or trimmed and lowered in volume.

## For the director to decide

1. **Keep touch buttons as the standard.** Recommended. Simulated beginners fell least with them on nine of the ten levels. Real players may differ, so confirm this in the playtest.
2. **Level 9 is still the hardest for beginners.** About 15 falls on Casual with buttons, down from 29. Easing it further would remove its identity as the balance exam. I suggest deciding after the playtest.
3. **Challenge is not ready for phones.** With buttons, simulated players fail most rides from level 3 on, except on level 6. Balanced is too hard for beginners on levels 4, 5, 9 and 10. I suggest offering only Casual on phones for now.

## Controls

| | Touch buttons (standard) | Joystick | Tilt |
|---|---|---|---|
| Steer and balance | ‹ and ›, left thumb | Ring appears under the thumb | Tilt the phone; 20° is full |
| Speed | Rolls by itself. GO and BRAKE | Push up or down | GO and BRAKE, left thumb |
| Jump | JUMP, right thumb | JUMP, right thumb | JUMP, right thumb |
| Adjustable | Sensitivity | Sensitivity, dead zone | Sensitivity, dead zone, middle position |

- **The wheel rolls by itself, but it is not an auto-runner.** Steering still leans the wheel and you can still topple. Braking and sprinting remain choices.
- **Long jumps:** hold GO, then roll the thumb onto JUMP. The sprint carries over.
- **Forgiving jumps:** a tap up to 0.24 s too early still counts.
- **Tilt** falls back to the buttons if there is no motion sensor.
- **Layout:** follows the safe area and the real size of the screen. The smallest riding button is 10.8 mm across on the nine screen shapes checked.
- **Pause screen:** scheme, sensitivity, button strength, left-handed layout, vibration, 30 or 60 fps, volumes and levels. A temporary, working design.
- **Tips** appear when a skill is first needed and go away once it is used. They replace the keyboard help.
- **Vibration** on jumps, landings, near-falls, checkpoints and the finish. It uses Android's own touch feedback and needs no permission.
- **Interruptions:** leaving the app, opening the notification shade or an incoming call pauses the ride and releases every button. Riding on starts with a new countdown.

Touch feeds the same input structure as the keyboard, which still works. The physics was not touched. No packages were added. Three unused ones (Purchasing and Analytics) were removed, and with them the billing permission.

## Levels 4, 9 and 10

| Level | What changed | Beginner falls with buttons, before → after |
|---|---|---|
| 4 | Four decks after sharp turns 9 → 11 m | 11.3 → 5.9 |
| 9 | Thinnest beam 1.6 → 2 m, 2 m beams → 2.4 m, two others 2.4 → 3 m, gentler zigzag (25° → 18°), larger rest islands, one more checkpoint | 29.4 → 14.5 |
| 10 | Thinnest beam 1.6 → 2 m, four corners 9 → 11 m, one longer platform, one wider lead-in | 14.5 → 12.8 |

The test bot still finishes all three without falling, on Casual and Balanced.

## Simulated thumbs: ten levels, three schemes

Average falls per ride on Casual: practised / average / beginner. 12 rides each. Numbers in brackets: beginners who finished, if not all 12.

| Level | Touch buttons | Joystick | Tilt |
|---|---|---|---|
| 1 | 0.0 / 0.0 / 0.0 | 0.0 / 0.0 / 1.8 | 0.0 / 0.0 / 2.3 |
| 2 | 0.2 / 0.4 / 3.7 | 0.0 / 0.8 / 4.5 | 0.6 / 1.3 / 5.3 |
| 3 | 0.2 / 0.6 / 4.6 | 0.0 / 1.7 / 18.6 (11) | 0.2 / 1.6 / 16.7 |
| 4 | 0.5 / 1.3 / 5.9 | 0.7 / 3.8 / 38.3 (4) | 0.5 / 3.3 / 36.5 (5) |
| 5 | 0.5 / 1.3 / 6.8 | 0.5 / 2.2 / 11.4 | 1.3 / 3.7 / 11.8 |
| 6 | 0.3 / 0.4 / 1.3 | 0.0 / 1.0 / 5.1 | 1.0 / 1.1 / 5.4 |
| 7 | 0.2 / 0.8 / 4.3 | 0.1 / 1.0 / 10.9 | 0.6 / 1.8 / 10.5 |
| 8 | 0.3 / 1.3 / 10.9 (11) | 0.3 / 2.0 / 17.3 (11) | 0.9 / 1.8 / 9.4 |
| 9 | 0.3 / 3.0 / 14.5 | 3.5 / 8.8 / 47.8 (1) | 1.3 / 13.3 / 43.1 (2) |
| 10 | 0.4 / 2.3 / 12.8 | 0.6 / 4.7 / 28.7 (8) | 0.9 / 7.0 / 25.7 (8) |

One average rider on tilt also did not finish level 9.

**How far to trust this:** these are programs with a fixed delay and fixed errors, not people. The joystick and tilt riders first failed everywhere because of how I had modelled their hands. I then chose the steering habits that worked best on levels 3 and 5. The table is good for comparing levels, weaker for comparing schemes, and does not predict real players.

**Balanced with buttons:** everyone finishes levels 1 to 3 and 6 to 8. On level 5, 8 of 12 beginners finish. On level 4 none do. On level 9 only 3 of 12 practised riders finish, and on level 10 all of them do, with about 10 falls.

## Android checks (emulator, Android 16)

**33 of 33 passed on the delivered APK**, using injected finger touches and motion-sensor values:

- Steering and jumping together, braking while steering, and rolling from GO to JUMP at full sprint speed.
- Joystick and tilt steering in both directions.
- Five screens, from 20:9 to a 4:3 tablet: every control visible, both thumbs working.
- Home and return, Android's back button, notification shade, incoming call while steering.
- Finishing level 1, tapping Next level, closing the app and reopening at level 2.
- Vibration requests reach Android.

| Emulator, 2400×1080 | Average fps | Slowest 1% of frames |
|---|---|---|
| Levels 4, 5, 9, 10, Medium, 60 fps | 60.0 | 16.7 ms |
| Level 5, Low and High, 60 fps | 60.0 | 16.7 ms |
| Levels 5 and 9, Medium, 30 fps | 30.0 | 33.3 ms |

No falls in any of these bot rides. An emulator uses the Mac's graphics chip, so **this says nothing about a real phone's speed.**

**Mac M4, 1920×1080, Medium, first 16 s:** on level 5 the touch controls add no measurable GPU time (2.11 ms with, 2.20 ms without). Levels 4, 9 and 10 take 1.9 to 2.0 ms. Average 97 to 100 fps on a 100 Hz limit.

## Regression

| Check | Result |
|---|---|
| Approved ride on the old course, 4 quality levels | Identical |
| 31 gameplay checks × 4 quality levels × 2 rides | 31 of 31 in all 8 runs |
| Bot rides at 30, 60 and 120 fps | All finish, no falls |
| Saving, unlocking, restart, events, second start | 24 of 24 |
| Touch logic: layouts, two fingers, early taps, cancelling, frame rates, no memory garbage | 43 of 43 |
| Audio, repeated after the final tuning | 23 of 23. A full ride peaks at −5.9 dBFS |

The regression, audio and level-flow suites ran before the last small Android changes (pausing on a call, test options). Level flow and touch were repeated afterwards.

## Bugs found and fixed

- The ride carried on behind an incoming-call banner. It now pauses.
- The 30 fps test option was ignored, so a first 30 fps measurement was thrown away and repeated.

## Known issues

- **Real phone: not tested.** Speed, heat, touch delay, notches, vibration strength, speaker sound and real tilt are all open.
- **Vulkan: not tested.** The emulator crashes with it, so every Android test used OpenGL ES. Most real phones will use Vulkan. Check this first.
- On the emulator, a first start shows Unity's "device does not match the hardware requirements" warning. It is probably caused by the emulator. Look for it on the phone.
- The APK still lists the internet permission, which Unity adds. The game does not use the network.
- There is no credits screen. The music must be credited before any public release.
- Finish buttons partly cover the mouse, and the pause screen is plain. Both belong to the UI phase.

## Human playtest (to be filled in)

**Who:** 5 or more people who have not played, on their own Android phones. About 15 minutes each.

**Install:** `adb install -r Phase_07_Android.apk`, or open the file on the phone. For levels 4 and 9: pause > Levels > "For testing: open all levels".

**Steps:** say nothing about the controls. Play levels 1, 2, 4 and 9 with touch buttons, at most 4 minutes each. Then play level 2 with the joystick and with tilt. Use headphones for one level.

| Level | Scheme | Finished? | Time | Falls | Comfort 1–5 | Response 1–5 | Accidental touches | Difficulty 1–5 (3 = right) | Could see the way 1–5 | Sound 1–5 |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Buttons | | | | | | | | | |
| 2 | Buttons | | | | | | | | | |
| 4 | Buttons | | | | | | | | | |
| 9 | Buttons | | | | | | | | | |
| 2 | Joystick | | | | | | | | | |
| 2 | Tilt | | | | | | | | | |

**Ask afterwards:** Which scheme would you keep? Did a fall ever feel unfair, and where? Did your thumbs hide anything? Did you find GO and the long jump by yourself?

**Note:** phone model, Android version, any stutter, heat after 10 minutes, and whether the hardware warning appeared.

**Suggested targets:** everyone finishes levels 1 and 2, most finish level 4 in 4 minutes, comfort and response average 4 or more, and at most one accidental touch per level.
