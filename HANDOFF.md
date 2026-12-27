# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file from first to last line. Verify the live repository, branch, HEAD, workflows and Releases only after that. Never rely on summaries or old chat state.

## Current versions and source
- Stable latest: **1.1.0**, Android `versionCode=2`, source `717cdf6e51b1cbb535e15d6574099236e446b04e`. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0
- Last published prior test prerelease: **1.1.1-rc.1**, app version 1.1.1 / code 3.
- Published current test prerelease: **1.1.2-rc.3**, app version 1.1.2 / code 4. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.3
- Published APK source commit: `9e7dc15b6a6dc01be2ca1b791e74abf3909c8d6d`; APK `Snapmaker-U1-Monitor-IC-Android-1.1.2.apk`; 21,877,474 bytes; SHA-256 `e8d24270d3d70683bc70bb05411596b3b53386b274d68a99ce740f93a37251a1`.
- Direct APK: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.2-rc.3/Snapmaker-U1-Monitor-IC-Android-1.1.2.apk
- Current source HEAD: `362d913f16c6122e23dcb259a3bee060eb996893`. Run `52181108640` built and signed this commit successfully, but its publisher correctly refused to overwrite existing `v1.1.2-rc.3`. Its source archive is retained as Actions artifact ID `18005780177`.
- Run `52181003152` succeeded fully: build, signature/permission/package validation and direct Release asset creation.
- Run `52181108640` ended with Publisher step exit 1 only because `v1.1.2-rc.3` already exists from successful run 24. This is expected duplicate-publication protection, not an APK compilation error.

## Build, signing and release procedure
- .NET MAUI/C#, `net10.0-android`; Release ARM64 only, `dotnet publish`, `RuntimeIdentifier=android-arm64`, APK format.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose secrets.
- Keep the 1.1.0 signing identity: normalized SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Verify signature, package/version, SHA-256, merged permissions, `debuggable=false`, and no AccessibilityService.
- Publish the verified APK directly from the same build job using `GH_TOKEN: ${{ github.token }}` and `gh release create`; compare Release asset name, size and digest. Actions Artifacts are internal traceability only, never the download location. Never use `--clobber`.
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
- Manual update check is only in Settings. It selects stable Monitor APK assets, stores the installed APK SHA-256 on first manual check, validates official asset size/SHA/package/versionCode, and offers the official download. Never check automatically at startup or in background.
- Stable 1.1.2 must not be published until real-U1 physical verification passes.

## Next tasks
- Install test APK over 1.1.1-rc.1; do not uninstall. Test screen retention while printing, 15-minute idle timer, Device Admin activation and auto-lock, camera stop/resume at deadline/unlock, camera flicker/layout, lamp, Settings > Check version and all prior U1 behavior.
- Current branch contains a small source update after rc.3 to guard `LongVersionCode` with `OperatingSystem.IsAndroidVersionAtLeast(28)`; run 25 proved it compiles and signs. If a new test Release is needed, use a fresh unique tag and do not alter rc.3.
- After physical tests pass, publish stable `v1.1.2` as a new Release; preserve all previous Releases and assets.


## 2026-12-28 — RC update test preparation
- Preparation baseline: branch `work/rc4-update-test`, source HEAD `beacf250ec98a85d80215473f53501371e9bd593`.
- New test package target: app version `1.1.2`, Android versionCode `5`, prerelease tag `v1.1.2-rc.4`. It must be published as a prerelease only; do not mark it stable.
- The regular **Check version** path remains stable-only. A separate, user-triggered **Check test version (RC)** path is added for explicit prerelease update testing. Both use the same APK size, SHA-256, package identity and version validation; no automatic/background update check is introduced.
- Keep package ID and signing certificate unchanged so the Android installer can perform an in-place update from a previously installed Monitor build.
- The RC4 workflow must use a fresh tag and must refuse to overwrite any existing Release or asset. Preserve `v1.1.2-rc.3`, `v1.1.1-rc.1`, `v1.1.0`, and the historical releases.
- After CI completes, record the exact run, release URL, APK size/SHA-256, signer fingerprint, source archive artifact and outcome below. Do not publish stable `v1.1.2` until the required real-U1 verification is complete.
