# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file and the entire HISTORY.md from first to last line. Only then verify the live repository, branch, HEAD, workflows and Releases. Never rely on summaries or old chat state.

## Current release state
- Latest stable: **1.1.5** / Android `versionCode=12` (published; unchanged): https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.5.
- Preserve all earlier Releases/assets: stable `v1.1.0`, RC1–RC4 (`v1.1.4-rc.1` through `v1.1.4-rc.4`), and stable `v1.1.5`. RC4 remains an archived test prerelease; it is not the latest stable.
- Stable APK: `Snapmaker-U1-Monitor-IC-Android-1.1.5.apk`; 21,910,242 bytes; SHA-256 `8d5365c178680386607bbd451df743bb00fac5bd696ede8b5a6dcc1ba50b8b9b`.
- Stable 1.1.5 includes Settings Help with manufacturer-specific troubleshooting and exact-model web search; tap-to-expand live camera; chamber light; print-start wake and background monitoring. The in-app RC updater remains removed; manual Check version is stable-only.
- 1.1.6 candidate is being prepared on `feature/u1-foreground-monitor-service-rc2`: Help pre-fills editable manufacturer/brand/model, Android release/API, app version and Android versionCode; Search includes them only in the Google query. It does not send them to Snapmaker or a backend. One UI / HyperOS version is not reliably exposed by the supported public API and remains user-editable.
- Release `v1.1.5` is published as a normal stable Release (`prerelease=false`), built from source commit `23544caa8ff5044f3bdec6f0a2319707ae4f03a2`.
- Preserve package ID `com.companyname.snapmakeru1monitor` and signing certificate SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose or commit them.
- Build target is signed Standard Android ARM64 only; .NET MAUI `net10.0-android`. CI must run deterministic tests, build/publish with warnings as errors, and verify signature, identity, version, merged permissions, service type, `debuggable=false`, APK SHA-256 and Release asset digest.
- Source archive for 1.1.5: `Snapmaker-U1-Monitor-IC-source-23544caa8ff5044f3bdec6f0a2319707ae4f03a2.zip`; 3,134,247 bytes; SHA-256 `bace564818de6dbe67176437b71a81697f442acb382b38955cb290e99907314b`; Actions artifact ID `18158514616`. APK traceability artifact ID `18158759017`. Every source commit needs a commit-pinned ZIP archive and SHA-256. Never use `--clobber`.

## Mandatory pre-CI gate — protect GitHub Actions usage
- Before any push triggering Android CI, read the complete current HANDOFF.md and HISTORY.md; verify repository/branch/HEAD; review the complete diff and every changed file from beginning to end.
- Review the entire affected workflow: YAML, PowerShell, build commands, version assertions, manifest checks, signing checks, tag/Release guards and artifact paths.
- Run the same available deterministic tests and Release Android ARM64 build/publish locally with warnings as errors. Check C# API signatures, nullable-flow paths, Android API guards and manifest declarations.
- If the local environment cannot run the Android workload or signing step, state that limitation and complete all other available checks first. Never claim an unrun local check passed.
- Group related fixes into one reviewed commit. Do not use repeated Actions runs as an incremental compile loop. After a failed run, inspect its complete log, fix all identified causes together, repeat the full pre-CI gate, then start the minimum necessary new run.
- Documentation-only edits to root HANDOFF.md/HISTORY.md do not need an Android build. Workflow push paths are `SnapmakerU1Monitor/**` and `.github/workflows/build-snapmaker-u1-monitor-android.yml`.

## Active scope and architecture
- Standard Android only. Do not touch LG G2 or Spool Loader source, assets or workflows.
- Foreground Android service uses `connectedDevice`, `START_STICKY`, ongoing low-importance notification, Partial WakeLock and Wi-Fi lock; MainPage owns foreground 3-second polling and the service takes over while the Activity is paused. Never run two polling loops simultaneously.
- A background printing/paused transition posts a high-importance notification with a MainActivity PendingIntent and optional Full-Screen Intent. Android 14+ uses `CanUseFullScreenIntent()` and the Special App Access route; normal-notification tap-to-open remains the fallback.
- `MainActivity` is SingleTop and consumes `wake_for_print`; ShowWhenLocked / TurnScreenOn apply during printing. MainPage owns the 15-minute post-print KeepScreenOn release/latch.
- No `REQUEST_IGNORE_BATTERY_OPTIMIZATIONS`, location, camera, media or storage permissions. No Nearby Wi-Fi/location runtime prompt.
- Camera snapshots: 1500 ms; `camera.start_monitor` WebSocket heartbeat: 10 seconds, only while panel expanded and Activity foreground. The new full-screen view is an overlay on MainPage (not a modal page), so it must not stop camera polling; mirror each completed buffer swap to the overlay.
- Chamber light uses existing G-code. Preserve Device Admin strong-auth warning, A/B camera buffering, stable-only manual updater validation, and `TimeSpan.TotalHours` / date-aware ETA.

## User-confirmed physical results
- Print-start wake and app display on the lock screen confirmed by the user on Xiaomi 12 (Android 15), Xiaomi 14 (Android 17), Samsung Galaxy S26 Ultra (Android 17) and Xiaomi 11T Pro (Android 14).
- User confirmed the chamber-light button works.
- Do not claim the new full-screen camera overlay or 15-minute post-print behavior has passed until the user tests them on the printer/phones.

## 1.1.6 candidate and release gate
- Candidate version: **1.1.6** / Android `versionCode=13`; source commit `afee867ad85d982098123a68a0ff5c4a4546f5e5` (Help auto-fill + version/workflow updates).
- CI must build and upload traceability artifacts. Stable publication is guarded behind a manual workflow dispatch with `physical_verification_confirmed=true`; never set this until the user confirms required physical checks.
- Release workflow validates version `1.1.6` / code `13`, package ID, signing certificate, permissions, service declaration, debuggable state and asset SHA/size; it refuses existing tag/release `v1.1.6`.

## Remaining hardware follow-up after stable 1.1.5
- Verify Help's exact-model search and the new full-screen camera view on physical devices; note these have not yet been confirmed by the user.
- During an active print, tap the camera image; verify it fills the app display, keeps updating, closes by button and Android Back, and resumes the normal monitor screen.
- On each phone, verify background printer polling / ONLINE after unlock and no duplicate notifications or polling.
- Verify 15-minute KeepScreenOn release/latch, camera stop/resume at idle, and chamber-light operation remain unchanged.
- GitHub Actions run #56 / ID `52554470854` completed SUCCESS: 22 deterministic tests passed; ARM64 build succeeded with warnings as errors; APK signing and asset SHA/size checks passed. Package ID `com.companyname.snapmakeru1monitor`; Android code `12`; signer SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
