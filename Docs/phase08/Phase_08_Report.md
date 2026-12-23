# Phase 08: Game Juice, Character Animation and Effects

Starts from tag `phase07-approved` · 23 December 2026 · waiting for director approval, Phase 09 not started

## Result

The mouse now reacts to everything that happens in the ride, and every important moment has its own effect and sound. The ride itself is unchanged: on the reference course it is identical to Phase 07 down to the byte, and no collider moved in any of the ten levels.

**No person has played this, and it has not run on a real phone.** Results come from test bots and an Android emulator that was sent real finger touches. How the game feels, and how fast it runs on a phone, are still open.

- `Phase_08_Comparison.png`: twelve moments, Phase 07 and Phase 08 at the same frame of the same ride.
- `Phase_08_Gameplay.mp4`: 70 s, automated and marked so on screen, with the game's own sound. Some shots use a close-up camera that is not in the game. Recorded on a Mac at a fixed 60 fps, so it does not show live speed.
- `Phase_08_Android.apk`: 92.4 MB, ARM64, Android 8.0 or later, debug key. Not for the store.

Music in the video and game: "Carpe Diem", "Glitter Blast" and "Umbrella Pants" by Kevin MacLeod (incompetech.com), licensed under Creative Commons: By Attribution 4.0, <http://creativecommons.org/licenses/by/4.0/>, shortened or trimmed and lowered in volume.

## Animation inventory

| Moment | What the mouse does |
|---|---|
| Waiting | Breathes, blinks (sometimes twice), glances about, twitches an ear, sways its tail |
| Rolling | Bobs with the wheel. Head stays level and looks into the curve |
| Sprint and brake | Leans in, ears flat, scarf out; leans back to brake |
| Leaning | Body tips against the lean, the high arm goes up as a balancing pole, tail swings across |
| Jump | Quick crouch, stretch on the way up, arms and ears float on the way down |
| Landing | Squash sized to the impact, then a small overshoot. Blinks on hard landings |
| Nearly falling | Trembles, arms circle, ears flatten, stops blinking |
| Saved | Ear flick and a wink |
| Toppled or falling | Panic: arms and legs paddle, head darts around |
| Hit by a sail | Flinches away from the hit |
| Checkpoint | One-armed cheer |
| Back at a checkpoint | Pops up from a squash |
| Finish | Crouch, five hops with arms up, eyes shut with joy, then a happy bounce facing the camera |

- 30 of the 31 bones take part. The root bone stays still on purpose.
- All motion is calculated while playing and added on top of the modelled pose. There are no recorded clips. States ease in and out, and springs give the follow-through and overshoot.
- Ears, tail and scarf are chains of springs, not cloth simulation.
- Eyelids are two small new shapes, drawn only while an eye is closing.
- **The jump is not delayed.** The wheel leaves the deck at once and the crouch plays during take-off, so the controls respond as before.
- Animation only reads the ride. Nothing it moves has a collider.

## Effects

| Moment | Effect |
|---|---|
| Rolling | A few cheese crumbs; light dust when leaning hard |
| Sprint | Thin speed lines beside the mouse, never in front of it |
| Jump | Small dust burst |
| Landing | Dust and crumbs sized to the impact, a ring on harder landings |
| Nearly falling | "!" over the head and sweat drops |
| Saved | Brief golden sparkle |
| Toppled or falling | Crumbs, circling stars, sweat drops |
| Checkpoint | Golden burst and two rings |
| Finish | Golden burst, four rounds of confetti, golden glitter |

- **Budget:** eight reused pools, at most 289 pieces together, of which at most 241 are see-through. When every effect was fired at once for 120 frames, 277 were alive and no objects were created.
- All see-through effects share one 512 px picture and one material.
- Animation and effects together cost about 10 microseconds of processor time per frame on the Mac and create no memory garbage.

## Camera

Small nudges on hard landings, sail hits, toppling, checkpoints and the finish. The camera never turns or shakes. On the reference course it is at most 4.2 cm from its Phase 07 position. The approved framing is unchanged.

## Sound

- Landing, jump, warning, save and checkpoint sounds start on the same event as their animation and effect. Each hop at the finish also gets a soft landing sound.
- **New rule against overlapping tunes:** if a more important tune has just started, a lesser one is skipped. If a lesser one is already playing, it is turned down. Landings and other short sounds are not affected.
- **Music loops:** reviewed, left as they are. Two tracks join at matching bars with a 0.25 s blend. The third plays to its real ending and starts again after about 1.7 s of fade.

## Comfort settings

On the pause screen under Controls, saved on the device, both off at first:

- **Reduced motion:** about a third of the bounce and squash; no camera nudges, landing dip or speed zoom.
- **Reduced effects:** about a third of the pieces, one round of confetti, no speed lines or rings. The "!" warning stays.

## Director decisions carried out

- Touch buttons are the standard; joystick and tilt are optional.
- Phones offer only Casual, which all ten levels start with. Balanced and Challenge stay in the project for tests and have no button.
- Level difficulty is unchanged until human playtesting.

One small layout change: the finish message moved from the middle of the screen to the top, because it covered the celebration. Nothing else was redesigned.

## Performance

**Mac M4, 1920×1080, Medium.** Three runs of each version, taking turns, nothing else measured at the same time.

| Average graphics time per frame | Phase 07 | Phase 08 | Change |
|---|---|---|---|
| Level 5, first 13 s | 2.20 ms | 2.25 ms | +2% |
| Level 10, first 13 s | 2.17 ms | 2.14 ms | −1% |
| Five seconds after the finish, with confetti | 1.78 ms | 1.88 ms | +6% |

All three are within the 10% limit. Single runs vary by up to 0.35 ms, so small differences are noise. One of the three confetti runs was slower (2.09 ms). Memory changed by about 1% or less, and average speed stayed at about 100 fps, the screen's limit.

**Android emulator, 2400×1080:**

| Setting | Levels ridden | Average speed | 99% of frames within |
|---|---|---|---|
| Medium, 60 fps | 4, 5, 9, 10 | 59.9 to 60.0 fps | 16.7 ms |
| Low, 60 fps | 5 | 59.8 fps | 16.7 ms |
| High, 60 fps | 5 | 60.0 fps | 16.7 ms |
| Medium, 30 fps | 5, 9 | 30.0 fps | 33.3 ms |

All eight rides finished without a fall.

An emulator uses the Mac's graphics chip, so **this says nothing about a real phone's speed.** See-through effects cost phones relatively more than a Mac, so check the finish first.

## Regression, repeated on the final version

| Check | Result |
|---|---|
| Reference ride, 4 quality levels | Identical to Phase 07 |
| 31 gameplay checks × 4 quality levels × 2 rides | 31 of 31 in all 8 runs; results identical to Phase 07 at Medium |
| Bot rides at 30, 60 and 120 fps | All finish, no falls |
| Ten levels, Casual and Balanced | All checks pass, no falls |
| Ten levels, Challenge | Same results as Phase 07, including the bot's known falls |
| Colliders in the ten level files | Identical |
| Saving, unlocking, restart, events, second start | 24 of 24 |
| Touch logic | 43 of 43 |
| Real touches on the emulator, on the delivered APK, five screens | 33 of 33 |
| Audio, with three new checks for the tune rule | 26 of 26. A full ride peaks at −6.9 dBFS |
| New: animation, effects, comfort settings, budget | 16 of 16 |
| Comfort settings on the emulator: switch, restart the app, reset | Work |

The simulated-thumb rides from Phase 07 were not repeated, because the ride and the levels are identical.

## Bugs found and fixed along the way

- The new eyelids were invisible although their check passed: it only asked whether they were switched on. Fixed, and the check now covers it.
- The first speed comparison was thrown away and repeated, because the test copy had lost its animation scripts.

## Known issues

- **Real phone: not tested.** Speed, heat, touch delay and speaker sound are open.
- **Vulkan: not tested.** The emulator crashes with it. Most real phones will use it, so check this first.
- **Feel is not judged by people yet.** Strength of squash, camera nudges, amount of confetti and the "!" sign are my choices.
- In the normal riding view the mouse is seen from behind, so blinking and facial expression show mainly at the finish.
- The buttons after the finish still partly cover the mouse. This belongs to the UI phase.
- The flinch after a sail hit is covered by an event test but is not shown in the video.
- Still open from before: no credits screen for the music, an internet permission the game does not use, and a hardware warning on the first start in the emulator.

## For the director to decide

1. Is the celebration the right length and size? It lasts about six seconds.
2. Should the "!" warning stay? The balance bar already gives the same information, but the sign is easier to see.
