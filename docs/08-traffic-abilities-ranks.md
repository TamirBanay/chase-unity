# Feature: traffic, abilities, style, boss, spikes, weather, ranks, daily challenge

Tamir approved all eight ideas ("add all of them").

## 📋 What each one does
| Feature | Rule | Main tuning (`Cfg` unless noted) |
|---|---|---|
| Traffic | 12 civilian cars drive in the right-hand lane and turn at junctions. Hitting one costs the player 55 % of their speed, and the car becomes a wreck. A police car that hits a car or a wreck shoves it aside and drops to 35 % of its speed (it used to crash, which removed more police than the player did). | `TrafficCars`, `TrafficSlowdown` |
| Abilities | These are always on, with no buttons. Sedan: a star drops after 6 s clear instead of 8 s. Sport: a drift of 0.8 s or more gives 1.3 s of nitro. Van: ramming a car or bike costs no life, and traffic doesn't slow it. Turbo: every 40 s, a shockwave hits when 3 or more police are within 16 m. | `SedanEscapeSeconds`, `DriftHold`, `ShockwaveCharge` |
| Style | Close calls, drifting within 8 m of a cop, and passing between two cops each raise a multiplier up to x4. Without another move it resets after 3.5 s. The multiplier applies to coins, crashes, close calls and the boss. | `Core/Style.cs` |
| Boss | At 5 stars, an interceptor arrives after 20 s, then every 60 s. It is fast, has 3 HP and does 2 damage. It loses HP from walls, from other police and from traffic. Taking it down pays 100. | `BossHp`, `BossReward` |
| Spikes | From 3 stars, a strip is laid before the next junction every 13 s. Driving over it costs a life and most of your speed. Police (not SWAT or the boss) that drive over it crash. | `SpikesFromStars`, `SpikesEvery` |
| Weather | 55 % clear, 25 % rain, 20 % night. Rain: steering is 88 %, police crash at 80 % of their usual speed, and rain streaks show on screen. Night: dark, with headlights. | `World/Weather.cs` |
| Ranks | XP comes from seconds survived, plus 5 per crash, 30 per heist, 15 per escape and 60 per boss. The ranks need 100, 300, 600, 1000… XP. Sport needs rank 2, Van rank 3 and Turbo rank 5. Each new rank pays 50 × the rank. Cars you already own stay unlocked. | `Core/Ranks.cs` |
| Daily | One rule a day, rotating through 7: five-star start, no power-ups, heist rush, one life, night shift, storm, wreck them. The first win of the day pays 150. | `Core/Daily.cs` |

## 🧪 QA
- Unit tests for Style, Ranks, Daily and the new escape time: 42 pass.
- The scripts compile with the project's own Unity references.
- A scripted play check ran in a scratch copy of the project (Unity 6000.0.85f2) and passed:
  - 12 traffic cars; hitting one cut the speed from 29.5 to 13.7.
  - The style multiplier reached x3.
  - At five stars the interceptor arrived, and hits lowered its HP.
  - A spike strip cost one life.
  - The game-over screen showed the XP gain.
  - The daily FiveStars rule started the run at 5 stars.
  - The Turbo's shockwave charged after 40 s.
- Fixed during QA:
  - The interceptor's "hit" popup repeated while it was in its short protected period.
  - Night was too dark to see the car; headlight beams were added.
- Screenshots: `docs/media/menu-ranks-daily.png`, `docs/media/rain-boss.png`.
- Not checked yet: balance on a real phone.
