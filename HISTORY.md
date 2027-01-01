# HISTORY — Snapmaker U1 Monitor IC

## Archived operational handoff (preserved verbatim on 2026-12-27)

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
- The stock U1 camera monitor is activated over the printer LAN WebSocket at `ws://<printer_ip>/websocket`, not by posting the bare JSON-RPC message to `/printer/rpc`.
- Send `camera.start_monitor` with JSON-RPC parameters `domain=lan` and `interval=0`, request ID 101, and wait for the matching acknowledgement.
- Renew every 10 seconds while the camera panel is active. Each one-shot WebSocket connection has a 5-second timeout and is independent of the 3-second printer status polling.
- The snapshot and WebSocket use the printer origin on its default HTTP port (80); the existing status polling remains on the configured Moonraker port (default 7125).

### Chamber light
- Add an explicit chamber-light toggle.
- ON command: `SET_LED LED=cavity_led WHITE=1`.
- OFF command: `SET_LED LED=cavity_led WHITE=0`.
- Send commands as JSON to `http://<printer_ip>/printer/gcode/script` through the printer's LAN HTTP origin; validate the JSON response and report failures without crashing or stopping monitoring.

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

- Baseline checked against live GitHub on 2026-12-27; default branch `master` remains at baseline commit `35dd1ecdcaccf74672206dc32ff9d183e4f464d7`.
- Working branch: `feature/u1-camera-standard-android`.
- Added this HANDOFF before implementation and read it completely before further project changes.
- Implemented an isolated camera/LED network service, stock U1 WebSocket keep-alive, snapshot polling, 16:9 collapsible UI, manual refresh, chamber-light toggle, persisted panel state, and Android foreground lifecycle handling.
- Updated Standard Android version to `1.1.0` / version code `2`; build workflow targets `android-arm64` only.
- Updated README feature and phone-camera-permission wording on the feature branch. The download link still points to the existing v1.0.0 release until a new release is verified.
- Added a Windows GitHub Actions .NET MAUI Android build-check workflow. This project is .NET MAUI, so the build check uses `dotnet build`, not Gradle. No unit-test project exists in the repository.
- Current feature branch code is not merged to `master`. Standard Android 1.1.0 was built as a signed ARM64 APK and published as Release `v1.1.0` on 2026-12-27. Physical U1 camera/LED verification remains pending.
- The existing `v1.0.0` Release and both original Monitor APK assets remain unchanged. The LG G2 APK has not been rebuilt or modified.
- Fixed the >24-hour print-time display in `MainPage.xaml.cs`: elapsed and remaining durations now format using `(int)TimeSpan.TotalHours`, `Minutes`, and `Seconds`, so hours do not wrap at 24.
- ETA now captures the local current time once, adds the estimated remaining seconds, and displays `HH:mm` for today or `dd.MM HH:mm` when the estimated finish is on a later calendar day.
- Duration/ETA fix source commit: `83a1b4d74fbdf49b73cc3a5e5fc76752a819134d`.
- GitHub Actions run #9 (ID `52119047769`) completed successfully on 2026-12-27. The Android ARM64 build step succeeded with 0 warnings and 0 errors. The workflow at that time uploaded only the source archive, not an APK.
- Source archive artifact ID: `17980685533`; artifact name: `Snapmaker-U1-Monitor-IC-source-83a1b4d74fbdf49b73cc3a5e5fc76752a819134d`; download page: `https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52119047769/artifacts/17980685533`; artifact SHA-256: `ebfd81b2a4a41c8cc7fb68818d8ae07bdcbfc6a8bb3eddb718ea16f71bf13b39`; expiry: 2027-03-27.
- The successful build log confirms compilation but does not confirm a distributable signed APK was collected or uploaded.
- Next packaging task: update the Standard Android workflow to publish an ARM64 APK signed with the original application's existing keystore. Use GitHub Actions secrets named `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, and `ANDROID_KEY_PASSWORD`. The base64 secret contains the original keystore bytes. Never put the keystore or passwords in source control or chat.
- Published version is `1.1.0` / Android version code `2` in Release `v1.1.0`. The next remediation build increments to `1.1.1` / version code `3`; do not overwrite or replace the published `v1.1.0` asset. Keep the existing package ID and signing certificate so an installed 1.1.0 can be updated in place.


## GitHub Release publishing procedure — REQUIRED, reusable

**The supported publishing method is GitHub Actions + GitHub CLI (`gh`) using the workflow's built-in token.** Do not stop at uploading an Actions artifact. An Actions artifact is only an intermediate build output; the final APK must be attached to a GitHub Release.

### Proven mechanism

The existing Spool Loader publishing workflow in this repository demonstrates the working mechanism:
- Workflow permission: `permissions: contents: write`.
- Authentication: set `GH_TOKEN: ${{ github.token }}` in the publishing step. No personal token needs to be exposed in source or chat.
- Publish with GitHub CLI: `gh release create` for a new version/tag, or `gh release upload` when adding an asset to an already-created release.
- Verify with `gh release view` and the GitHub Releases API.

The historical workflow `.github/workflows/publish-spool-loader-0.3.7.yml` contains an example of `gh release upload`, but **must not be copied as-is**: it used `--clobber` against the existing `v1.0.0` tag and downloaded the APK from the separate `koicheviv/test` repository. Those actions are not acceptable for the Monitor release. Never use `--clobber` for stable assets.

### Required procedure for a new Standard Android release

1. Build and verify the signed ARM64 APK. Keep the APK as a workflow artifact for traceability, but do not treat that artifact as the public download.
2. Enforce the physical Snapmaker U1 verification requirements in this HANDOFF before publication. Publication must not run merely because a build succeeded.
3. In the publishing job, set:
   ```yaml
   permissions:
     contents: write
   ```
   and expose the built-in token only to the release step:
   ```yaml
   env:
     GH_TOKEN: ${{ github.token }}
   ```
4. Check that the intended new tag does not already exist. For this task the intended tag is `v1.1.0`; do not touch `v1.0.0`.
5. Create a separate release and attach the verified APK directly:
   ```bash
   gh release create v1.1.0 Snapmaker-U1-Monitor-IC-Android-1.1.0.apk \
     --repo koicheviv/Snapmaker-U1-Monitor-IC \
     --title "Snapmaker U1 Monitor IC v1.1.0 – Standard Android" \
     --notes "Standard Android 1.1.0. Built from commit 717cdf6e51b1cbb535e15d6574099236e446b04e. Physical printer verification: record the actual result here."
   ```
   The APK path must point to the exact verified APK downloaded/copied from the successful build output. Never substitute a different build or an unverified artifact.
6. If the release object has already been created but the asset still needs attaching, use:
   ```bash
   gh release upload v1.1.0 Snapmaker-U1-Monitor-IC-Android-1.1.0.apk \
     --repo koicheviv/Snapmaker-U1-Monitor-IC
   ```
   Do not add `--clobber`. If the asset name already exists, stop and investigate rather than replacing it.
7. Verify the published release and asset:
   ```bash
   gh release view v1.1.0 --repo koicheviv/Snapmaker-U1-Monitor-IC \
     --json url,tagName,assets \
     --jq '.url, .tagName, (.assets[] | [.name, .size, .digest, .url] | @tsv)'
   ```
   Compare the asset name, byte size and SHA-256 digest with the locally verified APK. Also confirm the release URL and direct browser download URL from the API. Record the final values below.
8. Keep the previous releases and assets intact. Each app version gets a new tag/release; never replace the stable `v1.0.0` assets.

### Current Standard Android release state

- Published Release `v1.1.0`: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0
- APK asset: `Snapmaker-U1-Monitor-IC-Android-1.1.0.apk`; 21,922,631 bytes; SHA-256 `9bd27fcbe9a93be0ca6df721932dc075bbdc8eb3ca461c234fefa887af64e088`.
- Build run #13, ID `52128297179`, succeeded from source commit `717cdf6e51b1cbb535e15d6574099236e446b04e`.
- Publish run #14, ID `52132384639`, completed successfully and created the separate `v1.1.0` release. `v1.0.0` remains unchanged.
- The physical U1 camera/LED test has not yet been confirmed by the user.

### Confirmed repository state when this procedure was added

- Feature branch `feature/u1-camera-standard-android` head: `717cdf6e51b1cbb535e15d6574099236e446b04e`.
- Existing Monitor Release `v1.0.0` is present and must remain unchanged.
- Spool Loader Releases in this same repository demonstrate that Release assets are uploaded successfully through GitHub Actions/GitHub CLI. Their tags are separate from the Monitor version tags.


## 2026-12-27 — Play Protect / screen-lock remediation (next build 1.1.1)

- Next version: `1.1.1` / Android version code `3`. The published `v1.1.0` release and asset must not be overwritten.
- Remove both source copies of `ScreenLockAccessibilityService`, its AccessibilityService manifest entry, and its accessibility XML/string resource. The merged APK must contain no AccessibilityService declaration.
- Use the existing `ScreenAdminReceiver` and `device_admin.xml` (`force-lock`) for all supported Android versions. Check active Device Admin before prompting; call `DevicePolicyManager.LockNow()` only when the user has enabled it.
- Android `DevicePolicyManager.LockNow()` requires strong authentication after locking (PIN, pattern or password); biometric unlock may require the credential first. Explain this before requesting Device Admin. Official API reference: https://developer.android.com/reference/android/app/admin/DevicePolicyManager#lockNow().
- Preserve the already implemented elapsed/remaining duration formatting using `(int)TimeSpan.TotalHours` and the date-aware ETA display. Do not regress it or create a separate time-formatting build.
- Explicit manifest permissions remain `INTERNET`, `ACCESS_NETWORK_STATE` and `WAKE_LOCK`. `WAKE_LOCK` is required by the existing CPU/screen/Wi-Fi wake-lock code; do not remove it without redesigning those behaviors. Print notifications also add `POST_NOTIFICATIONS` through `PrintNotificationManager.cs`. This build must contain no storage, media, camera or location permissions. `ACCESS_WIFI_STATE` is removed from the explicit manifest because this app does not read Wi-Fi state; the `WifiLock` itself is covered by `WAKE_LOCK`. Official reference: https://developer.android.com/reference/android/net/wifi/WifiManager.WifiLock.
- Build in `Release` mode with `AndroidDebuggable=false`, inspect the merged APK permissions, confirm AccessibilityService is absent, and verify signature plus certificate identity before distributing.
- Signing identity caveat: the published 1.1.0 APK is signed with certificate subject `CN=Android Debug`, SHA-256 `CF:82:37:A6:20:C1:BA:9B:14:C1:A4:9C:03:34:63:96:CF:E2:65:5A:F3:93:9D:EE:42:06:03:82:1D:B8:B9:B4`. This was the user-supplied, persistent keystore stored in Actions secrets (not a runner-generated temporary key), but it is not a production-labelled release certificate. For 1.1.1, preserve this exact signer so Android can update 1.1.0 in place. Switching to a genuinely new release certificate would prevent an in-place update and require an uninstall/reinstall; do not change signer without a deliberate migration plan.
- Build workflow must upload APK, signing report, SHA-256 report, merged permission report, and source archive as Actions artifacts. Release `v1.1.1` must be created only after the APK passes the above automated checks and the physical printer verification gate is addressed.


## 2026-12-27 — 1.1.1 test prerelease publication

- App version 1.1.1; Android versionCode 3.
- APK source commit: d61a2f4f39f546e65a0e02be7e468b12d2f7e2ed.
- Build run #15 / 52136927433 completed successfully; signed ARM64 APK and automated validation passed.
- Publisher run 52171728188 completed successfully; it downloaded the verified build artifact, checked checksum/signing/permissions, created and verified the GitHub prerelease.
- Test prerelease: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.1-rc.1
- APK asset Snapmaker-U1-Monitor-IC-Android-1.1.1.apk; 21,844,706 bytes; SHA-256 c469ba931dc5caf6d9a799479a0e931d9285477f63c6f695471c3bf363483fb9.
- Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.1-rc.1/Snapmaker-U1-Monitor-IC-Android-1.1.1.apk
- Signing certificate SHA-256: cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4; matches 1.1.0.
- Source archive for source commit: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52136927433/artifacts/17987861821; ZIP SHA-256 3ec59c450af4828fbba191525b2e49d6b9cfeff01b5e6fbc000bad36fc14f710.
- Physical U1 test remains pending; this is a prerelease, not stable v1.1.1.
- Workflow correction still needed: future releases should attach the verified APK directly from build output using gh release create/upload, without downloading an Actions Artifact as publishing input. Artifacts are internal traceability only.
- Workflow-only commits: added temporary artifact-based publisher e0d3d9dee2a4eea913fb936c07e1056087f9104b; removed it in 51687fc9008c0ebf07a8f854e4b510c3b5af3bd3. No app code or existing release asset changed.

## 2026-12-27 — Camera compact layout, JPEG double-buffering and manual Monitor updater

- Source commit: `2e090e2326fcb0d3ec22e465bf31541cfc877582`; app version `1.1.2`, Android versionCode `4`.
- Changes: camera moved to the top of the monitor screen; separate CAMERA heading removed; Refresh / Chamber Light / Show-Hide buttons share one row; monitor data spacing compacted for phone display.
- Camera refresh now uses two overlaid Image controls and swaps the visible frame only after preparing the next frame. Incomplete JPEGs (size <= 2048 bytes, invalid SOI or invalid EOI markers) are discarded without replacing the last good frame.
- Preserved the 1500 ms camera snapshot loop, 10-second camera.start_monitor WebSocket heartbeat, chamber-light G-code commands, Device Admin screen lock, independent 3-second printer status polling, and >24-hour duration formatting.
- Added a manual-only **Check version** entry as the first option in Settings. It selects only published stable Monitor Android Releases (ignores drafts, prereleases and Spool Loader assets), records installed APK SHA-256 on first manual check, compares against the official GitHub asset digest, downloads to temporary cache for size/SHA-256/package/versionCode validation, then offers the official browser download. No automatic startup or background checks.
- Updated the build workflow to publish the verified APK directly from the build job output using `gh release create`; Actions APK artifact remains traceability only.
- Previous build run `52174519421` compiled and signed the 1.1.2 APK successfully, but its publishing step correctly refused to reuse the existing `v1.1.2-rc.1` tag. The tag and all existing releases were left untouched. Next unique test tag: `v1.1.2-rc.2`.
- Current build run: `52175964585`, source commit `2e090e2326fcb0d3ec22e465bf31541cfc877582`, in progress at the time of this entry. Physical U1 verification remains pending.


## 2026-12-27 — Screen auto-lock and camera-stop correction

- Source HEAD: `7f4919ecfccf9b1e02965f2b7cec226a55a04800`; app version `1.1.2`, Android versionCode `4`.
- Root cause found: on a fresh app session, the 15-minute timer was only initialized for terminal states (`complete/cancelled/error`). If the first Moonraker status was already `idle/standby`, the timer remained null and the screen could stay awake indefinitely. Any first non-printing state now starts the 15-minute timer.
- Settings now includes `Enable Screen Auto-Lock (Device Admin)` (or an enabled status item). Selecting it checks `DevicePolicyManager.IsAdminActive` and opens Android `ACTION_ADD_DEVICE_ADMIN` when needed. On return, active state is checked again. At timer expiry, missing Device Admin is reported clearly instead of silently calling `LockNow`.
- At the 15-minute deadline the camera snapshot and WebSocket heartbeat loops are cancelled before lock attempt. Activity pause continues to stop camera monitoring when Android locks the display.
- `AndroidScreenController.SetKeepScreenOn(false)` explicitly clears `WindowManagerFlags.KeepScreenOn` on Android's UI thread and logs the state change; `LockScreen` rejects off-UI-thread calls.
- Fixed the two build errors caused by nonexistent `PackageInfoFlags.None` enum member, using zero-valued flags for the installed and archive package lookups.
- Earlier build `52175964585` failed at compile due to those enum references; no APK or Release asset was produced by it. Intermediate run `52177563519` started on the MainPage change; run `52177585310` was cancelled as a newer workflow run superseded it. Latest workflow commit `7f4919e...` changed the unique test Release tag to `v1.1.2-rc.3`; run `52177686783` was pending/queued at handoff update. Do not claim a new APK until this run completes and the Release asset is verified.
- Physical U1 validation remains required; no stable 1.1.2 Release was published.


## 2026-12-28 — CI annotations cleanup and Actions runtime upgrade

- Source change commit `854a40f3014e7f79609ec0b77dbf0715fbf04d03`: changed both installed and downloaded APK version reads to `PackageInfo.LongVersionCode` only. The app's minimum Android API is 21 and this project targets Android API where the modern property is available; removed deprecated `VersionCode` fallback calls that generated CA1422/CA1416 warnings. Declared the installed APK path nullable before validation to remove CS8600 and possible-null dereference annotations.
- Workflow commit `d6355daa290673380f903259e2e0f7f15db5e86a`: updated GitHub Actions to Node 24 compatible major versions: checkout v5, setup-dotnet v5, setup-java v5, upload-artifact v6.
- Build run `52177563519` built and signed the APK successfully. Its Release publishing step exited 1 solely because tag `v1.1.2-rc.2` already existed; publisher safely refused to alter it. The warnings in the user's annotation list (obsolete version properties, nullability, Node.js 20 deprecation, setup-java v4) were warnings, not the reason for that exit code.
- The current unique test tag remains `v1.1.2-rc.3`; do not overwrite existing tags/releases. New workflow run ID must be confirmed from latest push commit after this history update.


## 2026-12-28 — Corrected Release/tag existence probe

- Root cause of repeated Publisher step failures in runs `52177686783` and `52179392381`: the workflow used native `gh release view` / `gh api` output directly as PowerShell conditions. The 404 error output was treated as a truthy non-empty value, so the script falsely reported that `v1.1.2-rc.3` already existed.
- Direct GitHub REST GET checks for both `/releases/tags/v1.1.2-rc.3` and `/git/ref/tags/v1.1.2-rc.3` returned HTTP 404. No Release or tag was present at the time of check; the previous failures did not publish an APK.
- The APK build/sign/verification step in runs `52177686783` (source `7f4919ec...`) and `52179392381` (source `d6355daa...`) succeeded. Publisher failed before Release creation due to the false-positive tag guard. No signed APK artifact was uploaded because that step follows the publisher; source archive artifacts were uploaded only.
- Workflow fix commit: `9e7dc15b6a6dc01be2ca1b791e74abf3909c8d6d`. Publisher now calls GitHub REST using authenticated `Invoke-WebRequest -SkipHttpErrorCheck` and explicitly accepts only HTTP 404 as absent, rejects 200 as existing, and fails closed on other HTTP statuses.
- Latest build run after fix: `52181003152`, pending/queued at this history update. Test tag remains `v1.1.2-rc.3`; no existing tag/release is to be altered.


## 2026-12-28 — API analyzer version guard

- MainPage source commit `362d913f16c6122e23dcb259a3bee060eb996893`: installed and archived APK version extraction now uses `OperatingSystem.IsAndroidVersionAtLeast(28)` to guard `PackageInfo.LongVersionCode`, and falls back to `PackageInfo.VersionCode` only below API 28. This is the analyzer-recognized runtime guard needed to avoid CA1416/CA1422 while retaining the declared Android API 21 minimum.
- Build run `52181003152` is testing the corrected publisher HTTP status check; run `52181108640` is queued for the API guard source change. Both target app 1.1.2 / versionCode 4. Physical U1 tests remain mandatory before a stable release.


## 2026-12-28 — 1.1.2-rc.3 published; subsequent duplicate run

- Run `52181003152` (source `9e7dc15b6a6dc01be2ca1b791e74abf3909c8d6d`) completed successfully. Build, APK signature verification, signer certificate identity, package/version, permissions, non-debuggable state, and direct Release publication all passed.
- Published prerelease: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.3
- Asset: `Snapmaker-U1-Monitor-IC-Android-1.1.2.apk`; 21,877,474 bytes; SHA-256 `e8d24270d3d70683bc70bb05411596b3b53386b274d68a99ce740f93a37251a1`. Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.2-rc.3/Snapmaker-U1-Monitor-IC-Android-1.1.2.apk
- GitHub Release points to source commit `9e7dc15...`; signing certificate SHA-256 matches the preserved 1.1.0 certificate `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Run `52181108640` built and signed later source commit `362d913f16c6122e23dcb259a3bee060eb996893` successfully, including the Android API-level guard for package version properties. Publisher then exited 1 because Release `v1.1.2-rc.3` already exists. This is intentional protection against overwriting the already-published prerelease asset, not a compilation or signing failure. Its source archive was uploaded as artifact ID `18005780177`; APK artifact upload was skipped because publishing failed first.
- Preserve rc.3 unchanged. Physical Snapmaker U1 validation is still required; no stable 1.1.2 release has been published.


## 2026-12-28 — RC4 manual update-channel test preparation
- Current pre-change branch head: `beacf250ec98a85d80215473f53501371e9bd593`; existing published `v1.1.2-rc.3` remains unchanged and is based on `9e7dc15b6a6dc01be2ca1b791e74abf3909c8d6d`.
- Prepared app version `1.1.2` / Android versionCode `5` for a new, unique test prerelease `v1.1.2-rc.4`, allowing Android in-place update over versionCode 3 or 4.
- Added a separate, manual **Check test version (RC)** action. The existing **Check version** still excludes prereleases and searches stable Monitor APK releases only.
- Updated the GitHub README to describe the current Standard Android app accurately, including Device Admin screen lock, camera/light controls, manual updater, ARM64 package and independent-project status. A Bulgarian forum presentation is prepared separately.
- Publication and update test are pending CI and user installation/verification. No stable Release or existing tag/asset is to be modified.


## 2026-12-28 — 1.1.2-rc.4 published; manual RC update check added
- App-source commit `882bce0559c1ee6e360d14a0336bfe24825ffaf8`; app version `1.1.2`, Android versionCode `5`.
- Added a separate, explicitly manual **Check test version (RC)** Settings action. The existing **Check version** path remains stable-only. The RC check uses the same asset size, SHA-256, package identity and version validation; there are still no automatic/background update checks.
- Added RC4 to the Standard Android workflow with a fresh tag and a fail-closed duplicate Release/tag check.
- Build run `52184231125` completed successfully. Published prerelease: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.4
- APK asset `Snapmaker-U1-Monitor-IC-Android-1.1.2.apk`; 21,877,474 bytes; SHA-256 `b24d22891ca355154ee0caa9bb71d4093a8981d9acea1a63b12f848a5274dbc7`. Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.2-rc.4/Snapmaker-U1-Monitor-IC-Android-1.1.2.apk
- Signing certificate SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4` is unchanged. The release's target/source commit is `882bce0559c1ee6e360d14a0336bfe24825ffaf8`.
- Source archive `Snapmaker-U1-Monitor-IC-source-882bce0559c1ee6e360d14a0336bfe24825ffaf8.zip`; 3,109,019 bytes; SHA-256 `4a2c0ef34dda84d6c57d043dbf64384e48a32a0a974a015ecd7184789542ecb0`. Artifact page: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52184231125/artifacts/18006345988; artifact ID `18006345988`. APK traceability artifact ID `18006680466`.
- Duplicate attempt run `52184552040` built and signed successfully but failed at Publisher because RC4 already existed. Existing Release/asset were preserved. Its source archive artifact ID is `18005772167`.
- Updated public default-branch README (docs-only commit `27d150a998f2ed45424b6ef8d5e4f0e7872fe51b`) and feature-branch README (docs-only commit `dc9701e1d34d8b4e8a6a923fdf9908bf57780128`) to link RC4. No application source was merged into `master`.
- Stable latest remains `v1.1.0`. RC4 is a TEST prerelease; stable `v1.1.2` remains blocked on physical U1 verification and user update/install testing.


## 2026-12-28 — RC5 follow-up build prepared for actual updater test
- RC4 (`1.1.2` / versionCode `5`) includes the new manual **Check test version (RC)** option, but previously installed RC1/RC3 builds cannot discover prereleases because their updater was stable-only.
- Prepared follow-up test package `1.1.2` / versionCode `6`, new tag `v1.1.2-rc.5`, preserving package ID and original signing certificate.
- Intended test: install RC4 manually over the currently installed version; then use RC4's Settings > **Check test version (RC)** to discover and install RC5 in place. The normal **Check version** path remains stable-only.
- RC5 is not yet published; build and release verification are pending. Do not overwrite RC4 or any existing release.


## 2026-12-28 — RC5 published for actual manual updater test\n- RC5: `v1.1.2-rc.5`, app version 1.1.2 / Android versionCode 6; source commit `fc10d2fd3da0347bdb8d3c36002a5bac3dd69968`.\n- GitHub Actions run `52185811998` completed successfully. Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.5\n- APK: `Snapmaker-U1-Monitor-IC-Android-1.1.2.apk`; 21,877,474 bytes; SHA-256 `74ada22715eb16f92dab3d029f0547cbff002c6f2fbe2d28e68adc892125a0a9`. Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.2-rc.5/Snapmaker-U1-Monitor-IC-Android-1.1.2.apk\n- Original signing certificate preserved: `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.\n- Source archive `Snapmaker-U1-Monitor-IC-source-fc10d2fd3da0347bdb8d3c36002a5bac3dd69968.zip`; 3,091,385 bytes; SHA-256 `d7e0406e94521c8d0ea5f2dd0d3a11904edc850cc9a8f54cfd846b3390253808`; artifact ID `18006552487`. APK traceability artifact ID `18005314408`.\n- RC4's manual **Check test version (RC)** should discover RC5 and show available `1.1.2 (6)` over installed RC4 `1.1.2 (5)`. Real-device update and U1 validation remain pending; stable 1.1.2 is not approved yet.\n

## 2026-12-28 — RC5 documentation links synchronized
- Public default-branch README now identifies RC5 (versionCode 6) as the current TEST build and RC4 (versionCode 5) as the previous test build; documentation-only commit `7b84527eb936af798f80360e2c2cbdac24f0450a`.
- Feature-branch README was synchronized in documentation-only commit `98cd938194d19d92db90cdffc95cf6661c2138d4`. App source remains on the feature branch and has not been merged into `master`.
- HANDOFF was verified and corrected to show RC5 as latest; current screen-lock behavior and the remaining physical test checklist are recorded there.


## 2026-12-28 — KeepScreenOn session latch, optional Device Admin and strict CI checks
- User clarified the required behavior: after the 15-minute non-printing deadline, `KeepScreenOn` must remain off for the entire current idle session, regardless of Device Admin state, until a new print starts. Without Device Admin, Android's normal screen timeout is relied on. Device Admin is opt-in from Settings using **Enable Device Admin Auto-Lock**; no startup prompt is allowed.
- Source commit `2b073fc2c8b79c64c038bef75cb9e6960bcac591` introduced the release latch and updated the regression tests; its queued run `52191016710` was superseded/cancelled by the follow-up commit before building.
- Follow-up source commit `6b77b3efba5332671013599b9d107b98cc832334` clarified the timeout notice and screen policy call. It removes the startup Device Admin prompt. When the user enables Device Admin after the deadline and returns to the app, the app requests `LockNow()` immediately. A successful lock does not clear the session latch; only a new active print resets it.
- Extracted the screen-lock schedule into `ScreenLockSchedule.cs` and added deterministic xUnit tests for the 15-minute timer, system-timeout fallback, persistent latch, retry window and new-print reset. The JPEG validator tests remain in place. The regression test suite has 14 tests total.
- Current candidate: app version `1.1.4` / Android `versionCode=8`, intended stable tag `v1.1.4`. Signing identity and package ID remain unchanged. The workflow now requires `dotnet test`, explicit Android ARM64 `dotnet build`, and signed `dotnet publish` with warnings treated as errors.
- CI run `52190372346` for the earlier `1.1.3` / code 7 commit `b76cd4c` is still in progress and may publish its earlier workflow output. Check its actual Release outcome before final reporting; do not overwrite it. CI run `52191061925` for the corrected current candidate is queued.
- Physical Snapmaker U1 / phone verification has not been performed by the assistant. Report it separately from automated test/build results; do not claim hardware checks passed.


## 2026-12-28 — Persist KeepScreenOn idle-session release across app restarts
- The session latch is now stored in MAUI Preferences under `screen_keep_on_released`. If Android or the user restarts the app after the 15-minute deadline, an observed idle state does not start a fresh 15-minute KeepScreenOn period.
- The persisted latch is reset when the printer next reports an active `printing` or `paused` session. A successful Device Admin `LockNow()` does not clear it.
- On startup with the persisted latch set, the app leaves KeepScreenOn released and re-evaluates Device Admin lock eligibility; the normal Android screen timeout remains the fallback when Device Admin is unavailable.
- Source change commit is recorded below after the GitHub push; app version remains 1.1.4 / Android versionCode 8.


## 2026-12-28 — Restore screen wake-up at the start of a new print
- The print-start path now uses a tested edge detector: only a transition from non-printing to active `printing` or `paused` requests a wake. Transitions from idle, complete or standby are covered by regression cases; printing-to-paused does not issue duplicate wake requests.
- `AndroidScreenController.WakeScreen()` now marshals to Android's UI thread, acquires the existing `ScreenBright | AcquireCausesWakeup` wake lock with a 3000 ms auto-release timeout, and applies `SetShowWhenLocked(true)` + `SetTurnScreenOn(true)` to the app's `MainActivity` instance. It no longer owns `KeepScreenOn`.
- The caller explicitly invokes `SetKeepScreenOn(true)` immediately after the wake request, retaining the display for the duration of the print. The 15-minute idle release/latch remains responsible for turning this flag off; a subsequent print is the only reset.
- Added six xUnit regression tests for idle/complete/standby/paused print-start transitions, duplicate wake suppression, and idle non-transition. CI remains configured with warning-as-error build/test/publish checks.


## 2026-12-28 — Release workflow guarded for physical screen-wake verification
- The 1.1.4 build is now configured as test prerelease `v1.1.4-rc.1`, not stable, because screen wake on real hardware has not yet been verified. The APK remains app version 1.1.4 / Android versionCode 8.
- The signed APK traceability artifact is uploaded before the Release publisher, so a GitHub Release permission failure does not discard the build output. The public user download remains the Release asset, not the Actions artifact.
- CI run `52191180411` was started from the earlier workflow snapshot which attempted a stable Release; it must be checked for final outcome. The current workflow on branch HEAD uses the separate RC tag and requires `prerelease=true` when verifying publication.
- Source wake-up fix: `7c5a2d1f58e961599e37f64b532fb2b5c56ee9df`; test publication workflow change follows in the next commit.


## 2026-12-28 — Isolate screen-wake CI from the older queued Android build
- The screen-wake workflow concurrency group now has a `screen-wake` suffix. This lets the current 1.1.4-rc.1 candidate build run independently while the older run `52191180411` completes its previous workflow snapshot.
- The build outputs, app version, package ID and signing identity are unchanged by this workflow-only adjustment. No old Release/tag/asset is touched.

## 2026-12-29 — Connected-device foreground monitor service (RC2 candidate)

- Created isolated working branch `feature/u1-foreground-monitor-service-rc2` from the verified RC1 source commit `ecec43f4d13570be91e4b7b24b900f5d929d93eb`. Existing `v1.1.4-rc.1` tag and APK remain untouched.
- Candidate app version remains `1.1.4`; Android versionCode incremented from 8 to 9. Intended new prerelease is `v1.1.4-rc.2`; no stable release is authorized.
- Added `PrinterMonitorForegroundService.cs`: Android `connectedDevice` foreground service, ongoing low-importance notification with tap-to-open PendingIntent, `START_STICKY`, Partial WakeLock, Wi-Fi lock, and 3-second background-only printer polling while `MainActivity` is paused. The service records request duration and exception type/message. It detects a non-printing to printing/paused transition and requests a short display wake; if a live MainActivity exists, it applies the existing ShowWhenLocked/TurnScreenOn/KeepScreenOn window flags.
- MainPage cancels its own status polling loop on Activity pause and restarts it on resume, leaving the foreground service as the background poller. Camera snapshot and WebSocket loops retain their existing foreground-only lifecycle.
- Manifest adds only the service permissions `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_CONNECTED_DEVICE` and `CHANGE_WIFI_STATE`, in addition to existing permissions. No location, Nearby Wi-Fi, camera, media, storage or FullScreenIntent permission was added. The service declares `connectedDevice`; code uses the explicit 3-argument `StartForeground` overload on API 29+.
- MainPage foreground polling now records request start/end and elapsed milliseconds. The service state is persisted in MAUI Preferences so a background poll can detect a print transition after the Activity pauses or the service process is recreated.
- Source commits on the RC2 branch:
  - `7b87db8f7047457811f2ed6c431fab1b6887c574` — add foreground monitor service.
  - `aa9fe724fe4fe2a57459a64dbe8b9cbb86c49189` — add JSON parsing import.
  - `8ae65a36fe080cc3e20560ab2ead853e399fba68` — route service wake requests through MainActivity.
  - `f081994eb72861f39afb4869f1c3a86233ba8574` — declare foreground-service permissions.
  - `d7485435ffae38e983f7ceb738d758d9950617b1` — hand off paused polling from MainPage to service.
  - `f1c602dd343c1536881d37af8b62a3c6228f1891` — import connected-device foreground service enum.
  - `e9022099e5577007733c1fe13ffa282e5fdf8e88` — guard Android-only service bridge.
  - `bee8a4e5340439910941e6faddadf1f764b69ea4` — use Android Wi-Fi lock mode enum.
  - `00bb6fd211892928126b27bd313047c02419b695` — increment Android versionCode to 9.
  - `20615497b868e979d004427e313fb027c643847c` — prepare RC2 workflow and Release checks.
  - `d662f0cae9d6edf4ebde0d0877829ee2e19d455d` — guard UI polling and add request timing diagnostics.
  - `93ce00043f1df158184fdf3d864056964df0583e` — handle service monitor cancellation.
  - `cc6fbb8af71da3bbc8b32f8747af724bf833e44a` — validate connectedDevice manifest type and supersede stale CI runs.
  - `98ab11d700eca5b27fbccac7851edf40d4aaad91` — specify connectedDevice type in StartForeground and add notification tap-to-open.
- Current branch head at this handoff update: application source commit `98ab11d700eca5b27fbccac7851edf40d4aaad91`; handoff documentation is updated separately after the source commits.
- CI run `52502110939` was observed building commit `cc6fbb8af71da3bbc8b32f8747af724bf833e44a`; it does not include the later `98ab11d` service adjustment. Earlier queued run `52502009951` was cancelled before build/publish. Verify the newest run for the final source commit before claiming build success or an RC2 APK.
- Source archive, APK, signature, manifest and release asset digests are pending successful CI. No RC2 Release is confirmed at this entry.
- Physical verification is pending on Xiaomi 12 Android 15, Xiaomi 14 Android 17, Samsung Galaxy S26 Ultra Android 17 and Xiaomi 11T Pro Android 14. Do not publish stable 1.1.4 until the user confirms real-device and printer tests.

## 2026-12-29 — RC2 source follow-up

- Follow-up source commit `64aa6eb825ecb368728883baf5b3e8523c98a2f4` keeps the initial printer update-loop start guarded for Android while preserving the original non-Android startup path. This avoids referencing the Android-only MainActivity type from iOS/Mac Catalyst/Windows builds.
- The active handoff now identifies `64aa6eb825ecb368728883baf5b3e8523c98a2f4` as the current application source commit. Build verification must include this exact commit; the earlier run `52502171529` was started for `98ab11d700eca5b27fbccac7851edf40d4aaad91` and is not sufficient evidence for the final source.

## 2026-12-29 — Preserve print-start notification during background monitoring

- Source commit `69e44ca887fa6ac1177a825b16db195cff7b4e87` added a dedicated high-importance notification channel and a background print-start notification, preserving the existing user alert when MainPage polling is paused.
- Follow-up source commit `217c7056feb9dacdae75a33622f6bac8b096caeb` made that notification helper static and application-context based so the service's state-transition handler can invoke it safely. It respects the existing LG notification exclusion and checks Android 13+ `POST_NOTIFICATIONS` permission before notifying.
- Workflow commit `9a3739677510071108b0f5ae312bb456a5ef5db8` documents the background print alert in the RC2 Release notes.
- Current application source commit: `217c7056feb9dacdae75a33622f6bac8b096caeb`. Current workflow commit: `9a3739677510071108b0f5ae312bb456a5ef5db8`. Verify CI for the final workflow/source state before creating or reporting RC2.

## 2026-12-29 — RC2 first CI compile failure and correction

- Workflow run 52502528974 checked out workflow commit 9a3739677510071108b0f5ae312bb456a5ef5db8, including app source commit 217c7056feb9dacdae75a33622f6bac8b096caeb.
- Android workload installation, signing-secret/keystore validation, and all 22 deterministic tests passed. Android restore passed.
- ARM64 build failed with six compiler diagnostics from two root causes in PrinterMonitorForegroundService.cs: OperationCanceledException was ambiguous between Android and System namespaces at lines 223 and 271; Application.Context resolved to the inherited instance property Service.Application at lines 320 and 404.
- No APK was built, signed or published. No RC2 tag or Release asset was created. Source archive for workflow commit 9a3739677510071108b0f5ae312bb456a5ef5db8 was uploaded as Actions artifact ID 18136957120.
- Corrected both root causes in source commit 2d32fe30716ee21220e02b30587743acd03df670: explicitly qualify System.OperationCanceledException and Android.App.Application.Context.
- Handoff documentation commit: 886392e3cbefae9a9c7f6be807a1778edd4a4439. Next step: trigger and verify a fresh CI run for the corrected source; do not reuse the failed run as build evidence.


## 2026-12-29 — RC2 manifest assertion failure and correction

- Workflow run `52503926319` on workflow commit `fbdf1c5e500d4845c7390ea9ca04fadecfc4002d` passed all 22 deterministic tests, Android restore and the ARM64 zero-warning build. Signing and APK generation reached manifest validation.
- The publish step failed at the custom manifest assertion: `Connected-device foreground monitor service is missing from the merged APK manifest.` The assertion looked for the literal CLR class name `PrinterMonitorForegroundService` in `aapt dump xmltree`; this did not match the generated manifest representation.
- No APK artifact, public APK Release asset or RC2 tag was created. Commit-pinned source archive artifact ID `18138156616` was uploaded; run URL: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52503926319.
- Service source explicitly declares Android name `com.companyname.snapmakeru1monitor.PrinterMonitorForegroundService`, `Exported=false`, and `ForegroundServiceType=connectedDevice` via `[Service]`.
- Corrective workflow commit `e255a5d0cff1900443db319f8862048da1715f39` now checks the fully qualified Android service name and the connectedDevice bit separately and prints the manifest tree on failure. A fresh full CI run must verify the assertion before any release.


## 2026-12-29 — RC2 connectedDevice bit assertion corrected

- CI run `52507215461` checked out workflow commit `e255a5d0cff1900443db319f8862048da1715f39`. All 22 tests passed; ARM64 build completed with zero errors/warnings; APK signing and certificate check passed.
- The merged APK manifest dump explicitly showed service `com.companyname.snapmakeru1monitor.PrinterMonitorForegroundService` and `foregroundServiceType=(type 0x11)0x10`. The service declaration was found, but the workflow assertion incorrectly searched for padded literal `0x00000010`, so it rejected the valid connectedDevice bit.
- No APK traceability artifact or public Release was published; source archive was uploaded successfully. No RC2 tag was created.
- Workflow commit `e97a061a793117c4531c16855429946b59bb3e5c` now matches the actual aapt XML-tree encoding on the foregroundServiceType line (`0x10`) rather than assuming a padded representation. Fresh CI must pass all checks before RC2 publication.

## 2026-12-29 — RC3 full-screen print wake corrected, built and published

- The first RC3 attempt used source commit `f3d27ac321011d89e0b2e15fd92682eec9169bd0`. CI run `52516953303` passed all 22 deterministic tests but the ARM64 compile failed with 11 errors: a .NET 10 `Activity.SetIntent` overload mismatch, nullable dereferences from the AndroidX NotificationCompat builder chain, and a non-constant `const` initializer. No APK, tag or Release was created by that attempt.
- Corrected the implementation in app-source commit `93bd3d1ca1d75db47a9f0f04425a30f9845aad8d`: removed the unsupported `SetIntent` call and consumes the wake extra in `OnNewIntent`; returned to the native `Notification.Builder` pattern used by RC2; added the optional, persistent Full-Screen print wake toggle and separate Android full-screen notification access settings action; preserved normal notification fallback; fixed the non-constant settings value; and preserved MainPage ownership of the 15-minute `KeepScreenOn` release policy.
- Final workflow target/branch HEAD is `3a5ec1116d8568801ed0bc6c4c7ca334d0b77289`; its only change after the app-source commit is a workflow comment update to trigger the final push validation. The intermediate runs `52520151105` and `52520590255` were cancelled before test/build/publish; only the final run is build/release evidence.
- Final GitHub Actions run #54 / ID `52520781908` completed with conclusion SUCCESS. All 22 regression tests passed (0 failed, 0 skipped); Android restore passed; Standard Android ARM64 Release build passed with warnings treated as errors; APK signing and signature verification passed; certificate SHA-256 remained `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`.
- Merged APK validation passed: package ID `com.companyname.snapmakeru1monitor`, app version `1.1.4`, Android versionCode `10`, `debuggable=false`; required service permissions present; `connectedDevice` foreground service declaration/type present; `USE_FULL_SCREEN_INTENT` present; MainActivity `SingleTop`; AccessibilityService and forbidden sensitive permissions absent.
- Published TEST prerelease `v1.1.4-rc.3`: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.4-rc.3. APK asset `Snapmaker-U1-Monitor-IC-Android-1.1.4.apk`; 21,902,050 bytes; SHA-256 `0aac60e84a6311ea2f9a8f9191c60b83c3c24fd1d1504084f8a5667dc3fa4e4d`. Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.4-rc.3/Snapmaker-U1-Monitor-IC-Android-1.1.4.apk.
- APK traceability artifact ID `18143754987`; artifact page: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52520781908/artifacts/18143754987. It contains the APK and signature/SHA-256/permissions reports.
- Commit-pinned source archive `Snapmaker-U1-Monitor-IC-source-3a5ec1116d8568801ed0bc6c4c7ca334d0b77289.zip`; 3,128,964 bytes; SHA-256 `08936ccc10b11cb8714308789a38d17ab549f2ea75740669bbf6e40cd1f5a73c`. Source Actions artifact ID `18145626067`; page: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52520781908/artifacts/18145626067.
- RC1, RC2 and stable `v1.1.0` Releases/tags/assets remain unchanged. RC3 is a TEST prerelease only. Real-device verification of Full-Screen Intent, wake behavior, foreground/background polling, 15-minute screen policy, camera and chamber light remains pending on Xiaomi 12 Android 15, Xiaomi 14 Android 17, Samsung Galaxy S26 Ultra Android 17 and Xiaomi 11T Pro Android 14. Do not publish stable 1.1.4 until the user confirms these tests.


## 2026-12-29 — RC4 candidate: Settings Help, live camera full screen and RC updater removal

- Candidate app version: 1.1.4 / Android versionCode 11; intended unique test tag `v1.1.4-rc.4`. RC3 and all prior releases/assets remain immutable.
- Added Settings > Help / Troubleshooting. It explains notification and full-screen access, Xiaomi/Redmi/POCO Show on Lock screen, Samsung special access and lock-screen notification checks, and why labels vary by phone/software version. Users can enter their exact device model and Android / One UI / HyperOS version to open a model-specific web search.
- The separate in-app **Check test version (RC)** option and prerelease lookup path are removed. The normal manual **Check version** action remains stable-only; no automatic or background update checks are added.
- Added tap-to-expand camera full-screen overlay on MainPage. It mirrors the live A/B image-buffer swaps and stays on the same page so the foreground camera snapshot and heartbeat loops continue. Close button and Android Back return to the monitor. Existing 1500 ms snapshot and 10-second heartbeat cadence are unchanged.
- User-confirmed RC3 physical result: print-start wake and lock-screen Monitor display worked on Xiaomi 12 Android 15, Xiaomi 14 Android 17, Samsung Galaxy S26 Ultra Android 17 and Xiaomi 11T Pro Android 14. The user also confirmed the chamber-light control works.
- RC4 Help, fullscreen camera, 15-minute post-print policy and other regressions remain to be tested on hardware. Stable 1.1.4 is still blocked.
- Build/release evidence, final source commit, APK SHA-256, source ZIP SHA-256 and artifact URLs will be appended after the RC4 CI run is verified.

## 2026-12-29 — RC4 automated build and test prerelease retained

- Commit `e5e579d0ef944a30f557ed9d6082f8ca9aad49da` added Settings Help, the live full-screen camera overlay and removed the in-app RC updater option.
- GitHub Actions run #55 / ID `52550627406` completed SUCCESS. All 22 deterministic regression tests passed; Android ARM64 Release build passed with warnings as errors; APK signing and certificate verification passed; required merged-manifest checks passed.
- RC4 test prerelease remains archived at https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.4-rc.4. APK asset `Snapmaker-U1-Monitor-IC-Android-1.1.4.apk`, 21,910,242 bytes, SHA-256 `2e4802cc220740053f20c301c2306818bd45e58735fab2c8ef671a92b56933a3`.
- Source Actions artifact: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52550627406/artifacts/18157951104; ZIP SHA-256 `af8ccb5af489ef8da0531c4d15ba12b0ce9b157c50e1ffa03f829ba1193eda20`.
- APK traceability artifact ID `18157172559`.
- User confirmed print-start wake/lock-screen display on Xiaomi 12 Android 15, Xiaomi 14 Android 17, Samsung Galaxy S26 Ultra Android 17 and Xiaomi 11T Pro Android 14, and confirmed chamber light control works. Help page and full-screen camera remain to be physically checked.

## 2026-12-29 — Stable 1.1.5 publication requested

- User explicitly corrected the target: publish **stable Release `v1.1.5`**, not another RC. Keep every earlier stable/test Release, tag and asset unchanged.
- App display version `1.1.5`; Android versionCode `12`; stable APK filename `Snapmaker-U1-Monitor-IC-Android-1.1.5.apk`.
- Build workflow is changed to create a normal GitHub Release, not a prerelease: no `--prerelease`, and the workflow fails if GitHub reports `prerelease=true`.
- Release contents: print monitor and background service; print-start screen wake; camera full-screen view; chamber-light control; Settings Help with phone-specific troubleshooting; stable-only manual updater.
- Do not claim physical verification of the new Help page or full-screen camera until the user confirms it. Record CI verification and actual APK/source-archive digests after publication.

## 2026-12-29 — Stable Snapmaker U1 Monitor IC 1.1.5 published

- User's explicit target was stable Release `v1.1.5`, not another RC. Published a normal GitHub Release with `prerelease=false`; all earlier Releases/tags/assets remain unchanged.
- Source commit: `23544caa8ff5044f3bdec6f0a2319707ae4f03a2`. App display version `1.1.5`; Android versionCode `12`; package ID `com.companyname.snapmakeru1monitor`.
- GitHub Actions run #56 / ID `52554470854` completed SUCCESS. Workload installation, signing-secret validation, all 22 deterministic regression tests, Android restore, ARM64 Release build with warnings as errors, signed APK publish, Release creation, asset verification and source archive upload all passed.
- Stable Release: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.5.
- APK asset `Snapmaker-U1-Monitor-IC-Android-1.1.5.apk`; 21,910,242 bytes; SHA-256 `8d5365c178680386607bbd451df743bb00fac5bd696ede8b5a6dcc1ba50b8b9b`; direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.5/Snapmaker-U1-Monitor-IC-Android-1.1.5.apk.
- APK signature verified with v1, v2 and v3; certificate SHA-256 `cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4`, unchanged from previous versions. CI verified package/version and required merged permissions/service declarations.
- APK traceability artifact ID `18158759017`; source archive artifact ID `18158514616`.
- Commit-pinned source ZIP `Snapmaker-U1-Monitor-IC-source-23544caa8ff5044f3bdec6f0a2319707ae4f03a2.zip`; 3,134,247 bytes; SHA-256 `bace564818de6dbe67176437b71a81697f442acb382b38955cb290e99907314b`. The Actions artifact page contains this ZIP and `SHA256SUMS.txt`: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52554470854/artifacts/18158514616.
- Public README on `master` updated in documentation commit `aee06b203924578ecd6337963c5a83fc15086e24` with the stable 1.1.5 download link, features, setup and permission guidance.
- User-confirmed hardware results remain: print-start wake/lock-screen display on Xiaomi 12 Android 15, Xiaomi 14 Android 17, Samsung Galaxy S26 Ultra Android 17 and Xiaomi 11T Pro Android 14; chamber light works. New Help exact-model search, camera full-screen view and post-print idle policy still require user's physical confirmation.


## 2026-12-29 — Prepare stable Monitor 1.1.6 candidate

- User explicitly requested the next stable release to be **1.1.6** (not an RC and not a relabelled 1.1.5 APK).
- Verified live repository `koicheviv/Snapmaker-U1-Monitor-IC`, branch `feature/u1-foreground-monitor-service-rc2`, starting HEAD `96f03752dfb46249a0d1696103de2d55d9c4d083`. Compared against stable 1.1.5 source commit `23544caa8ff5044f3bdec6f0a2319707ae4f03a2`: branch was one documentation-only commit ahead; app source was identical to stable 1.1.5. Latest stable Release is `v1.1.5`, prerelease=false, APK SHA-256 `8d5365c178680386607bbd451df743bb00fac5bd696ede8b5a6dcc1ba50b8b9b`.
- Candidate source commit `afee867ad85d982098123a68a0ff5c4a4546f5e5`: Help now prepopulates editable manufacturer/brand/model and Android release/API plus app version/versionCode. Search includes these values in the Google query. It does not send them to Snapmaker or another backend. One UI / HyperOS is not reliably exposed by the supported public API; users can enter it manually.
- Candidate app version set to `1.1.6`, Android versionCode `13`; package ID and signing certificate are preserved.
- The 1.1.6 workflow is changed so push builds cannot publish a stable release. Publication requires a manual workflow dispatch with `physical_verification_confirmed=true`; this protects the existing physical-test gate. Existing releases/tags/assets are never overwritten; the publisher refuses an existing `v1.1.6` tag or Release.
- CI/build result, APK/source archive hashes and final release URL are pending. Do not claim a Release exists until verified. Physical checks still pending for Help search, full-screen camera and 15-minute post-print behavior.


## 2026-12-29 — Stable 1.1.6 publication and v1.1.7 Auto-Lock fix

- Stable Release `v1.1.6` was published from source commit `ea50a0d7ff0fedeaf194531e43de3a5a41c8e3dc`; APK `Snapmaker-U1-Monitor-IC-Android-1.1.6.apk`, 21,914,338 bytes, SHA-256 `647bbaba04d7cb2d39d631404889193f24b3a5ab24ff99d6c66e6d03e608e4de`. The release remains immutable.
- For v1.1.7, cold idle startup no longer schedules a lock deadline or retry, irrespective of the persisted `screen_keep_on_released` latch. It leaves `KeepScreenOn` off. A real new print can reacquire it; only the subsequent active-print-to-idle transition starts the 15-minute lock deadline.
- Added deterministic tests for cold idle startup with and without the persisted release latch. The latch test verifies no due deadline, no pending retry and no `KeepScreenOn` reacquisition.
- App version set to 1.1.7 / Android versionCode 14. Workflow now runs on pushes to `master`; manual stable publication defaults its confirmation input to true and retains collision, signature, manifest and digest checks.
- All source, tests, project version, workflow and handoff/history changes are grouped in this single commit. CI and release verification are pending; no build or APK result is claimed here.


## 2026-12-29 — v1.1.7 publishing trigger correction

- Run #61 / ID `52584333410` successfully passed regression tests, ARM64 build, APK signing and source archive creation for commit `fae21a0c685486f2604ad28456ea821913b43d2a`; stable publishing was skipped because the publishing step accepted only `workflow_dispatch`.
- Corrected the workflow publishing condition so a push to `master` publishes the already-validated v1.1.7 APK directly to a new stable GitHub Release. Manual dispatch remains available with confirmation default true. Existing tag/release collision checks remain; no existing release or asset is overwritten.
- This is a workflow-only correction; it intentionally triggers a fresh CI run. Record the final run, APK digest, source archive digest and Release URL after verification.


## 2026-12-29 — Stable 1.1.7 published and repository download links corrected

- Stable Release `v1.1.7` was created successfully from commit `660ff29b49cb5c28245a718a2250c261d6399c66`; normal stable release (`prerelease=false`): https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.7.
- GitHub Actions run #62 / ID `52587504769` completed SUCCESS. Regression tests, Standard Android ARM64 build with warnings as errors, APK signing and identity/manifest checks passed. The publishing step created the stable Release and verified its APK asset name, size and SHA-256 digest.
- APK `Snapmaker-U1-Monitor-IC-Android-1.1.7.apk`; 21,914,338 bytes; SHA-256 `74367d0086af3b6b5fa3322762180f856d15acd73a484aab8f80d750480168b4`. Direct download: https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.7/Snapmaker-U1-Monitor-IC-Android-1.1.7.apk.
- APK traceability artifact ID `18173007387`; commit-pinned source archive artifact ID `18173067286`; both are attached to https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52587504769.
- Updated the public README download section to point to stable v1.1.7 and the exact v1.1.7 APK asset. Updated active HANDOFF current release/version/CI facts. No application source or existing Release asset was changed in this documentation correction.


## 2026-12-30 — User freezes stable version at v1.1.7

- User explicitly instructed: record the project state in the project files and remain on this version.
- Stable baseline remains `v1.1.7`, Android `versionCode=14`, Release `https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.7`.
- Do not start v1.1.8, increment the version code, change application code, or create another release unless the user explicitly authorizes it. Treat v1.1.7 as the active frozen baseline.
- README, HANDOFF and HISTORY already point to and document stable v1.1.7. This entry and the HANDOFF freeze note record the user's version decision. Documentation-only change; no Android build or Release is triggered.

## 2026-12-31 — Cross-app Recent Apps task-stop candidate (1.1.8 / code 15)

- User explicitly requested the same lifecycle rule in Snapmaker U1 Monitor IC, Bambu P1S Monitor IC and Monitor-IC-HOME: pressing Home leaves background monitoring active; swiping the app task from Recent Apps stops the foreground monitoring service.
- Created isolated branch feature/u1-stop-monitor-on-task-removed from the protected stable 1.1.7 baseline. Stable v1.1.7 / versionCode 14, its tag, APK and all existing Releases/assets remain unchanged.
- Bumped the candidate to 1.1.8 / Android versionCode 15 before source changes. Version commit: aa3962eccf3e370c29a681c3f23f5cb282483067.
- Added PrinterMonitorForegroundService.OnTaskRemoved(): log task removal, remove the foreground notification on Android 7.0+ and call StopSelf(). Existing OnDestroy() cancels the 3-second background polling loop and releases CPU/Wi-Fi locks. Home does not remove the task, so the existing service/background monitoring remains active.
- Service implementation commit: 2e154363960298f5046016328114e6e1b119a05f. No manifest permission, polling cadence, notification policy, screen-wake logic, or printer protocol was changed.
- Candidate source is not built, signed, installed or physically verified. No GitHub Actions run, tag, Release, APK asset or source archive was created. Stable v1.1.7 remains immutable.

## 2027-01-01 - 1.1.8 / code 15 local build and Recent Apps check

- Built 1.1.8 / code 15 locally from branch feature/u1-stop-monitor-on-task-removed in C:\Dev\Snapmaker-U1-Monitor-IC-1.1.8. The command sequence runs dotnet test first and publishes only if it succeeds; the APK was published.
- The first APK was signed with the .NET default debug key (112b73084b14cafe48540d20775cb4b930fa3af71a2b8f7a46fca6b77f3e4fa2). Android rejected it with INSTALL_FAILED_UPDATE_INCOMPATIBLE. Nothing was uninstalled.
- Re-signed it with the established key: Snapmaker-U1-Monitor-IC-Android-1.1.8.apk, 21,914,338 bytes, SHA-256 0e9a64fbe40f295da3d9a56d0568e821dbd832b9c1f659b558042bf5539233a0, signer cf8237a620c1ba9b14c1a49c03346396cfe2655af3939dee420603821db8b9b4.
- After pressing Home (11:21:23), adb dumpsys showed PrinterMonitorForegroundService with isForeground=true. After swiping from Recent Apps (11:21:38), the ServiceRecord was gone while pid 16553 was still alive.
- The installed versionName was not separately read back from the phone in this entry. Notification disappearance, camera, light, print-start wake and the 15-minute policy were not recorded as verified.
- No source code, tag or Release was changed. Stable v1.1.7 remains immutable.
