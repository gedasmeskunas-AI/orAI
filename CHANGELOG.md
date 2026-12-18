# orAI release history

## [Mac and Windows 1.0.0-beta.5](https://github.com/gedasmeskunas-AI/orAI/releases/tag/v1.0.0-beta.5) - 2026-12-18

Weather text now adapts to the scenery directly behind each line. The gray patch behind the temperature, location and weather details is gone.

## [Android 0.1.0-beta.5](https://github.com/gedasmeskunas-AI/orAI/releases/tag/android-v0.1.0-beta.5) - 2026-12-18

The clock and compact weather widget are transparent. Tap the clock and choose **Text color > Auto**, **Light** or **Dark**. Auto samples the middle of the orAI wallpaper because launchers do not provide the widget's exact position. Use a fixed color if you move the widget to a brighter or darker area.

## [Mac and Windows 1.0.0-beta.4](https://github.com/gedasmeskunas-AI/orAI/releases/tag/v1.0.0-beta.4) - 2026-12-18

- Daily checks and a manual **Check for updates** command in the Mac menu bar and Windows tray.
- Choose **Update** or **Later**. The app verifies the release signature and file checksum before replacing itself and restarting. Install Beta 4 manually once.
- [Update process and recovery](docs/updates.md).

## [Android 0.1.0-beta.4](https://github.com/gedasmeskunas-AI/orAI/releases/tag/android-v0.1.0-beta.4) - 2026-12-18

- Daily checks while active, manual checks under General and optional system notifications.
- Verifies signed update metadata and the APK checksum before asking Android to install an update. Install Beta 4 manually over the previous version.

## [Android 0.1.0-beta.3](https://github.com/gedasmeskunas-AI/orAI/releases/tag/android-v0.1.0-beta.3) - 2026-12-17

- First public Android beta. A native live wallpaper follows the light and weather at the selected location.
- Add a transparent, resizable clock to a single home screen page. Time, date and temperature can be toggled separately. Choose from three clock weights.
- [Android setup, screenshots and build instructions](android/README.md). Mac and Windows remain on 1.0.0-beta.3.

## [1.0.0-beta.3](https://github.com/gedasmeskunas-AI/orAI/releases/tag/v1.0.0-beta.3) - 2026-12-17

- First Windows x64 beta with a standalone executable, WebView2, a tray menu and the Ctrl + Shift + O shortcut. The universal Mac build keeps Cmd + Shift + O.
- English is the default on both platforms. Choose **English** or **Lietuvių** beside the city or in the native menu. The setting is saved locally.
- Language changes apply immediately to the forecast, sound mixer, weather lab, history replay, desktop displays and menus. City searches request results in the selected language.

[Compare with Beta 2](https://github.com/gedasmeskunas-AI/orAI/compare/v1.0.0-beta.2...v1.0.0-beta.3)

## [1.0.0-beta.2](https://github.com/gedasmeskunas-AI/orAI/releases/tag/v1.0.0-beta.2) - 2026-12-16

### Wallpaper and sound

- Cover the desktop with one maximized window or several tiled windows and the wallpaper stops drawing. Reveal any part of the work area to resume the scene at up to 30 fps. Sound keeps playing if you turned it on.
- Each display pauses independently. A visible second display keeps receiving weather updates while the primary display is covered.
- The wallpaper and controls now share a 30 fps limit. Locking the Mac or putting the display to sleep pauses rendering automatically. These defaults replace the two optional menu switches.

### Resource use

- A display that starts covered waits to load shaders and landscape textures until it becomes visible.
- While hidden, the app pauses the scene, replay, CSS animations, clock and mixer meters. After four seconds it releases temporary render buffers while keeping the last landscape frame.
- The app skips intermediate updates to hidden secondary displays and sends the latest weather when they resume. Live weather refreshes continue while sound is on or another display is visible.
- The renderer keeps a steady drawing schedule across different refresh rates and skips missed frames after a pause.

In a two-display test with sound playing, the covered wallpaper drew zero frames. Average CPU use fell from 55.18% to 3.86% of one core. The combined physical memory footprint fell from 980.66 to 486.35 MiB. [Test setup, measurements and limits](docs/performance.md)

[Compare changes with Beta 1](https://github.com/gedasmeskunas-AI/orAI/compare/v1.0.0-beta.1...v1.0.0-beta.2)

## [1.0.0-beta.1](https://github.com/gedasmeskunas-AI/orAI/releases/tag/v1.0.0-beta.1) - 2026-12-16

First public macOS beta with a live weather wallpaper, ambient sound, a mixer, a forecast and weather simulations.
