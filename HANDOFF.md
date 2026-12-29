# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file and the entire HISTORY.md from first to last line. Only then verify the live repository, branch, HEAD, workflows and Releases. Never rely on summaries or old chat state.

## Current release state
- Latest stable remains **1.1.0** / Android `versionCode=2`: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0.
- Preserve RC1 `v1.1.4-rc.1` (app 1.1.4 / code 8) and RC2 `v1.1.4-rc.2` (app 1.1.4 / code 9). RC2 APK SHA-256: `af01f7d43954c88eefe2274ea3bd7ebff1025149d54665a3d6895b136d5a686e`.
- **Current test release: `v1.1.4-rc.3`**, app 1.1.4 / Android `versionCode=10`; Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.4-rc.3.
- RC3 APK: `Snapmaker-U1-Monitor-IC-Android-1.1.4.apk`, 21,902,050 bytes; SHA-256 `0aac60e84a6311ea2f9a8f9191c60b83c3c24fd1d1504084f8a5667dc3fa4e4d`. Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.4-rc.3/Snapmaker-U1-Monitor-IC-Android-1.1.4.apk.
- RC3 app-source commit: `93bd3d1ca1d75db47a9f0f04425a30f9845aad8d`. Final workflow/release target commit and current branch HEAD: `3a5ec1116d8568801ed0bc6c4c7ca334d0b77289`.
- Final CI run #54 / ID `52520781908`: SUCCESS. 22/22 deterministic tests passed; ARM64 Release build succeeded with warnings as errors; APK signing, manifest, identity, version, non-debuggable and Release asset digest checks passed.
- RC3 signing certificate SHA-256 remains `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- RC3 source archive: `Snapmaker-U1-Monitor-IC-source-3a5ec1116d8568801ed0bc6c4c7ca334d0b77289.zip`; 3,128,964 bytes; SHA-256 `08936ccc10b11cb8714308789a38d17ab549f2ea75740669bbf6e40cd1f5a73c`. Actions artifact ID `18145626067`: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52520781908/artifacts/18145626067.
- APK traceability artifact ID `18143754987` (APK plus signature, SHA-256 and permission reports). Artifacts are internal traceability; the Release asset is the user download.
- **RC3 is a TEST prerelease, not a stable release.** Never publish stable 1.1.4 until the user confirms physical printer/phone testing. Never overwrite/delete any tag, Release, APK or archive.

## Build, signing and release procedure
- .NET MAUI/C#, `net10.0-android`; signed Release ARM64 APK only.
- Preserve package ID `com.companyname.snapmakeru1monitor` and signer certificate SHA-256 above.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose or commit them.
- CI must run deterministic tests, ARM64 build and signed publish with warnings as errors; verify signature, identity, version, merged permissions, service declaration/type, `debuggable=false`, APK SHA-256 and Release asset digest.
- Every source commit needs a commit-pinned ZIP archive and SHA-256. Never use `--clobber`.

## Mandatory pre-CI gate — protect GitHub Actions usage
- GitHub Actions is the final verification gate, not the first compiler or debugger. Never push a known-unreviewed change just to discover whether it compiles.
- Before any push that triggers Android CI, read the complete current HANDOFF.md and HISTORY.md; verify repository/branch/HEAD; review the complete diff and every changed file from beginning to end.
- Review the entire affected workflow: YAML, PowerShell, build commands, version assertions, manifest checks, signing checks, tag/Release guards and artifact paths.
- Run the same available deterministic tests and Release Android ARM64 build/publish locally with warnings as errors. Check C# API signatures, nullable-flow paths, Android API guards and manifest declarations.
- If the local environment cannot run the Android workload or signing step, state that limitation and complete all other available checks first. Never claim an unrun local check passed.
- Group related fixes into one reviewed commit. Do not use repeated Actions runs as an incremental compile loop. After a failed run, inspect its complete log, fix all identified causes together, repeat the full pre-CI gate, then start the minimum necessary new run.
- Documentation-only edits to root HANDOFF.md/HISTORY.md do not need an Android build. Workflow push paths are `SnapmakerU1Monitor/**` and `.github/workflows/build-snapmaker-u1-monitor-android.yml`; preserve this separation.

## Active scope and architecture
- Standard Android only. Do not touch LG G2 or Spool Loader source, assets or workflows.
- Foreground Android service uses `connectedDevice`, `FOREGROUND_SERVICE_CONNECTED_DEVICE`, `FOREGROUND_SERVICE` and `CHANGE_WIFI_STATE`; starts while MainActivity is foreground; uses `START_STICKY`, ongoing low-importance notification, Partial WakeLock and Wi-Fi lock.
- MainPage owns the 3-second printer poll while Activity is resumed. It cancels that loop on pause; the service takes over while paused. Resume UI polling on Activity resume; never run two polling loops simultaneously.
- On a background printing/paused transition, the service sends a high-importance print notification with a MainActivity PendingIntent. Optional Full-Screen Intent uses `USE_FULL_SCREEN_INTENT`, `CanUseFullScreenIntent()` on Android 14+ and the Settings special-access route. A user setting in app Settings can disable full-screen print wake; normal tap-to-open/high-priority notification remains the fallback.
- `MainActivity` is SingleTop and consumes `wake_for_print`; it asserts ShowWhenLocked/TurnScreenOn while printing or explicitly woken. MainPage retains ownership of the existing 15-minute KeepScreenOn release policy.
- No `REQUEST_IGNORE_BATTERY_OPTIMIZATIONS`, location, camera, media or storage permissions. No Nearby Wi-Fi/location runtime prompt.
- Camera snapshot interval 1500 ms while expanded/foreground; WebSocket `camera.start_monitor` heartbeat every 10 s; camera stops on Activity pause and at the existing 15-minute idle deadline.
- Preserve chamber-light G-code, Device Admin force-lock and strong-auth warning, A/B camera image buffering, updater validation and `TimeSpan.TotalHours` / date-aware ETA.
- Screen timer starts after print end or first observed idle state. At 15 minutes clear KeepScreenOn and stop camera loops; latch remains released until a new printing/paused session.
- Manual update checks only in Settings: stable-only **Check version** and separate manual **Check test version (RC)**. No automatic startup/background update checks.

## Current physical verification checklist
- Automated RC3 CI is green; that does **not** prove real-device Full-Screen Intent, wake, printer polling or OEM behavior.
- Test on Xiaomi 12 Android 15, Xiaomi 14 Android 17, Samsung Galaxy S26 Ultra Android 17 and Xiaomi 11T Pro Android 14.
- On each: lock screen for at least 10 minutes, start a new print while MainActivity is not foreground, verify display wake and print notification, background polling, ONLINE after unlock, and no duplicate notifications/polling.
- Also test Full-screen print wake toggle; on Android 14+ check/grant **Manage full-screen notification access** where available. Confirm normal-notification fallback when special access is denied or user disables full-screen wake.
- Verify post-print 15-minute KeepScreenOn release/latch, camera stop/resume and chamber-light operation remain unchanged.
- Record actual device/printer results only after the user confirms them. Keep stable 1.1.4 blocked until then.
