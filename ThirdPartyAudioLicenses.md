# Third-party audio licences

Every sound file in `UnityCheese/Assets/Audio` that comes from someone else, and what its licence asks for. Licences were read on each original page on **23 December 2026**; licence texts and the notes that came with the packs are in [`Licenses/`](Licenses/).

## Outstanding

| Item | Needed before | Status |
|---|---|---|
| Show the music credits below to players | Any public release, including a public test | **Done in Phase 09.** The Credits page (main menu, and Settings) shows them in full; its text is `UnityCheese/Assets/UI/Credits.txt` |
| Credit line for Kenney | Not required, recommended | Done, on the same page |
| 51 UI sound effects: the pack's readme names no licence, its page says CC0 | Release | Accepted on the page's statement; a saved copy of the page is recommended |

Phase 09 added four interface sounds, all made for this game. Phase 14 added eleven sounds for Cheese Chaos, also made for this game. Phase 15 added seven for coins, shop, daily tasks and badges, also made for this game. Last reviewed 24 December 2026.

## Must be credited in the game

The three music tracks are CC BY 4.0. Commercial use is allowed as long as this text is shown to players (the Credits page does; keep it in every release). The first three lines of each credit are the wording incompetech.com gives. The last line is there because CC BY 4.0 asks for changes to be stated.

```
"Carpe Diem" Kevin MacLeod (incompetech.com)
Licensed under Creative Commons: By Attribution 4.0 License
http://creativecommons.org/licenses/by/4.0/
Changes: shortened to a loop, volume lowered

"Glitter Blast" Kevin MacLeod (incompetech.com)
Licensed under Creative Commons: By Attribution 4.0 License
http://creativecommons.org/licenses/by/4.0/
Changes: shortened to a loop, volume lowered

"Umbrella Pants" Kevin MacLeod (incompetech.com)
Licensed under Creative Commons: By Attribution 4.0 License
http://creativecommons.org/licenses/by/4.0/
Changes: silence at the end cut, volume lowered
```

## Music (CC BY 4.0)

Licence: Creative Commons Attribution 4.0 International, <https://creativecommons.org/licenses/by/4.0/>. Commercial use: allowed, with the credit above.

| File in the game | Original title | Creator | Original source | What was changed |
|---|---|---|---|---|
| `Music_CarpeDiem.ogg` | Carpe Diem (ISRC USUAN1600023) | Kevin MacLeod | <https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1600023> | Seconds 35 to 225 kept, ends blended into a loop, volume lowered, saved as OGG |
| `Music_GlitterBlast.ogg` | Glitter Blast (ISRC USUAN1900001) | Kevin MacLeod | <https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1900001> | Seconds 36 to 151 kept, ends blended into a loop, volume lowered, saved as OGG |
| `Music_UmbrellaPants.ogg` | Umbrella Pants (ISRC USUAN1100636) | Kevin MacLeod | <https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100636> | Silence after the ending cut, volume lowered, saved as OGG |

## Recordings (CC0 1.0)

Licence: CC0 1.0 Universal, <https://creativecommons.org/publicdomain/zero/1.0/>. Commercial use: allowed. Required attribution: none. These are Freesound's own MP3 previews, found through Openverse.

| File in the game | Original title | Creator | Original source | What was changed |
|---|---|---|---|---|
| `Wind.ogg` | a gentle breeze, wind 4 | mario1298 | <https://freesound.org/people/mario1298/sounds/181253/> | 24 s made into a loop, lows and highs softened, louder |
| `Birds.ogg` | Early summer, czech wood outside the camp, early morning ambiance | J.Zazvurek | <https://freesound.org/people/J.Zazvurek/sounds/353311/> | 40 s made into a loop, lows removed, louder |
| `Waterfall.ogg` | waterfall small stream nearby.flac | kyles | <https://freesound.org/people/kyles/sounds/637979/> | 12 s made into a loop, lows and highs softened, louder |

## Effects (CC0 1.0)

Licence: CC0 1.0 Universal, <https://creativecommons.org/publicdomain/zero/1.0/>. Commercial use: allowed. Required attribution: none. The creator, Kenney (www.kenney.nl), says credit "would be nice but is not mandatory", so a line in the credits is recommended.

| File in the game | Original file and pack | Creator | Original source | What was changed |
|---|---|---|---|---|
| `Complete.wav` | `jingles_PIZZA10.ogg`, 85 Short music jingles | Kenney | <https://opengameart.org/content/85-short-music-jingles> | Trimmed, volume set |
| `Bump.wav` | `cloth1.ogg`, 50 RPG sound effects | Kenney | <https://opengameart.org/content/50-rpg-sound-effects> | Laid over a knock made for this game |
| `Clatter.wav` | `doorClose_1.ogg`, 50 RPG sound effects | Kenney | <https://opengameart.org/content/50-rpg-sound-effects> | Faded, volume set |
| `Click.wav` | `click1.wav`, 51 UI sound effects | Kenney | <https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks> | Trimmed, volume set |
| `Locked.wav` | `switch10.wav`, 51 UI sound effects | Kenney | <https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks> | Trimmed, volume set |

The readme inside the 51 UI sounds pack does not name a licence. It allows personal and commercial use, and the pack's page, posted by Kenney, states CC0.

## Made for this game

Computed from scratch by [`Tools/make_sounds.py`](Tools/make_sounds.py), with no outside material: `Roll_Wood`, `Wobble`, `Jump_1` to `Jump_3`, `Land_1` to `Land_4`, `HardLand_1` and `HardLand_2`, `Critical`, `Recover`, `Topple`, `Fall`, `Respawn`, `Checkpoint`, `Unlock`, `Count`, `Go`, `RaceCount`, `RaceGo`, `PlaceUp`, `PlaceDown`, `RivalHome`, `LastSeconds`, `Found`, `Victory`, `Defeat`, `Open`, `Close`, `Toggle`, `Star`, and for Cheese Chaos (Phase 14) `PowerReady`, `PowerUse`, `TrapDrop`, `TrapHit`, `WindBlast`, `WindWarn`, `ShieldUp`, `ShieldBlock`, `Turbo`, `PowerEnd`, `PowerNo`, and for coins, shop, daily tasks and badges (Phase 15) `Coin`, `CoinsIn`, `Buy`, `NoCoins`, `Badge`, `TaskDone`, `Reveal`. These need no licence and no credit.

## Left out

- **Pixabay** and **Kenney.nl** refuse automated downloads. That was not worked around: nothing comes from Pixabay, and the Kenney packs come from Kenney's own posts on OpenGameArt.
- "Plastic ball rolling on a wooden floor.wav" (Freesound 493244, CC0) was downloaded but is not used.
- No asset with a non-commercial, editorial-only or unclear licence was used.
