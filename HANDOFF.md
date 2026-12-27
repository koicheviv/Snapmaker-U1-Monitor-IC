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
- Current feature branch code is not merged to `master`. No signed APK has been verified, no physical U1 camera/LED test has been completed, and no new Release has been published.
- The existing `v1.0.0` Release and both original Monitor APK assets remain unchanged. The LG G2 APK has not been rebuilt or modified.
- Fixed the >24-hour print-time display in `MainPage.xaml.cs`: elapsed and remaining durations now format using `(int)TimeSpan.TotalHours`, `Minutes`, and `Seconds`, so hours do not wrap at 24.
- ETA now captures the local current time once, adds the estimated remaining seconds, and displays `HH:mm` for today or `dd.MM HH:mm` when the estimated finish is on a later calendar day.
- Duration/ETA fix source commit: `83a1b4d74fbdf49b73cc3a5e5fc76752a819134d`.
- GitHub Actions run #9 (ID `52119047769`) completed successfully on 2026-12-27. The Android ARM64 build step succeeded with 0 warnings and 0 errors. The workflow at that time uploaded only the source archive, not an APK.
- Source archive artifact ID: `17980685533`; artifact name: `Snapmaker-U1-Monitor-IC-source-83a1b4d74fbdf49b73cc3a5e5fc76752a819134d`; download page: `https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/actions/runs/52119047769/artifacts/17980685533`; artifact SHA-256: `ebfd81b2a4a41c8cc7fb68818d8ae07bdcbfc6a8bb3eddb718ea16f71bf13b39`; expiry: 2027-03-27.
- The successful build log confirms compilation but does not confirm a distributable signed APK was collected or uploaded.
- Next packaging task: update the Standard Android workflow to publish an ARM64 APK signed with the original application's existing keystore. Use GitHub Actions secrets named `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, and `ANDROID_KEY_PASSWORD`. The base64 secret contains the original keystore bytes. Never put the keystore or passwords in source control or chat.
- Package version remains `1.1.0` / Android version code `2`. Upload APK and commit-pinned source ZIP as Actions artifacts first. Do not modify or add assets to `v1.0.0`; create a separate `v1.1.0` Release only after signed APK identity/signature/hash and physical-printer verification have been completed.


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

### Current Standard Android publication gate

- Successful signed ARM64 build: Actions run #13, ID `52128297179`, commit `717cdf6e51b1cbb535e15d6574099236e446b04e`.
- Build artifact exists, but an Actions artifact is not a public Release asset.
- Physical Snapmaker U1 camera/LED/behavior verification has not yet been recorded.
- Therefore `v1.1.0` must not be published until that physical verification is completed and its result is recorded. The publishing mechanism above is ready to use after the gate is satisfied.

### Confirmed repository state when this procedure was added

- Feature branch `feature/u1-camera-standard-android` head: `717cdf6e51b1cbb535e15d6574099236e446b04e`.
- Existing Monitor Release `v1.0.0` is present and must remain unchanged.
- Spool Loader Releases in this same repository demonstrate that Release assets are uploaded successfully through GitHub Actions/GitHub CLI. Their tags are separate from the Monitor version tags.
