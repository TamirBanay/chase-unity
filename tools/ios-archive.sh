#!/bin/bash
# Archives the App Store build and uploads it to App Store Connect.
# Needs a paid Apple Developer membership and Xcode signed in to that account (Xcode > Settings > Accounts).
#   1. Unity: Chase > Build iOS for the App Store (real ads)    -> Builds-AppStore/
#   2. tools/ios-archive.sh <TEAM_ID>                            -> archive + upload
# TEAM_ID is the 10-character id on https://developer.apple.com/account (Membership details).
set -euo pipefail
TEAM="${1:?usage: tools/ios-archive.sh <TEAM_ID>}"
cd "$(dirname "$0")/../Builds-AppStore"
export LANG=en_US.UTF-8
OUT=../Builds-AppStore-out
rm -rf "$OUT"; mkdir -p "$OUT"
# every upload needs a new build number: minutes since 2026
BUILD=$(( ($(date -u +%s) - $(date -u -j -f %Y-%m-%d 2026-01-01 +%s)) / 60 ))

xcodebuild -workspace Unity-iPhone.xcworkspace -scheme Unity-iPhone -configuration Release \
  -destination 'generic/platform=iOS' -archivePath "$OUT/Chase.xcarchive" \
  DEVELOPMENT_TEAM="$TEAM" CODE_SIGN_STYLE=Automatic CURRENT_PROJECT_VERSION="$BUILD" \
  -allowProvisioningUpdates archive

cat > "$OUT/ExportOptions.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>method</key><string>app-store-connect</string>
  <key>destination</key><string>upload</string>
  <key>teamID</key><string>$TEAM</string>
  <key>signingStyle</key><string>automatic</string>
  <key>uploadSymbols</key><true/>
</dict></plist>
PLIST

xcodebuild -exportArchive -archivePath "$OUT/Chase.xcarchive" -exportOptionsPlist "$OUT/ExportOptions.plist" \
  -exportPath "$OUT" -allowProvisioningUpdates
echo "Uploaded build $BUILD. It shows in App Store Connect > TestFlight after processing (about 15 minutes)."
