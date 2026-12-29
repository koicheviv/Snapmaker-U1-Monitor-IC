# Snapmaker U1 Monitor IC — Android

An independent Android companion for **Snapmaker U1** owners. Monitor the printer over your local network, see live print progress, wake the phone display when a print starts, view the chamber camera full screen and control the chamber light.

> This is an independent community project. It is not an official Snapmaker application and is not affiliated with Snapmaker.

## Download

**Latest stable release: [Snapmaker U1 Monitor IC v1.1.7](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/tag/v1.1.7)**

[Download the Android APK](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases/download/v1.1.7/Snapmaker-U1-Monitor-IC-Android-1.1.7.apk)

[All releases and archived test builds](https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases)

## Features

- Live printer state, print progress, elapsed time, remaining time and estimated finish.
- Screen wake when a new print begins, with lock-screen display support where Android and the phone manufacturer allow it.
- Background printer monitoring through an Android connected-device foreground service.
- 15-minute post-print idle policy that releases the app's KeepScreenOn request; optional Device Admin can request an immediate lock.
- Stock Snapmaker U1 chamber-camera snapshots with a tap-to-open full-screen live view.
- Manual camera refresh and chamber-light ON/OFF control.
- Settings Help with manufacturer-specific troubleshooting and web search using the exact phone model and Android / One UI / HyperOS version.
- Manual **Check version** in Settings checks stable Monitor releases only. There is no in-app RC update channel and no automatic background update check.

## First-time setup

1. Connect the phone and Snapmaker U1 to the same local network.
2. Open the app and enter the printer IP address. The default Moonraker port is `7125`.
3. Allow app notifications. On Android 14 and newer, also allow **Full-screen notifications** for the app under Android's Special app access, if available.
4. To let the app appear on the lock screen, enable the relevant manufacturer permission:
   - **Xiaomi / Redmi / POCO:** App info → Other permissions → **Show on Lock screen** → Allow. Depending on HyperOS/MIUI version, this may be under Settings → Apps → Manage apps or Privacy protection.
   - **Samsung Galaxy:** Settings → Apps → Special access → **Full-screen alerts / Full-screen notifications**. Also allow the app's notifications on the lock screen.
5. The Settings → Help section contains these steps and a search for the exact phone model and software version. Menu names vary between Android, One UI and HyperOS versions.

## Screen behavior

When a new print starts, the app requests that Android wake the display and show the monitor. Manufacturer restrictions and Android notification permissions may affect whether it can appear above the lock screen.

During printing, the app maintains its screen-on request. After printing ends, the existing 15-minute idle policy releases that request. When optional Device Admin Auto-Lock is enabled, the app may request an immediate lock; otherwise the phone uses its normal Android screen timeout. Android may require the device PIN, password or pattern after an immediate lock.

## Camera and chamber light

The camera panel displays snapshots from the printer's built-in chamber camera. It does **not** use the phone camera. Tap the image to open the full-screen view; camera frames continue to refresh while the app is in the foreground. Camera polling stops when the camera panel is hidden or the app moves to the background.

The chamber-light control sends the existing Snapmaker U1 chamber-light command over the local network.

## Network, permissions and privacy

Printer status, camera snapshots and chamber-light commands communicate with the printer over the local network. The app does not use the phone camera or microphone and does not request contacts, SMS, storage or location access.

Android notification, wake-lock and foreground-service permissions are used for their respective features. The app does not silently install updates. A version check runs only when the user explicitly selects **Check version** in Settings; it checks stable Monitor releases and validates the official APK's size, SHA-256, package identity and version before offering the download.

## Compatibility

The published Standard Android APK is built for **ARM64 Android devices**. The project targets Android API 21 or later; actual behavior also depends on the device manufacturer and Android implementation.

## Feedback

For a bug report, include the app version, phone model, Android / One UI / HyperOS version and relevant screenshots or diagnostic logs.

**Repository:** https://github.com/koicheviv/Snapmaker-U1-Monitor-IC  
**Releases:** https://github.com/koicheviv/Snapmaker-U1-Monitor-IC/releases