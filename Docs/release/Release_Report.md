# Cheese Rider: final release report

24 December 2026. Starting point: Phase 16 (`phase16-approved`). Status: **waiting for director approval**

## In short

**The game was submitted to Google for review on 24 December 2026**, on the director's word: version 1.0.0, build 1, for all 178 countries and regions. Google first runs quick checks; if they pass, the review starts by itself. Google says reviews are typically done within 7 days, but can take longer. Managed publishing is off, so **the game goes public by itself once it is approved**.

On the director's word the internal test in Google Play was skipped. The live privacy page and home page were compared with the game before sending, and match it. One small gap: the data answer says "shared", but the privacy page does not say that Google may use Analytics data for its own products.

**Known risk:** nobody has played this version on a real phone, nor the copy that Google Play delivers. It was tested on an emulator only.

## 1. Play Console: what is there

As seen on 24 December, after the upload of the signed file.

| Item | State |
|---|---|
| App and package | "Cheese Rider", `com.cheeserider.game`. One app, no duplicate made |
| Account | Company account, no open issues. The rule about 12 testers for 14 days is for new personal accounts; the production page here is open |
| App signing by Google | On, since the first upload |
| Google's automatic protection | On. It changes the program a little, so the version from Google Play itself has to be tried on a phone |
| Download size, by Google's count | 109 MB |
| Internal test | Draft 1 (1.0.0), no testers, not started; skipped on the director's word |
| Production | 1 (1.0.0) with release notes, all 178 countries and regions, no errors. Submitted for review |
| Declarations | All 11 filled in, none marked by Google. The data answer stays "shared" on the director's word, see section 5 |
| Store listing | New title, texts and pictures, in review. No video yet |
| "Send app for review" | Pressed on 24 December, 13 changes |
| Managed publishing | Off: once Google approves, the game goes live by itself |

## 2. What is switched on

| On | Off |
|---|---|
| Single player, ten levels | Rewarded video ads |
| Cheese Coins, wardrobe | Ads between levels |
| Daily challenges, achievements | Multiplayer, Quick Match, Cheese Chaos |

The remote settings already said exactly this for the store version, so they were left alone. In the store version there is no "Ride together" button and no ad offer.

## 3. What was tested

All on an **emulator** (a pretend phone on the Mac), not on a real phone. The levels were ridden by the game's own test pilot in the test version. The store version was used by touch.

| Test | Result |
|---|---|
| Fresh install, choice of steering | Passed |
| All ten levels, one after another | Passed: each finished with 0 falls and three stars |
| Level 10, menu, map, daily, achievements, wardrobe without internet | Passed |
| Stars and progress after a restart | Passed |
| Coins, three daily rewards, buying and wearing a hat, a scarf and a trail | Passed. Each reward paid once, each price taken once |
| Store version: a fall, and back on the bridge | Passed |
| Store version: steering by joystick and by tilt | Both react. No level was finished with them |
| Store version: leave the game and come back | Passed, it waits on "Paused" |
| Store version: steering and sound settings after a restart | Kept |
| Store version: update over the older one | Settings and started level kept |
| Screens: 16:9 phone, long phone, tablet | Menu fits on all three |
| Memory | 400 to 480 MB |
| Crashes | None seen |
| Signed file: signature, package, permissions | Signed with your key. `com.cheeserider.game`, no advertising ID permission |
| Signed file, made installable and started on the emulator | Menu, wardrobe, credits and the start of level 1 work |
| 16 KB memory pages | Libraries are laid out correctly in the file. Not run on such a device |

**Not tested in this phase:** a real phone (smoothness, heat, battery, real tilt and vibration, loading time), how it sounds, and whether Google's statistics and crash reports arrive from the final signed version. They arrived in Phase 16. `Phone_Checklist.md` has 13 short steps for a real phone, with the file to install.

### Repaired

The Credits page still said **"Working title"** under the name. That line is gone, and the store version was rebuilt and checked. No other change to the game. The script for the upload key stopped without a message; that is repaired too.

## 4. Store listing, saved as a draft

Everything is in `Docs/release/store`.

| Piece | File |
|---|---|
| Title, short and full description, release notes | four text files |
| Icon 512 × 512, feature picture 1024 × 500 | the existing ones, still right |
| 8 phone pictures, 1920 × 1080 | `phone` |
| 6 tablet pictures, 2560 × 1600 | `tablet`. Not used: Google takes only 16:9 there, and cutting them would cut off the buttons. The 8 phone pictures stand in both tablet sections |
| Trailer, 30 seconds, 1080p with music | `Trailer.mp4`, with the text for YouTube beside it |

All pictures and scenes come from the running game, ridden by the test pilot. They do not show multiplayer, Cheese Chaos or ads. Google takes the trailer only as a YouTube link, so it has to be uploaded there first. The music's credit must stay in the video description.

**Website:** the changes for the first version are live, checked on 24 December. For launch day, see section 4 of `Website_Changes.md`.

## 5. Privacy and ads

| Play Console answer | Now | Should be |
|---|---|---|
| Ads | **No**, changed on the director's word | No, for this version. Change back to Yes together with the first version that shows ads |
| Data safety: location (rough), app use, crash reports, diagnostics, device IDs | Collected **and shared** | **Collected, not shared.** App use, crash reports and diagnostics: the player can switch them off |
| Data encrypted on the way, link for deletion | Yes | Stays |

**Decision of the director, 24 December:** Analytics sharing stays on and the data answer stays "shared". The table shows what would fit if sharing were turned off.

"Not shared" is only a safe answer when the Google Analytics account does not pass data on. There, three kinds of sharing are still ticked, first of all "Google products & services". Also, the privacy policy says two months of storage, and Analytics is set to 14.

These are my reading of Google's rules, not legal advice.

**Ads later:** the AdMob account is approved, but the app itself still said "Requires review" when last seen. It needs to be live in the store first. So this version earns nothing yet.

## 6. The way to the store

| Step | Who |
|---|---|
| Upload key made, signed file built and checked | Done |
| Keep a copy of the key and its password outside this Mac | You |
| Signed file uploaded to the internal test, as a draft | Done |
| Internal test | Skipped, on your word |
| New texts and pictures in the store page, production release | Done, as drafts |
| Ads answer changed to "No" | Done, on your word |
| Data answer | Stays "collected and shared", on your word |
| Sharing in Analytics | Stays on, on your word: the account also holds other projects |
| Privacy page says 14 months of storage, as set in Analytics | Done, by you |
| Website changes for the first version | Done, by you |
| Upload the trailer to YouTube | You |
| Play on a real phone with the checklist | You |
| Choose all countries | Done, on your word |
| Sent for review; it goes live by itself after approval | Done, on your word |

## 7. Known limits

- The pages for multiplayer and ads are in the program but switched off.
- Low graphics and 30 pictures per second were chosen on the emulator; a good phone gets more.
- Google asks games to stay under memory limits from 15 February 2027. The measured use has to be compared on real phones.
