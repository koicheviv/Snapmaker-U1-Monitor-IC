# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file from first to last line. Verify the live repository, branch, HEAD, workflows and Releases only after that. Never rely on summaries or old chat state.

## Current release state
- Latest confirmed stable: **1.1.0**, Android `versionCode=2`; Release https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0.
- Previous screen-wake test: **v1.1.4-rc.1**, app 1.1.4 / code 8, source `ecec43f4d13570be91e4b7b24b900f5d929d93eb`. Preserve its tag and APK: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.4-rc.1
- Last verified connected-device foreground-service test release: **v1.1.4-rc.2**, app 1.1.4 / Android `versionCode=9`, source commit `e97a061a793117c4531c16855429946b59bb3e5c`; CI run `52510574946` succeeded. Preserve its Release and APK: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.4-rc.2 (APK SHA-256 `af01f7d43954c88eefe2274ea3bd7ebff1025149d54665a3d6895b136d5a686e`).
- Never overwrite any existing Release, tag, APK or source archive. Do not publish stable 1.1.4 until physical printer/phone tests pass.

## Build, signing and release procedure
- .NET MAUI/C#, `net10.0-android`; signed Release ARM64 APK only.
- Preserve package ID `com.companyname.snapmakeru1monitor` and signer certificate SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose or commit them.
- CI must run all deterministic tests, ARM64 build and signed publish with warnings as errors; verify signature, identity, version, merged permissions, service declaration/type, `debuggable=false`, APK SHA-256 and Release asset digest.
- Every source commit needs a commit-pinned ZIP archive and SHA-256. Actions artifacts are traceability only; the verified APK must be attached to a new GitHub prerelease. Never use `--clobber`.


## Mandatory pre-CI gate — protect GitHub Actions usage
- GitHub Actions is the final verification gate, not the first compiler or debugger. Never push a known-unreviewed change just to discover whether it compiles.
- Before any push that triggers Android CI, read the complete current HANDOFF.md and HISTORY.md, verify repository/branch/HEAD, then review the complete diff and every changed file from beginning to end.
- Review the entire affected workflow before CI: YAML structure, PowerShell scripts, build commands, version assertions, merged-manifest checks, signing checks, tag/Release guards and artifact paths. Do not validate only the changed workflow lines.
- Run the same available deterministic tests and Release Android ARM64 build/publish commands locally before pushing, with warnings treated as errors. Check C# API signatures, nullable-flow paths, Android API guards, manifest declarations and expected version/code. Inspect generated APK/manifest/signature locally when the toolchain supports it.
- If the local environment cannot run the exact Android workload or signing step, state that limitation explicitly and complete every available test/static/API/workflow review first. Never describe an unrun local check as passed, and never push while a known compiler, test or workflow defect remains.
- Group all related fixes into one reviewed commit. Do not push one speculative fix at a time and do not use repeated Actions runs as an incremental compile loop.
- After a failed run, inspect the complete relevant job log, identify all root causes, fix them together, repeat the full pre-CI gate, and only then start one new run. Keep Actions runs to the minimum needed for genuine final verification.
- Documentation-only edits to root HANDOFF.md/HISTORY.md do not need an Android build. The current workflow push filter watches `SnapmakerU1Monitor/**` and `.github/workflows/build-snapmaker-u1-monitor-android.yml`; preserve that separation unless there is a specific reason to change it.

## Current RC3 verification state
- RC3 source commit: `f3d27ac321011d89e0b2e15fd92682eec9169bd0`; app 1.1.4 / Android `versionCode=10`; intended tag `v1.1.4-rc.3`.
- CI run `52516953303` failed in the ARM64 compile step with 11 compiler errors (including `Activity.SetIntent` argument mismatch, nullable dereferences in `PrinterMonitorForegroundService.cs`, and a non-constant `const` initializer in `MainPage.xaml.cs`). The 22 deterministic regression tests passed, but no APK was built/published and no RC3 Release/tag was created.
- Source archive traceability artifact ID `18143950938` exists for the failed run; it is not an APK or a Release. Do not rerun this commit unchanged. Resolve all known issues together, review the entire workflow and complete the pre-CI gate before another push that starts Actions.

## Active scope and architecture
- Standard Android only. Do not touch LG G2 or Spool Loader source, assets or workflows.
- Foreground Android service uses `connectedDevice`, `FOREGROUND_SERVICE_CONNECTED_DEVICE`, `FOREGROUND_SERVICE` and `CHANGE_WIFI_STATE`; starts while MainActivity is foreground; uses `START_STICKY`, ongoing low-importance notification, Partial WakeLock and Wi-Fi lock.
- MainPage owns the 3-second printer poll while Activity is resumed. It cancels that loop on Activity pause; the service takes over polling while Activity is paused and records request duration/errors. On Activity resume, UI polling restarts. Do not allow duplicate simultaneous polling loops.
- RC2 baseline uses a normal tap-to-open print notification. The unverified RC3 candidate at branch HEAD adds `USE_FULL_SCREEN_INTENT` and a full-screen notification/PendingIntent path; treat this as experimental until compilation, automated checks and physical Android/OEM behavior are verified. Do not assume FullScreenIntent is working merely because it is present in source.
- Do not add `REQUEST_IGNORE_BATTERY_OPTIMIZATIONS`, location, camera, media or storage permissions. `connectedDevice` prerequisites include `CHANGE_WIFI_STATE`; no Nearby Wi-Fi/location runtime prompt is needed.
- Camera snapshot interval 1500 ms while expanded/foreground; WebSocket `camera.start_monitor` heartbeat every 10 s; camera stops on Activity pause and at the existing 15-minute idle deadline.
- Preserve chamber-light G-code, Device Admin force-lock and strong-auth warning, existing print notifications, A/B camera image buffering, updater validation and `TimeSpan.TotalHours` / date-aware ETA.
- Screen timer starts after print end or first observed idle state. At 15 minutes clear KeepScreenOn and stop camera loops; latch remains released until a new printing/paused session.
- Manual update checks only in Settings: stable-only **Check version** and separate manual **Check test version (RC)**. No automatic startup/background update checks.
- No stable Release until physical Snapmaker U1 and phone verification is confirmed by the user.

## Current verification checklist
- Latest failed CI run `52502528974` exposed two compile issues in `PrinterMonitorForegroundService.cs`: ambiguous `OperationCanceledException` and ambiguous `Application.Context` resolving to `Service.Application`. Source commit `2d32fe30716ee21220e02b30587743acd03df670` qualifies the exception as `System.OperationCanceledException` and application context as `Android.App.Application.Context`. Re-run CI against this commit and require 0 warnings and 0 errors; verify manifest contains the service and connectedDevice type, required permissions only, signed APK identity and digest, new unique RC2 tag and asset.
- Test on Xiaomi 12 Android 15, Xiaomi 14 Android 17, Samsung Galaxy S26 Ultra Android 17 and Xiaomi 11T Pro Android 14.
- For each device: lock screen for at least 10 minutes, start a new print, verify background polling continues, display wakes, state returns ONLINE after unlock, and no duplicate notifications/polling. Record Xiaomi Autostart/battery restrictions only if observed.
- Preserve previous Releases and keep rollback available. Real-device verification is not proven by CI.
