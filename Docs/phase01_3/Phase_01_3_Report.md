# Phase 01.3: Mobile Rendering Foundation

22 December 2026. Unity 6000.6.7f1, URP 17.6. **Status: waiting for director approval.**

**Result:** the median frame meets the draw-call target on all three phone profiles, and the triangle target on Low and Medium. All 31 gameplay checks pass unchanged on every profile. The test APK runs on an Android emulator. **Performance on a real Android phone is unverified**, because no phone was connected.

## Performance, before and after

One full automatic ride at 1920×1080 on a Mac M4 (100 Hz, vsync on). Values are medians, with the busiest 5% of frames (p95) in brackets.

| | Target | Before | Low | Medium | High | Desktop now |
|---|---|---|---|---|---|---|
| Draw calls | 100–200 | 1,378 | **95** (209) | **102** (226) | **121** (269) | 296 (476) |
| Triangles | 150K–400K | 3.94M (4.95M) | **332K** (704K) | **375K** (775K) | 491K (1.07M) | 4.21M (7.72M) |
| SetPass calls | – | 75 | 32 | 35 | 38 | 63 |
| Shadow map | 1024–2048 | 4096 | 1024 | 2048 | 2048 | 4096 |
| Cascades | 1–2 | 4 | 1 | 1 | 2 | 4 |
| GPU time, Mac (mean) | – | 7.7 ms | 1.9 ms | 2.3 ms | 2.8 ms | 7.6 ms |
| **Android phone FPS** | 30–60 | unverified | **unverified** | **unverified** | **unverified** | – |

The brief's 1,149 draws and 3.3M triangles came from an earlier ride without vsync. The "Before" column was measured the same way as the new results.

### Targets not fully reached
- **Triangles on High (491K):** High keeps detailed trees and grass visible farther away. Reaching 400K would make it look like Medium.
- **Busiest frames:** where the whole course is in view, every phone profile goes over 200 draws and 400K triangles. Going lower would need simpler near trees or fewer visible islands, both of which would show.
- **30–60 FPS:** cannot be claimed without a phone.

## What changed

**Levels of detail.** Islands, trees, rocks, decks, props, balloons, clouds, the mouse and the cheese have lighter versions.

| Triangles | LOD0 | LOD1 | LOD2 |
|---|---|---|---|
| Grove island | 67,802 | 29,796 | 13,285 |
| House island | 61,642 | 27,178 | 11,602 |
| Mill island | 72,009 | 32,195 | 13,791 |
| Base island | 14,033 | 6,083 | 2,835 |

- Phones start at LOD1; Desktop always uses LOD0. Islands, decks and balloons dissolve between levels over half a second.
- Collision still uses the original full meshes.
- **Rock normals:** 127 pointed the wrong way; now none do. Six tiny triangles elsewhere are still flipped (five on simplified deck models, one in a mouse eye).

**Vegetation.** Each island's leaves and grass are one mesh with one shared material. Distant grass is thinned, with fewer, wider blades. The wind now uses cheap sine waves.

**Batching.** Matte scenery shares one material. In the Frame Debugger, the Medium start view draws the world in 10 SRP batches, and **all visible leaves and grass are one batch of 17 draws**. GPU instancing is not used, because the merged meshes made it unnecessary. The dump is in `frame_debugger_medium.txt`; it was taken before the last change, which only moved the distance at which decks switch detail.

**Sky and water.** Phones use fewer noise layers for the clouds, cloud sea and waterfalls.

## Quality profiles

| | Low | Medium (Android default) | High | Desktop (reference) |
|---|---|---|---|---|
| Render scale | 0.75 | 0.85 | 1.0 | 1.0 |
| Shadow map / distance | 1024 / 30 m | 2048 / 45 m | 2048 / 60 m | 4096 / 90 m |
| Cascades | 1 | 1 | 2 | 4 |
| Shadow edges | hard | soft, low | soft, medium | unchanged |
| Anti-aliasing | MSAA 2× | MSAA 4× | MSAA 4× | MSAA 4× + SMAA |
| Ambient occlusion | off | off | off | on |
| Bloom | quarter size, 3 steps | quarter size, 4 steps | half size, 5 steps | unchanged |
| LOD distance (bias) | 0.7 | 1.0 | 1.6 | always full detail |

Colour grading, fog, sun and HDR are the same on every profile. On a computer, `-quality Low` (or Medium, High, Desktop) picks a profile.

## Regression

| | Low | Medium | High | Desktop |
|---|---|---|---|---|
| 31 gameplay checks | 31 pass | 31 pass | 31 pass | 31 pass |
| Check values match the original | yes | yes | yes | yes |
| 1,820-frame ride (position, lean, speed, camera) | identical | identical | identical | identical |

This includes the 8,310-point collision height map of the whole level.

## Android

- **APK:** `UnityCheese/Build/CheeseRider-benchmark.apk`, 59 MB. IL2CPP, ARM64, ASTC textures, Vulkan with OpenGL ES 3 fallback. Debug-signed for testing, not for the store.
- **Benchmark:** starts by itself, rides the course on Low, Medium and High, then shows the results on screen and saves them to `benchmark.txt` in the app's data folder.
- **Emulator check (OpenGL ES):** all three rides finished with no falls. Draws were 92, 102 and 122; triangles 338K, 383K and 501K. Its frame rates come from the Mac's GPU, so **they are not phone measurements**.

## Remaining issues

1. **No phone measurements.** Connect a phone with USB debugging, install the APK and let it finish.
2. **Vulkan is untested.** The emulator program crashed while the game was starting with Vulkan. The cause is unknown, and most phones will use Vulkan, so check this first.
3. **Visible differences on phones:** without ambient occlusion, cheese holes and contact shadows are lighter. Near grass is sparser and island rock is smoother.
4. **Desktop draws more triangles** in its busiest frames (p95 4.95M → 7.72M), because merged islands are culled as a whole. GPU time did not rise.
5. **No touch controls yet**, as instructed. On a phone, only the automatic ride is playable.
6. **Unused template packages** (Unity Purchasing and Analytics) add a billing permission to the APK. Remove them before release.
7. **Far islands still have low contrast** from the haze. This is lighting, which was off limits.
