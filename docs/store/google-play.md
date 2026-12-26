# Google Play listing (Android)

Copy these into the Play Console. The character limits are Google's.

## App name (30)

**Chase: Cop Escape**

## Short description (80)

**Dodge the police, make them crash, and survive the endless city chase.**

## Full description (4000)

Use the description from [app-store.md](app-store.md). It fits Play's limit and needs no changes.

## Category and tags

- Category: **Racing**
- Tags: Arcade, Car, Casual, Offline, Single player

## Content rating (IARC questionnaire)

- Violence: cartoon vehicles crash and burst, no people or blood → expected **Everyone 10+ / PEGI 7**
- Ads: **Yes**
- In-app purchases: **No** for now (switch to **Yes** when "Remove ads" ships)

## Target audience

Choose **13 and older** only (13–15, 16–17, 18+). Choosing younger ages puts the app under the Families policy, which limits the ads it may show.

## Data safety form

The game itself collects nothing. Declare what the Google Mobile Ads SDK collects:

| Data type | Collected | Shared | Purpose | Optional |
|---|---|---|---|---|
| Device or other IDs (Advertising ID) | Yes | Yes | Advertising or marketing, fraud prevention | No |
| Approximate location (from IP) | Yes | Yes | Advertising or marketing, analytics | No |
| App interactions (ad views, taps) | Yes | Yes | Advertising or marketing, analytics | No |
| Crash logs, diagnostics | Yes | Yes | Analytics | No |

- Data encrypted in transit: **Yes**
- Users can request deletion: **No** (the game has no account and keeps nothing on a server)

Check this against Google's current guide before submitting: [Prepare for Google Play's Data safety section](https://developers.google.com/admob/android/privacy/play-data-disclosure).

## URLs

- Privacy policy: https://tamirbanay.github.io/chase-unity/privacy
- Contact: an email address for the Play Console (required, shown publicly). Use one meant for apps rather than a personal one.

## Graphics

Ready to upload, in [`google-play-art/`](google-play-art):

| Play Console field | File | Size |
|---|---|---|
| App icon | `icon-512.png` | 512 × 512 |
| Feature graphic | `feature-graphic.jpg` | 1024 × 500 |
| Phone screenshots | `screenshot-1.jpg` … `screenshot-6.jpg` (five chase moments, then the menu) | 2160 × 1080 (2:1, Play's widest allowed) |
| Tablet screenshots, 7" and 10" (required) | `tablet-1.jpg` … `tablet-6.jpg` | 1920 × 1080 (must be 16:9) |

The screenshots are real frames of the game, taken by `Chase.EditorTools.LookShot.Run` with `CHASE_STORE=1` (add `CHASE_TABLET=1` for tablets). The feature graphic is the opening picture.

## Upload (signed app bundle)

1. Build: **Chase → Build Android AAB (Google Play)** (or `-executeMethod Chase.EditorTools.BuildScripts.AndroidBundle` in batch mode). It writes `Builds-Android/Chase.aab`, signed with the upload key, with a fresh version code. It shows Google's test ads until `StoreBuildsUseRealAds` in `Assets/Scripts/Editor/BuildScripts.cs` is set to true (do that when the game goes public).
2. The upload key lives outside the repo in `~/.chase-signing/` (`chase-upload.keystore` and `keystore.properties` with its passwords). **Back this folder up** (for example to a password manager or an encrypted drive). If it is lost, Google Play support can reset the upload key, but that takes days.
3. In Play Console, keep **Play App Signing** on (the default): Google holds the app signing key, and this key only proves the uploads are yours.
4. First release: **Testing → Closed testing**, add at least 12 testers, and keep it running 14 days before applying for production.
