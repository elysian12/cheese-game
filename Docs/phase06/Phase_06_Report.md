# Phase 06: Physics, Gameplay and Difficulty Balancing

Starts from tag `phase05-approved` · 23 December 2026 · approved by the director, Phase 07 not started

## Result

Balancing is now the main skill. In Phase 05 you could hold full steering at cruising speed forever and never fall over. Now the wheel goes unstable, then critical, then topples, with time to steer back. Three presets are ready to try, and the Phase 05 ride is kept exactly.

**Nobody has playtested this.** Every result below comes from a test bot, scripted inputs or simulated players. They can show that the physics is fair and consistent. They cannot show that it is fun.

Video: `Phase_06_Gameplay.mp4`, 45.6 s, 1600×900. **It is entirely automated and contains no human play.** A bot rides the Balanced preset. The two falls and the two "held too long" moments are staged, and the bot then recovers with the normal controls. It was recorded at a fixed 60 frames per second, so it does not show live performance.

## What changed

| Area | Change |
|---|---|
| Balance | Three states: stable, unstable, critical. No randomness: the same input always gives the same result |
| Steering | Builds up instead of snapping, eases at sprint speed, and the turn follows the lean with slight momentum |
| Speed | Sprinting has a run-up, coasting is gentler, braking is firmer |
| Jumping | Same height and length as before, now exact at every frame rate. Less steering in the air, and the wheel straightens for landing. Landing while leaning costs balance |
| Deck edges | A landing up to half a wheel short scrambles up onto the deck |
| Falling | Detected from the last ground touched, not from the checkpoint. The wheel cannot topple just after a respawn |
| Feedback | The existing balance marker turns yellow, orange or red by state, and the mouse rocks when balance is going. No new UI |

**A bug from earlier phases is fixed.** Landing slightly short could leave the wheel stuck on a deck's front edge forever, with only the R key to escape. It happened at 22 of 61 tested heights in Phase 05, and at none now.

### Architecture
- **`RideSettings`**: all tuning values, in `Assets/Settings/Ride_*.asset`. Rebuilding the level keeps your changes.
- **`KeyboardInput`** fills in a small `RideInput` (steer, sprint, brake, jump). The physics never reads the keyboard, so Phase 07 touch controls only need to fill in the same four values.
- **Choosing a preset**: the Settings slot on the Rider, or start the app with `-preset casual`, `balanced`, `challenge` or `phase05`.

## Physics parameters and presets

| Parameter | Phase 05 | Casual | **Balanced** (default) | Challenge |
|---|---|---|---|---|
| Brake / cruise / sprint speed, m/s | 2.5 / 6 / 10 | same | same | same |
| Speeding up to cruise / to sprint, m/s² | 14 / 14 | 14 / 9 | 14 / 9 | 14 / 9 |
| Coasting / braking, m/s² | 7 / 7 | 5 / 10 | 5 / 10 | 5 / 10 |
| Steering push | 5.5 | 6.2 | 6.5 | 6.2 |
| Time to full steering | instant | 0.03 s | 0.08 s | 0.08 s |
| Turning per lean | 3.2 | 3.8 | 3.4 | 3.4 |
| Damping of the lean | 2.6 | 3.6 | 3.0 | 2.8 |
| Self-righting at cruise | 11 | 11 | 12 | 9.7 |
| Tipping over when slow | 1.5 | 0 | 1 | 2 |
| Unstable / critical / limit, radians of lean | none / none / 0.85 | 0.45 / 0.75 / 0.95 | same | same |
| Tipping over when critical | none | 1 | 2.5 | 4 |
| Counter-steer boost | none | ×1.8 | ×1.6 | ×1.35 |
| Grace at the limit, first → last deck | 0 s | 0.7 → 0.45 s | 0.5 → 0.25 s | 0.25 → 0.1 s |
| Late jump / early press allowed | 0.12 / 0.12 s | 0.18 / 0.18 s | 0.12 / 0.12 s | 0.08 / 0.10 s |
| Imbalance from a leaning landing | 0 | 0.3 | 1 | 2 |
| No toppling after a respawn | 0 s | 1.5 s | 1.0 s | 0.7 s |
| Jump speed / gravity | 9 / 19.6 | same | same | same |

## Balance measurements

Full steering held from upright, Balanced preset:

| Speed | Unstable | Critical | Topples | Rights itself if released by | Saved if countered by |
|---|---|---|---|---|---|
| 2.5 m/s | 0.47 s | 0.64 s | 1.23 s | 0.18 s | 1.14 s |
| 4 m/s | 0.50 s | 0.70 s | 1.31 s | 0.42 s | 1.22 s |
| 6 m/s | 0.57 s | 0.90 s | 1.52 s | 0.68 s | 1.44 s |
| 10 m/s | 0.66 s | 1.20 s | 1.85 s | 0.98 s | 1.74 s |

At cruising speed:

| | Phase 05 | Casual | Balanced | Challenge |
|---|---|---|---|---|
| Topples after holding full steering for | never | 1.87 s | 1.52 s | 1.17 s |
| Last moment to counter | – | 1.78 s | 1.44 s | 1.06 s |

- **Turning radius** at the edge of stable, Balanced: 1.2 m at brake speed, 4.8 m at cruise, 9.7 m at sprint.
- **Sudden change of direction** at cruise, after 0.4 s of steering: upright 0.40 s after reversing, with no topple at any speed.
- **What a save costs** at cruise: from unstable, about 50° and 1.6 m off course. From critical, about 150° and 4.7 m.

## Jumping and edges

| | Phase 05 | Balanced |
|---|---|---|
| Length at cruise, over 30 / 60 / 120 fps | 5.40 to 5.50 m | 5.55 to 5.60 m |
| Length at sprint | 9.00 to 9.17 m | 9.25 to 9.33 m |
| Height | 1.92 to 2.03 m | 2.07 m every time |
| Longest level gap, cruise / sprint | 5.90 / 9.65 m | 6.25 / 10.15 m |

- **No double jumps:** jump pressed on every frame for 8 seconds gave 9 jumps, one per landing.
- **Consecutive jumps:** five in a row all landed, with no speed lost.
- **No tunnelling:** 0 of 40 high drops and 0 of 40 sprints into a deck's side went through.

## Consistency at 30, 60 and 120 fps

The same scripted ride gives **identical** positions, headings and leans at all three rates, to 0.1 mm. In Phase 05 the same script drifted by several centimetres. The test bot finishes at each rate with no falls. It decides once per frame, so its own times differ slightly (29.3 to 30.3 s).

## Falling and respawning

| | Phase 05 | Now |
|---|---|---|
| Falling into open sky until respawn | 1.13 s | 0.80 s |
| Topple until respawn | 0.82 s | 0.50 s |
| Respawn until back at cruising speed | 0.53 s | 0.55 s |

- **Checkpoints were not moved.** They already sit before both bridges and before the jump sections.
- **Respawns are safe:** at all five checkpoints, on all three presets, holding full steering for half a second after the respawn caused no second fall.

## Difficulty

### The level against what the player can do (Balanced)

| Section | Challenge | Margin |
|---|---|---|
| Start: hop 1, hop 2 | Gaps 2.5 and 3.5 m, decks 5 to 8 m wide | Large: 6.25 m can be jumped |
| Middle: turn 1, bridge 1 | 90° turn on a 9 m deck, then a bridge 2.0 m wide | Small: needs early steering or braking |
| Middle: big jump | 6.8 m gap | Needs a sprint; 10.15 m can be jumped |
| End: steps, turn 2, bridge 2, finish | Offset decks, a 90° turn, a 2.4 m bridge, a 4 m gap | Medium: everything combined |

Jump limits were measured between decks at equal height.

### Simulated players
60 rides per type and preset, repeatable. They press keys only, react late (0.16, 0.22 or 0.30 s), aim imperfectly and mistime jumps. **They are a rough model, not people.** Use them to compare presets, not to predict real fall counts.

| Average falls per ride | Phase 05 | Casual | Balanced | Challenge |
|---|---|---|---|---|
| Practised | 0.1 | 0.2 | 0.1 | 1.5 |
| Average | 1.1 | 1.0 | 1.6 | 6.6 |
| Newcomer | 6.9 | 6.1 | 10.1 | 18.9 |
| Newcomers finishing within 3 minutes | 59 of 60 | 60 of 60 | 59 of 60 | 49 of 60 |

**The difficulty curve is not fully gradual yet.** The start is easy, but turn 1 and bridge 1 are the hardest point, harder than the end. Physics alone cannot fix that. The simplest fix is to swap the two bridge widths (2.0 m and 2.4 m) and widen turn 1. I left this for you to decide, because you asked for no substantial redesign.

## Regression

| Check | Result |
|---|---|
| 31 checks, Balanced, on Low / Medium / High / Desktop | 31 pass on each |
| 31 checks, Casual and Challenge, on Medium | 31 pass on each |
| 31 checks, Phase 05 preset, on all four profiles | 31 pass on each |
| Phase 05 preset against the approved ride | Every ride value identical on every frame |

With the old camera, one camera angle in one frame differs from the approved trace by 0.0001°.

### Checks that changed, and why
- **Topples when slow:** waits for the topple itself, because the wheel now teeters at the limit first. It also allows a tiny lean after the respawn, because steering is still held in this test.
- **Sprint speed:** measured after 40 frames instead of 25, because sprinting has a run-up.
- **Height map:** also reports a total without the rider, whose changed position alters the old total. That total is the same in all ten runs.
- **Different numbers, same test:** steering, self-righting, jump height, fall time and finish time.

## Performance

Mac M4, 1920×1080 full screen, same app with old and new physics alternating.

| Medium, average of three rides | Your baseline | Phase 05 physics, today | Balanced |
|---|---|---|---|
| Draw calls, median | 98 | 97 | 96 |
| Triangles, median | 353K | 346K | 346K |
| GPU time, mean | 2.80 ms | 2.24 ms | 2.25 ms |
| Memory, mean | 744 MB | 747 MB | 736 MB |

**The new physics has no measurable cost.** The GPU time is lower than your baseline for both versions, so that comes from the Mac's state today, not from this work. Riding allocates 0 bytes per 1,000 frames.

| One ride each, indicative only | Draws | GPU | Memory |
|---|---|---|---|
| Low | 85 → 86 | 1.82 → 1.84 ms | 701 → 699 MB |
| High | 124 → 122 | 2.72 → 2.74 ms | 781 → 795 MB |
| Desktop | 277 → 296 | 7.70 → 7.75 ms | 1,013 → 1,108 MB |

**Android:** app size 88.1 MB, unchanged. In the emulator all three phone profiles finished with no falls at 58 to 60 fps. Medium had a few 50 ms frames; the gameplay video was being encoded on the Mac at the same time, which may be the cause. The emulator uses the Mac's graphics chip, so this is not a phone speed.

## Known issues

1. **No human has played it.** Feel, fun and fairness need your hands on it.
2. **Balanced is harder than Phase 05 for simulated newcomers** (10.1 falls against 6.9). Casual may be the better first-time default.
3. **Repeated falls still happen at turn 1.** In 28 of 60 Balanced newcomer rides, one deck caused four or more falls in a row. The respawns are safe; the turn is hard.
4. **Saving a critical wheel usually costs your line,** so it works on wide decks but rarely on a bridge. Stronger counter-steering was tried and made players over-correct.
5. **Below 30 frames per second the game slows down** instead of skipping, as before.
6. **Real phone speed and Vulkan are still unmeasured.**
