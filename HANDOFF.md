# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file from first to last line. Verify the live repository, branch, HEAD, workflows and Releases only after that. Never rely on summaries or old chat state.

## Current versions and source
- Stable latest: **1.1.0**, Android `versionCode=2`, source `717cdf6e51b1cbb535e15d6574099236e446b04e`. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0
- Last published test prerelease: **1.1.1-rc.1**, app version 1.1.1 / code 3. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.1-rc.1
- Current source: `2e090e2326fcb0d3ec22e465bf31541cfc877582`; app version **1.1.2**, Android `versionCode=4`.
- Current build: run `52175964585` — https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52175964585 — pending at last check.
- Intended test Release tag: `v1.1.2-rc.2`. Do not reuse or alter `v1.1.2-rc.1`; prior publisher run detected that tag and stopped without replacing anything.

## Build, signing and release procedure
- .NET MAUI/C#, `net10.0-android`; Release ARM64 only, `dotnet publish`, `RuntimeIdentifier=android-arm64`, APK format.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose secrets.
- Keep the 1.1.0 signing identity: normalized SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Verify signature, package/version, SHA-256, merged permissions, `debuggable=false`, and no AccessibilityService.
- Publish the verified APK directly from the same build job using `GH_TOKEN: ${{ github.token }}` and `gh release create`; compare Release asset name, size and digest. Actions Artifacts are internal traceability only, never the download location. Never use `--clobber`.
- Never overwrite/delete any Release, tag, signed APK, source archive or stable asset. A source ZIP and SHA-256 are created for every source commit.

## Active guardrails
- Standard Android only. Do not touch LG G2 or Spool Loader source, assets or workflows.
- Camera snapshot interval 1500 ms while expanded/foreground; WebSocket `camera.start_monitor` heartbeat every 10 s; printer status polling remains independent at 3 s.
- Camera uses two Image buffers; discard invalid/incomplete JPEGs and retain last valid frame.
- Preserve chamber-light G-code, panel persistence/lifecycle stop-resume, Device Admin force-lock and strong-auth warning, screen behavior, notifications, and `TimeSpan.TotalHours` / date-aware ETA.
- No phone CAMERA, location, storage or media permissions. Expected permissions include INTERNET, ACCESS_NETWORK_STATE, WAKE_LOCK and POST_NOTIFICATIONS.
- Manual update check is only in Settings. It selects stable Monitor APK assets, stores the installed APK SHA-256 on first manual check, validates official asset size/SHA/package/versionCode, and offers the official download. Never check automatically at startup or in background.
- Stable 1.1.2 must not be published until real-U1 physical verification passes.

## Next tasks
- Confirm build run `52175964585`; verify APK signatures, permissions, package/version, digest, and direct Release asset `v1.1.2-rc.2`.
- Install the test APK over 1.1.1-rc.1; do not uninstall. Test camera layout/flicker, the lamp control, Settings > Check version, camera lifecycle and all prior U1 monitor behavior.
- After physical tests pass, publish stable `v1.1.2` as a new Release; preserve `v1.1.2-rc.2`, `v1.1.1-rc.1`, `v1.1.0` and `v1.0.0`.
