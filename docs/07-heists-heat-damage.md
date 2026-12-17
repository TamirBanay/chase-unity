# Feature: heists, heat and car damage

Goal: give every run a purpose and real choices, instead of only "survive as long as you can".
Approved by Tamir: ideas 1–3 (heists, wanted level you can raise and lose, car damage with repairs).

## 👔 CEO: why and how we measure it
- Today the player only reacts. After this, they pick goals and take risks for a reward.
- Success: average run length and runs per session go up in the closed test. Testers mention heists in feedback.
- Out of scope: new maps or districts, bosses, a daily challenge, and new cars.

## 📋 PM: stories and acceptance criteria

**H1: Heist.** As a player, I want a target to rob, so that each run has a goal.
- A gold beam marks a heist target 90–140 m away. A gold arrow at the screen edge points to it while it is off screen.
- Driving through the target grabs the loot. The loot is worth `30 + 10 × stars` coins at that moment, and the wanted level goes up by one star.
- A green drop-off point then appears 140–200 m away. Delivering the loot adds its coins to the run and pays a mission.
- Being busted while carrying loses the loot. A revived run keeps carrying it.
- While carrying, heat rises twice as fast.
- After a delivery, the next target appears 4 s later. A target the player has driven far away from (more than 220 m) moves closer.

**H2: Heat (wanted level you can lose).** As a player, I want to shake the police off, so that skill lowers the pressure.
- Heat grows with time exactly as the stars do today (one star every 20 s), and a heist adds a star.
- The number of police, how often they spawn, bikes, SWAT, roadblocks and the helicopter all follow heat instead of the clock.
- Escape: if no moving police car is within 40 m and the helicopter does not see you, an escape bar fills over 5 s. When it is full, you lose one star, and police more than 45 m away give up. If a cop comes within 40 m, the bar drains.
- You never go below one star.

**H3: Car damage and repair.** As a player, I want hits to matter but be fixable, so that I decide between risk and repair.
- Each lost life makes the car slower (down to 85 % top speed) and steer less well (down to 80 %).
- A blue workshop is on the map 60–110 m away. A blue arrow points to it only while the car is damaged.
- Driving through it with a damaged car repairs one life for 25 run coins. Without enough coins, it shows how many more you need.

New mission: "Deliver N heists" (1 / 2 / 4).

## 🎨 UX
- A HUD pill under the wanted bar shows the current goal: `HEIST · 120m`, `DELIVER 80 · 150m`.
- A thin bar under the stars fills while you are escaping, and a popup says `LOST THEM!`.
- Popups: `LOOT +80`, `HEIST DONE +80`, `REPAIRED -25`.
- Goal arrows are larger than the police arrows and coloured by goal: gold for the heist, green for the drop-off, blue for the workshop.

## 🏗️ CTO: design
- `Core/Heat.cs` is pure C# with no Unity types. It holds heat, stars, the escape meter and "pressure seconds", and has unit tests.
- `World/Objectives.cs` is a MonoBehaviour like `PowerUps`. It holds the heist state machine and the workshop markers and reports events to `GameManager`.
- `GameManager` uses `heat.PressureSeconds` wherever it used `elapsed` for difficulty. Survival time is still `elapsed`.
- `PlayerCar` scales speed and turning by health. `UIManager` gets the goal pill, the escape bar and goal arrows.
- No new dependencies and no save-format changes, apart from the new mission kind (an index, safe for old saves).

## 🔒 Security
- No new data, permissions or network access. Nothing to flag.

## 🧭 Tech lead: tasks

| # | Task | Files | Done when | Status |
|---|---|---|---|---|
| F1 | Heat logic and unit tests | `Core/Heat.cs`, `Tests/` | Tests pass | done |
| F2 | Difficulty follows heat; helicopter comes and goes with stars | `GameManager.cs` | Same feel as today when the player neither robs nor escapes | done |
| F3 | Heist and workshop markers and state | `World/Objectives.cs`, `GameManager.cs` | Grab, deliver, lose on bust | done |
| F4 | Car damage slows the car; repair | `Cars/PlayerCar.cs`, `GameManager.cs` | Visible in the editor | done |
| F5 | HUD: goal pill, escape bar, goal arrows; texts; mission | `UI/UIManager.cs`, `Core/Loc.cs`, `Core/Missions.cs` | Readable on a phone screen | done |
| F6 | QA: unit tests, compile, editor play check | — | All pass; screenshots | done |

## QA results
- Unit tests: 23 pass (10 new for `Heat`).
- Unity 6000.0.85f2 compiles with no errors.
- A scripted editor run (driving the car to each beam) checked:
  - grab: loot 40, one star up
  - deliver: +40 coins
  - repair: one life back for 25 coins
  - 5 s clear of the police: one star down
  - screenshot: `docs/media/heist.png`
- Not yet checked: feel and balance on a real phone. That needs a playtest by Tamir or the testers.
