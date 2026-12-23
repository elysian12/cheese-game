# Phase 05: Dynamic Third-Person Camera

Starts from tag `phase04-approved` · 23 December 2026 · waiting for director approval, Phase 06 not started

## Result

The mouse and wheel are about 25% larger on a 16:9 screen, sit in the lower third, and the next deck is about as visible as before. The ride itself is identical on every frame, all 31 checks pass on all four quality profiles, and there is no performance cost.

- Pictures: `Phase_05_Comparison.png` (same frames of the same ride, old and new camera)
- Video: `Phase_05_Gameplay.mp4` (38.5 s, 1600×900, 60 fps)

Both are real Unity captures. The video is the self-riding test bot, with one fall staged by steering it off the narrow bridge. It was recorded at a fixed 60 frames per second, so it shows the motion, not live performance.

## Implementation summary

Cinemachine is not installed, so the existing controller was replaced rather than adding a package.

| File | What it does |
|---|---|
| `RideCamera.cs` | The camera. The old code moved here from `CheeseRider.cs` |
| `CameraSettings.cs` | All tuning values, with explanations |
| `Assets/Settings/RideCamera.asset` | **Tune the camera here**, in the Inspector, also while playing. Rebuilding the level keeps your changes |

**The previous camera is preserved.** Tick `Previous Camera` on the Camera object, or start the app with `-camera previous`.

### Behaviour by situation

| Situation | What the camera does |
|---|---|
| Normal rolling | Follows with no lag at steady speed; only changes are softened |
| High speed | Widens by 4° and drops back 0.25 m, blended in |
| Sharp turns | Glances up to 16° towards the next deck before the turn, which opens space on that side |
| Jumping | Follows 70% of the jump height, pulls back and tilts down 2° towards the landing |
| Landing | Dips 5 cm and settles. There is no shake anywhere |
| Falling | Stays up at deck height and watches the mouse drop |
| Respawning | Cuts to the checkpoint slightly further back, then eases in. A cut is gentler than flying back across the level |
| Finish | Circles slowly to show the mouse's face |

- **Stability:** the camera uses only the rider's position and heading. Camera roll was 0.0000° in every measured frame.
- **Dead zones** ignore small sideways, height and heading changes.
- **Look-ahead** combines turning speed with the direction of the next deck.

### Obstructions
- One light sphere check per frame. The camera pulls in quickly and eases out slowly.
- The finish arch has three camera-only blockers. They are triggers on a layer that the ride ignores.
- **Staged wall test:** with a wall 2 m behind the rider, the camera never went past 1.72 m, and returned within 2 seconds after the wall was removed.

## Main camera parameters

| Parameter | Previous | New |
|---|---|---|
| Distance behind | 5.2 m along an 18° line, plus about 0.5 m of lag | 3.95 m, no steady lag |
| Height above wheel centre | About 2.5 m | 2.7 m |
| Vertical field of view | 60° | 57°, up to 61° at speed |
| Character's middle, from the bottom of the screen | 42% | 33% |
| Position / height / heading softness | Fixed | 0.22 / 0.22 / 0.40 s |
| Dead zones, side / height / heading | None | 6 cm / 3 cm / 0.8° |
| Sideways view limits | None | 74° to 100° |

## Framing measurements

Measured on every frame of the same ride. "Next deck visible" is the share of its landing area that is on screen and not hidden by anything, including the mouse.

| Screen | Character size | Next deck visible, before → after | Sideways view, before → after |
|---|---|---|---|
| 16:9 | +25% | 86% → 85% | 91° → 88–93° |
| 19.5:9 | +25% | 88% → 88% | 103° → 99–104° |
| 20:9 | +26% | 89% → 88% | 104° → 100–105° |
| 4:3 | +20% | 83% → 83% | 75° → 74–78° |

- **Character visibility:** 100% in every frame, in all four shapes.
- **Clipping:** the camera never came closer than 1.6 m to any drawn object.
- **Touch controls:** the character never enters the bottom corners (28% of the width, 45% of the height each side).
- **Edge stretching:** at cruising speed the view is slightly narrower than before in every shape, so there is slightly less.

### Smoothness at 16:9

| | Before | After |
|---|---|---|
| Camera acceleration, 95th percentile | 32 m/s² | **20 m/s²** |
| Camera acceleration, 99th percentile | 74 m/s² | **25 m/s²** |
| Turning speed, 95th percentile | 98°/s | 98°/s |
| Turning speed, highest | 107°/s | 117°/s |
| Tilt speed, highest | 0°/s | 12°/s |

- **Frame rate independence:** on a swerving test path, 60 fps stays within 2.2 cm and 0.3° of 120 fps, and 30 fps within 6.2 cm and 0.9°.
- **Memory:** 1,000 camera updates allocated 0 bytes.

## Performance

Mac M4, 1920×1080 full screen. The same app was run with the old and new camera alternating, so the camera is the only difference.

### Medium (average of three rides each)
| | Your baseline | Previous camera, today | New camera |
|---|---|---|---|
| Draw calls, median | 105 | 101 | 98 |
| Triangles, median | 369K | 362K | 353K |
| GPU time, mean | 2.84 ms | 2.83 ms | 2.80 ms |
| System memory, mean | 754 MB | 750 MB | 744 MB |

The new framing draws slightly less, but the difference is within ride-to-ride variation.

### Other profiles (one ride each, indicative only)
| | Draws, median | Triangles, median | GPU, mean | Memory, mean |
|---|---|---|---|---|
| Low | 97 → 86 | 322K → 301K | 2.37 → 2.38 ms | 698 → 703 MB |
| High | 119 → 112 | 467K → 450K | 3.57 → 3.54 ms | 773 → 771 MB |
| Desktop | 288 → 300 | 4.32M → 4.35M | 7.07 → 7.19 ms | 1,129 → 1,007 MB |

### Android
- App size 88.0 MB, unchanged.
- In the emulator at 20:9, all three phone profiles finished with no falls at about 60 fps (Medium: 93 draws, 358K triangles). It uses the Mac's graphics chip, so this is not a phone speed.

## Regression results

| Check | Low | Medium | High | Desktop |
|---|---|---|---|---|
| 31 gameplay checks | 31 pass | 31 pass | 31 pass | 31 pass |
| Ride identical, new camera, every frame | Yes | Yes | Yes | Yes |
| Whole trace identical, previous camera | Yes | Yes | Yes | Yes |

- **One check was updated:** "Camera follow" now tests the new framing (position on screen, no roll, field of view). The other 30 lines are identical to the original reference.
- **Untouched:** physics, movement, controls, level layout, art and lighting values. The scene gained only the camera component and the arch blockers.

## Known issues

1. **Slightly less of the deck after next is visible:** 77% against 81% at 16:9, because the camera is closer.
2. **The second sharp turn is the weakest spot:** 50% of the next deck is visible while crossing that large platform, against 56% before.
3. **Thin posts are not treated as obstacles.** Pulling in for every lantern would make the camera jumpy. The bot's ride never came near one, but a player riding along a deck edge might briefly see a post cross the view.
4. **Tested with the bot, not with people.** It weaves more than a player would. Comfort and feel need your own hands on it.
5. **The staged fall covers one place.** Other falls use the same code but were not filmed.
6. **Real phone speed and Vulkan are still unmeasured,** and there are no touch controls yet.
