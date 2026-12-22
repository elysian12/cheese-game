# Phase 02: Lighting & Cinematic Rendering

22 December 2026. Unity 6000.6.7f1, URP 17.6. **Status: waiting for director approval.**

**Result:** the hero is now clearly lit from every side, the far islands stand out from the sky, and depth is back in the cheese holes and around objects. The Medium profile costs the same as before. All 31 gameplay checks pass unchanged on every profile. **Speed on a real Android phone is still unverified.**

Pictures: `Phase_02_Comparison.png` shows five identical camera positions on Medium. They are rendered by Unity from the game scene, with the game's camera setup and the Medium settings.

## What changed

- **Sun and ambient light:** the sun is slightly stronger and warmer. The ambient light is lower and bluer, so shadows are cool instead of warm grey.
- **Mouse and cheese:** a new hero shader adds a soft fill from the camera side, light that wraps past the shadow edge, and a warm rim. There are no extra lights. The cheese gets about half as much, because the full amount bleached its gold to lemon.
- **Distance:** the haze was peach, the same colour as the sky, so far islands melted into it. It is now a pale cool violet and slightly thinner.
- **Contact shading:** occlusion is baked into the vertex colours of the islands, trees, props, mouse and cheese. A small shader term also darkens the wood under the wheel. Screen-space occlusion stays off on phones.
- **Sky and clouds:** the blue is deeper, with a soft peach band above the horizon. Clouds have brighter rims, and the cloud sea has more shape.
- **Post-processing:** less bloom, a little more saturation, and a faint cool-shadow, warm-highlight tint.

## Settings

| | Before | After |
|---|---|---|
| Sun intensity / colour | 2.1 / (1, .84, .64) | 2.3 / (1, .82, .60) |
| Ambient sky | (.70, .78, .95) | (.60, .70, .95) |
| Ambient sides | (.80, .70, .70) | (.68, .66, .74) |
| Ambient ground | (.62, .52, .54) | (.56, .48, .50) |
| Fog colour / density | peach / .0036 | #C4C3DC / .0032 |
| Sky middle / top | #A9D3EA / #78B4DC | #9CCBE8 / #5E9FD6 |
| Bloom threshold / intensity | 1.05 / .55 | 1.1 / .40 |
| Exposure / contrast / saturation | .35 / 6 / 10 | .30 / 6 / 18 |
| Split toning | none | shadows #7C808C, highlights #887F75 |
| Tonemapping | ACES | ACES |

The sun's direction, the vignette, shadow resolution, shadow distance, cascades, render scale and anti-aliasing are unchanged on every profile.

### ACES or Neutral?

**ACES stays.** With all other settings the same, Neutral lifted the dark tones by about 12–39% and lowered saturation by about 7–10% in the five views, so the picture looked flatter and greyer. I did not make a separate grade tuned for Neutral.

## Performance

One full automatic ride at 1920×1080 on a Mac M4 (vsync on). Draw calls and triangles are medians; GPU time is the mean.

| | Draw calls | Triangles | GPU time |
|---|---|---|---|
| Your Medium budget | about 102 | 375K | 2.3 ms |
| **Medium, before** (3 rides) | 105 | 376K | 2.89 ms |
| **Medium, after** (2 rides) | **106** | **380K** | **2.87 ms** |
| Low, before → after | 93 → 100 | 325K → 342K | 2.47 → 2.42 ms |
| High, before → after | 130 → 121 | 519K → 491K | 3.55 → 3.61 ms |
| Desktop, before → after | 308 → 305 | 4.26M → 4.22M | 7.11 → 7.02 ms |

- **Why not 2.3 ms?** The approved Phase 01.3 build also measured 2.89 ms today, so the Mac was simply slower than when 2.3 ms was recorded. Compared side by side, Phase 02 adds no measurable GPU time.
- **Draw calls and triangles** vary by about 10% between rides of the same build, so the small differences above are noise.
- **Busiest 5% of frames on Medium:** up to 228 draws and 824K triangles, about the same as before (228 and 807K).
- **Memory** on Medium is unchanged at about 695 MB.

## Regression

| | Low | Medium | High | Desktop |
|---|---|---|---|---|
| 31 gameplay checks | 31 pass | 31 pass | 31 pass | 31 pass |
| Check values match the original | yes | yes | yes | yes |
| 1,820-frame ride (position, lean, speed, camera) | identical | identical | identical | identical |

The asset audit found no missing materials and no shader errors.

## Android

The benchmark APK was rebuilt (`UnityCheese/Build/CheeseRider-benchmark.apk`, 60.5 MB). On an Android emulator with OpenGL ES, all three rides finished with no falls, holding about 60 fps (the cap), with 102 draw calls and 383K triangles on Medium. Emulator frame rates come from the Mac's graphics chip, so **they are not phone measurements**.

## Known issues

1. **Real phone speed and Vulkan are still unverified**, as in Phase 01.3.
2. **Shaded sides are darker than before.** This gives the contrast you asked for, but undersides of near islands, shaded windmill walls and the cheese wheels on the finish arch look noticeably darker.
3. **Baked shading does not move.** Turning windmill sails and swaying leaves keep theirs, and only the wheel darkens the wood under it.
4. **Contact shading varies with mesh detail**, so it is softer on the lighter distant models.
5. **Desktop changed too.** Its quality settings are the same, but it shares the new lighting. The Phase 01.3 look is kept in git as `phase01.3-approved`.
6. **Still open from Phase 01.3:** no touch controls, and unused Purchasing and Analytics packages in the APK.
