# HANDOFF — Snapmaker U1 Monitor IC

> **Rule #1:** Before any GitHub inspection, code change, build or release, read this entire file from first to last line. Verify the live repository, branch, HEAD, workflows and Releases only after that. Never rely on summaries or old chat state.

## Current release state
- Latest confirmed stable: **1.1.0**, Android `versionCode=2`; Release https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0.
- Previous screen-wake test: **v1.1.4-rc.1**, app 1.1.4 / code 8, source `ecec43f4d13570be91e4b7b24b900f5d929d93eb`. Preserve its tag and APK: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.4-rc.1
- Current foreground-service candidate: app **1.1.4 / code 9**, intended test tag **v1.1.4-rc.2**. Working branch: `feature/u1-foreground-monitor-service-rc2`. Latest source commit: `2d32fe30716ee21220e02b30587743acd03df670`; latest workflow fix: `e97a061a793117c4531c16855429946b59bb3e5c`. CI run `52507215461` passed tests/build/signing but the custom manifest assertion incorrectly expected padded hex; corrected to match aapt's actual `(type 0x11)0x10` encoding. Await fresh CI before reporting/publishing APK.
- Never overwrite any existing Release, tag, APK or source archive. Do not publish stable 1.1.4 until physical printer/phone tests pass.

## Build, signing and release procedure
- .NET MAUI/C#, `net10.0-android`; signed Release ARM64 APK only.
- Preserve package ID `com.companyname.snapmakeru1monitor` and signer certificate SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Signing secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Never expose or commit them.
- CI must run all deterministic tests, ARM64 build and signed publish with warnings as errors; verify signature, identity, version, merged permissions, service declaration/type, `debuggable=false`, APK SHA-256 and Release asset digest.
- Every source commit needs a commit-pinned ZIP archive and SHA-256. Actions artifacts are traceability only; the verified APK must be attached to a new GitHub prerelease. Never use `--clobber`.

## Active scope and architecture
- Standard Android only. Do not touch LG G2 or Spool Loader source, assets or workflows.
- Foreground Android service uses `connectedDevice`, `FOREGROUND_SERVICE_CONNECTED_DEVICE`, `FOREGROUND_SERVICE` and `CHANGE_WIFI_STATE`; starts while MainActivity is foreground; uses `START_STICKY`, ongoing low-importance notification, Partial WakeLock and Wi-Fi lock.
- MainPage owns the 3-second printer poll while Activity is resumed. It cancels that loop on Activity pause; the service takes over polling while Activity is paused and records request duration/errors. On Activity resume, UI polling restarts. Do not allow duplicate simultaneous polling loops.
- On background transition to printing/paused, service requests a short screen wake and asks a live MainActivity to apply ShowWhenLocked/TurnScreenOn/KeepScreenOn. If Android has recreated only the service and no Activity exists, the wake lock can light the display briefly but cannot bypass Android's background-activity-launch restrictions; the notification offers a tap-to-open path. Do not add FullScreenIntent.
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
