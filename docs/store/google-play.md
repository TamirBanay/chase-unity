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

- Privacy policy: the published `docs/privacy.md` page (GitHub Pages)
- Contact: an email address for the Play Console (required, shown publicly). Use one meant for apps rather than a personal one.

## Graphics

- App icon: 512 × 512 PNG (from `Assets/Branding`)
- Feature graphic: 1024 × 500
- At least 2 phone screenshots (landscape works). `docs/media` has gameplay shots to start from.
