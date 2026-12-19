# Feature: the power bar, and NEW RECORD in the middle of a run (0.2.7)

Feedback on 0.2.6 from a tester (Dan): every few seconds of escaping should give you a boost or an "invisible shadow"; a bar that fills during the game with a satisfying sound when it is full, so there are small wins inside the main one (escaping); a slow-mo like Need for Speed: Most Wanted; and feedback the moment you break a record.
Tamir's call: put all the powers inside the bar, and let the player choose what to buy each time, with stronger powers costing more. Smoke and SMASH move into the bar too.

## The bar

| Rule | Tuning (`Core/PowerBar.cs`) |
|---|---|
| Fills 2 a second at one star, +0.5 a second for every star above it (4 a second at five stars) | `FillPerSecond`, `FillPerStar` |
| Jumps: police wreck +4, head-on +8 (a ram while smashing pays only +4, so SMASH can't pay for itself), close call +4, ramp jump +6, heist delivered +15, star lost by escaping +12 | `WreckBonus` ... `LostThemBonus` |
| Max 100. Full: a rising sparkle sound, a gold flash, "POWER BAR FULL!", and the bar blinks | `Sfx` `Sound.BarFull` |
| Only fills once the police are out (not before the tutorial's first deposit). Empty at the start of every run; a continue keeps it. | |

## The powers (cheapest first)

| Power | Price | What it does |
|---|---|---|
| BOOST | 25 | Nitro for 3 s |
| SMOKE | 30 | The smoke screen (3 s of smoke; police that drive into it lose you for 2 s). No recharge of its own any more: the bar pays. Pulses with 2+ police within 30 m. |
| SMASH | 40 | A 2 s burst that wrecks anything it touches, roadblocks and SWAT too. Pulses when a roadblock or SWAT van is ahead (70 m, 30°). |
| SHADOW | 80 | 5 s invisible: police lose you (they drive straight on, slower), they pass through you (no hits, roadblocks included), the helicopter can't spot you, and the escape bar fills as if nobody were near. Purple tint; the car shimmers. |

A power that is already running can't be bought again until it ends. Tapping one you can't afford says how much more is needed. Keys for the editor: 1 to 5 (E smoke, Q smash).
The charged ram (hold both sides, let go) stays as it was, free, with its own 3 s recharge.

## The screen

The old SMOKE (bottom right) and SMASH (bottom left) buttons are gone. The power bar sits at the bottom centre, between the thumbs, with five buttons under it, each with its name and price (seconds left while it runs). A button grey = can't buy yet; it pops when it becomes affordable. The tutorial and hint cards moved up above the bar, and the charge meter above them.

## NEW RECORD

Under the clock: "BEST 1:23" (from the second run on). It pulses gold in the last 10 s before the record. The moment the run passes it: a fanfare, a gold flash, sparks and "NEW RECORD!", and the line says NEW RECORD for the rest of the run. The game-over screen still says NEW BEST as before.

## Tutorial (version 6)

Step 4 (charge) is only about holding both sides. New step 5, POWER BAR: the bar is filled to 45, enough for BOOST, SMOKE or SMASH, and the card names every price; buying one (or 15 s) moves on. The last card mentions the ways out and the NEW RECORD moment. A first-time hint when the bar is first full explains SLOW-MO and SHADOW.

## 🧪 QA
- Unit tests for the bar (filling, the full event, prices, buying, the tutorial's gift) and the new tutorial step; smoke tests updated for no recharge.
- Compile-checked outside Unity against UnityEngine 2021.3 modules with stubs for uGUI, the Input System and URP.
- Not yet played in Unity or on a phone: the prices, fill speed and layout need a real run.

## Test ads during the closed test

Tamir's call (Dec 19): while the game is in closed testing, the Google Play build shows Google's test ads, so testers still see where the ads go and how CONTINUE and x2 COINS work, with no risk to the AdMob account. The switch is `StoreBuildsUseRealAds` in `Assets/Scripts/Editor/BuildScripts.cs` (false now); set it to true when the game goes public.

## After the first play on a phone

- The bar filled far too fast. It now fills **only from coins, heists and deposits**: 3 per coin, 12 for robbing a heist, 25 for depositing the loot, so BOOST takes 9 coins, SMOKE 10, SMASH 14 and SHADOW 27. The fill over time and the bonuses for wrecks, head-ons, close calls, jumps, heists and escapes are gone.
- SLOW-MO is removed: four powers are left (keys 1 to 4 in the editor).
- The police were no real threat, so there are more of them: 7 allowed at the start of the normal rule (was 5), one more every 3 s of pressure (was 4), a new one every 1.2 s at the start (was 1.6), and the gentle start climbs from 3 to 7 police (was 2 to 5).
- A run that ends mid shadow clears its tint.
- Holding both sides of the screen no longer charges a smash: two fingers on the screen happened by accident and set it off. SMASH is bought from the power bar only. The tutorial's charge step is gone (four steps now, `Tutorial.Version` 7).
- Still too fast: the bar now takes 1.5 per coin (BOOST 17 coins, SMASH 27, SHADOW 54), 8 for robbing a heist and 15 for depositing the loot.
