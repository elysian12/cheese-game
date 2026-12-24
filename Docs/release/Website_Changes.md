# Website changes for the first version

For cheeserider.online, checked on 24 December 2026. The first version has **no multiplayer, no ads and no purchases**, but it does have coins, daily challenges, achievements and crash reports. Make these changes **before you send the app for review**: Google compares the privacy policy with the game.

Contact, credits, `app-ads.txt`, the ten levels, the Android requirements and "13 and older" are fine as they are.

## 1. Home page: `app/page.tsx`

| Where | Change to |
|---|---|
| Hero, "Ten rides high above the clouds, alone or with friends." | `Ten rides high above the clouds.` |
| Menu, `<a href="#friends">With friends</a>` | Delete the line |
| The whole `<section className="friends" id="friends">` | Delete it, and the line `import { Together } from "./together";`. Move `<Share />` below the video if you want to keep the share button |
| `facts`: `playMode: ["SinglePlayer", "MultiPlayer"]` | `playMode: "SinglePlayer"` |
| `facts`: the line `numberOfPlayers: …` | Delete the line |

The last two are invisible, but search engines read them and would still list the game as multiplayer.

**Questions** (the `questions` list):

```ts
{ q: "Can I play with friends?", a: "Not in the first version. We are working on it." },
{ q: "Do I need the internet?", a: "No. All ten levels, the wardrobe and the daily challenges work offline. When you are online, the game fetches its settings and, if you allow it, sends play statistics and crash reports." },
{ q: "Are there ads?", a: "No. The first version has no ads and nothing to buy. If that changes, we will say so here and in the privacy policy first." },
{ q: "Is my progress saved?", a: "Yes, on your phone. This includes your coins and looks. It is not copied to an online account, so deleting the app also deletes your progress." },
```

## 2. Wardrobe: `app/wardrobe.tsx`

Text under "Dress for the ride":

> Pick a scarf for the mouse and a cheese to roll on. Go ahead, try them on! The game also has hats and trails. Extra looks cost Cheese Coins, which you earn by finishing rides, collecting stars and taking on daily challenges. Coins cannot be bought, and looks never change the ride.

Label under the looks: `"Optional video ad"` becomes `"Cheese Coins"`.

## 3. Privacy policy: `app/privacy/page.tsx`

Change the date at the top to the day you publish it. Sections not listed here stay.

**What stays on your phone**, replace the first paragraph:

> Your progress, best times, stars and settings. Your Cheese Coins, what you earned and spent, your looks, daily challenges and achievements. So does a random number from 0 to 99 that the game does not use at the moment.
>
> Cheese Coins are part of the game only. They have no money value and cannot be bought.

**Asking for your consent**, new section after Firebase Remote Config:

> Each time the game starts, a Google library checks whether the law where you are requires us to ask for your consent. To do this it contacts Google and sends details such as the game's name and version, your phone model, Android version, language and screen size, and an ID for your consent choice. Google also receives your IP address. This happens even though this version shows no ads.

**Play statistics from Firebase Analytics**, replace the second paragraph:

> They cover your first steps in the game and the controls you chose, levels started, finished and left, falls, time and stars, and the length of a play session. They also cover Cheese Coins earned and spent, daily challenges, achievements, and looks unlocked and worn. Firebase also records some things by itself, such as first start, screen views, engagement time, and general device and region information.

**Crash reports from Firebase Crashlytics**, new section:

> If the game crashes, stops responding or runs into an error, a report helps us repair it. It contains what went wrong in the program, your phone model and Android version, the level, the graphics and control settings, and an ID for your copy of the game. If play statistics are on, it can also contain the last events before the error. While crash reports are on, Google also receives a short note when you start a session, with the game version, phone model and kind of connection.
>
> No crash report is sent until the consent question is settled. Where no consent is required, reports are on and you can switch them off. Until then, or while they are off, reports stay on your phone. They can be sent if you switch crash reports on later.
>
> To stop them, open Settings, then Privacy, and turn off "Send crash reports". This takes full effect the next time you start the game.

**Riding with friends through Photon**, replace the whole section, new title "Playing with others":

> This version has no way to ride with other players, and sends nothing to other players. If we add this, we will update this page first.

**Ads from Google AdMob**, replace the whole section, new title "Ads":

> This version shows no ads. The game does not use your advertising ID. It contains Google's ad library for a later version, but does not start it. If we add ads, we will update this page first.

**Why we may use this data**: delete the line "Riding with friends", and replace the first line with these two:

> Play statistics and crash reports: your consent, where the law requires it. You can withdraw it at any time in the game under Settings, then Privacy. Elsewhere, our legitimate interest in improving and repairing the game.
>
> Checking whether consent is needed: our legal duty to ask, and our legitimate interest in asking only where it is needed.

**How long data is kept**: delete the line "Rides with friends", change "Ads and website visits: Google and Cloudflare keep" to "Website visits: Cloudflare keeps this data under its own privacy policy.", and add:

> Crash reports: Google deletes them, and the IDs linked to them, after 90 days.

In the existing line about play statistics, change **"after 2 months"** to **"after up to 14 months"**. That is how Google Analytics is set today, and the Analytics settings stay as they are.

**Your rights and deleting data**, replace the second paragraph:

> You can do much of this yourself. Turning off "Share play statistics" stops the statistics and resets the ID they are linked to. Turning off "Send crash reports" stops new reports from the next start. Deleting the app removes everything it saved on your phone.

**More from Google, Photon and Cloudflare**: new title "More from Google and Cloudflare", delete the Photon link.

A lawyer should look at this page, above all at the legal reasons.

## 4. On launch day

- "Coming soon to Android" becomes a button with the Google Play link.
- "When can I play it?" gets the real answer.
- Replace the video and its line "Recorded from a development version" with the new trailer.
