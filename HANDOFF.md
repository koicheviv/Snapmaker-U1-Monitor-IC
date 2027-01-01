# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file and the entire HISTORY.md from first to last line. Only then verify the live repository, branch, HEAD, workflows and Releases. Never rely on summaries or old chat state.

## Current release state
- Current and retained stable version: **1.1.7** / Android `versionCode=14` (published; immutable): https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.7.
- **USER DECISION — STABLE BASELINE PROTECTED:** published v1.1.7 / versionCode 14 remains immutable. On 2026-12-31 the user explicitly authorized one narrowly scoped candidate change across all three monitor apps: stop background monitoring when the launcher task is swiped from Recent Apps, while keeping it active after Home. Only this isolated candidate branch may move to 1.1.8 / code15; do not merge or publish without a separate explicit request.
- Preserve all earlier Releases/assets: stable `v1.1.0`, all RC releases, stable `v1.1.5`, `v1.1.6` and `v1.1.7`. Never overwrite or replace any of them.
- Stable 1.1.7 APK: `Snapmaker-U1-Monitor-IC-Android-1.1.7.apk`; 21,914,338 bytes; SHA-256 `74367d0086af3b6b5fa3322762180f856d15acd73a484aab8f80d750480168b4`.
- Stable 1.1.6 includes Settings Help with editable device/app details, tap-to-expand live camera, chamber light, print-start wake and background monitoring. The in-app RC updater remains removed; manual Check version is stable-only.
- Stable 1.1.7 source/workflow commit: `660ff29b49cb5c28245a718a2250c261d6399c66`; GitHub Actions run #62 succeeded and published a normal stable Release (`prerelease=false`). Stable `v1.1.6` and `v1.1.5` remain available for rollback.
- Preserve package ID `com.companyname.snapmakeru1monitor` and signing certificate SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose or commit them.
- Build target is signed Standard Android ARM64 only; .NET MAUI `net10.0-android`. CI must run deterministic tests, build/publish with warnings as errors, and verify signature, identity, version, merged permissions, service type, `debuggable=false`, APK SHA-256 and Release asset digest.
- Stable 1.1.7 APK traceability artifact ID `18173007387` and source archive artifact ID `18173067286` are attached to run #62: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52587504769. APK asset is 21,914,338 bytes; Release API digest verified against build SHA-256. Every source commit needs a commit-pinned ZIP archive and SHA-256. Never use `--clobber`.

## Mandatory pre-CI gate — protect GitHub Actions usage
- Before any push triggering Android CI, read the complete current HANDOFF.md and HISTORY.md; verify repository/branch/HEAD; review the complete diff and every changed file from beginning to end.
- Review the entire affected workflow: YAML, PowerShell, build commands, version assertions, manifest checks, signing checks, tag/Release guards and artifact paths.
- Run the same available deterministic tests and Release Android ARM64 build/publish locally with warnings as errors. Check C# API signatures, nullable-flow paths, Android API guards and manifest declarations.
- If the local environment cannot run the Android workload or signing step, state that limitation and complete all other available checks first. Never claim an unrun local check passed.
- Group related fixes into one reviewed commit. Do not use repeated Actions runs as an incremental compile loop. After a failed run, inspect its complete log, fix all identified causes together, repeat the full pre-CI gate, then start the minimum necessary new run.
- Documentation-only edits to root HANDOFF.md/HISTORY.md do not need an Android build. Workflow push paths are `SnapmakerU1Monitor/**` and `.github/workflows/build-snapmaker-u1-monitor-android.yml`.

## Active scope and architecture
- Standard Android only. Do not touch LG G2 or Spool Loader source, assets or workflows.
- Foreground Android service uses `connectedDevice`, `START_STICKY`, ongoing low-importance notification, Partial WakeLock and Wi-Fi lock; MainPage owns foreground 3-second polling and the service takes over while the Activity is paused. Never run two polling loops simultaneously. `OnTaskRemoved()` removes the foreground notification and calls `StopSelf()` when the task is swiped from Recent Apps; pressing Home does not remove the task, so background monitoring remains active.
- A background printing/paused transition posts a high-importance notification with a MainActivity PendingIntent and optional Full-Screen Intent. Android 14+ uses `CanUseFullScreenIntent()` and the Special App Access route; normal-notification tap-to-open remains the fallback.
- `MainActivity` is SingleTop and consumes `wake_for_print`; ShowWhenLocked / TurnScreenOn apply during printing. MainPage owns the 15-minute post-print KeepScreenOn release/latch.
- No `REQUEST_IGNORE_BATTERY_OPTIMIZATIONS`, location, camera, media or storage permissions. No Nearby Wi-Fi/location runtime prompt.
- Camera snapshots: 1500 ms; `camera.start_monitor` WebSocket heartbeat: 10 seconds, only while panel expanded and Activity foreground. The new full-screen view is an overlay on MainPage (not a modal page), so it must not stop camera polling; mirror each completed buffer swap to the overlay.
- Chamber light uses existing G-code. Preserve Device Admin strong-auth warning, A/B camera buffering, stable-only manual updater validation, and `TimeSpan.TotalHours` / date-aware ETA.

## User-confirmed physical results
- Print-start wake and app display on the lock screen confirmed by the user on Xiaomi 12 (Android 15), Xiaomi 14 (Android 17), Samsung Galaxy S26 Ultra (Android 17) and Xiaomi 11T Pro (Android 14).
- User confirmed the chamber-light button works.
- Do not claim the new full-screen camera overlay or 15-minute post-print behavior has passed until the user tests them on the printer/phones.

## Stable 1.1.7 screen-lock fix
- Stable **1.1.7** is published and immutable: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.7.
- Stable v1.1.7 / versionCode 14 remains unchanged. The sole explicitly authorized candidate is isolated on `feature/u1-stop-monitor-on-task-removed`, version 1.1.8 / code15; it contains only the Recent Apps task-removal stop behavior. Do not merge/publish it until local build and physical checks pass and the user separately requests publication.
- Cold start in an idle printer state never creates a post-print deadline or retry, regardless of persisted `screen_keep_on_released`. The latch only prevents reacquiring `KeepScreenOn`.
- `DevicePolicyManager.LockNow()` is eligible only after a real active-print to idle transition observed during the current app session and the 15-minute post-print deadline.
- Workflow push on `master` runs CI and publishes stable v1.1.7 after all APK checks pass; manual `workflow_dispatch` also defaults `physical_verification_confirmed=true`. Existing tag/release collision guards and APK identity/signature/digest validations remain.

## Remaining hardware follow-up / maintenance while v1.1.7 is frozen
- Candidate branch HEAD: `2e154363960298f5046016328114e6e1b119a05f`; version bump commit `aa3962eccf3e370c29a681c3f23f5cb282483067`; task-removal implementation commit `2e154363960298f5046016328114e6e1b119a05f`. Built locally on 2027-01-01: 21,914,338 bytes, APK SHA-256 `0e9a64fbe40f295da3d9a56d0568e821dbd832b9c1f659b558042bf5539233a0`, signer `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`. Device check PASSED: pressing Home keeps PrinterMonitorForegroundService running; swiping from Recent Apps stops it. Other physical checks are pending. No tag or Release was created.
- Local signing: a plain local `dotnet publish` uses the .NET default debug key (`112b73084b14cafe48540d20775cb4b930fa3af71a2b8f7a46fca6b77f3e4fa2`), which cannot update installed versions. Re-sign with `apksigner` (Build Tools 36.0.0) and `%USERPROFILE%\.android\debug.keystore`, alias `androiddebugkey`, then verify the `cf8237a6...` certificate before installing.
- During an active print, tap the camera image; verify it fills the app display, keeps updating, closes by button and Android Back, and resumes the normal monitor screen.
- On each phone, verify background printer polling / ONLINE after unlock and no duplicate notifications or polling.
- Verify 15-minute KeepScreenOn release/latch, camera stop/resume at idle, and chamber-light operation remain unchanged.
- GitHub Actions run #62 / ID `52587504769` completed SUCCESS: deterministic tests, ARM64 build with warnings as errors, APK signing, identity/manifest checks, Release creation and asset SHA/size/digest verification passed. Package ID `com.companyname.snapmakeru1monitor`; app version `1.1.7`; Android code `14`; APK SHA-256 `74367d0086af3b6b5fa3322762180f856d15acd73a484aab8f80d750480168b4`; signer SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
