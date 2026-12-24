# Chase – Unity project

A landscape car-chase game for phones: you drive through an endless city, dodge police, make them crash into each other and collect coins.

The game is assembled from code: the city, the police, the coins, the menus, the sounds. The cars are by [Daniel Zhabotinsky](https://sketchfab.com/DanielZhabotinsky) (CC BY 4.0, changed), the surface textures come from [ambientCG](https://ambientcg.com) (CC0) and other city models from [Kenney](https://kenney.nl) (CC0); see [CREDITS.md](CREDITS.md). There is nothing to drag into the scene or wire up in the Inspector. Open the project, press Play, and drive.

![Gameplay](docs/media/gameplay.gif)

| Menu and garage | In the city | Running from the police |
|---|---|---|
| ![Menu and garage](docs/media/menu.png) | ![Driving through the city](docs/media/gameplay-1.png) | ![Police chase](docs/media/gameplay-2.png) |

## Setup (once, on the Mac)

1. Install **Unity Hub** and **Unity 6** (6000.0.85f2 or newer 6000.0 LTS). In the installer, tick these modules:
   - **iOS Build Support**
   - **Android Build Support** (with OpenJDK and the Android SDK and NDK)
2. Install **Xcode** from the App Store. You need it to build for iPhone.
3. Clone this repository, then in Unity Hub choose **Add → Add project from disk** and pick the `chase-unity` folder.
4. Open the scene `Assets/Scenes/SampleScene` and press **Play**.

Controls in the editor: arrow keys or A/D to steer, P or Esc to pause, Enter to start. On a phone, tap the left or right side of the screen.

> **If you see an error about `UnityEngine.InputSystem`:** open Window → Package Manager, install **Input System**, and accept the restart. New Unity 6 projects already include it.

## Game features

- An endless city that builds itself around the player
- Heists: drive through a gold beam to grab the loot, then deliver it to a green drop-off while the police close in
- A wanted level you can raise and lose: heists add a star, and staying clear of the police for 5 seconds drops one
- Police that grow with the wanted level, plus bikes, SWAT trucks, roadblocks, and a helicopter at four stars
- Car damage: every lost life makes the car slower and harder to steer, and a blue workshop repairs it for coins
- Traffic: ordinary cars in their lanes slow you down when you hit them, and police that hit them crash
- An ability and a stronger power-bar power for every car (gold dot on its button): the sedan loses stars faster and its SMOKE lasts longer; the sport car gets a nitro burst after a drift and a longer BOOST; the van rams police without damage and its SMASH lasts longer; the Turbo Taxi's SMASH button is SHOCK, a blast that wrecks every police car around it
- A style multiplier (up to x4) for close calls, drifting next to a cop, and threading between two
- At five stars, an armoured interceptor that takes three hits; from three stars, spike strips on the road ahead
- Weather for each run: clear, rain (slippery roads, police crash more easily), or night (headlights)
- Player ranks from XP, which unlock the garage cars and pay a bonus
- A daily challenge, the same for everyone on a given day, with its own rule and a reward
- Close calls, crash combos, and coins
- Fight back: drive your nose into a police car to wreck it for a bonus; a police car that hits your side or tail costs a life and coins
- A power bar (bottom centre) that fills only from coins (1.5 each), heists (8) and deposits (15) while the police are out, with a sound when it is full. Spend it on the power you choose; stronger ones cost more: BOOST 25, SMOKE 30 (lay smoke, then turn inside it), SMASH 40 (a burst through anything, roadblocks and SWAT too; it pulses when one is ahead), SHADOW 80 (5 s invisible: the police lose you and pass through you)
- Ways past a roadblock or a SWAT truck that take skill: ramps in front of some roadblocks (hit one straight and fast to jump the block), or SMASH from the power bar
- NEW RECORD: the moment a run passes your best time, a flash, a fanfare and "NEW RECORD!" (the best time shows under the clock, and pulses when you're close)
- First-time hint cards that explain roadblocks, ramps, SWAT and side hits the first time you meet them
- A gentle first 45 seconds of each chase: police come one at a time (from three up to seven) and the wanted level climbs more slowly
- Road pick-ups: a power cell (fills the power bar by 15) and a magnet (pulls coins in for a few seconds)
- A garage with four cars and upgrades for speed, handling, and armor
- Paints for the cars, bought with coins (two taps: the first shows the price); one paint is worn by every car
- Three daily missions with coin rewards, and a list of your top runs
- Arrows at the screen edge pointing at off-screen police
- Sound effects and music generated in code, and iPhone haptics
- A first-run tutorial in four short steps (drive, rob, deposit, the power bar) with no police until the first deposit, labels on the arrows during that run, and a Skip button; then a pause screen and a sound toggle
- Turning 3D car previews in the garage, crash sparks, camera punch, and nitro speed lines
- Google AdMob ads: an optional rewarded ad to continue a run, and an ad break at most every third run (none in the first two)
- Google's consent form where the law requires it, with a Privacy button in the menu

## Code layout

All scripts live in `Assets/Scripts`.

| File | What it does |
|---|---|
| `GameManager.cs` | The brain: game states, spawning police and coins, collisions, scoring, missions, and saving. Creates itself in any scene. |
| `Core/GameConfig.cs` | **Every number worth tuning**, and the list of garage cars. Start tweaking the game here. |
| `Core/SaveData.cs` | Saves coins, best time, top runs, owned cars, upgrades, missions, and settings on the device. |
| `Core/PowerBar.cs` | The power bar: how it fills, and the powers' prices and lengths. Unit-tested. |
| `Core/Charge.cs`, `Core/Jump.cs` | The smash burst and its path check (used by SMASH), and ramp jumps. Unit-tested. |
| `Core/Style.cs`, `Core/Ranks.cs`, `Core/Daily.cs` | The style multiplier, player ranks and XP, and the daily challenge. Unit-tested. |
| `Core/Heat.cs` | The wanted level: heat from time and heists, losing a star by escaping, and the pressure the police spawning follows. Unit-tested. |
| `Core/Tutorial.cs` | The first-run tutorial's steps: drive, rob, deposit, then the police warning. Unit-tested. Bump `Tutorial.Version` to show a changed tutorial once more to every player. |
| `Core/Missions.cs` | Picks three daily missions and tracks their progress. |
| `Core/Loc.cs` | All on-screen text in one place. |
| `Cars/PlayerCar.cs` | Driving: the car moves forward by itself and the player only steers. Also handles power-up timers. |
| `Cars/PoliceCar.cs` | Police AI: they drive from junction to junction, and charge straight at you when close or on the same road. |
| `Cars/Helicopter.cs` | The police helicopter that circles overhead with a searchlight. |
| `Cars/CarModel.cs` | Puts the Kenney car models on the player and police (with light bars), and builds bikes from simple shapes. |
| `World/CityGrid.cs` | The endless city as a grid, and collisions with buildings. |
| `World/CityBuilder.cs` | Builds and removes streets, buildings, parks and lamps around the player, a few cells per frame. |
| `World/ModelLibrary.cs` | Loads the Kenney models from `Resources/Models` and scales them to fit. |
| `World/Prims.cs` | Creates and reuses (pools) the simple shapes everything is made of. |
| `World/PowerUps.cs` | Places power-ups on the map and detects pickups. |
| `World/Traffic.cs` | Civilian cars that drive in their lane and turn at junctions. |
| `World/Spikes.cs` | Police spike strips across the road. |
| `World/Ramps.cs` | Ramps in front of some roadblocks. |
| `World/Weather.cs` | Clear, rain or night for each run: the light, the fog, and the grip. |
| `World/Objectives.cs` | The heist target, the drop-off, and the workshop: glowing beams you drive through. |
| `World/Effects.cs` | Skid marks, smoke, and fire. |
| `World/Debris.cs` | Crash explosions. |
| `World/Look.cs` | Lighting, shadows, anti-aliasing, and post-processing: the overall look. |
| `World/CameraFollow.cs` | Top-down camera that follows the player and shakes on crashes. |
| `UI/UIManager.cs` | Every screen: HUD, menu and garage, game over, ad, and pause. |
| `UI/CarPreview.cs` | The turning 3D cars on the garage cards. |
| `Services/Sfx.cs` | Sound effects, engine, siren, helicopter, and music, all generated in code. |
| `Services/Haptics.cs` | iPhone vibration feedback (native code in `Assets/Plugins/iOS/ChaseHaptics.mm`). |
| `Core/AdPacing.cs` | When an ad break is due (unit-tested in `Tests/Chase.Tests`). |
| `Core/CrashPay.cs` | What a police crash pays: full reward and combo (up to ×3) near the player, 1 coin far away. Unit-tested. |
| `Services/AdsService.cs` | Ad interface, and a simulated ad for the editor. |
| `Services/AdMobAds.cs`, `Services/AdConfig.cs` | Google AdMob ads and consent, and the AdMob ids (only the store builds can show real ads, and only once `StoreBuildsUseRealAds` in `Editor/BuildScripts.cs` is true; during the closed test it is false, so every build shows Google's test ads). |
| `Editor/AdMobSetup.cs` | **Chase → Enable AdMob**: writes the AdMob app ids and turns on the `CHASE_ADMOB` switch. |
| `Editor/AutoShot.cs`, `Editor/GifWriter.cs` | Plays the game unattended and saves screenshots and a gameplay GIF (used for this README). |
| `Editor/BrandingSetup.cs` | Applies the app icon and splash screen from `Assets/Branding`. |
| `Editor/LandscapeBuildSettings.cs`, `Editor/IosBuildFix.cs` | Keep the build landscape-only and patch the Xcode project so it builds cleanly. |

Collisions use grid math instead of Unity's physics engine. This keeps the behavior exactly like the original browser prototype and makes it easy to tune.

The font is [Russo One](https://fonts.google.com/specimen/Russo+One), under the SIL Open Font License (see `Assets/Resources/Fonts/RussoOne-OFL.txt`).

## Next steps

1. **Purchases:** Unity IAP for "Remove ads" (the game already skips ad breaks when `noAds` is saved).
2. **Store:** build with **Chase → Build Android AAB (Google Play)** or **Chase → Build iOS for the App Store**; only these builds can show real ads, once `StoreBuildsUseRealAds` in `Editor/BuildScripts.cs` is set to true (it is false until the game goes public). Listing texts are in `docs/store`, and the privacy policy is `docs/privacy.md`, published at https://tamirbanay.github.io/chase-unity/privacy.

## Tests

The ad pacing and crash reward rules have unit tests that run without Unity:

```bash
dotnet test Tests/Chase.Tests
```

GitHub Actions runs them on every push.

## Building for phones

- **Before the first iPhone build:** install CocoaPods (`brew install cocoapods`).
- **iPhone:** File → Build Profiles → iOS → Build into the `Builds` folder (choose **Append** when rebuilding). Open `Builds/Unity-iPhone.xcworkspace` (not the `.xcodeproj`, because the Google ads SDK comes in through CocoaPods) in Xcode, pick your Apple account under Signing, connect the iPhone, and press Run. After the first wired run, Xcode can also install over Wi‑Fi. You don't need a paid account to test on your own phone; publishing to the App Store or TestFlight needs the Apple Developer Program ($99 a year).
- **Android:** **Chase → Build Android APK (test)** builds `Builds-Android/Chase.apk` to install on a phone or emulator (`adb install -r Builds-Android/Chase.apk`). **Chase → Build Android AAB (Google Play)** builds the `.aab` for the Google Play Console ($25 once). Needs Android 7 (API 24) or newer.
- The game runs in landscape only; this is already set in Player Settings.
