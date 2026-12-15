# 05 – Plan (Sprint 1)

Branch: `sprint-1`, opened as one PR at the end. One commit per task.
Status values: `todo` · `doing` · `done` · `blocked`.

## Coding standards
- C#: 4 spaces, PascalCase types and methods, camelCase locals, and `Cfg` for every tunable number. Files use namespace `Chase`.
- No new MonoBehaviours where a static or plain class will do. Everything is still built from code; there is no scene wiring.
- Third-party code sits behind `CHASE_ADMOB` or `CHASE_IAP`; the project must compile without either one.
- Logic that can be pure C# (no `UnityEngine`) gets a unit test in `Tests/`.
- Every task is checked on the iPhone before it's marked `done` (and on Android once T6 lands).

## Tasks

| # | Task | Owner | Files | Definition of done | Status |
|---|---|---|---|---|---|
| T1 | Ad pacing rule and unit tests | ⚙️ Backend + 🧪 QA | `Core/AdPacing.cs`, `Tests/` | Rule from 03-ux.md; tests pass in CI | done |
| T2 | `ModelLibrary` + Kenney Car Kit for player, police, bike, SWAT | 🖥️ Frontend | `World/ModelLibrary.cs`, `Cars/CarModel.cs`, `Resources/Models/Cars` | Models in game; box fallback if missing; 60 fps on iPhone | done |
| T3 | Turning 3D car previews in garage cards | 🖥️ Frontend | `UI/UIManager.cs`, `UI/CarPreview.cs` | Each card shows its model; no frame drop in menu | done |
| T4 | Kenney City Kit buildings, roads, props | 🖥️ Frontend | `World/CityBuilder.cs`, `Resources/Models/City` | City uses models; collisions unchanged; car never hidden | done |
| T5 | Juice: sparks, camera punch, nitro speed lines, screen fades | 🖥️ Frontend | `World/Effects.cs`, `World/CameraFollow.cs`, `UI/UIManager.cs` | Visible on device; no garbage spikes | done |
| T6 | Android target: settings, vibration fallback, `.apk` build | 🚀 DevOps | `Services/Haptics.cs`, `Editor/AndroidBuildSettings.cs` | `.apk` installs and plays in landscape | done: APK runs on Android 15 emulator, test ads checked |
| T7 | `AdMobAds` behind `CHASE_ADMOB`, test IDs, interstitial and rewarded | ⚙️ Backend | `Services/AdMobAds.cs`, `Services/AdConfig.cs`, `Services/AdsService.cs` | Test ads show on iPhone; game carries on when an ad fails | done: test ads checked on iPhone |
| T8 | Game-over and menu UI for ads: Continue only when ready, Get ready countdown, Remove ads, Restore, Privacy | 🖥️ Frontend | `UI/UIManager.cs`, `GameManager.cs`, `Core/SaveData.cs` | Matches 03-ux.md wireframe | done |
| T9 | Privacy policy page and store texts | 📋 PM + 🚀 DevOps | `docs/privacy.md`, `docs/store/*.md` | Page published on GitHub Pages (after Tamir's yes) | done: https://tamirbanay.github.io/chase-unity/privacy (Pages serves sprint-1 /docs; switch to main after merge) |
| T10 | Screenshots, gameplay GIF, README update | 🧪 QA + 🚀 DevOps | `docs/media/`, `README.md` | README shows GIF and 3 screenshots | done |
| T11 | *(Could)* `UnityShop` Remove ads purchase behind `CHASE_IAP` | ⚙️ Backend | `Services/ShopService.cs` | Buy and Restore work in Unity's fake store | todo |

## Order and dependencies
```
T1 ──► T7 ──► T8 ──► T11
T2 ──► T3
T2 ──► T4 ──► T5 ──► T10
T6 (as soon as Tamir installs Android Build Support)
T9 (any time)
```

## Decisions needed from Tamir during the build
- Before T2 and T4: OK to download the Kenney packs (CC0, from kenney.nl).
- Before T7: OK to download the Google Mobile Ads Unity plugin (official GitHub release).
- Before T9: OK to turn on GitHub Pages for the repository.
- For T6: install Android Build Support in Unity Hub.
