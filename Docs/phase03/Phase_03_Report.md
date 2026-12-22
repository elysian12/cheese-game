# Phase 03: Environment Design and World Building

**Sky Meadows (working title)** · starts from tag `phase02-baseline` (commit `a3f4f4a`) · 23 December 2026 · waiting for director approval, Phase 04 not started

## Result

The islands are now a mouse civilization in three parts: a green village at the start, a pink cheesemakers' valley in the middle and a golden fair at the finish. All 31 gameplay checks pass on all four quality profiles, and the automatic ride is identical to the approved one frame for frame. At Medium, median draw calls, triangles, GPU time and memory are all within 10% of the baseline. **One exception needs your attention:** the Android app grew from 60.5 MB to 88.5 MB (see Performance).

Pictures: `Phase_03_Comparison.png`, real Unity captures, same cameras, Medium profile.

## Implementation summary

### Three areas, one kit
| Area | Identity | Landmarks | Story props |
|---|---|---|---|
| Start | Green trees, white and yellow flowers | Sky Meadows sign, three-cottage village on a spring, windmill straight ahead | Vegetable beds, well, fences, cheese crates, barrels, signpost |
| Middle | Pink blossom | Treehouse, giant ancient cheese with a walk-through hole, cheese works | Ripening racks, cheese stacks, hand carts, lanterns |
| Finish | Golden trees, flags | Cheese-rind gateway, three-storey Cheese Hall behind it | Market stalls, garlands, flagpoles |

- **23 reusable Blender pieces**, including four cheese buildings (wedge, whole wheel, A-frame slice, hall) with doors and windows, two of them with chimneys. All stand on the same materials and textures.
- **Every piece is modelled separately for each of its three detail levels**, instead of being crushed automatically, so silhouettes, doors and cheese holes survive at a distance.
- **Placement is by hand.** Each island is composed for the point where the rider first sees it. The generator stops with an error if a prop hangs over an edge or sits under a deck.
- **Finish gateway:** its opening is 6.8 m wide, the same as the old arch.

### Vegetation
- Uniform scatter is replaced by clumps that follow a density field: thick meadow, thin edges and bare turf.
- Blades have a broad root and a short blunt end instead of a needle tip. Height, lean and three greens vary by clump.
- Flowers grow in single-colour patches. Low bushes add a layer between grass and trees.
- Grass gathers around rocks, trunks, fences and walls, and stays out of paths, streams, buildings and the ground hidden under decks.
- Batching and the three detail levels work as before.

### Water and motion
- New waterfall shader: two moving noise layers, painted foam at the rim and in the falling strands, and distance haze. No textures, particles or simulation. Streams now start from a stone-ringed spring.
- Flags and garlands wave using the existing foliage wind. Windmills turn as before. Balloons drift about twice as far, more slowly.

## Modified assets

| File | Change |
|---|---|
| `Tools/kit.py` | New: the village kit |
| `Tools/make_scenery.py` | Island composition, vegetation, springs, gateway |
| `Tools/level.py` | Island model names only; no position, angle or size changed |
| `Assets/Art` | 15 newly named island models; Mill, Grove, bunting and finish models updated; the old Base and House models removed |
| `Assets/Editor/Builder.cs` | 13 new palette materials, water colours, balloon drift |
| `Assets/Editor/Shots.cs` | Three new comparison cameras |
| `Assets/Shaders/Water.shader` | Rewritten |

Everything is produced by the scripts, so it survives regeneration. Scripts for character, physics, camera and controls, quality settings, deck models and Phase 02 lighting values are unchanged.

## Performance

Mac M4, 1920×1080 full screen, automatic ride. Old and new builds alternated, three rides each; figures are averages of the three rides.

### Medium (primary Android profile)
| | Phase 02 | Phase 03 | Change |
|---|---|---|---|
| Draw calls, median | 108 | 105 | −2% |
| Draw calls, 95th percentile | 223 | 217 | −2% |
| Triangles, median | 382K | 362K | −5% |
| Triangles, 95th percentile | 793K | 738K | −7% |
| GPU time, mean | 2.93 ms | 2.87 ms | −2% |
| System memory, mean | 689 MB | 732 MB | +6% |

Single rides varied by about 10%, so read the small reductions as "no measurable change". Against the figures in the brief (106 draws, 380K triangles, 2.87 ms, about 695 MB), the result is 105, 362K, 2.87 ms and 732 MB (+5%).

### Other profiles (one ride each, so indicative only)
| | Draws, median | Triangles, median | GPU, mean | Memory, mean |
|---|---|---|---|---|
| Low | 95 → 100 | 331K → 320K | 2.50 → 2.45 ms | 635 → 691 MB (+9%) |
| High | 129 → 128 | 511K → 485K | 3.45 → 3.68 ms | 737 → 790 MB (+7%) |
| Desktop | 305 → 321 | 4.25M → 4.30M | 7.12 → 7.05 ms | 1,073 → 1,116 MB (+4%) |

### Exception: download size
The Android app is **88.5 MB, up from 60.5 MB (+46%)**. Phase 02 repeated four island models; Phase 03 has 17, because a distinct look for each area needs distinct islands. The cost is storage and some memory, not drawing time. The app also carries the full-detail island meshes that phones never show. Leaving those out of the Android build should recover part of the increase; it was not done here because it changes the approved rendering foundation.

### Android emulator
The new app ran all three phone profiles to the finish with no falls at about 60 fps (Medium: 102 draws, 370K triangles). It ran on OpenGL ES using the Mac's graphics chip, so this shows that it works, not how fast a phone will be.

## Regression results

| Check | Low | Medium | High | Desktop |
|---|---|---|---|---|
| 31 gameplay checks | 31 pass | 31 pass | 31 pass | 31 pass |
| Output identical to the original reference | Yes | Yes | Yes | Yes |
| Automatic ride identical, every frame | Yes | Yes | Yes | Yes |

- The checks include a height map of every collider in the level, which is unchanged.
- **Clear path:** no vertex of the 3.3 million checked in island, balloon and cloud models lies above a deck or in the corridor between decks. The gateway, bunting and lanterns stand on the decks as before and have no collision.
- **Scene audit:** no missing materials or shader errors. Four tiny triangles on two distant deck models face the wrong way; these date from before this phase.

## Remaining issues

1. **App size**, as above.
2. **Real phone speed is still unmeasured**, as is Vulkan, which crashes on the emulator.
3. **Shaded faces stay dark** where they turn away from the sun, notably the front of the finish gateway and the first windmill. Fixing this means changing Phase 02 lighting.
4. **Leaves and grass look angular** within a few metres. The ride camera does not get that close.
5. Touch controls and removal of unused packages remain open from earlier phases.
