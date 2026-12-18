# 11 - Remove ads (in-app purchase)

## Business model
- The game stays free to download, with ads (AdMob): an interstitial between runs (never in the first 2 runs of a
  session, then at most every 3rd run) and an optional rewarded ad to continue after being busted.
- One in-app purchase: **Remove ads**, a one-time (non-consumable) product, suggested price about ₪9.90 / $2.99.
  It removes the interstitials for good. The rewarded "continue" ad stays, because the player chooses it.
- No subscription and no sign-up: the purchase lives on the player's Google account.
- Later, with more players: coin packs or special cars (needs something worth spending on first).

## Optional rewarded ads on the game-over screen
- **CONTINUE · watch ad**: up to 2 per run (`AdRewards.MaxContinues`); the second is labelled LAST CONTINUE.
  Same revive as before: 1 heart, a short shield, nearby cops cleared.
- **x2 COINS · watch ad**: once per run, for a run that earned coins; adds the run's coins again
  ("+N coins from the ad" under the stats).
- Both side by side; one alone sits in the middle. They stay after Remove ads, because the player chooses them.
- We decided against forcing an ad to keep playing (a lives/energy gate): it drives players away in a short-run
  arcade game and would break the Remove ads promise.
- `Core/AdRewards.cs`, unit-tested in `AdRewardsTests`.
- Play check (editor, fake ads): both buttons after the first bust; x2 added 40 coins (9089 -> 9129) and hid its button;
  first continue -> playing; next bust shows LAST CONTINUE; second continue -> playing; a third is refused.

## How it works
- `Core/RemoveAds.cs` (pure C#, unit-tested in `RemoveAdsTests`): the product id `remove_ads`, ownership check,
  buy-button label, and `RemoveAdsOffer` (offer at most once per session, never to owners, only when the store is ready).
- `Services/PurchasesService.cs`: `IPurchasesService`, plus `FakePurchases` (editor: buying succeeds at once) and
  `NoPurchases` (iOS for now: buttons hidden).
- `Services/GooglePlayPurchases.cs` (Android devices only): Unity IAP 5.6.2 `PurchasingController`.
  On connect it fetches the product and then the account's purchases, so Remove ads comes back by itself after a
  reinstall or on a new phone. The purchase is granted (saved as `SaveData.noAds`) before it is confirmed.
- **Restore purchases** fetches the account's purchases again and shows a short note under the store buttons.
- UI: REMOVE ADS (with the local price) and RESTORE PURCHASES under DRIVE in the menu, shown only when the store can
  sell. After an interstitial, once per session, a "NO MORE ADS?" card offers it before the next run ("Not now" goes on).

## Setup in Play Console (owner)
1. Set up a payments (merchant) profile: Play Console > Settings > Payments profile. Needs bank details.
2. Upload a build that includes billing (0.2.4 or later) to a testing track.
3. Monetize > Products > In-app products > Create: product id `remove_ads`, name "Remove ads", price, Activate.
4. Add testers to License testing (Settings > License testing) so they can buy without being charged.

## Play check (editor, fake store)
- Menu shows REMOVE ADS ₪9.90 and RESTORE PURCHASES under DRIVE.
- After an interstitial the offer card shows; buying sets `noAds`, closes the card and starts the run.
- A second interstitial in the same session shows no offer. After buying, the menu hides REMOVE ADS;
  Restore shows "Purchases restored".
- Android bundle 0.2.4 builds, is signed, and its manifest has `com.android.vending.BILLING`.

## Later: iOS (backlog)
- Needs an Apple Developer Program account ($99/year).
- Create the `remove_ads` non-consumable in App Store Connect and add the In-App Purchase capability.
- Add an iOS store (`UnityIAPServices.GetDefaultStore()` already returns the App Store there) and use it instead of
  `NoPurchases` on iOS. Apple requires the RESTORE PURCHASES button, which is already in the menu.
- Build the iOS store version with real ads (`CHASE_REAL_ADS`), as on Android.
