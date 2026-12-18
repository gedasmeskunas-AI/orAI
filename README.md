# orAI - a live weather wallpaper for Mac, Windows and Android

When it rains in your city, raindrops ripple across the lake on your desktop or home screen. Turn on the sound to hear rain on leaves, wind in the pines and distant thunder.

## Downloads

| Platform | Download | Open the controls |
| --- | --- | --- |
| macOS 13 or later, Apple silicon and Intel | [orAI for Mac (.zip)](https://github.com/gedasmeskunas-AI/orAI/releases/download/v1.0.0-beta.5/orAI-macOS-universal.zip) | Cmd + Shift + O |
| Windows 10 and 11, x64 | [orAI for Windows (.exe)](https://github.com/gedasmeskunas-AI/orAI/releases/download/v1.0.0-beta.5/orAI-Windows-x64.exe) | Ctrl + Shift + O |
| Android 8.0 or later with live wallpapers and OpenGL ES 3.0 | [orAI for Android (.apk)](https://github.com/gedasmeskunas-AI/orAI/releases/download/android-v0.1.0-beta.5/orAI-Live-Wallpaper.apk) | Open the app or tap the clock widget |

[Android setup and screenshots](android/) · [Android release notes](https://github.com/gedasmeskunas-AI/orAI/releases/tag/android-v0.1.0-beta.5) · [Android SHA-256](https://github.com/gedasmeskunas-AI/orAI/releases/download/android-v0.1.0-beta.5/SHA256.txt)

[Desktop release notes](https://github.com/gedasmeskunas-AI/orAI/releases/tag/v1.0.0-beta.5) · [SHA-256 checksums](https://github.com/gedasmeskunas-AI/orAI/releases/download/v1.0.0-beta.5/SHA256.txt) · [All changes](CHANGELOG.md)

**English is the default on Mac and Windows.** Click **EN** beside the city or choose **Language** in the menu bar or system tray. Switching languages keeps your current scene and audio playing. The app remembers your choice on this computer.

**Lietuviškai** - spustelėkite **EN** šalia miesto ir pasirinkite **Lietuvių**. Kalbą taip pat galite pakeisti per programos meniu. Kitą kartą programa atsidarys lietuviškai.

![The English orAI controls with live weather in Šiauliai and the EN language selector beside the city.](docs/valdymas.jpg)

## Beta 5

Weather text now adapts to the scenery directly behind each line. The gray patch behind the temperature, location and weather details is gone.

The clock and compact weather widget are transparent. Tap the clock and choose **Text color > Auto**, **Light** or **Dark**. Auto samples the middle of the orAI wallpaper because launchers do not provide the widget's exact position. Use a fixed color if you move the widget to a brighter or darker area.

## Getting updates

**Beta 4 users can update in the app.** For Beta 3 or earlier, download Beta 5 above. Quit the desktop app and replace the old copy in the same folder, keeping its name. On Android, install the new APK over the existing installation.

orAI checks for a newer build for your platform once a day while active. Select **Update** to download and verify the new version or **Later** to skip this prompt. Mac and Windows replace the app and restart. Android asks you to confirm installation.

| Platform | Check manually |
| --- | --- |
| Mac | Menu bar icon > Check for updates |
| Windows | Right-click the tray icon > Check for updates |
| Android | Settings > General > Check for updates |

**Lietuviškai** - jei turite „Beta 4“, rinkitės **Tikrinti atnaujinimus**. Jei naudojate senesnę versiją, atsisiųskite „Beta 5“ iš lentelės viršuje. Pasirinkite **Atnaujinti** arba **Vėliau**. „Android“ sistemos pranešimus galite įjungti skiltyje **Bendrieji**.

[How updates are verified](docs/updates.md)

## Opening the beta

Download the file for your platform above. GitHub's source archives contain the code. Live weather requires an internet connection. No account or API key is needed.

### Android

Install the locally signed beta APK, choose a city and tap **Set live wallpaper**. Add **orAI Clock** from your home screen widget picker. Tap it to change the date, time, temperature and clock weight. The wallpaper itself stays clear behind your icons. [Android instructions and privacy details](android/README.md)

### Mac

Quit the previous version from the menu bar. Unzip the download, move **orAI.app** to **Applications** and open it. Look for the waveform icon in the menu bar. The app runs without a Dock icon.

This build is signed locally and has no Apple notarization. If macOS cannot verify the developer, check the source and SHA-256 before deciding whether to open it. [Apple's guidance](https://support.apple.com/en-us/102445)

### Windows

Save **orAI-Windows-x64.exe** in a folder you plan to keep and open it as a regular user. The .NET runtime is bundled. If prompted, install the [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The executable is unsigned, so Windows may show an unknown publisher warning.

The controls open first. Press **Esc** to put the scene on the desktop. Use the tray icon near the clock to reopen the controls or quit. This is the first Windows beta. Wallpaper placement depends on Windows Explorer. If attachment fails, orAI stays in a regular window. [Windows notes](docs/windows.md)

### Check your desktop download

Compare the output with [SHA256.txt](https://github.com/gedasmeskunas-AI/orAI/releases/download/v1.0.0-beta.5/SHA256.txt). Run the command in the folder where you saved the download.

Mac Terminal

```sh
shasum -a 256 orAI-macOS-universal.zip
```

Windows PowerShell

```powershell
Get-FileHash .\orAI-Windows-x64.exe -Algorithm SHA256
```

## Things to try on desktop

Click the city to choose a location. Select **Play soundscape** for audio and press **Esc** to return to the desktop. To close the app, choose **Quit orAI** in the menu bar or system tray.

| English | Lietuvių | What it does |
| --- | --- | --- |
| 24-hour forecast | Prognozė (24 val.) | Preview the next 24 hours of weather and sound. |
| Mixer | Mikseris | Adjust wind, water, birds and rain separately. Add a little piano if you like. |
| Weather lab | Orų laboratorija | Try a thunderstorm, snowfall or the northern lights. Replay 30 days in 30 seconds when local weather history is available. |
| Clean / Center / Corner | Švari / Centrinis / Kampe | Show the landscape alone, center the weather or move it to a corner. |

![A calm lake at sunset with the controls hidden.](docs/peizazas.jpg)

The same mountain lake appears in every location. Light, weather and sound change with the place you choose. Ice, vegetation and snow are simulated.

Cover the desktop with other windows and orAI pauses drawing. Sound can keep playing. [Mac performance measurements](docs/performance.md)

## Desktop privacy and data

The default city is Šiauliai, Lithuania. Live weather normally refreshes every 15 minutes. Your computer contacts the following services directly.

| Service | What it receives |
| --- | --- |
| [Open-Meteo](https://open-meteo.com/) | Coordinates for the selected location to retrieve weather data. |
| [Open-Meteo Geocoding](https://open-meteo.com/en/docs/geocoding-api) | Your search text as you type, starting at two characters. Place names come from GeoNames. |
| [NOAA SWPC](https://www.swpc.noaa.gov/) | A request for the global Kp index, without location data. |

The update check requests a small signed record from raw.githubusercontent.com. Downloads come from GitHub Releases. No city, coordinates or saved preferences are sent to GitHub. These services see your IP address. There are no ads, analytics or developer account credentials in the app.

**My location** ("Mano vieta") is optional. If you grant permission, the app rounds GPS coordinates to 0.01° on your device before saving them or requesting weather. It displays "My location" instead of looking up a street address. To display a city name, select a city in the search results. The last selected location is stored on your computer and replaced when you choose another one.

To detect a covered desktop, orAI checks window positions and sizes locally. It does not record your screen, store the window list or send it to a server.

Windows uses a WebView2 virtual host for local files. The Swift app on Mac serves its bundled files on the loopback address `127.0.0.1`. It normally uses port `18475`. If that port is busy, the app chooses a free port and your saved location may be unavailable. The audio and landscape assets are bundled with the app.

## Build from source

[Android build and testing instructions](android/README.md#build-and-test)

[Windows x64 preview build and testing instructions](docs/windows.md)

On a Mac, install Node.js with npm and Xcode Command Line Tools with Swift 6. The beta was built with Node.js 22.19.

```sh
git clone https://github.com/gedasmeskunas-AI/orAI.git
cd orAI
npm ci
npm test
npm run mac
open macos/build/orAI.app
```

Quit any running copy before rebuilding. The `mac` script builds both CPU architectures and signs the app locally. Use `npm run dev` to preview the interface in a browser.

- `macos/Sources` handles windows, the menu bar, the keyboard shortcut and the local server.
- `src/services` handles weather, location search and landscape history.
- `src/visuals` renders the WebGL2 scene. The textures are ready to use. If you change the panoramas, install FFmpeg and run `node tools/alpine-depth.mjs` to rebuild the depth map.
- `src/audio` contains the recordings and the Web Audio mixer.

## Contributing

[Open an issue](https://github.com/gedasmeskunas-AI/orAI/issues) to report a bug or suggest a feature. Include your operating system version, processor type and steps to reproduce the issue. Hide your location and personal details in screenshots. For code changes, fork the project, run `npm test` and include the results in your pull request.

## Licenses and credits

The original orAI code and landscape artwork are available under the [MIT License](LICENSE). Keep the copyright and license notice with copies. The [nature and piano samples](public/Garsu-saltiniai.txt) are sourced from CC0 recordings. See [third-party notices](public/Licencijos.txt) for library licenses and credits.

Weather data from Open-Meteo and place data from GeoNames are used under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The app processes these values to drive the scene and audio. Open-Meteo's free API is for non-commercial use. Check the [service terms and limits](https://open-meteo.com/en/terms) before using it in a commercial product.
