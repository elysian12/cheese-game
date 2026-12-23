# Phase 09: Interface, Menus and Branding

Starts from tag `phase08-approved` · 23 December 2026 · **waiting for director approval**, Phase 10 not started

## Result

All temporary developer screens are gone. The game now opens in a 3D main menu and has an illustrated level map, a new riding display, tutorial tips, pause, settings, victory, loading and credits. The ride is unchanged: on the reference course it is identical to Phase 08 down to the byte, and no collider moved in any of the ten levels.

**No person has played this, and it has not run on a real phone.** Results come from test bots and an Android emulator that was sent real finger touches.

- `Phase_09_UI_Showcase.png`: every screen, labelled, at 20:9 with a pretend camera cutout and at 4:3. All are captures from the running game.
- `Phase_09_UserJourney.mp4`: 66 s, from the first launch through level 1 to the start of level 2, with the game's own sound (raised by 5 dB). The taps and the ride are automated. Recorded on a Mac at a fixed 60 fps, so it does not show live speed.
- `Phase_09_Android.apk`: 95.3 MB, ARM64, Android 8.0 or later, debug key. Not for the store. It stays on the Mac and is not in the repository.

Music in the video and game: "Carpe Diem", "Glitter Blast" and "Umbrella Pants" by Kevin MacLeod (incompetech.com), licensed under Creative Commons: By Attribution 4.0, <http://creativecommons.org/licenses/by/4.0/>, shortened or trimmed and lowered in volume.

## Design system

| Part | Choice |
|---|---|
| Main colour | Cheese yellow, only for the most important button on a screen |
| Surfaces | Warm cream in wooden frames |
| Second colours | Sky blue and forest green for other actions, red ribbons for headings |
| Text | Dark brown on light, cream with a brown outline on dark |
| Lettering | Baloo 2, SIL Open Font License, commercial use allowed |
| Buttons | Rounded, with a thick lower edge. They sink when pressed, with a small sound |
| Icons | One hand-made set, one line weight |
| Pictures on the map | Rendered from the game's own models |

- The panels, buttons and icons are drawn by one script (`Tools/make_ui.py`). Panels and buttons are nine-sliced, so they scale without blurring.
- **Name and logo are placeholders.** Name, tagline and logo sit in one file, `Assets/UI/Brand.asset`. Adding a logo picture there replaces the wooden sign.

## Screens

| Screen | What it does |
|---|---|
| Main menu | The mouse on its wheel in Sky Meadows. Tap the mouse and it cheers. Play becomes Continue, with the next level's name, once there is progress |
| First start | Asks once how to steer and which thumb jumps. Players with an old save are not asked |
| Level map | Ten islands joined by a plank path, with number, lock, stars and best time. It scrolls to the next level, which glows |
| Loading | The mouse on its wheel above a progress bar, with one short riding hint |
| Riding | Level, progress with checkpoint flags, time and falls at the top; balance meter at the bottom; pause at the top right |
| Tips | One small bubble at a time, with the matching button ringed. A tip goes away once the player has done it |
| Pause | Resume, Restart, Settings, Level map. Resuming counts down again |
| Settings | Controls, Sound and Display pages. Credits are one tap away |
| Victory | Stars land one by one beside the mouse; time, falls, best time; Next level, Replay, Map |
| Credits | Music, sounds, lettering and full licence text |

- **Stars:** one for finishing, one for two falls at most, one for the time shown on the map. They open nothing.
- **Balance meter:** each state has its own shape, position and colour: a round green smile, a yellow square, a red triangle with "!". Arrows show which way to steer.
- **Victory buttons** work 1.5 seconds after the finish.
- **All three control schemes** are kept, with left-handed layout, sensitivity and vibration.
- **Not shown to players:** the old developer panel (removed) and the Balanced and Challenge presets (test launches only).
- No ads, purchases, currencies or other monetisation.

### Old saves

Best times, open levels and settings carry over. Old saves hold no fall counts, so a finished level starts with one star, or two if its best time was fast enough. Riding it again can earn the rest.

## How it is built

- Unity UI and TextMeshPro. The whole interface is one prefab, made from seven reusable ones by "Cheese > Rebuild interface".
- One sprite atlas for the interface pictures.
- Still parts, moving parts and touch buttons of the riding display are on separate canvases. Text is written only when it changes.
- Everything important stays inside the phone's safe area. Backgrounds fill the whole screen.

## Performance

**Mac M4, 1920×1080, Medium, touch buttons shown.** Two runs of each version, taking turns, nothing else measured at the same time.

| | Phase 08 | Phase 09 |
|---|---|---|
| Level 5, graphics time | 2.03 and 2.14 ms | 2.27 and 2.05 ms |
| Level 10, graphics time | 2.09 and 1.97 ms | 2.07 and 1.99 ms |
| After the finish, graphics time | 1.67 and 1.60 ms | 1.68 and 1.53 ms |
| Draw calls, level 5 / level 10 / finish | 134 / 171 / 52 | 129 / 171 / 45 |
| Memory | 249 to 256 MB | 247 to 259 MB |

Times are medians. The differences are within the spread between runs. The main menu takes 1.99 ms and the map 1.47 ms (one run each). Memory garbage per frame could not be measured in this build.

**Android emulator, 2400×1080, the delivered APK:**

| Setting | Level | Phase 08 | Phase 09 |
|---|---|---|---|
| Medium, 60 fps | 4 | 59.6 and 59.8 fps | 60.0 and 59.6 fps |
| High, 60 fps | 5 | 59.8 and 60.0 fps | 59.2 and 59.9 fps |
| Medium, 30 fps | 5 | 30.0 and 29.9 fps | 30.0 and 30.0 fps |
| Low, 60 fps | 5 | not repeated | 59.5 and 59.9 fps |
| Medium, 60 fps | 5, 9, 10 | not repeated | 59.8, 59.9 and 59.8 fps |

**One slow run is not in this table.** The first Phase 09 emulator run gave 51 fps on level 4, 33 fps on High, 55 fps on Low and 24 fps at the 30 fps setting. Those four cases were repeated twice with no other test running, three of them alternating with Phase 08, and the slowdown did not return. Other work on the Mac is the likely cause, but this was not proved.

An emulator uses the Mac's graphics chip, so **this says nothing about a real phone's speed.**

## Tests

Mac tests were run on the final version, emulator tests on the delivered APK.

| Check | Result |
|---|---|
| **New:** layout at 16:9, 20:9 and 4:3, with a camera on the left, a camera on the right with round corners, a bar at the top, and none | 81 of 81 at each shape |
| **New:** tapping through every screen, back key, double taps, old saves | 60 of 60 |
| **New:** second start: progress, stars and all settings kept | 6 of 6 |
| **New:** Android's own cutout simulation: hole, double, tall | 3 of 3 |
| Real touches on the emulator, five screen sizes, now also through the new menus | 45 of 45 |
| Reference ride, 4 quality levels | Identical to Phase 08 |
| 31 gameplay checks × 4 quality levels × 2 rides | 31 of 31 in all 8 runs |
| Bot rides at 30, 60 and 120 fps | All finish, no falls |
| Ten levels, Casual and Balanced | All checks pass, no falls |
| Ten levels, Challenge (hidden) | Same results as Phase 08, including the bot's known falls |
| Colliders in the ten level files | Identical |
| Saving, unlocking, restart, events, second start | 25 of 25 |
| Touch logic / audio / animation and effects | 43 of 43 / 26 of 26 / 16 of 16 |

The emulator tests cover phone calls, the home button and the notification shade during a ride: the game pauses and no button stays held.

**A repeat run failed before the final one.** Both causes were in the test setup: a test build without the reference course, and two tests changing the same saved sound settings at once. Both were fixed and everything was run again; the table shows that last run.

## Licences

| Item | Licence | Commercial use |
|---|---|---|
| Three music tracks, Kevin MacLeod | CC BY 4.0 | Yes, with credit. Now shown in Credits |
| Wind, birds, waterfall | CC0 | Yes |
| Five sounds by Kenney | CC0 (for the click and locked sounds only the pack's web page says so; its readme names no licence) | Yes. Keep a saved copy of that page before release |
| Baloo 2 lettering | SIL Open Font License 1.1 | Yes. Full text shown in Credits |
| Interface pictures, four new interface sounds | Made for this game | Yes |

## Known issues

- **Real phone: not tested.** Speed, thumb reach, text size in the hand, heat and touch delay are open.
- **Vulkan: not tested.** The emulator crashes with it. Most real phones will use it, so check this first.
- **No human playtest.** Whether tips come at the right moment and the map is clear is my judgement.
- The interface is in English only.
- The app carries an internet permission the game does not use.
- The emulator shows a hardware warning on the first start. It has not been seen on a phone, because no phone was tested.

## For the director to decide

1. **Name:** is "Cheese Rider" the final name? No trademark or store search has been done.
2. **Logo:** keep the wooden sign as the direction for a final logo, or try another?
3. **Stars:** are "two falls at most" and the time limits right as goals? They come from bot rides.
