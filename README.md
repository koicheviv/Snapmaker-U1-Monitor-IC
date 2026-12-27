# Snapmaker U1 Monitor IC — Android

An independent Android companion for **Snapmaker U1** owners. Connect over your local network to monitor printer status and print progress, view the chamber camera, and control the chamber light.

> This is an independent community project. It is not an official Snapmaker application and is not affiliated with Snapmaker.

## Downloads

- **Latest stable version:** [Snapmaker U1 Monitor IC v1.1.0](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.0)
- **Current test build:** [Snapmaker U1 Monitor IC v1.1.2-rc.5 — TEST](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.5) (Android versionCode 6)
- **Previous test build:** [Snapmaker U1 Monitor IC v1.1.2-rc.4 — TEST](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.2-rc.4) (Android versionCode 5)
- **All stable releases and test builds:** [GitHub Releases](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases)

Test prereleases are marked **TEST** in their release title. They are intended for validation and should not be confused with stable releases.

## Main features

- Connects to the Snapmaker U1 over the local network.
- Displays printer state, print progress, elapsed time and estimated remaining time.
- Detects a new print, wakes the phone screen and keeps it awake while the printer is working.
- Provides an optional screen auto-lock timer, 15 minutes after printing finishes or after the app detects an idle printer.
- Shows snapshots from the stock U1 chamber camera in a collapsible panel.
- Includes manual camera refresh and a chamber-light ON/OFF control.
- Stops camera polling when the camera panel is closed or the app moves to the background, independently of printer-status monitoring.

## Screen-lock setup

Screen locking requires the user to enable the relevant Android system permission; the app does not enable it silently.

- In stable v1.1.0, Android 9 and later use the Accessibility global lock action. The service is used only to request the lock action; it does not read or retrieve screen contents.
- Android 8.1 and earlier use Android Device Administrator with the Force lock policy.
- Newer test prereleases may use Device Administrator for the screen-lock action on all supported Android versions. Android can require the device PIN, pattern or password after a forced lock.

## Network, permissions and privacy

Printer monitoring and chamber-camera snapshots use the **local network** connection to the U1. The camera panel displays the printer's camera feed; it does **not** use the phone camera.

The app uses Android permissions needed for network communication, wake/screen behavior and (on Android 13+) print-start notifications. It does not request access to the phone camera, microphone, contacts, SMS, storage or location.

The version-check feature is manual and is available in newer test builds through Settings. It contacts GitHub only when the user explicitly starts a check. Stable checks look for stable Monitor releases; test builds can provide a separate manual RC check. The app verifies APK size, SHA-256, package identity and version before offering the official GitHub download. It does not silently install updates.

## Compatibility

The current Standard Android package is built for **ARM64 Android devices**. The project targets Android API 21 or later, but actual compatibility also depends on the device's CPU architecture and Android implementation.

## Feedback

Suggestions, bug reports and test results from other Snapmaker U1 owners are welcome. When reporting an issue, please include the app version, Android version and relevant screenshots or diagnostic logs.

**Repository:** https://github.com/koicheviv/Snapmaker-U1-Monitor-IC  
**Releases:** https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases
