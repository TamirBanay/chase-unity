# Feature: smoke you can find, and a SMASH button for roadblocks (0.2.5)

Feedback on 0.2.4 from Tamir: he couldn't work out how to release smoke; smoke should be more available; and the smash was too slow to charge between seeing a roadblock and reaching it. He suggested a button like the smoke one that shows when there is a roadblock.

| Change | Rule | Tuning |
|---|---|---|
| Smoke | The SMOKE button is on screen whenever the police are out (not before the tutorial's first deposit). Light when ready, grey with "SMOKE 8" while recharging, and it pulses when 2 or more police are within 30 m. It works with any number of police around. Before: it showed only with 4 police within 25 m, and the recharge was 20 s. | `Core/Smoke.cs`: `CopsToSuggest` 2, `Range` 30, `CooldownSeconds` 12 |
| SMASH button | Bottom left, orange, pulsing: it shows while a roadblock (parked police) or a SWAT van is within 70 m and 30° of straight ahead. One tap starts a 2 s burst at once (long enough to reach the block). Grey with "SMASH 3" while recharging. | `Core/Charge.cs`: `ButtonBurstSeconds` 2, `SmashRange` 70, `SmashHalfAngle` 30 |
| Charged ram | Still there: hold both sides, but the meter fills in 0.45 s (was 1.1 s), and the recharge is 3 s (was 5 s). It shares the recharge with the button. | `Core/Charge.cs`: `FillSeconds`, `CooldownSeconds` |

The roadblock and SWAT hint cards now point to the SMASH button.

## 🧪 QA
- Unit tests for the smoke's readiness and recharge, the button burst, and the in-path check.
- Not yet played in Unity or on a phone.
