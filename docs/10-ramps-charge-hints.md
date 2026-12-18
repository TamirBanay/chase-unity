# Feature: ramps, the charged ram, and first-time hints

Tamir asked for a way past a roadblock that takes an action, not a free pass, and chose two of four ideas:
ramps (3) and a charged ram (4). He also asked that the game explain them, and the rules for hits.

## 📋 Rules
| Feature | Rule | Tuning |
|---|---|---|
| Ramp or gap | Every roadblock has a way through. 60 % get a yellow ramp (the first of a run always does); the rest are two cars at the road's edges (3.4 m each side of the centre line) with a gap in the middle to thread. A ramp roadblock gets a yellow ramp 10 m before the junction. Hit it at 19 or faster, within 25° of the road, and the car jumps for 0.95 s (3.2 m high). In the air nothing hits it, and landing pays 15 coins and a style move. Slower or at an angle, and you roll over it into the block. | `Core/Jump.cs`, `Cfg.RampChance` |
| Charged ram | Hold both sides of the screen (Space on a keyboard). The car brakes to 45 % of its top speed and doesn't steer while an orange meter fills in 1.1 s. Let go when it reads LET GO! and the car bursts for 0.8 s at 170 % speed, wrecking anything it touches: police, SWAT, roadblocks, traffic; the interceptor loses a hit point. Letting go early wastes the charge. After a burst it recharges for 5 s. | `Core/Charge.cs`, `Cfg.ChargeSlow`, `Cfg.BurstSpeed` |
| Hints | A card at the bottom, once per player, the first time they meet: a roadblock (with a ramp or a gap), a missed ramp, SWAT, a hit from the side or rear, the ram power-up, or a charge let go too early. It stays 6 s and waits while the tutorial card is up. | `GameManager.Hint`, `SaveData.hintsSeen` |
| Tutorial | The police step now says: head-on wrecks police; side or rear hits cost a life and coins; hold both sides and let go to smash. | `Loc tutText_Police` |

The risk in the charge is the braking: the police behind you catch up while you charge.
The ramp needs a straight, fast line, which is hard with police on your tail.

## 🧪 QA
- Unit tests: charge fill, burst, early release, recharge, reset; jump speed and angle, the arc, and that a minimum-speed jump clears a roadblock. 78 tests pass.
- Scripted play check in a scratch copy of the project (Unity 6000.0.85f2):
  - Ramp at speed 25: the car jumped and landed 18 m past the roadblock with no damage; the block was untouched.
  - Ramp at speed 10: no jump.
  - Holding Space for 1.4 s filled the meter and braked the car; letting go started a 0.8 s burst.
  - SWAT head-on without a burst: 2 lives lost. With a burst: SWAT wrecked, no damage.
  - The roadblock + ramp hint card showed once.
- Screenshot: `docs/media/charge.png` (the meter reads LET GO!, a ramp before the roadblock ahead).
- Not checked yet: a burst into a roadblock by touch on a real phone, and how the jump feels.

## Faster police and drivable pavement (tester feedback on 0.2.2)

- The warm-up made the start too empty (two minutes with barely a police car, so no roadblock or ramp).
  Now: first police car after 3 s, two allowed from the start, warm-up 45 s (was 120), police at 85% speed
  at the start (was 75%), the wanted level climbs at 70% of its pace (was 40%). Core/Ramp.cs.
- Roadblocks come from 2 stars (was 3), and the first roadblock of every run always has a ramp.
- Pavement: the player can drive on the pavement and in parks at 80% of top speed (Cfg.PavementSpeed),
  with a small bump and camera shake going up the kerb. Walls are now the building's real footprint
  (CityBuilder.RecordFootprint, from its renderers, never past the block), so the wide pavement beside a
  narrow building is open ground. Police still keep to the road (CityGrid.Collide with kerb: true).
- Play check: first police after 3.0 s, 2 police at 12 s; driving at a block side the car stopped at the
  building wall, 2.4 m further in than before; on the pavement the speed settled at 23.6 (80% of 29.5).

## More police (tester feedback: reaching 4 stars was slow but never hard)

A scripted 100 s drive counted the police and why they disappeared. Most were wrecked by traffic (18) and by
walls (15) on their own, so at 4 stars only 4 or 5 were chasing out of a cap of 14.

- Police that hit a civilian car shove it aside and slow to 35 % instead of crashing (`Cfg.CopTrafficSlowdown`).
- Police brake into each junction when following the roads, aim straight at you only when close on the same
  road, and crash only on a near head-on wall hit (`Cars/PoliceCar.cs`); `Cfg.CopCrashSpeed` 15 -> 17.
- One more police car allowed every 4 s of pressure (was 5); half of the warm-up's time counts toward it.
- Police spawn 45-62 m away (was 52-70) and gain 8 % top speed per star (was 6 %).
- A star is lost after 8 s clear (was 5), 6 s in the sedan (was 3.5).
- Same drive after the change: 10-11 police chasing at 4 stars, on average 1.5 within 30 m (was 0.4-0.85).

## A way through every roadblock

- Tester feedback: every roadblock needs a ramp or a gap. Roadblocks without a ramp now have two cars with a
  gap in the middle (`Cfg.RoadblockGapOffset`), and their own hint card ("ROADBLOCK WITH A GAP").
- Play check: through the gap on the centre line and 0.8 m off it, no damage and no car touched; 2.6 m off,
  the car hits the roadblock. Over 200 roadblocks, 110 had a ramp and 90 a gap.

## Smoke screen and the longer tutorial

| What | How it works | Where |
|---|---|---|
| Smoke screen | When 4 or more police are within 25 m, a SMOKE button pulses at the bottom right (E on a keyboard). Tapping it lays smoke behind the car for 3 s. A police car in the smoke loses you for 2 s: it slows to 55 % and drives straight on, so smoke before a junction plus a turn shakes them off. It wrecks nothing and doesn't lower the wanted level. 20 s to recharge. A tap on the button doesn't steer. | `Core/Smoke.cs`, `World/SmokeTrail.cs`, `PoliceCar.confused` |
| Tutorial | Version 4, so testers see it once more. After the deposit: a card on hits (head-on wrecks police; side or rear costs a life and coins), step 4/4 "SMASH" (hold both sides, let go when full; moves on after a burst or 15 s), then a "WAYS OUT" card (ramp or gap, pavement, smoke). | `Core/Tutorial.cs` |

Play check: the tutorial went deposit -> hits card -> step 4 -> (Space held 1.4 s and released) -> ways-out
card -> done, and saved version 4. Five police right behind: the button showed, a press started the smoke, up
to 3 of the 5 police were lost in it at once, then the button stayed hidden while recharging.
