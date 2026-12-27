# Snapmaker U1 Monitor IC — Android

A lightweight Android companion for monitoring a **Snapmaker U1** over your local network. It keeps printer status visible, follows print progress, and adds quick access to the U1 chamber camera and light.

> **Independent community project.** This is not an official Snapmaker application and is not affiliated with Snapmaker.

## Download

- **Latest stable release:** [Snapmaker U1 Monitor IC v1.1.0](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0)
- **Current test build:** [Snapmaker U1 Monitor IC v1.1.2-rc.5 — TEST](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.5) (Android versionCode 6)
- **Previous test build:** [Snapmaker U1 Monitor IC v1.1.2-rc.4 — TEST](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.4) (Android versionCode 5)
- **All releases and test builds:** [GitHub Releases](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases)

Test prereleases are clearly marked **TEST**. They are intended for validation and should not be confused with stable releases.

## What it does

- Connects to the Snapmaker U1 over the local network.
- Displays printer state and print progress, including elapsed time and estimated remaining time.
- Detects print starts, wakes the phone screen, and keeps it awake while the printer is working.
- Can automatically lock the phone 15 minutes after printing finishes or when the app detects an idle printer state. Android Device Administrator permission must be enabled by the user.
- Displays live snapshots from the U1 chamber camera in a collapsible panel.
- Provides manual camera refresh and a chamber-light ON/OFF control.
- Stops camera polling when the camera panel is closed or the app moves to the background, independently of printer-status monitoring.
- Includes a manual version check in Settings. Stable checks look only for stable Monitor releases. Test builds may also provide a separate manual RC check.

## Network, permissions and privacy

Printer monitoring and camera access use the **local network** connection to the U1. The app displays the printer's camera feed; it does **not** use the phone camera.

The app uses the Android permissions required for network communication, screen/wake behavior and (on Android 13+) print-start notifications. It does not request access to the phone camera, microphone, contacts, SMS, storage or location.

Automatic screen locking is optional. To use it, enable **Screen Auto-Lock (Device Admin)** in the app's Settings and approve Android's Force lock administrator permission. Android may require the device PIN, pattern or password after the screen is locked.

The version check is manual and is started only from Settings. It checks GitHub Releases and verifies the APK's published size, SHA-256 fingerprint, package identity and version before offering the official download. The app does not silently install updates.

## Compatibility

The current Standard Android package is built for **ARM64 Android devices**. The project targets Android API 21 or later, but actual compatibility also depends on the device's CPU architecture and Android implementation.

## Feedback

Suggestions, bug reports and test results from other Snapmaker U1 owners are welcome. Please include the app version, Android version and relevant screenshots or diagnostic logs when reporting a problem.

**Repository:** https://github.com/koicheviv/Snapmaker-U1-Monitor-IC  
**Releases:** https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases
