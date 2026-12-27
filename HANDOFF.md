# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file from first to last line. Verify the live repository, branch, HEAD, workflows and Releases only after that. Never rely on summaries or old chat state.

## Current versions and release state
- Stable latest: **1.1.0**, Android `versionCode=2`, source `717cdf6e51b1cbb535e15d6574099236e446b04e`. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0
- Older test prereleases remain available: `v1.1.1-rc.1` (1.1.1 / code 3) and `v1.1.2-rc.3` (1.1.2 / code 4). Do not alter either release or asset.
- Latest published test prerelease before this build: **`v1.1.2-rc.4`**, app version `1.1.2`, Android `versionCode=5`.
- Next test target being prepared: **`v1.1.2-rc.5`**, app version `1.1.2`, Android `versionCode=6`. This is a separate prerelease to let RC4's new manual RC updater check a higher version code. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.4
- APK: `Snapmaker-U1-Monitor-IC-Android-1.1.2.apk`; 21,877,474 bytes; SHA-256 `b24d22891ca355154ee0caa9bb71d4093a8981d9acea1a63b12f848a5274dbc7`. Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.2-rc.4/Snapmaker-U1-Monitor-IC-Android-1.1.2.apk
- RC4 tag and APK source commit: `882bce0559c1ee6e360d14a0336bfe24825ffaf8`. Package ID remains `com.companyname.snapmakeru1monitor`; signing certificate SHA-256 remains `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Build run `52184231125` completed successfully (all steps). It verified the ARM64 signed APK, app identity/version, manifest permissions, `debuggable=false`, signing certificate and Release asset size/digest.
- Source archive: `Snapmaker-U1-Monitor-IC-source-882bce0559c1ee6e360d14a0336bfe24825ffaf8.zip`; 3,109,019 bytes; SHA-256 `4a2c0ef34dda84d6c57d043dbf64384e48a32a0a974a015ecd7184789542ecb0`. Actions artifact page: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52184231125/artifacts/18006345988
- APK traceability artifact ID: `18006680466` (internal only; the user download is the Release asset above).
- Run `52184552040` also built and signed successfully but its Publisher step refused to reuse `v1.1.2-rc.4`, which was already published by run 26. This is intentional duplicate-release protection; it did not alter the Release or APK. Its source archive artifact ID is `18005772167`.
- App code remains on `feature/u1-camera-standard-android`; it has not been merged into `master`. Only README documentation was updated on `master` (latest docs commit `27d150a998f2ed45424b6ef8d5e4f0e7872fe51b`). The feature-branch README links RC4 too.

## Build, signing and release procedure
- .NET MAUI/C#, `net10.0-android`; Release ARM64 only, `dotnet publish`, `RuntimeIdentifier=android-arm64`, APK format.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose secrets.
- Keep the existing signing identity: normalized SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Verify signature, package/version, SHA-256, merged permissions, `debuggable=false`, and no AccessibilityService.
- Publish the verified APK directly from the same build job using `GH_TOKEN: ${{ github.token }}` and `gh release create`; compare Release asset name, size and digest. Actions Artifacts are internal traceability only, never the user download location. Never use `--clobber`.
- Publisher checks Release/tag existence using GitHub REST HTTP status codes. HTTP 200 means exists; HTTP 404 means absent; any other status fails closed. Do not use a native `gh api` command as a PowerShell truthy/falsy condition.
- Never overwrite/delete any Release, tag, signed APK, source archive or stable asset. A source ZIP and SHA-256 are created for every source commit.

## Active guardrails
- Standard Android only. Do not touch LG G2 or Spool Loader source, assets or workflows.
- Camera snapshot interval 1500 ms while expanded/foreground; WebSocket `camera.start_monitor` heartbeat every 10 s; printer status polling remains independent at 3 s.
- Camera uses two Image buffers; discard invalid/incomplete JPEGs and retain last valid frame.
- Preserve chamber-light G-code, panel persistence/lifecycle stop-resume, Device Admin force-lock and strong-auth warning, notifications, and `TimeSpan.TotalHours` / date-aware ETA.
- Screen timer starts after print end and when the app first observes any non-printing/idle state after startup. After 15 minutes, stop camera snapshot + heartbeat loops, clear `WindowManagerFlags.KeepScreenOn` on Android UI thread, then call `LockNow()` only after confirming Device Admin is active. If inactive, show a clear prompt; Settings has `Enable Screen Auto-Lock (Device Admin)`.
- Camera monitoring stops immediately at the 15-minute post-print deadline and whenever Android pauses the Activity / locks the display.
- No phone CAMERA, location, storage or media permissions. Expected permissions include INTERNET, ACCESS_NETWORK_STATE, WAKE_LOCK and POST_NOTIFICATIONS.
- Manual update check is only in Settings. **Check version** is stable-only. **Check test version (RC)** is a separate, explicitly manual path that includes prereleases. Both validate APK size, SHA-256, package identity and version before offering the official download. Never check automatically at startup or in background.

## Next tasks — physical update verification
- Older installed builds (RC1/RC3 and stable 1.1.0) do not contain the new **Check test version (RC)** action; their existing **Check version** checks stable releases only. Install RC4 manually over the current app without uninstalling (versionCode 5, same package ID and signing certificate).
- After RC5 is published, open Settings in RC4 and choose **Check test version (RC)**. Confirm it finds `v1.1.2-rc.5`, reports available version `1.1.2 (6)`, validates APK size/SHA/package/version and opens the official GitHub download. The regular **Check version** must continue to ignore prereleases.
- Download/install RC5 using Android's normal update installer. Confirm the update is in-place and printer settings remain present.
- Then test screen retention while printing, 15-minute idle timer, Device Admin activation/auto-lock, camera stop/resume at deadline/unlock, camera layout/flicker, chamber light, stable-only version check and all prior U1 behavior.
- Stable `v1.1.2` must not be published until required real-U1 physical verification passes. Preserve every previous Release and asset.


## 2026-12-28 — RC5 updater validation target prepared
- RC5 is a deliberate follow-up test package because earlier installed versions cannot see prereleases with their original stable-only updater. RC4 is installed manually first; RC4's **Check test version (RC)** then checks the higher-code RC5.
- Prepared app version `1.1.2` / Android versionCode `6`, tag `v1.1.2-rc.5`; RC4 remains unchanged.
- RC5 must be a TEST prerelease only. Do not publish stable `v1.1.2` until real-U1 verification is complete.
