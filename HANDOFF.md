# HANDOFF — Snapmaker U1 Monitor IC

> **Rule 1 — Before any work:** read this entire HANDOFF.md from the first line to the last line before inspecting or changing project files. Do not rely on snippets, keyword searches, previous chat summaries, or assumptions. After reading, verify the live GitHub repository, branch, commit, and Releases before making changes.

## Project identity

- Project: Snapmaker U1 Monitor IC
- Repository: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC
- Source repository: this repository (public).
- Default branch: `master`
- Working feature branch for the chamber-camera task: `feature/u1-camera-standard-android`
- Baseline commit for this task: `35dd1ecdcaccf74672206dc32ff9d183e4f464d7`
- Baseline project: .NET MAUI / C#, Android target `net10.0-android`.
- Application ID: `com.companyname.snapmakeru1monitor`
- Baseline display version: `1.0`
- Baseline Android version code: `1`

## Release and variant protection

The existing public release `v1.0.0` is historical and must never be overwritten, deleted, or have assets replaced.

It contains two separate Snapmaker Monitor APK assets:
- Standard Android: `Snapmaker-U1-Monitor-IC-Android.apk` (32,344,509 bytes; SHA-256 `f04d94e41316b5a07a611144f65612a68198a514be22adbb2985f3dfef1473db`).
- Legacy LG G2 / Android 5: `Snapmaker-U1-Monitor-IC-LG-G2-Android-5.apk` (32,344,509 bytes; SHA-256 `5debde41a2ed53aece925fc2cc5f51635dec4f161a678de858c857f157b9bbfb`).

**Current task scope: modify only the Standard Android variant.** Do not modify, rebuild, replace, or remove the LG G2 APK or its legacy-specific behavior. Publish any future standard APK only as a new, separate Release with a new version/tag. Preserve rollback to v1.0.0.

The repository also contains Spool Loader NFC files and Release assets. Do not modify Spool Loader source, APK assets, catalog assets, or its workflows as part of this project. In particular, do not change workflows that upload with `--clobber`.

## Verified baseline architecture

- `SnapmakerU1Monitor/SnapmakerU1Monitor.csproj` targets `net10.0-android` and currently declares runtime identifiers `android-arm;android-arm64`.
- The app currently uses a 3-second Moonraker printer-status polling loop in `MainPage.xaml.cs`.
- Printer status requests are handled by `PrinterService.cs` using the configured Moonraker base URL (default port 7125).
- The main screen and current responsive portrait/landscape layout are in `MainPage.xaml` and `MainPage.xaml.cs`.
- Existing print thumbnails use a separate HTTP client and must remain independent of chamber-camera polling.
- Android screen wake/lock behavior is implemented in `Platforms/Android/AndroidScreenController.cs`; preserve it.
- Android lifecycle is currently not exposed as app-level events by `MainActivity.cs`.
- No root `HANDOFF.md` existed at the start of this task. This file establishes the project handoff.

## Chamber camera task — approved scope

Add a collapsible **CAMERA** panel to the Standard Android main monitor screen only.

### Snapshot
- Stock U1 snapshot URL: `http://<printer_ip>/server/files/camera/monitor.jpg?t=<System.currentTimeMillis()>`.
- Poll every 1500 ms only while the camera panel is expanded, the main page is visible, and the Android activity is in the foreground.
- Add a manual Refresh action.
- Send no-cache request headers and a unique timestamp query value.
- Perform network retrieval and image validation/decoding away from the UI thread.
- If the request fails (including HTTP 404), retain the last valid image and show a small unobtrusive “Camera offline / waiting” status. Camera failures must not stop or delay the printer-status polling loop.

### Camera keep-alive
- While the camera panel is active, send JSON-RPC heartbeat every 10 seconds:
  `{"jsonrpc":"2.0","method":"camera.start_monitor","id":101}`.
- Use the existing Moonraker connection where supported, or HTTP POST to the configured printer RPC endpoint. Keep this heartbeat independent from the 3-second printer status polling.

### Chamber light
- Add an explicit chamber-light toggle.
- ON command: `SET_LED LED=cavity_led WHITE=1`.
- OFF command: `SET_LED LED=cavity_led WHITE=0`.
- Send commands through Moonraker G-code script API; report failures without crashing or stopping monitoring.

### UI and persistence
- CAMERA card contains a 16:9 image with fit-center behavior, Refresh action, and chamber-light toggle.
- Persist expanded/collapsed state using MAUI Preferences (SharedPreferences on Android).
- Stop snapshot and heartbeat loops immediately when collapsed, when the page disappears, or when the Android activity pauses. Resume them only when all active/visible conditions are true.
- Do not add Android CAMERA permission: this feature displays the printer's network camera and does not use the phone camera.

## Non-regression requirements

- Do not change the existing printer status polling interval, request, parsing, error handling, screen wake/lock, notifications, or print-thumbnail logic except where a narrowly scoped integration is essential.
- Camera and light network operations must use separate cancellation/error handling and must never block the printer-status polling task.
- Keep the existing UI usable in portrait and landscape.
- Keep all changes limited to the Standard Android project scope.
- Do not publish a release or replace any stable APK until build and physical-printer verification have passed.

## Versioning, build, verification, and handoff

- Increment `ApplicationDisplayVersion` and `ApplicationVersion` cleanly for the next Standard Android release; never reuse version code 1.
- Build the Standard Android APK for `android-arm64`; do not rebuild or distribute the legacy LG G2 APK as part of this task.
- Run available build/unit checks and verify the signed APK identity/signature and SHA-256.
- Verify on a real Snapmaker U1 stock-firmware printer: camera snapshot refresh, 10-second keep-alive, offline/404 behavior retaining last frame, manual refresh, panel persistence, foreground/background/collapse stop/start, and chamber light ON/OFF.
- Verify the original 3-second printer status updates and existing screen-management behavior remain functional.
- For every completed source commit, create a source archive tied to that exact commit SHA and record its link and SHA-256 here.
- Record every commit SHA, version name/code, build result, APK filename, APK SHA-256, signing-certificate fingerprint, source archive link/SHA-256, and test outcome in this file.
- Never overwrite an existing Release, APK, source archive, or stable artifact. Use a new version/tag and preserve rollback.

## Current task status

- Baseline checked against live GitHub on 2026-12-27.
- Working branch created from baseline commit: `feature/u1-camera-standard-android`.
- No application source code has been changed yet.
- No APK has been built or published for this task.
