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

- **Who am I:** the player's car always has a lime "V" on the road in front of its nose (a lime disc under it was tried and dropped: Tamir didn't like it)
  (it hides in the air). A "YOU" label over the car was tried and dropped:
  Tamir didn't like it.
- **Who is coming and from where:** off-screen police are grouped by direction (`Core/ArrowGroups.cs`, unit-tested):
  police within 24° share one arrow (a count like "x3" next to it was tried and dropped: confusing), at most 5 arrows, nearest first. An arrow blinks white and grows
  for 1.6 s when one of its police cars has just arrived; SWAT vans and the interceptor make their arrow bigger.
- **Fewer cars appearing at once:** at the peak a new police car came every 0.25 s; now at most every 0.5 s
  (`Cfg.SpawnEveryMin`). How many police may chase you is unchanged, so the game stays as hard; they just arrive one by one.

## Less chaos on screen (advisor round, approved by Tamir)

The first pass fixed the screen edge, but up to 32 police could still swarm you. `Core/Pursuit.cs` (unit-tested):

- **Only a few press at once:** 4 police (5 from four stars) close in and go straight for you; the rest hold back,
  trailing about 34 units behind (outside the screen, shown by the arrows), and take a slot when a pressing car crashes
  or falls 48 units behind. Slots are sticky so cars don't flip. The interceptor always presses. How many police
  there are is unchanged.
- **The real threat is marked:** a pulsing red ring under the one or two pressing police that are within 15 units and
  closing in.
- **The camera pulls back with the wanted level:** +6% view per star above one (+24% at five), eased in slowly and reset
  at the start of each run.
- **The marker is lime, and visible:** it was white, like the police cars, and sat just under the road surface (the ground's
  top is at 0.05), so it never showed. It is lime now (no car, siren, power or coin uses it) and raised above the road.
- **Arrows stay readable:** police within 24° share an arrow (16° left the arrows for police behind you bunched up), and
  arrows behind you stay above the power bar and buttons instead of hiding under them.

## To check on a phone

- The steal and deposit sounds at normal volume, and that the ticks aren't too much on a big deposit.
- The loot pill doesn't cover anything between the wanted stars and the coins on a narrow phone.
- The lime marker reads well by day, at night and in rain.
- The red threat ring shows up as police close in (not caught on the simulator), and whether 4–5 pressing police is too
  easy late in a run (`Pursuit.Slots`).
- Whether 0.5 s between new police feels too easy late in a run (one line in `GameConfig.cs` to change back).
