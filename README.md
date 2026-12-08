# NEXUS LINK
Turn an Android phone/tablet into a PC control center for Windows 10/11 — secure pairing, remote input,
hardware dashboard, phone control, file transfer and (eventually) a real second monitor.

> **Status: Phase 1 (foundation).** Pairing, secure connection (Wi-Fi, USB via `adb reverse`) and the app shells are
> written but **not yet compiled or tested on devices**. See [CHECKLIST.md](CHECKLIST.md) for the exact state of every
> feature. Modules that are not built are labelled *In development* and have no active controls.

## Repository layout
```
android/    Kotlin + Jetpack Compose app (:app) and pure-Kotlin protocol module (:protocol)
windows/    .NET 8 solution: Nexus.Protocol, Nexus.Net (TLS WebSocket server), Nexus.App (WPF), Nexus.Tests
protocol/   PROTOCOL.md + cross-language test vectors
drivers/    Virtual display driver plan (Phase 5)
documentation/  SECURITY.md      tests/  how to run tests      .github/workflows/  CI
```

## Build — Android APK
**From GitHub (no local setup):** push to `main` → **Actions → Android → latest run → Artifacts** →
download `nexus-link-debug-apk` (installable) or `nexus-link-release-apk`.

**Locally** (JDK 17 + Android SDK 34 + Gradle 8.9):
```
cd android
gradle wrapper --gradle-version 8.9      # once; commit gradlew afterwards
./gradlew :protocol:test :app:assembleDebug
# → android/app/build/outputs/apk/debug/app-debug.apk
```
**Signed release:** create a keystore (`keytool -genkeypair -v -keystore release.jks -alias nexus -keyalg RSA -keysize 2048 -validity 10000`),
then either export `NEXUS_KEYSTORE_PATH`, `NEXUS_KEYSTORE_PASSWORD`, `NEXUS_KEY_ALIAS`, `NEXUS_KEY_PASSWORD` and run
`./gradlew :app:assembleRelease`, or add GitHub secrets `ANDROID_KEYSTORE_BASE64` (`base64 -w0 release.jks`),
`ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Without them the release APK is unsigned.
Keep the keystore safe and never commit it.

## Build — Windows
**From GitHub:** **Actions → Windows → latest run → Artifacts**: `nexus-link-windows-installer` (Setup.exe) or `nexus-link-windows-portable`.

**Locally** (.NET 8 SDK on Windows):
```
dotnet test windows/Nexus.Tests
dotnet publish windows/Nexus.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o windows/publish
```
The self-contained build needs no separate .NET runtime. The installer adds a **private-network** firewall rule for TCP 47800.

## Connect
**Wi-Fi:** same network → PC: *Connections* page shows a QR + PIN → phone: *Connect → Scan QR* (or enter address + PIN).
If it fails, allow `NexusLink.exe` / TCP 47800 on the **Private** profile in Windows Firewall (the installer does this).
Some routers isolate Wi-Fi clients ("AP isolation") — disable that or use USB.

**USB:** phone *Settings → About → tap Build number 7×*, then *Developer options → USB debugging*; connect cable, accept the
prompt; install [platform-tools](https://developer.android.com/tools/releases/platform-tools); run
`adb reverse tcp:47800 tcp:47800`; in the app enable the USB switch, enter the PIN printed on the PC.

**Bluetooth:** not implemented (planned for discovery/low-bandwidth commands only — never video).

## Permissions
Android: Internet and network state only in Phase 1. Later phases request accessibility/ADB authorization only for the
features that need it (touch injection, phone control) and explain why. Nothing is bypassed silently.

## Troubleshooting
| Symptom | Check |
|---|---|
| "Could not reach the PC" | Same network? Firewall rule? App running (tray icon)? Correct adapter chosen in *Connections*? |
| "Certificate does not match" | PC data was reset/reinstalled → *Forget* on the phone and re-pair. |
| "Pairing rejected" | Code expired (5 min) or locked after 5 wrong tries → *Generate new pairing code*. |
| QR scanner unavailable | Needs Google Play services; use the address + PIN fields. |
| Port 47800 in use | Close the other program; check `%LOCALAPPDATA%\NexusLink\nexus.log`. |

Protocol: [protocol/PROTOCOL.md](protocol/PROTOCOL.md) · Security: [documentation/SECURITY.md](documentation/SECURITY.md) · Driver plan: [drivers/README.md](drivers/README.md)
