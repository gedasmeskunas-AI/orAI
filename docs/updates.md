# Updating orAI

Beta 4 is the first release with an update checker. On Beta 3 or earlier, install the latest beta manually from [GitHub Releases](https://github.com/gedasmeskunas-AI/orAI/releases). Keep your existing Android installation and desktop app paths.

## What to expect

- While active, orAI checks once a day after a successful check. If a check fails, it can retry sooner. You can also check from the Mac menu bar, Windows tray or Android **General** settings.
- A signed release record identifies a single platform, an increasing build number, a version, a file size and a SHA-256 digest. Beta releases are included. Each client reads its own record under `updates/` from the main branch on raw.githubusercontent.com. These requests include your IP address. They do not include location, language or a device identifier.
- Choose **Later** to dismiss the offer. Use the manual command to bring it back. Choosing **Update** downloads the fixed asset name for your platform from this repository's GitHub Releases. orAI checks the size and SHA-256 before installation.
- Mac and Windows replace the existing app at the same path and start the new version. If launching the replacement process fails, the updater attempts to restore the previous file. A later crash does not trigger an automatic rollback.
- Android checks while the app, wallpaper or widget is active. The offer appears in the app. System notifications are optional. Android asks for permission to install from orAI where necessary and confirms each installation. The Android package name and signing key must stay compatible.

## If installation fails

Quit the desktop app and replace it manually in a writable location. Keep the same name and folder to preserve startup shortcuts. On Android, install the new APK over the existing app. Uninstalling first can erase settings. If the device rejects a signature, check that you have the correct download.

The update records use ECDSA P-256 with SHA-256. The Mac app uses local ad-hoc signing and the Windows executable has no Authenticode signature. The APK uses a local Android debug key with debugging disabled. Platform warnings can still appear.

## Publishing a later build

Increase the platform build counter even when changing the marketing version. Use CFBundleVersion on Mac, the fourth AssemblyVersion component on Windows and versionCode on Android. Use version strings such as 1.0.0-beta.5 or 1.0.0. The downloads use tags beginning with v on desktop and android-v on Android.

After building and testing, sign the exact release files. Keep the private key in a protected location outside the repository. The public verification key ships in each app. Keep a separate secure backup of the signing keys. The following commands illustrate a future release.

```sh
node tools/sign-update.mjs mac 5 1.0.0-beta.5 /path/orAI-macOS-universal.zip "$ORAI_UPDATE_KEY"
node tools/sign-update.mjs windows 5 1.0.0-beta.5 /path/orAI-Windows-x64.exe "$ORAI_UPDATE_KEY"
node tools/sign-update.mjs android 5 0.1.0-beta.5 /path/orAI-Live-Wallpaper.apk "$ORAI_UPDATE_KEY"
```

Publish the corresponding release files and checksums, verify the public downloads, then push the matching signed records to main. An existing tag or file alone does not trigger the updater. Never replace a file behind a signed record. Publish a new build instead.
