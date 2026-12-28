# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file from first to last line. Verify the live repository, branch, HEAD, workflows and Releases only after that. Never rely on summaries or old chat state.

## Current versions and release state
- Latest confirmed stable at this update: **1.1.0**, Android `versionCode=2`, source `717cdf6e51b1cbb535e15d6574099236e446b04e`. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0. Older CI run `52190372346` (source `b76cd4c`) is still executing a 1.1.3 build; verify whether it creates `v1.1.3` before reporting stable status.
- Previous test prereleases remain available: `v1.1.1-rc.1` (1.1.1 / code 3), `v1.1.2-rc.3` (1.1.2 / code 4), and `v1.1.2-rc.4` (1.1.2 / code 5). Never alter their tags or APK assets.
- Latest test prerelease: **`v1.1.2-rc.5`**, app version `1.1.2`, Android `versionCode=6`. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.5
- RC5 APK: `Snapmaker-U1-Monitor-IC-Android-1.1.2.apk`; 21,877,474 bytes; SHA-256 `74ada22715eb16f92dab3d029f0547cbff002c6f2fbe2d28e68adc892125a0a9`. Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.2-rc.5/Snapmaker-U1-Monitor-IC-Android-1.1.2.apk
- RC5 tag and APK source commit: `fc10d2fd3da0347bdb8d3c36002a5bac3dd69968`. Package ID remains `com.companyname.snapmakeru1monitor`; signing certificate SHA-256 remains `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Build run `52185811998` completed successfully (all steps). It verified the ARM64 signed APK, app identity/version (`1.1.2` / code `6`), manifest permissions, `debuggable=false`, signing certificate and Release asset size/digest.
- RC5 source archive: `Snapmaker-U1-Monitor-IC-source-fc10d2fd3da0347bdb8d3c36002a5bac3dd69968.zip`; 3,091,385 bytes; SHA-256 `d7e0406e94521c8d0ea5f2dd0d3a11904edc850cc9a8f54cfd846b3390253808`. Actions artifact page: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52185811998/artifacts/18006552487
- APK traceability artifact ID: `18005314408` (internal only; the user download is the Release asset above).
- Run `52184552040` also built and signed successfully but its Publisher step refused to reuse `v1.1.2-rc.4`, which was already published by run 26. This is intentional duplicate-release protection; it did not alter the Release or APK. Its source archive artifact ID is `18005772167`.
- App code remains on `feature/u1-camera-standard-android`; it has not been merged into `master`. Only README documentation was updated on `master`; the default-branch README links RC5 as current TEST and RC4 as previous TEST. The feature-branch README is synchronized.
- Current Standard Android test candidate: **1.1.4 / Android versionCode 8**, latest wake-fix source commit `7c5a2d1f58e961599e37f64b532fb2b5c56ee9df`; intended test tag `v1.1.4-rc.1`. Do not publish stable `v1.1.4` until physical U1/phone verification passes. Older run `52191180411` uses the previous workflow snapshot; verify its outcome and never overwrite any tag/asset. The latest screen-wake CI uses an isolated concurrency group so it is not blocked by that stale run.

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
- Screen timer starts after print end and when the app first observes any non-printing/idle state after startup. At 15 minutes, stop camera snapshot + heartbeat loops and clear `WindowManagerFlags.KeepScreenOn` on the Android UI thread. A session latch keeps it disabled for the rest of that idle session, even after successful `LockNow()`; only a new `printing`/`paused` print session resets it. Without Device Admin, rely on Android's normal screen timeout. With Device Admin, call `LockNow()`; if Device Admin is enabled after the deadline, request the lock immediately when the app returns from Android Settings. Do not prompt for Device Admin at startup; Settings offers `Enable Device Admin Auto-Lock`.
- Camera monitoring stops immediately at the 15-minute post-print deadline and whenever Android pauses the Activity / locks the display.
- No phone CAMERA, location, storage or media permissions. Expected permissions include INTERNET, ACCESS_NETWORK_STATE, WAKE_LOCK and POST_NOTIFICATIONS.
- Manual update check is only in Settings. **Check version** is stable-only. **Check test version (RC)** is a separate, explicitly manual path that includes prereleases. Both validate APK size, SHA-256, package identity and version before offering the official download. Never check automatically at startup or in background.
- Deterministic regression tests now cover the 15-minute timeout, permanent per-session KeepScreenOn release, new-print reset, retry behavior and JPEG marker/size validation. CI runs `dotnet test`, explicit Android ARM64 `dotnet build`, and signed `dotnet publish` with `-warnaserror`; require 0 warnings and 0 errors.

## Next tasks — physical update verification
- Older installed builds do not contain the new **Check test version (RC)** action. Install RC4 manually over the current app without uninstalling (versionCode 5, same package ID and signing certificate).
- RC5 is now published. In Settings on RC4 choose **Check test version (RC)**. Confirm it finds `v1.1.2-rc.5`, reports available version `1.1.2 (6)`, validates APK size/SHA/package/version and opens the official GitHub download. The regular **Check version** must continue to ignore prereleases.
- Download/install RC5 using Android's normal update installer. Confirm the update is in-place, the app opens normally, and printer settings remain present.
- At a new transition from non-printing to `printing`/`paused`, `AndroidScreenController` requests a 3-second `ScreenBright | AcquireCausesWakeup` lock and sets `MainActivity` ShowWhenLocked/TurnScreenOn; the caller then explicitly enables KeepScreenOn for the print. At 15 minutes after print end or first observed idle, it clears KeepScreenOn and persists the release until the next print. Device Admin is optional.
- Then test screen retention while printing, 15-minute idle timer with Device Admin both disabled and enabled, enabling Device Admin after timeout, camera stop/resume at deadline/unlock, camera layout/flicker, chamber light, stable-only version check and all prior U1 behavior.
- Stable `v1.1.2` must not be published until required real-U1 physical verification passes. Preserve every previous Release and asset.


## 2026-12-28 — RC5 updater validation target prepared
- RC5 is a deliberate follow-up test package because earlier installed versions cannot see prereleases with their original stable-only updater. RC4 is installed manually first; RC4's **Check test version (RC)** then checks the higher-code RC5.
- Prepared app version `1.1.2` / Android versionCode `6`, tag `v1.1.2-rc.5`; RC4 remains unchanged.
- RC5 must be a TEST prerelease only. Do not publish stable `v1.1.2` until real-U1 verification is complete.


## 2026-12-28 — RC5 published for in-app updater test
- RC5 prerelease `v1.1.2-rc.5`, app version `1.1.2`, Android versionCode `6`, source commit `fc10d2fd3da0347bdb8d3c36002a5bac3dd69968`.
- Run `52185811998` completed successfully. Release/API verified: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.5
- APK size 21,877,474 bytes; SHA-256 `74ada22715eb16f92dab3d029f0547cbff002c6f2fbe2d28e68adc892125a0a9`; direct URL https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.2-rc.5/Snapmaker-U1-Monitor-IC-Android-1.1.2.apk
- Certificate SHA-256 unchanged: `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Source archive `Snapmaker-U1-Monitor-IC-source-fc10d2fd3da0347bdb8d3c36002a5bac3dd69968.zip`, 3,091,385 bytes, SHA-256 `d7e0406e94521c8d0ea5f2dd0d3a11904edc850cc9a8f54cfd846b3390253808`; artifact ID `18006552487`. APK traceability artifact ID `18005314408`.
- The explicit RC updater test path in RC4 can now discover the higher versionCode 6 prerelease. Physical U1 validation remains pending; do not publish stable `v1.1.2` yet.
