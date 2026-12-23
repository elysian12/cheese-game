# Phase 06.1: Difficulty, Ten Levels and Audio

Starts from tag `phase06-approved` · 23 December 2026 · awaiting director approval, Phase 07 not started

## Result

The prototype is now a ten-level game with sound. Levels unlock in order, best times are saved, and new players start on Casual. The approved Phase 06 ride is unchanged, down to the byte.

**No person has played or listened to this.** Every result comes from a test bot, scripted inputs, simulated players or measurements of the sound files. They show that the levels can be finished and that nothing breaks. They cannot show that the levels are fun or that the mix sounds good.

- `Phase_06_1_Levels.png`: one screenshot per level, taken while the bot rides.
- `Phase_06_1_Gameplay.mp4`: 78.5 s, 1280×720. **Entirely automated**, and marked so on screen. One near-fall and one fall are staged. The sound is the game's own output, recorded with the picture. It runs at a fixed 60 frames per second, so it does not show live speed.

Music in the video and game: "Carpe Diem", "Glitter Blast" and "Umbrella Pants" by Kevin MacLeod (incompetech.com), licensed under Creative Commons: By Attribution 4.0, <http://creativecommons.org/licenses/by/4.0/>, shortened or trimmed and lowered in volume.

## For the director to decide

1. **Challenge is very hard from level 4 on.** On level 9 no simulated average player finished. Skilled ones did, with about 11 falls. It is the same Challenge ride you approved, now on narrower beams. On Balanced, no simulated newcomer finished level 9 either; everyone else did.
2. **Level 9 is the hardest level, harder than level 10.** That suits a precision exam, but newcomers fall about 12 times on Casual.
3. **The music needs a credits screen before any release.** The licence requires it, and there is no production UI yet.

## Difficulty correction

- **Casual is the default.** Balanced and Challenge are unchanged and available.
- **First bridge** 2.0 → 2.4 m. **First sharp-turn deck** 9 × 9 → 11 × 11 m.
- **A new rule: no narrow deck straight after a sharp turn, outside level 5.** Simulated riders of every skill fell there most. Levels 4, 9 and 10 got a wider lead-in deck after those turns. On Casual this cut newcomer falls from 8.7 to 3.8 on level 4 and from 18.4 to 7.9 on level 10. Level 9 went from 27.4 to 11.6, partly because a few beams were also made wider. Level 5 keeps the approved layout.

## The levels

| Level | What it teaches or tests | Narrowest | Widest gap | Landmark |
|---|---|---|---|---|
| 1. First Roll | Rolling, steering, gentle bends, two tiny hops | 7 m | 1.5 m | Cheese hall behind the finish |
| 2. Little Leaps | Hops in rhythm, small steps up and down | 4 m | 3.6 m | Great cheese wheel at the corner |
| 3. Winding Woods | S-bends, then a loop. Shortcut: a 2.4 m plank | 5 m | 3 m | Treehouse inside the loop |
| 4. Cloud Crossing | Bridges of 4, 3, then 2.4 m. Shortcut: a 1.6 m beam | 2.4 m | 2 m | Great wheel in the loop |
| 5. Cheese Village | The approved course with a wider corner and first bridge, plus a village lane | 2.4 m | 6.8 m | Village and hall |
| 6. Windmill Valley | 5 turning sail gates, 5 gliding decks | 5 m | 3 m | Four windmills |
| 7. Sky Steps | Stairs, slopes, 3 lifts, an 11 m climb, then a long way down | 4 m | 7 m | Tower the course climbs around |
| 8. The Great Leap | Run-ups and sprint jumps from 5.5 to 7.6 m. Shortcut: an 8.2 m leap | 4 m | 7.6 m | Giant cheese wheel |
| 9. Wobbly Heights | Beams from 3 down to 1.6 m, a checkpoint after each group | 1.6 m | 2.4 m | Treehouse and hall |
| 10. Golden Gateway | Everything, in 39 decks. Shortcut: a 1.6 m beam | 1.6 m | 7.6 m | Golden hall |

Gates of lanterns mark the edge before a sprint jump, and lanterns stand at the entrance of narrow bridges. Checkpoints come before the hard parts. Shortcuts are optional, faster and riskier. The narrowest and widest figures leave out shortcuts.

## Difficulty measurements (automated)

Falls are the average per ride over 12 simulated rides. Numbers in brackets are how many of the 12 finished; on Casual all of them did.

| Level | Bot, Casual | Bot, Balanced | Bot, shortcut | Casual: skilled | average | newcomer | Balanced: newcomer | Challenge: skilled | Challenge: average |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 30.8 s | 30.6 s | – | 0.0 | 0.0 | 0.0 | 0.0 (12) | 0.1 (12) | 0.5 (12) |
| 2 | 37.9 s | 36.8 s | – | 0.3 | 0.1 | 1.7 | 1.8 (12) | 0.1 (12) | 2.5 (12) |
| 3 | 45.2 s | 44.8 s | 33.9 s | 0.1 | 0.7 | 2.8 | 2.3 (12) | 0.5 (12) | 2.4 (12) |
| 4 | 51.6 s | 51.3 s | 39.6 s | 0.6 | 1.0 | 3.8 | 15.4 (11) | 6.7 (12) | 36.4 (3) |
| 5 | 39.9 s | 39.5 s | – | 0.5 | 0.7 | 3.2 | 6.9 (12) | 0.9 (12) | 9.1 (12) |
| 6 | 50.2 s | 48.0 s | – | 0.4 | 0.6 | 1.3 | 1.1 (12) | 1.2 (12) | 4.6 (12) |
| 7 | 44.6 s | 44.0 s | – | 0.2 | 0.4 | 1.6 | 4.3 (12) | 0.4 (12) | 5.3 (12) |
| 8 | 50.8 s | 50.6 s | 41.6 s | 0.0 | 0.4 | 4.2 | 3.4 (12) | 0.3 (12) | 19.3 (7) |
| 9 | 57.8 s | 57.2 s | – | 0.3 | 1.4 | 11.6 | 56.4 (0) | 10.8 (12) | 50.9 (0) |
| 10 | 84.8 s | 82.3 s | 74.5 s | 0.6 | 1.5 | 7.9 | 26.8 (10) | 3.5 (12) | 26.5 (9) |

- **Time:** a clean ride takes 31 to 85 s, inside the 30 to 90 s target.
- **Curve on Casual:** levels 1 to 8 stay gentle, with levels 6 and 7 as a breather after 4 and 5. Level 9 is the peak.
- **Simulated players** steer late and imprecisely by fixed amounts. They are useful for comparing levels, not for predicting real people.

## Level system

- **`LevelData`**: one asset per level with its id, name, target time, music, decks and islands. Edit it and choose **Cheese > Rebuild levels**.
- **`LevelLayout`** places decks and stops the build if a jump is out of reach, decks overlap, an island blocks the way or a checkpoint is missing.
- **`LevelFlow`**: countdown, finish, best time, unlocking, restart (R), next level (N). Scenes load in the background behind a short fade.
- **`Progress`**: saved on the device by level id, so renaming or reordering a level keeps its time.
- **Shared assets:** all scenes use the same meshes, materials and looks. A level adds only its layout.
- **Developer panel (Tab)**: pick a level, open all levels, forget progress, volumes and mute. Temporary, not production UI.

## Audio

| Part | How it works |
|---|---|
| Mixer | Master, with Music, SFX, Ambience and UI under it |
| Music | 3 tracks, streamed, looping, about 2 s crossfade. Quieter at the finish so the jingle stands out |
| Effects | 16 kinds. Repeated ones have several versions or slight pitch and volume changes. Each has a minimum pause, so none can fire every frame |
| Wheel | One rolling loop that follows speed and rings higher on narrow bridges, plus a wobble loop as balance goes |
| Surroundings | Wind and birds everywhere. Waterfalls sound from where they are |
| Limits | 12 one-shot voices, 24 real voices in all. Important sounds replace minor ones |
| Settings | Volumes and mute are saved |
| Android | Silent during calls, quieter under navigation voices, stops in the background |

**Sources:** 3 CC BY 4.0 music tracks, 3 CC0 field recordings and 5 CC0 Kenney effects, each checked on its original page. The other effects are generated by `Tools/make_sounds.py`. Details are in `ThirdPartyAudioLicenses.md`. Pixabay and kenney.nl refuse automated access: Pixabay was left out, and the Kenney packs came from OpenGameArt.

**Checks:** 23 of 23 in a Mac test player before two final tuning changes (roll volume and hard-landing threshold). All three tracks measure −19.5 LUFS. Glitter Blast has the weakest loop point and deserves a listen.

## Performance

Mac M4, 1920×1080, Medium, one level at a time. Each ride was timed for its first 18 to 20 s, so later parts of long levels are not covered.

| Level | Average fps (display limit 100) | GPU per frame | Draws, median / 95th percentile | Triangles, median | Memory |
|---|---|---|---|---|---|
| 1 | 99.3 | 2.05 ms | 82 / 166 | 250K | 678 MB |
| 2 | 99.4 | 2.11 ms | 94 / 198 | 277K | 711 MB |
| 3 | 99.3 | 2.15 ms | 106 / 218 | 320K | 702 MB |
| 4 | 99.3 | 2.18 ms | 104 / 210 | 285K | 703 MB |
| 5 | 99.3 | 2.26 ms | 100 / 211 | 347K | 716 MB |
| 6 | 99.6 | 2.24 ms | 125 / 264 | 342K | 727 MB |
| 7 | 99.6 | 2.10 ms | 92 / 204 | 278K | 725 MB |
| 8 | 99.3 | 2.19 ms | 113 / 244 | 310K | 716 MB |
| 9 | 99.3 | 2.14 ms | 87 / 228 | 279K | 741 MB |
| 10 | 99.4 | 2.22 ms | 122 / 286 | 296K | 736 MB |

Phase 06 on the old course: 96 draws, 346K triangles, 2.25 ms GPU, 736 MB. Level 10 on Low takes 1.88 ms and on High 2.71 ms. Windmill Valley and Golden Gateway draw about 30% more objects than the old course, with no more GPU time.

**Android emulator, level 5:** 58.8 fps on Low, 59.7 on Medium, 59.2 on High, no falls. An emulator uses the Mac's graphics chip, so **this says nothing about a real phone.**

**Audio on the emulator:** the game took audio focus, lost it during a simulated call, got it back afterwards, stopped in the background and returned in the same process.

**APK size:** 88.1 → 98.7 MB (+10.7 MB). Audio is about 4.2 MB of that by estimate, 3.3 MB of it music.

## Regression

| Check | Result |
|---|---|
| Phase 06 ride trace on the old course, 4 quality levels | Identical |
| 31 gameplay checks × 4 quality levels, Phase 05 and Balanced rides | 31 of 31 pass in all 8 runs |
| Ten levels on Casual and Balanced: finish, jumps, checkpoints, respawns, shortcuts, 30/60/120 fps, moving parts at other moments | All pass |
| Ten levels on Challenge | The bot falls on most levels, and does not finish level 9 cleanly. It passes everything only on level 1 |
| Saving, unlocking, restart, next level, events, second start | 24 of 24 pass |

The old course is no longer in the game. `CHEESE_LEGACY=1` rebuilds it in a test copy so the ride can always be compared.

## Bugs found and fixed

- Level scenes were built without their controller, so there was no countdown, saving or music, and the default was Balanced.
- The delayed end of the finish music change carried over into the next level.
- The hard-landing sound could never play on a big sprint jump.

## Not verified

- Play by real people, and how anything sounds to them.
- A real Android phone: speed, memory, heat, speaker balance, real calls.
- The sound of loop points after Unity's compression.
- Performance beyond the first 18 to 20 s of each level.

Keyboard only: touch controls are Phase 07.
