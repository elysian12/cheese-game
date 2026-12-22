# Phase 04: Character and Cheese Wheel Redesign

Starts from tag `phase03-approved` · 23 December 2026 · waiting for director approval, Phase 05 not started

## Result

The mouse is a new, rigged mascot and the cheese wheel has been resculpted. All 31 gameplay checks pass on all four quality profiles, and the automatic ride is identical to the approved one frame for frame. Performance at Medium is unchanged within measurement variation, and the Android app is 0.4 MB smaller.

Pictures: `Phase_04_Comparison.png`. All are real Unity captures (same cameras, Medium profile) except the wireframe and rig, which are from Blender.

## Implementation summary

### Mouse
- **Silhouette from behind:** oversized ears set wide, arms held out for balance, a curved tail on one side and the scarf ends on the other.
- **Signature details:** a nick in the left ear, a tuft of hair, and cream stripes on the scarf ends.
- **Face:** large brown eyes with painted sparkle, one raised eyebrow, a lopsided smile, round cheeks, a small pink nose and two front teeth.
- **Scarf:** a chunky wrap with sculpted spiral folds, a knot at the back and two rounded trailing ends.
- **Paint:** warm grey fur with a darker back stripe and soft strokes, cream belly and muzzle, pink ears, paws and tail. No fur or cloth simulation.

### Cheese wheel
- **Holes:** 41 holes of varied size and depth with rounded lips. A few run into each other.
- **Surface:** soft, slightly uneven, up to 4.5 mm inwards and never outwards. Edges are generously rounded.
- **Colour:** golden yellow with a slightly deeper rind. Holes darken towards amber, and shading inside them is baked.
- **Gloss:** soft on the surface, dull inside the holes.
- **Physics:** wheel radius, width, collider, balance and rolling are unchanged.

### Rig
31 bones, at most four per vertex.

| Area | Bones |
|---|---|
| Root, hips, chest, head | 4 |
| Arms (upper arm, forearm, hand) | 6 |
| Legs (thigh, shin, foot) | 6 |
| Ears (base and tip) | 4 |
| Tail | 5 |
| Scarf (wrap, long end 3, short end 2) | 6 |

I bent the rig into lean, jump and crouch poses in Blender and saw no tearing or collapsing. In Unity, every vertex has full weight and the rest pose matches the model to 0.001 mm. No animation was added; the character holds its rest pose in the game.

## Mesh, materials and textures

| | Before | After |
|---|---|---|
| Mouse triangles, phone profiles | 10,494 | **7,306** |
| Mouse triangles, Desktop | 26,236 | **7,306** |
| Wheel triangles | 9,284 | **7,600** |
| Mouse materials | 6 | **1** |
| Wheel materials | 2 | **1** |
| Mouse texture | None (flat colours) | 1024 px |
| Wheel textures | 1024 px colour + 1024 px normal map | 1024 px colour |

- Texel density is 585 per metre on the mouse and 479 on the wheel.
- One mesh serves every profile, so no separate detail levels are needed.
- Both use the Phase 02 hero shader. Its one change: the texture's alpha channel now scales gloss, so eyes can shine while fur stays matte on a single material.

## Performance

Mac M4, 1920×1080 full screen, automatic ride. Phase 03 and Phase 04 builds alternated.

### Medium (average of three rides each)
| | Your baseline | Phase 03, measured again today | Phase 04 |
|---|---|---|---|
| Draw calls, median | 105 | 107 | 105 |
| Triangles, median | 362K | 366K | 369K |
| GPU time, mean | 2.87 ms | 2.88 ms | 2.84 ms |
| System memory, mean | 732 MB | 750 MB | 754 MB |

Single rides vary by several percent, so these differences are not meaningful. The hero's own savings are real but small beside the whole scene.

### Other profiles (one ride each, indicative only)
| | Draws, median | Triangles, median | GPU, mean | Memory, mean |
|---|---|---|---|---|
| Low | 99 → 90 | 324K → 309K | 2.48 → 2.45 ms | 700 → 712 MB |
| High | 122 → 127 | 470K → 498K | 3.63 → 3.68 ms | 787 → 795 MB |
| Desktop | 332 → 302 | 4.45M → 4.53M | 7.08 → 7.16 ms | 1,015 → 1,119 MB |

The Desktop memory reading rose 10%, but the same Phase 03 build measured 1,116 MB in the previous phase, so ride-to-ride variation is the likely cause.

### Android
- App size: **88.0 MB** (was 88.5 MB).
- In the emulator, Low, Medium and High all finished with no falls at about 60 fps (Medium: 96 draws, 365K triangles). It ran on OpenGL ES using the Mac's graphics chip, so this shows that it works, not how fast a phone will be.

## Regression results

| Check | Low | Medium | High | Desktop |
|---|---|---|---|---|
| 31 gameplay checks | 31 pass | 31 pass | 31 pass | 31 pass |
| Output identical to the original reference | Yes | Yes | Yes | Yes |
| Automatic ride identical, every frame | Yes | Yes | Yes | Yes |

- **Environment:** all 215 baked environment meshes are byte-identical to Phase 03.
- **Lighting, camera and controls:** no gameplay script, project setting or lighting value changed. The mouse and wheel sit on the same attachment points.
- **Regeneration:** the hero comes from its own script, `Tools/hero.py`, which the main generator calls. A full regeneration ran without errors and kept every approved platform. A few scenery models show tiny run-to-run differences in Blender's mesh simplifier; the Phase 03 scripts do the same.

## Known issues

1. **Still pose:** arms, scarf and tail do not move yet. That is for the game-feel phase.
2. **Extreme poses are untested** beyond the three above. Very deep bends may need weight touch-ups.
3. **Sunlit fur looks pale**, because the Phase 02 sun is strong and warm. It reads clearly as grey from behind, the usual view.
4. **Ear edges and the nick look slightly angular** in extreme close-up.
5. **Speed on a real phone is still unmeasured**, and Vulkan is untested. Touch controls remain open from earlier phases.
