# Phase 10: Mobile QA and Gameplay Refinement

Starts from tag `phase09-approved` · 24 December 2026 · **waiting for director approval**, Phase 11 not started

## Result

- **Crash protection:** if a phone's Vulkan graphics driver crashes the game, the next start uses OpenGL ES instead.
- **Slow phones:** they start with lighter graphics and 30 fps, and the game steps down further by itself if rides stutter.
- **Stuck beginners get help:** after three falls in a row at the same checkpoint, the wheel gets easier to keep on the deck. The balancing itself is unchanged.
- **Small buttons** such as Pause and Close now accept touches slightly outside their picture.
- Graphics, character, environments and interface look the same as in Phase 09.

**No real phone and no human tester was available.** Real-phone speed, Vulkan graphics, heat, battery and first-time players are therefore **pending**. Everything below was measured on a Mac and an Android emulator, unless it says otherwise.

| File | Content |
|---|---|
| `Phase_10_Performance.png` | Measured speed on the Mac and in the emulator |
| `Phase_10_Gameplay.mp4` | 63 s from levels 4 to 10. The players are simulated, and yellow rings show their thumbs. Recorded on a Mac at a fixed 60 fps, so it does not show live speed |
| `Phase_10_Android.apk` | 95.4 MB, ARM64, Android 8.0 or later, debug key. A test build, not for the store. It stays on the Mac and is not in the repository |

Music in the video and game: "Carpe Diem", "Glitter Blast" and "Umbrella Pants" by Kevin MacLeod (incompetech.com), licensed under Creative Commons: By Attribution 4.0, <http://creativecommons.org/licenses/by/4.0/>, shortened or trimmed and lowered in volume.

## What is measured, estimated or pending

| Check | Status |
|---|---|
| OpenGL ES 3 on Android | Measured in the emulator |
| Vulkan | **Pending.** Vulkan crashes the emulator itself on this Mac, and the emulator's software Vulkan is rejected by Unity |
| Falling back from Vulkan to OpenGL ES | Measured in the emulator with real native crashes |
| Low, Medium, High: fps, frame pacing, processor time, memory, garbage collection, loading | Measured in the emulator |
| Graphics time per frame | Measured on the Mac only |
| Stable 30 fps on low-end and 60 fps on capable phones | **Pending** |
| 20 minutes of heat and battery | **Pending** |
| Which phones count as weak (less than 3,500 MB of memory) | Estimate |
| Difficulty for beginners | Estimate from simulated players |
| Onboarding with first-time players, comfort, thumb reach in the hand | **Pending** |

## 1. Android

### Graphics fallback

Unity already falls back when a phone has no usable Vulkan. That does not help when the driver exists but crashes, because the game would crash at every start. `SafeStart.java` now covers this:

1. The game starts with Vulkan and notes that it is trying.
2. After ten seconds, or when the player leaves the game normally, the note is cleared.
3. A native crash during the start switches the next start to OpenGL ES. So do two native crashes later in play. A start that ends without any trace counts as half a failure.
4. The choice stays until the game or Android is updated. Then Vulkan gets another chance.

Android's emulator always gets OpenGL ES, because Vulkan takes the emulator down on this Mac.

| Test in the emulator | Result |
|---|---|
| Normal start, and start after a forced stop | Vulkan stays first choice |
| Native crash during the start | Next two starts use OpenGL ES |
| Stopped by the user during the start, twice | Not counted as a crash |
| Game updated after a crash | Vulkan is tried again |
| Real Vulkan use that took the whole emulator down | Next start uses OpenGL ES |
| Emulator without test settings | OpenGL ES at once |

"Vulkan first" here means the guard asked for Vulkan. In these software-graphics tests Unity then rejected it and used OpenGL ES. The crashes in the second and fourth rows were triggered on purpose.

### Presets and speed

![Performance](Phase_10_Performance.png)

- All three presets hold about 60 fps in the emulator. High on level 10 is the weakest, with 58.5 fps and 1.9 % late frames.
- Memory stays between 228 and 232 MB, with no growth over six rides in a row.
- There was at most one garbage collection per ride. The ride code itself allocates nothing.
- The app starts in 2.2 to 2.3 s. Levels load in 35 to 510 ms. The loading page is shown for about a second longer so it can be read.
- Three of the first Mac runs (Medium on level 10, High on both levels) had stalls of up to 130 ms. Another program was building at that moment. The repeats were smooth, and the chart uses the repeats.
- The emulator was measured just before the touch areas were enlarged. Nothing else changed afterwards.

### Slow phones

| Step | Graphics | Frame rate |
|---|---|---|
| Normal start | Medium | 60 |
| First step down | Low | 60 |
| Second step down, and the start for phones under 3,500 MB | Low | 30 |

- The game steps down at once when more than half the frames of a ride are late, or after two uneven rides (more than 20 % late).
- Changes happen between levels, never during a ride.
- A choice made in Settings always wins. "Back to the standard settings" gives control back to the game.
- It does not step up again by itself. High is only used when the player picks it.

### The pending 20-minute test

The APK contains the test. It rides for 20 minutes and logs speed, memory, battery level, battery temperature and Android's heat status after each level. Charge the phone, unplug it, connect adb over Wi-Fi, and run:

```bash
adb shell "am start -n com.cheeserider.game/.SafeStart -e cheese 'bench levels=4,5,9,10 fps=60 quality=Medium minutes=20'"
```

The results stay on the screen at the end. Repeat it on a weak phone with `fps=30 quality=Low`.

**Suggested limits:** the average stays within 5 % of the target, late frames stay under 3 %, and the last five minutes are no slower than the first five. The heat status should not go above 2.

## 2. Gameplay

### Reviewed and kept

| Point | Measured | Judgement |
|---|---|---|
| Steering | A 0.2 s tap at cruising speed turns 29° | Kept. Longer taps give clearly bigger turns |
| Recovery | At cruising speed, holding the steering tips the wheel over after 1.9 s. Steering back saves it until 1.8 s | Kept. This is the heart of the game |
| Braking | Cruising to slow in 0.35 s | Kept |
| Jump pressed early | Remembered for 0.17 s | Kept. Within the usual range |
| Jump pressed late | Works until 0.17 s after the edge | Kept |
| Landing | The wheel climbs up when it just misses the edge | Kept. It got stuck in 0 of 61 tries |
| Coming back after a fall | 0.4 to 1.6 s from leaving the deck, at most 0.8 s in 59 of 64 checks. It never fell again straight away | Kept |
| Checkpoints | From every checkpoint on all ten levels, the bot rode on to the finish | Kept |

### Changed: help for whoever is stuck

- It starts with the third fall in a row at the same checkpoint and is strongest from the fifth fall on.
- Turns that lead off the edge get weaker. The wheel also stays up longer at the tipping limit.
- It never steers for the player, and it ends at the next checkpoint.
- An earlier version nudged the wheel back to the deck. It made simulated beginners fall more, so it was dropped.
- The player is not told about it. The setting is `helpAfter` in `Ride_Casual`, and 0 switches it off.

### Difficulty across the levels

Average falls per ride with touch buttons, 12 simulated rides per level and player:

| Level | Practised | Average | Beginner before | Beginner now | Worst beginner ride, before and now |
|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 | 0 | |
| 2 | 0.2 | 0.4 | 3.7 | 3.4 | |
| 3 | 0.2 | 0.6 | 4.6 | 4.6 | |
| 4 | 0.5 | 1.5 | 5.9 | 4.3 | 22, 8 |
| 5 | 0.5 | 1.3 | 6.8 | 6.3 | |
| 6 | 0.3 | 0.4 | 1.3 | 1.3 | |
| 7 | 0.2 | 0.8 | 4.3 | 3.3 | |
| 8 | 0.3 | 1.3 | 10.9 | 6.8 | 37, 15 |
| 9 | 0.3 | 2.8 | 14.5 | 9.7 | 28, 14 |
| 10 | 0.4 | 2.3 | 12.8 | 12.0 | 23, 21 |

With 12 rides per level, small differences are chance. The big ones on 8 and 9 also appeared in a separate comparison with 24 rides (10.3 to 6.5, and 14.3 to 11.3).

- **Level 4** is a fair first real test.
- **Level 9** was the hardest for beginners before the change, because narrow bridges follow each other. It is now clearly milder.
- **Level 10** hardly changes, because beginners fall in many different places. For a finale this seems acceptable.
- **Level 6** is easier than levels 3 to 5. It works as a breather.
- No course was changed. Real players should decide that, not simulated ones. If level 9 or 10 turns out too hard, widening the bridges `wire1` and `wire` is the first thing to try.

## 3. Mobile usability

| Check | Result |
|---|---|
| Riding buttons | 10.8 to 15 mm wide on four screen sizes. Android recommends about 7.6 mm (48 dp) |
| Menu buttons | Pause and Close were about 41 dp on a common phone. The touch area is now at least 48 dp. Settings sliders are about 42 dp high |
| Smallest text | About 11 sp on a common phone ("Replay" and the map hint). Readable, but small. Check it on a phone |
| Thumb reach | Jump is about 11 mm from the screen's edges, GO about 28 mm up, Brake about 28 mm in. Whether that is comfortable is pending |
| Steering and jumping together | Works with buttons, joystick and tilt, using real multi-touch in the emulator |
| Accidental touches | Palms, sliding fingers, extra fingers and cancelled touches: 43 of 43 checks |
| Offline | First start, a whole ride and the victory page work in airplane mode |
| Home button, notifications, phone call, screen off | The ride pauses and no button stays held. A countdown follows |
| Closed by Android in the background | Starts at the menu, and Continue leads to the right level. The unfinished ride is lost |
| Onboarding | The first start asks how to steer, then level 1 gives tips. First-time players are **pending** |

The app has one Android permission of note, internet, which Unity adds. The game does not use it.

## 4. Ready for later services?

This is an audit only. No SDK, account or placeholder was added.

**Short answer:** ads and analytics fit in easily. Multiplayer needs real preparation first.

### AdMob

| Topic | Finding |
|---|---|
| Interstitials | One good place: between the victory page and the next level, in `LevelFlow.Play` before the loading curtain. Never after a restart, a fall or in the first three levels |
| Rewarded ads | No natural reward exists yet. Falls cost nothing and there is no currency. Options are looks for the mouse or wheel, or opening the next level for someone who is stuck. Stars should not be for sale |
| Pause and resume | `LevelFlow.Pause` already reacts when an ad covers the game. The ad must finish before the curtain starts, or the countdown runs underneath |
| Sound | `AudioFocus` already goes silent when another app takes the sound. Test this with real ads |
| Threads | Ad messages can arrive outside Unity's main thread and must be passed on to it |
| To decide first | Consent in Europe, and whether children are a target group. With a cartoon mouse, Google Play's family rules may apply |

### Photon Fusion

| Topic | Finding |
|---|---|
| Already helpful | The ride reads one small input (`RideInput`), moves in fixed steps through `Advance(dt)`, and reports events (`Happened`). Moving decks and sails follow one clock |
| State to send | Position, direction, speed, fall speed, lean and its rate, turn rate, jump and shield timers, last checkpoint, falls, clock |
| Work needed | These values are private in `CheeseRider` and need one common structure. The course clock must come from the network |
| Biggest obstacle | The code assumes one rider and one set of controls. This affects `LevelFlow.It`, `TouchInput.It`, the riding display, tips and sound |
| Race events | Start, checkpoint, fall and finish already exist as events. Finish order must be confirmed by one authority |
| Private rooms | A short code as the room name, hidden from public lists. It needs new pages for create, join and lobby |
| Pausing | A race cannot pause. The menu has to open over a ride that continues, and leaving the app needs a time limit |
| Suggested start | Races against transparent opponents without collisions. That avoids the hardest network problem |

### Firebase and feature switches

- **Analytics:** `LevelFlow.OnRide` and `CheeseRider.Happened` cover level start, checkpoint, fall with its deck, and finish. Restart and leaving are single functions too. Falls per deck would replace the simulated difficulty numbers with real ones.
- **Remote configuration:** good candidates are `helpAfter`, the memory limit for slow phones and the pause between ads. Values should only change between levels, with built-in defaults for offline play.
- **Feature switches:** the menu is built from one prefab and all pages open through `Ui.Show`. One small list of switches, off by default, is enough to hide a button and its page.
- **Before release:** a privacy page, consent, and an entry for data safety in the store.

**Suggested order:** analytics, then remote configuration, then ads, then multiplayer.

## 5. Regression

| Test | Result |
|---|---|
| Reference ride on all four graphics levels | Identical to Phase 09, to the byte |
| Riding rules, 8 combinations | 31 of 31 each |
| Bot on all ten levels, Casual and Balanced | All finished without a fall, with the same times |
| Bot on Challenge, which players cannot select | The known falls, unchanged since Phase 08 |
| Start to finish, saving, pausing | 25 of 25 |
| Interface layout on three screen shapes | 81 of 81 each |
| Every page and button, and a second start | 60 of 60 and 6 of 6 |
| Touch rules | 43 of 43 |
| Animation and effects | 16 of 16 |
| Sound | 26 of 26 |
| New: help and slow phones | 13 of 13 |
| Real multi-touch on the delivered APK | 41 of 41 |
| Offline, background, closed by Android | 8 of 8 |

Interface, flow, touch and the new checks were repeated after the last change. The rest ran just before it. That change only affects menu buttons.

## 6. Human playtest checklist

**Who:** at least five people who have not played, on their own phones, 15 to 20 minutes each. Include one weak phone. **Install:** open the APK on the phone. **Say nothing about the controls.**

- [ ] The first start works. Note the phone, the Android version and any warning
- [ ] The player chooses a way to steer without help
- [ ] Level 1 is finished without explanation. Which tip was read, and which was missed?
- [ ] Levels 2 to 4: note time and falls. Was any fall felt to be unfair, and where?
- [ ] Level 9 or 10 (open with the test command below): hard but fair, 1 to 5
- [ ] After several falls at one place: did the player notice any help? Did it feel wrong?
- [ ] Did a jump ever not happen when it was pressed?
- [ ] Did thumbs reach GO, Brake and Jump comfortably? Did they hide anything?
- [ ] Count accidental touches
- [ ] Can the small text on the map and victory page be read at arm's length?
- [ ] Go to the home screen during a ride and come back
- [ ] Note stutter, heat in the hand and battery before and after
- [ ] Would you play another level? Why?

**Suggested targets:** everyone finishes levels 1 and 2, most finish level 4 within four minutes, and at most one accidental touch per level.

To open a level directly, here level 9:

```bash
adb shell "am start -n com.cheeserider.game/.SafeStart -e cheese 'log level=9'"
```

## 7. Known limits

- Vulkan has never been seen drawing this game. The first real phone should be checked for picture errors.
- The guard can only react after a crash. It cannot notice a picture that is wrong or black.
- The memory limit for weak phones is a guess. A phone with much memory and a slow graphics chip starts on Medium and steps down after a ride.
- On the first start, the emulator shows Unity's hardware warning. Check whether real phones show it too.
- The app is still signed with a debug key and contains test commands. A store build needs its own key and a build without them.
