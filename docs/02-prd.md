# 02 – Product requirements (Sprint 1: look and store readiness)

Short sprint, about 1–2 working days. Scope is cut to what proves "this can ship".

## User stories

### A. Graphics and feel
**A1 – Real cars.** As a player, I want cars that look like cars, so the game feels finished.
- The player car, police car, bike, and SWAT truck use low-poly models from a free CC0 pack (Kenney Car Kit).
- Each garage car shows its own model and color.
- Frame rate stays at 60 fps on iPhone 17.

**A2 – A real city.** As a player, I want streets and buildings with detail.
- Buildings, roads, and props come from a CC0 city pack (Kenney City Kit), placed by the existing grid code.
- Collisions don't change: you still can't drive through buildings, and the car is never hidden behind one.

**A3 – Juice.** As a player, I want crashes and pickups to feel punchy.
- Bigger crash bursts and sparks, a short camera punch on crashes, and a speed-lines effect during nitro.
- Menu screens fade in and out instead of popping.

### B. Store readiness
**B1 – Android build.** As an Android player, I can install and play the game.
- The project builds an `.aab` and an `.apk`; it runs in landscape with the same controls.
- Haptics fall back to Android vibration.

**B2 – Real ads (test mode).** As Tamir, I earn from ads.
- Google AdMob replaces `FakeAds` behind `IAdsService`. Only Google's official test ad IDs are used until Tamir creates his own AdMob account.
- A rewarded ad grants the continue only when the ad completes.
- An interstitial shows between runs, at most once every 3 runs and never in the first 2.
- If an ad fails to load, the game carries on: the continue button hides and there is no blocking screen.

**B3 – Remove ads purchase.** As a player, I can pay once to remove interstitials.
- Unity IAP non-consumable `remove_ads`, plus a Restore button (required on iOS).
- Works in Unity's fake store / sandbox; a real price needs store accounts.

**B4 – Store assets and policy.**
- A privacy policy page (GitHub Pages, free), linked from the menu.
- 5 landscape screenshots and a short gameplay GIF, plus short and long store descriptions in `docs/store/`.
- The README shows the GIF and screenshots.

## MVP backlog (MoSCoW)

| Priority | Item |
|---|---|
| **Must** | A1 Real cars · B1 Android build · B2 Ads (test mode) · B4 Privacy policy and store text |
| **Should** | A2 Real city · A3 Juice · B4 Screenshots and GIF in README |
| **Could** | B3 Remove ads purchase |
| **Won't (this sprint)** | Live store submission · Coin packs · New modes · Leaderboards |

## Needs from Tamir
- **Downloads:** OK to download the free CC0 Kenney packs and the Google Mobile Ads Unity plugin, both from their official sites.
- **Android setup:** Android Build Support must be installed in Unity Hub (if it isn't already).
- **Store accounts:** creating AdMob, Apple Developer, or Google Play accounts is Tamir's job, later. The team never creates accounts.
