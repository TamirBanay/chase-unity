# Feature: a gentler start, head-on hits and the ram power-up (0.2.2)

Feedback on 0.2.1 from Tamir: still too many police too fast, no time to learn the game, and no way to fight them, only to dodge. He approved all three changes ("start with everything").

## 📋 What each one does
| Change | Rule | Tuning |
|---|---|---|
| Gentle start | For the first 120 s of the chase (it counts from the first deposit on a tutorial run) the police are capped in a staircase: 1, then 2 at 30 s, 3 at 60 s, 4 at 90 s, whatever the heat. A new car comes at most every 6 s at first, the first one after 6 s, police start at 75 % speed, and the wanted level climbs by itself at 40 % of its normal speed, easing up to normal. The warm-up's own seconds don't count toward the number of police, so when it ends the normal rule starts from 5 police instead of jumping to the crowd it would have reached by then. The five-star daily skips all of this. | `Core/Ramp.cs` |
| Head-on | When a police car touches you and its centre is within 50° of straight ahead, it is wrecked and pays 10 coins plus the usual crash combo (5, 10, 15), times the style multiplier, with a gold flash and a big "HEAD-ON +N". You keep 70 % of your speed. SWAT vans and roadblocks still hurt head-on. | `Core/Bump.cs` |
| Side or rear | A police car that hits your side or tail still costs a life (two for a SWAT van) and now also 10 coins of the run (never coins already banked), with a red flash and a big "HIT FROM THE SIDE -10" or "HIT FROM BEHIND -10". No coins are lost during the 2 s grace after a hit. | `Core/Bump.cs` |
| Ram power-up | The shield is now the ram, in orange: for 6 s every police car you touch is wrecked and pays like a head-on ("RAMMED +N"), roadblocks and SWAT vans included; the interceptor loses a hit point; spikes and traffic don't slow you. The first pick-up of every run is a ram. | `Cfg.RamSeconds`, `World/PowerUps.cs` |

The tutorial's police step now says to ram them head-on and keep them off your sides, and `Tutorial.Version` is 3 so testers see the tutorial once more.

## 🧪 QA
- Unit tests for the staircase, the pressure that ignores the warm-up's own seconds, the slower heat, and the head-on, side and rear angles.
- Not yet played in Unity or on a phone: the angle (50°), the coin amounts and the warm-up length are first guesses to try out.
