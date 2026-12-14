# Chase – Unity project

A landscape car-chase game for phones: you drive through an endless city, dodge police, make them crash into each other and collect coins.

Everything is built from code: the city, the cars, the police, the coins, the menus, the sounds. There is nothing to drag into the scene or wire up in the Inspector. Open the project, press Play, and drive.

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
- Police that grow in number over time, plus bikes, SWAT trucks, roadblocks, and a helicopter after 60 seconds
- Close calls, crash combos, and coins
- Power-ups: nitro, shield, and magnet
- A garage with four cars and upgrades for speed, handling, and armor
- Three daily missions with coin rewards, and a list of your top runs
- Arrows at the screen edge pointing at off-screen police
- Sound effects and music generated in code, and iPhone haptics
- A first-run tutorial, a pause screen, and a sound toggle

## Code layout

All scripts live in `Assets/Scripts`.

| File | What it does |
|---|---|
| `GameManager.cs` | The brain: game states, spawning police and coins, collisions, scoring, missions, and saving. Creates itself in any scene. |
| `Core/GameConfig.cs` | **Every number worth tuning**, and the list of garage cars. Start tweaking the game here. |
| `Core/SaveData.cs` | Saves coins, best time, top runs, owned cars, upgrades, missions, and settings on the device. |
| `Core/Missions.cs` | Picks three daily missions and tracks their progress. |
| `Core/Loc.cs` | All on-screen text in one place. |
| `Cars/PlayerCar.cs` | Driving: the car moves forward by itself and the player only steers. Also handles power-up timers. |
| `Cars/PoliceCar.cs` | Police AI: they drive from junction to junction, and charge straight at you when close or on the same road. |
| `Cars/Helicopter.cs` | The police helicopter that circles overhead with a searchlight. |
| `Cars/CarModel.cs` | Builds cars, bikes, and SWAT trucks out of simple shapes. |
| `World/CityGrid.cs` | The endless city as a grid, and collisions with buildings. |
| `World/CityBuilder.cs` | Builds and removes streets around the player, a few cells per frame. |
| `World/Prims.cs` | Creates and reuses (pools) the simple shapes everything is made of. |
| `World/PowerUps.cs` | Places power-ups on the map and detects pickups. |
| `World/Effects.cs` | Skid marks, smoke, and fire. |
| `World/Debris.cs` | Crash explosions. |
| `World/Look.cs` | Lighting, shadows, anti-aliasing, and post-processing: the overall look. |
| `World/CameraFollow.cs` | Top-down camera that follows the player and shakes on crashes. |
| `UI/UIManager.cs` | Every screen: HUD, menu and garage, game over, ad, and pause. |
| `Services/Sfx.cs` | Sound effects, engine, siren, helicopter, and music, all generated in code. |
| `Services/Haptics.cs` | iPhone vibration feedback (native code in `Assets/Plugins/iOS/ChaseHaptics.mm`). |
| `Services/AdsService.cs` | Ad interface, with a simulated 3-second ad. |
| `Editor/BrandingSetup.cs` | Applies the app icon and splash screen from `Assets/Branding`. |
| `Editor/LandscapeBuildSettings.cs`, `Editor/IosBuildFix.cs` | Keep the build landscape-only and patch the Xcode project so it builds cleanly. |

Collisions use grid math instead of Unity's physics engine. This keeps the behavior exactly like the original browser prototype and makes it easy to tune.

The font is [Russo One](https://fonts.google.com/specimen/Russo+One), under the SIL Open Font License (see `Assets/Resources/Fonts/RussoOne-OFL.txt`).

## Next steps

1. **Real ads:** install **Unity LevelPlay** (or Google AdMob), write a class that implements `IAdsService`, and swap out `FakeAds` with one line in `GameManager`.
2. **Purchases:** Unity IAP for "Remove ads" and coin packs.
3. **Art:** replace the simple shapes in `CarModel.cs` and `CityBuilder.cs` with a low-poly city and car pack from the Unity Asset Store.

## Building for phones

- **iPhone:** File → Build Profiles → iOS → Build into the `Builds` folder (choose **Append** when rebuilding). Open `Builds/Unity-iPhone.xcodeproj` in Xcode, pick your Apple account under Signing, connect the iPhone, and press Run. After the first wired run, Xcode can also install over Wi‑Fi. You don't need a paid account to test on your own phone; publishing to the App Store or TestFlight needs the Apple Developer Program ($99 a year).
- **Android:** File → Build Profiles → Android → Build. You get an `.aab` file to upload to the Google Play Console ($25 once).
- The game runs in landscape only; this is already set in Player Settings.
