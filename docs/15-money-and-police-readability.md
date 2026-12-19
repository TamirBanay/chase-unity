# 0.2.9: money moments and clearer police

Tester feedback (via Tamir, Dec 19 2026):

1. Stealing, and then depositing, should have a sound and show on screen that you got money, something "addictive".
2. Later in a run the police part is chaos: it isn't clear who you are, who is coming and from where.

## Stealing and depositing

| Moment | Sound | Screen | Feel |
| --- | --- | --- | --- |
| Steal (grab the loot) | `Sound.Steal`: a metal clack, a two-bell "ka-ching", a coin jingle and a low bag thump | Big "+45 STOLEN!" in gold, a light gold flash, 8 coins burst from the car into a new loot pill left of the coin counter | haptic medium, shake, small camera punch |
| Carrying | | The loot pill ("$ +45", gold on dark gold) stays and breathes until you deposit | |
| Deposit | `Sound.Deposit`: eight rising coin blips into a major chord with a bell on top | Big "+45 BANKED!" in green, a stronger gold flash, 14 coins pour from the loot pill into the coin counter, which then counts up with a tick per step, rising in pitch (`Sfx.CoinTick`) and the counter pulsing | haptic success, bigger camera punch, sparks |

The deposit is bigger than the steal on purpose: it's the pay-off. The count-up (`Core/CoinTicker.cs`, unit-tested)
takes about 0.8 s whatever the amount, waits until the first coin lands, and drops at once when coins are spent or lost.
Ordinary coin pickups count up silently.

## Clearer police

- **Who am I:** the player's car always has a soft white disc under it and a white "V" on the road in front of its nose
  (it gives way to a power's coloured ring, and hides in the air). "YOU" floats over the car for the first 3 s of a run
  and 2.5 s after a continue.
- **Who is coming and from where:** off-screen police are grouped by direction (`Core/ArrowGroups.cs`, unit-tested):
  police within 16° share one arrow with a count ("x3"), at most 5 arrows, nearest first. An arrow blinks white and grows
  for 1.6 s when one of its police cars has just arrived; SWAT vans and the interceptor make their arrow bigger.
- **Fewer cars appearing at once:** at the peak a new police car came every 0.25 s; now at most every 0.5 s
  (`Cfg.SpawnEveryMin`). How many police may chase you is unchanged, so the game stays as hard; they just arrive one by one.

## To check on a phone

- The steal and deposit sounds at normal volume, and that the ticks aren't too much on a big deposit.
- The loot pill doesn't cover anything between the wanted stars and the coins on a narrow phone.
- The white marker reads well by day, at night and in rain.
- Whether 0.5 s between new police feels too easy late in a run (one line in `GameConfig.cs` to change back).
