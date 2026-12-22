# Phase 01.1: QA report

22 December 2026. Compared: `phase01-before` (old) and `phase01-after` (new).

## Verdict

**Gameplay: pass.** No regression found. **Visuals: pass with 4 minor defects**, most of them caused or worsened by Phase 1. **Mobile performance: unverified**, and the scene is heavy for a phone.

Nothing in the game was changed during this audit. All tests ran in throwaway copies.

## Update: defects fixed

The four visual defects were fixed after this report was written. The sections below describe the version **before** the fixes, including screenshots 01-05 and the video. [Before and after](07_fixes_before_after.png) shows the fixes: old on the left, new on the right.

| Defect | Before | After |
|---|---|---|
| Stone stretching (median) | 3.1x | 1.4x, same as wood |
| Stone area stretched over 4x | 29.4% | 0.3% |
| Texels per metre within 20 m of the path | not measured | stone 136, wood 146, grass 123 |
| Loose rocks | faceted | smooth |
| Cheese houses | pale cream `#E6D3AE`, blank back wall | warm cheese `#E6BF78`, darker holes `#A87638`, three holes in the back wall |

Checks repeated on the fixed version:

- Bot ride: all 1,820 frames identical to the original. All 31 gameplay checks pass with the same output.
- GPU time 7.7 ms, unchanged. 99.3 FPS with vsync on, with one 34 ms frame in the 28 s run.
- Texture flicker unchanged. The stone texture is now 1024x2048, which adds 1.2 MB of texture storage.

**Still open:** far islands remain low in contrast. That comes from the haze, which is a lighting setting and was off limits. The 127 wrongly shaded triangles in tight rock folds also remain; they aren't visible in the captures.

## 1. What Phase 1 changed

- Repainted wood, stone, grass and cheese textures; removed the stone and grass bump maps.
- Recoloured nearly all materials to the approved palette and put them on one roughness scale.
- Softened plank edges and smoothed the island rock.
- Two new materials for the cheese houses (`Rind`, `RindHole`).
- Environment textures cut from 1024 to 512 px, with ASTC compression set for Android.

Every changed file is in [modified_files.txt](data/modified_files.txt). The edited sources are `Tools/make_art.py`, `Tools/make_scenery.py`, `Builder.cs` and `Foliage.shader`. No gameplay script or level layout file changed. Light, fog, ambient, camera and post-processing values are identical. Unity itself added its default debug-key entries to the input settings; the game doesn't use them.

## 2. Evidence

| File | What it shows |
|---|---|
| [01_start](01_start_1920x1080.png) | Game View, starting platform, 1920x1080 |
| [02_character_closeup](02_character_closeup_1920x1080.png) | Game View, three-quarter close-up, 1920x1080 (camera moved for this shot only) |
| [03_midlevel](03_midlevel_1920x1080.png) | Game View, middle of the level, 1920x1080 |
| [04_unity_stats](04_unity_stats.jpg) | Unity Statistics overlay during play |
| [05_unity_profiler](05_unity_profiler.jpg) | Unity Profiler, CPU timeline |
| [gameplay_24s](gameplay_24s_1080p.mp4) | 24 s of rolling, steering, jumping and landing, ridden by the test bot |
| [06_before_after](06_before_after.png) | Nine matching before/after views |

## 3. Visual findings

| Check | Result | Detail |
|---|---|---|
| Missing or broken materials | Pass | 0 empty slots, 0 broken shaders across 198 renderers |
| Z-fighting | Pass | None on platforms. The few changing pixels were on shadow edges and grass tips |
| Texture flicker | Improved | Pixels that flicker as the camera turns fell by 33-50% in all six views |
| Platform geometry | Pass | Same size and height as before; bolts still rise 6 mm above the deck |
| Roughness | Pass | One scale: 0.08 natural, 0.14 painted, higher only for cheese, metal, eyes and pink skin |
| **Stone stretching** | **Defect, new** | Median stretch rose from 1.4x to 3.1x, and 29% of stone area is over 4x (was 4%). It reads as vertical smearing on nearby cliffs |
| **Texel density** | **Defect, worse than before** | Wood 146, grass 60, stone 30 texels per metre. Stone is about 5x coarser than wood. Before: 291, 119, 193 |
| **Loose rocks** | **Defect** | Still faceted next to smooth cliffs |
| Mesh normals | Minor, new | 127 of 2.1 million triangles shade the wrong way, in tight rock folds. Not visible in the captures |
| Texture repetition | Minor | The wood pattern repeats across large decks; noticeable only if you look for it |
| Seams | Pass with note | No gaps between platform parts. A small pale patch on one waterfall island's cliff was there before Phase 1 |
| **Contrast** | **Defect, new for the houses** | The cheese houses are now so pale that from behind they look like plain blocks. Far islands are low in contrast through the haze |

Dark blotches under the mouse's chin and on its belly are shadows from the scarf and whiskers, not a material fault. That belongs to a lighting phase.

## 4. Gameplay regression

Both versions ran the same bot ride with fixed time steps. **All 1,820 frames of position, heading, lean, speed, falls and camera were identical.** The 31 scripted checks also passed on both with identical output.

| Area | Result | Measured |
|---|---|---|
| Movement | Pass | Cruise 6.0, sprint 10.0, brake 2.5 m/s |
| Wheel physics | Pass | Rolls without slipping |
| Steering and balance | Pass | Left and right mirror exactly; rights itself; topples when slow and over-leaned |
| Jump and landing | Pass | 1.99 m high, 0.92 s in the air |
| Platform collision | Pass | 14 of 14 platforms, 289 test points each, 0 mm error |
| Whole-level collision | Pass | Same height map over 8,310 points, islands included |
| Fall detection | Pass | Void, toppling and touching an island all respawn |
| Checkpoints | Pass | Respawns at the last checkpoint |
| Level completion | Pass | Clock stops, wheel rolls to a stop |
| Restart | Pass | Falls and clock reset |
| Camera | Pass | Same position and angle on every frame |
| Real keyboard | Pass, new version only | W, A, S, D, Right arrow, Space and R all registered. Left, Up and Down arrows were not pressed |

## 5. Performance baseline (desktop, provisional)

**Setup:** Mac16,10, Apple M4, 16 GB, macOS 27.0.1. Release Mac build, Mono, 1920x1080 full screen, 100 Hz display. One full bot ride of about 28 s per run. Counters came from Unity's own profiler API. The machine had other background load during the uncapped runs.

| Measure | Old | New |
|---|---|---|
| Average FPS, as shipped (vsync on) | 100.0 | 100.0 |
| Frame time p99, as shipped | 11.0 ms | 11.0 ms |
| **GPU frame time** | 7.9 ms | 7.7 ms |
| CPU render thread | 1.5 ms | 1.6 ms |
| CPU main thread, uncapped | 0.9 ms | 0.9 ms |
| Average FPS, uncapped | 214 | 218 |
| Draw calls, median | 1,157 | 1,149 |
| SetPass calls, median | 73 | 75 |
| Triangles submitted, median / p95 | 3.35 M / 4.95 M | 3.30 M / 4.95 M |
| Vertices submitted, median | 4.85 M | 4.65 M |
| Imported texture storage | 8.0 MB | 2.8 MB |
| Unity memory in use | 215 MB | 224 MB |
| Unity memory reserved | 302 MB | 571 MB |
| Whole-app memory | 987 MB | 981 MB |
| Unique scene materials | 33 | 35 |

Reading these numbers:

- The "99 fps" I reported in Phase 1 was the display's 100 Hz limit, not the game's ceiling.
- The uncapped average is uneven (median 2 ms, p95 18 ms), so use the GPU time for planning. GPU clock speed varies with load, so treat it as approximate too.
- Triangle and vertex counts include the shadow passes, which draw objects again.
- Reserved memory rose by about 270 MB in both runs, while memory in use and whole-app memory barely moved. I haven't found the cause.
- **Batches:** not reported by this Unity version in a build. The editor shows no static or GPU-instanced batches and about 4 dynamic ones.

| Setting | Value |
|---|---|
| Unity / pipeline / graphics API | 6000.6.7f1 / URP 17.6.0 / Metal |
| Quality level | Ultra; all six levels use the same pipeline asset |
| Render features | HDR, 4x MSAA, SMAA, ambient occlusion, bloom, ACES, vignette |
| Real-time lights | 1 directional, soft shadows |
| Shadows | 4096 px, 90 m, 4 cascades |
| Vegetation | Ordinary meshes with a custom wind shader. No LODs and no instancing |
| GPU instancing | Ticked on every material, but 0 draws used it |
| SRP Batcher | On and working: turning it off raised SetPass calls from 62 to 114. Unity's overlay wrongly lists 0 batcher draws |
| Render textures | 25, 170 MB |
| All texture memory, development build | 250 MB, including render textures |

| Texture | Size | Mac format | Android setting |
|---|---|---|---|
| T_Cheese / T_Cheese_N | 1024 | DXT1 / DXT5 | ASTC 6x6 |
| T_Wood / T_Wood_N | 512 | DXT1 / DXT5 | ASTC 6x6 |
| T_Rock, T_Grass | 512 | DXT1 | ASTC 6x6 |

## 6. Known issues and limits

- **Android was not measured.** Unity's Android module isn't installed and no device was tested.
- **The controls are keyboard only**, so a phone build can't be played yet.
- **Scene weight:** 2.14 million triangles, with islands of 60-70 thousand each and no LODs.
- **Unused deprecated packages:** Unity In-App Purchasing 4 and Unity Analytics appear to trigger an error pop-up when the project opens. The game doesn't use either.
- The old keyboard input system is marked for removal by Unity.
- The bot rides one clean line, so it doesn't cover every way a person might play.
- Stills and video came from the Unity editor's Game View. Performance came from built apps.

## 7. Recommendations

1. **Small Phase 1 fix-up:** correct the stone stretching and density, smooth the loose rocks, and give the houses back a little cheese colour.
2. **Get a real Android number early:** install the Android module and test on a mid-range phone before adding more art.
3. **Mobile quality level:** smaller shadows, fewer cascades, and no ambient occlusion or HDR.
4. **LODs for islands and trees**, the biggest triangle saving available.
5. **Remove the two unused packages.**

## 8. Material settings, before and after

| Material | Colour before | Colour after | Smoothness before | Smoothness after | Other change |
|---|---|---|---|---|---|
| Belly | #E7DDD1 | #FFF0D8 | 0.10 | 0.08 | shine off |
| Black | #19191D | #1A1A1E | 0.85 | 0.85 | - |
| Blade1 | #95B555 | #86AC62 | - | - | - |
| Blade2 | #BCCB6C | #A2C47C | - | - | - |
| Blossom1 | #CE7C90 | #D592A5 | - | - | - |
| Blossom2 | #EFAAB5 | #E8ABBC | - | - | - |
| Blossom3 | #FAD4D1 | #F5C8D2 | - | - | - |
| Cheese | #FFFFFF | #FFFFFF | 0.50 | 0.34 | - |
| CheeseHole | #E7A23F | #DE9F42 | 0.40 | 0.20 | - |
| Cloth | #F1E7D4 | #EFE2CC | 0.20 | 0.14 | shine off |
| Cream | #F6E7C8 | #FBEBD2 | 0.20 | 0.14 | shine off |
| Dirt | #957355 | #9A7B5F | 0.05 | 0.08 | shine off |
| Fur | #9B9595 | #ACA3A3 | 0.10 | 0.08 | shine off |
| Glow | #FFD489 | #FFD58A | 0.50 | 0.14 | shine off |
| Grass | #FFFFFF | #FFFFFF | 0.05 | 0.08 | bump map removed, shine off |
| Iron | #3F3F45 | #5E5A5C | 0.55 | 0.35 | - |
| Leaf1 | #618E3F | #6A8E5C | - | - | - |
| Leaf2 | #86AD50 | #86AB6C | - | - | - |
| Leaf3 | #BCC865 | #A6C487 | - | - | - |
| Pink | #EDA6A6 | #F2A9B0 | 0.40 | 0.25 | - |
| Plaster | #EADDC5 | #F0E1C8 | 0.10 | 0.08 | shine off |
| Red | #DA4B3F | #CB7A6E | 0.20 | 0.14 | shine off |
| Rind | new | #E6D3AE | new | 0.14 | shine off |
| RindHole | new | #B8935C | new | 0.08 | shine off |
| Rock | #FFFFFF | #FFFFFF | 0.10 | 0.08 | bump map removed, shine off |
| Roof | #BC5945 | #B87468 | 0.25 | 0.14 | shine off |
| Scarf | #D33838 | #DE4A3D | 0.20 | 0.14 | shine off |
| Teal | #45A6AD | #8FBFD6 | 0.20 | 0.14 | shine off |
| Trunk | #81614B | #8A6A50 | 0.10 | 0.08 | shine off |
| White | #F3F3F3 | #FFFFFF | 0.70 | 0.60 | - |
| Wood | #FFFFFF | #FFFFFF | 0.22 | 0.14 | shine off |
| Yellow | #F9CE50 | #EBCF8A | 0.20 | 0.14 | shine off |

Textured materials (Cheese, Grass, Rock, Wood) keep a white tint; their colour changed in the texture. Foliage has no smoothness setting. Its through-the-leaf glow went from 0.80 to 0.35. The sky and cloud-sea colours also changed.
