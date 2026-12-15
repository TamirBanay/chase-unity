# 04 – Architecture (Sprint 1)

## Stack (unchanged, plus three packages)
| Layer | Choice | Why |
|---|---|---|
| Engine | Unity 6 (6000.0 LTS), URP | Already in use. One codebase for iOS and Android. |
| Models | Kenney Car Kit and City Kit (CC0, FBX) | Free, low-poly, consistent style, no attribution required. |
| Ads | Google Mobile Ads Unity plugin (AdMob) | Free, the biggest network, has official test IDs, and works on both stores. |
| Purchases | Unity IAP (`com.unity.purchasing`) | Free; one API for App Store and Google Play. |
| Privacy page | GitHub Pages | Free static hosting from the same repository. |

**Cost:** $0. Store accounts (Apple $99 a year, Google $25 once) are Tamir's choice and come later.

## Architecture

```mermaid
flowchart TB
  GM[GameManager] --> UI[UIManager]
  GM --> Ads[IAdsService]
  GM --> Shop[IShopService]
  GM --> Save[SaveData]
  Ads --> AdMob[AdMobAds<br/>#if CHASE_ADMOB]
  Ads --> Fake[FakeAds<br/>editor fallback]
  Shop --> IAP[UnityShop<br/>#if CHASE_IAP]
  Shop --> NoShop[NullShop]
  GM --> Pacing[AdPacing<br/>pure C#, unit-tested]
  CarModel --> Lib[ModelLibrary]
  CityBuilder --> Lib
  Lib --> Res[(Resources/Models<br/>Kenney FBX)]
  Lib -.missing model.-> Boxes[Current box shapes]
  Haptics --> iOS[ChaseHaptics.mm]
  Haptics --> Android[Vibrator via AndroidJavaObject]
```

### Key decisions (ADRs)
1. **Third-party code sits behind compile defines.** `CHASE_ADMOB` and `CHASE_IAP` switch on the real services. Without them, the project still compiles and plays with `FakeAds` and `NullShop`. This keeps the editor and CI free of SDK setup, and the repository builds on any machine.
2. **Models load through `ModelLibrary` with a fallback.** If a model is missing, the current box shapes are built instead, so a missing asset never breaks the game. Collision stays grid math; model meshes have no colliders.
3. **Ad pacing is pure C#.** `AdPacing` decides when an interstitial is due. It has no Unity dependencies, so it can be unit-tested in Edit Mode.
4. **Ad unit IDs live in one file.** `AdConfig.cs` holds the Chase AdMob IDs. They are not secrets, but they stay in one place. Real ad units are used only when the build defines `CHASE_REAL_ADS` (the store builds); every other build uses Google's test units, so testing never clicks a real ad.

## Data model (SaveData additions)
| Field | Type | Use |
|---|---|---|
| `noAds` | bool | Set by the Remove ads purchase or Restore. |
| `runsThisSession` | int (not saved) | Interstitial pacing. |
| `runsSinceInterstitial` | int (not saved) | Interstitial pacing. |

## Interfaces
```csharp
public interface IAdsService {
    bool RewardedReady { get; }
    void ShowRewarded(Action<bool> done);   // true only if the ad completed
    void ShowInterstitial(Action done);
}
public interface IShopService {
    string RemoveAdsPrice { get; }          // "" until the store answers
    void BuyRemoveAds(Action<bool> done);
    void Restore(Action<bool> done);
}
```

## Platforms
- **iOS:** as today. AdMob adds `GADApplicationIdentifier` and SKAdNetwork IDs to Info.plist through a post-build step.
- **Android:** landscape, IL2CPP, ARM64, minimum API 24, `.aab` for the store and `.apk` for side-loading. Haptics use `Vibrator`.

## Risks (from Security)
- **Consent:** before live ads, the game needs Google's UMP consent form (GDPR) and the iOS App Tracking Transparency prompt. This sprint uses test mode only, which is noted as a release blocker in 06-release.
- **Purchase receipts:** client-side validation only (no backend). This is acceptable for a $1.99 non-consumable.
- **Third-party SDKs:** download only from the official sources (Google's GitHub releases and Unity Package Manager), at pinned versions.
- **Privacy policy:** it must name AdMob's data collection.
