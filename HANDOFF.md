# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file from first to last line. Verify the live repository, branch, HEAD, workflows and Releases only after that. Never rely on summaries or old chat state.

## Current versions and source
- Stable latest: **1.1.0**, Android `versionCode=2`, source `717cdf6e51b1cbb535e15d6574099236e446b04e`. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0
- Test prerelease: **1.1.1-rc.1** (app version **1.1.1**, `versionCode=3`), source `d61a2f4f39f546e65a0e02be7e468b12d2f7e2ed`. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.1-rc.1
- Test APK: `Snapmaker-U1-Monitor-IC-Android-1.1.1.apk`, 21,844,706 bytes, SHA-256 `c469ba931dc5caf6d9a799479a0e931d9285477f63c6f695471c3bf363483fb9`.
- Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.1-rc.1/Snapmaker-U1-Monitor-IC-Android-1.1.1.apk
- Source archive for the build source commit: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52136927433/artifacts/17987861821 ; SHA-256 `3ec59c450af4828fbba191525b2e49d6b9cfeff01b5e6fbc000bad36fc14f710`.

## Build, signing and release procedure
- Project is .NET MAUI/C#, target `net10.0-android`; build Release ARM64 only using `dotnet publish`, runtime `android-arm64`, `AndroidPackageFormat=apk`.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose the keystore or passwords.
- Preserve the 1.1.0 signing identity: normalized certificate SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`; do not change signer without an approved migration plan.
- Verify APK signature, checksum, package/version, merged permissions, `debuggable=false`, and absence of AccessibilityService before distribution.
- Public APK delivery is always a GitHub Release asset at `/releases`, using GitHub Actions + `gh release create` / `gh release upload`; verify Release URL, asset name, size and digest.
- Publish from the verified APK output in the build job; do not download an Actions Artifact to use as publishing input. Actions Artifacts are internal traceability only, never the user's download location. Never use `--clobber`.
- Never overwrite/delete any Release, tag, signed APK, source archive or stable asset. Each app version gets a new tag.

## Active guardrails
- Modify Standard Android only. Never rebuild or alter the legacy LG G2 variant or Spool Loader files, workflows or assets.
- Preserve camera polling (1500 ms while visible/expanded), WebSocket keep-alive (10 s), independent 3 s printer polling, chamber-light commands, lifecycle stop/resume and panel persistence.
- No phone CAMERA, location, storage or media permissions. Expected existing permissions include INTERNET, ACCESS_NETWORK_STATE, WAKE_LOCK and POST_NOTIFICATIONS.
- AccessibilityService remains removed. Screen lock uses Device Admin `force-lock`; warn that strong authentication (PIN/pattern/password) may be required.
- Preserve elapsed/remaining formatting with `TimeSpan.TotalHours` and date-aware ETA.
- Keep rollback and signing continuity. Do not publish stable 1.1.1 before real-U1 physical verification.

## Next tasks
- User installs APK from the prerelease link above as an update over 1.1.0; do not uninstall.
- Physically verify camera refresh/keep-alive/offline behavior, panel state and lifecycle, chamber-light ON/OFF, 3-second printer status and screen-lock behavior.
- Record test results. After all gates pass, publish stable `v1.1.1` as a new Release with a new asset; preserve `v1.1.1-rc.1`, `v1.1.0` and `v1.0.0`.
- For the next workflow revision, put Release publishing directly after APK verification in the same build run; do not download an Actions Artifact to publish.
