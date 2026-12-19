# 0.2.8: improvements after the power bar

Suggested by a review of the game after 0.2.7 and built in one branch (`improvements`), one commit each.

| Change | Where | Why |
| --- | --- | --- |
| Menu overlap fixed, leftover charge code removed | `UI/UIManager.cs`, `Core/Charge.cs` | Missions box and message line overlapped; the hold-to-charge code was dead since SMASH moved to the bar. |
| "What's new" card for returning players | `Core/WhatsNew.cs`, `UI/UIManager.cs` | Testers who already finished the tutorial never learned about the power bar. Bump `WhatsNew.Version` with each release that changes how the game plays. |
| Run stats | `Core/RunStats.cs`, `SaveData.runLog` | The last 20 runs (time, coins, heists, deposits, cells, powers bought, what ended the run) are saved and logged as `[RunStats]`, so tuning is based on numbers. |
| Power cells instead of nitro and ram pick-ups | `World/PowerUps.cs`, `PowerBar.CellFill` | Nitro and ram did the same as BOOST and SMASH. A cell fills the bar by 15; magnets stay. |
| Smarter police | `Core/PoliceTactics.cs`, `Cars/PoliceCar.cs` | From one star every third police car heads for the junction two blocks ahead of you; from two stars every fourth comes along the parallel street. |
| Paints | `Core/Paints.cs`, garage | Five paints, 150 to 600 coins: something to spend coins on after the cars. Two taps to buy. |
| A stronger power per car | `Core/CarPerks.cs` | Same four buttons and prices for every car; one is stronger in each (sedan SMOKE 3 s, sport BOOST 5 s, van SMASH 4 s). The taxi's shockwave moved from every 40 s to its SMASH button (SHOCK), by Tamir's choice. Run stats record the car. |
| Daily leaderboard (not live yet) | `Services/LeaderboardService.cs` | Daily runs submit their score to an `ILeaderboard`. Today it is a no-op on devices and a logger in the editor. |

## Turning the leaderboard on (later, Tamir's steps first)

1. Play Console → Grow → Play Games Services → set up, create a leaderboard "Daily challenge" (higher is better, resets daily) and note its id.
2. App Store Connect (needs the Apple developer account) → Game Center → a leaderboard with the same meaning.
3. Then in code: add the Google Play Games plugin for Unity (a download, ask first), write a `PlayGamesLeaderboard : ILeaderboard`, pick it in `GameManager` on Android, and show a LEADERBOARD button in the daily-challenge card when `board.Ready`.

## To check with testers

- Is the bar still too fast or now too slow with cells on the road? Compare `[RunStats]` before and after.
- Do the interceptors feel fair? If they are too strong, raise `PoliceTactics.InterceptFromStars` or change the `n % 3` in `RoleFor`.
