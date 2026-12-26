# App Store listing (iPhone)

Copy these into App Store Connect. The character limits are Apple's.

## Name (30)

**Chase: Cop Escape**

Keep "Chase" in the name. If the name is taken in App Store Connect, try **Chase City: Cop Escape**.

## Subtitle (30)

**Make the police crash**

## Promotional text (170, can change any time)

Drive through an endless city, dodge every cop, and make them crash into each other. How long can you survive?

## Description (4000)

```
The cops are on your tail. You can't stop and you can't hide. All you can do is drive.

Chase is a car chase through an endless city at night, seen from right behind your car. Neon shop signs, wet streets, and sirens closing in. Your car speeds forward on its own: hold left or right to turn, weave through the streets, and trick the police into smashing into each other.

THE LONGER YOU LAST, THE HOTTER IT GETS
• More police join the chase as your wanted level climbs
• SWAT trucks, spike strips and roadblocks, with ramps to jump over them
• A helicopter follows you from above

ROB AND RUN
• Pull off heists, then get the loot to the drop-off
• Make cops crash for coins, and chain crashes for combo bonuses
• Fill the power bar and spend it: boost, smoke and more

BUILD YOUR RIDE
• Four cars to unlock, each with its own power
• Upgrade speed, handling and lives, and pick a paint
• Three new daily missions every day, with coin rewards

MADE FOR PHONES
• Simple controls: hold left, hold right
• A minimap shows the police, the heist and the repair shop
• Short runs, perfect for a quick break
• Plays offline

How long can you survive the chase?
```

## Keywords (100, comma-separated, no spaces)

```
police,cop,car,chase,escape,racing,driving,city,getaway,arcade,crash,pursuit,drift,offline,runner
```

## Category

- Primary: **Games → Racing**
- Secondary: **Games → Arcade**

## Age rating

Answer "Infrequent/Mild" for **Cartoon or Fantasy Violence** (cars crash and burst, no people hurt) and "None" for everything else. Expected rating: **9+**. Because the game shows ads, also answer **Yes** to "contains ads" (or the Advertising questions, depending on the form version).

## App Privacy ("nutrition label")

The game itself collects nothing. Google AdMob does. Declare:

| Data type | Collected by | Used for | Linked to the user | Used to track |
|---|---|---|---|---|
| Device ID (advertising identifier) | AdMob | Third-party advertising | No | Yes |
| Coarse location (from IP) | AdMob | Third-party advertising, analytics | No | No |
| Product interaction (ad views, taps) | AdMob | Third-party advertising, analytics | No | No |
| Crash data, performance data | AdMob | App functionality | No | No |
| Advertising data | AdMob | Third-party advertising | No | Yes |

Check this against Google's current guide before submitting: [Prepare for Apple's App Privacy details](https://developers.google.com/admob/ios/privacy/data-disclosure).

**Tracking and the ATT prompt.** The game doesn't show Apple's "Allow tracking?" prompt yet, so iOS never gives AdMob the advertising identifier, and AdMob serves non-personalized ads. Apple rejects apps that declare "Used to track: Yes" without the prompt. So for version 1, answer **Used to track: No** for every row, and drop the "Device ID" row if Google's guide says it is not collected without ATT. Adding the prompt later raises ad revenue; then switch these answers back.

## URLs

- Privacy policy: https://tamirbanay.github.io/chase-unity/privacy
- Support: https://github.com/TamirBanay/chase-unity/issues

## Screenshots and icon

Ready to upload, in [`app-store-art/`](app-store-art). They come from the iOS Simulator running the real game.

| App Store Connect slot | Files | Size |
|---|---|---|
| iPhone 6.9" display | `iphone-1.png` … `iphone-5.png` | 2736 × 1260 (iPhone Air) |
| iPad 13" display (the game also runs on iPad) | still to capture on the "iPad Pro 13-inch" simulator | 2752 × 2064 |
| App icon | `icon-1024.png`. The Xcode build already includes it; App Store Connect takes it from there. | 1024 × 1024, no transparency |

## Build and upload

1. Unity: **Chase → Build iOS for the App Store**. It writes a separate Xcode project to `Builds-AppStore/`, with real ad units once `StoreBuildsUseRealAds` in `Assets/Scripts/Editor/BuildScripts.cs` is true (test ads until then). In batch mode, run `Unity -batchmode -buildTarget iOS -projectPath . -executeMethod Chase.EditorTools.BuildScripts.IOSStore`. The `-buildTarget iOS` matters: without it the iOS post-build steps don't run.
2. Xcode → Settings → Accounts: sign in with the Apple account that has the paid membership.
3. Run `tools/ios-archive.sh <TEAM_ID>`. It archives with a fresh build number and uploads to App Store Connect. The Team ID is on developer.apple.com → Account → Membership details.
4. After about 15 minutes the build appears in App Store Connect under **TestFlight**. Install it on the iPhone through the TestFlight app. With real ads on, **never tap your own real ads**, or AdMob may suspend the account.

## App Store Connect checklist (first release)

1. **Apps → + → New App:** platform iOS, name "Chase: Cop Escape", primary language English, bundle ID `com.tamirbanay.chase`, SKU `chase-001`.
2. **App Information:** category (above), content rights: **Yes, it contains third-party content, and I have the rights to use it** (Kenney models under CC0, Russo One font under OFL; both allow commercial use).
3. **Pricing and Availability:** Free, all countries.
4. **App Privacy:** privacy policy URL and the data table above.
5. **Age rating:** the answers above. Also answer **Yes** to "advertising".
6. **Version 1.0:** screenshots, promotional text, description, keywords, support URL, then select the uploaded build.
7. **Export compliance:** already answered in the build (`ITSAppUsesNonExemptEncryption = NO`, only HTTPS).
8. **App Review notes:** "Ads appear between runs and as an optional rewarded continue. No login needed."
9. **Submit for Review.** The first review usually takes 1 to 3 days.
