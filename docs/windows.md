# orAI for Windows

x64 beta for Windows 10 and 11. The executable is unsigned. Desktop integration can vary with the Windows shell, display scaling and monitor setup.

## Run

Open orAI-Windows-x64.exe as a regular user. The .NET runtime and the web assets are in the executable. The app also needs the [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The first launch opens the controls. Select a location, press **Play soundscape** for sound and press **Esc** to put the scene on your desktop.

Select **EN** beside the city or **Language** in the tray menu to switch between English and Lithuanian. The app remembers your choice.

Click the tray icon or press **Ctrl + Shift + O** to reopen the controls. If another app owns the hotkey, click the tray icon or launch the executable again. Right-click the icon to toggle playback, return to live weather, mirror the landscape, enable launch at sign-in or select **Quit orAI** to quit.

The app creates a child window behind the desktop icons using Explorer's WorkerW or raised desktop layout. These shell details can change. If attachment fails, the controls remain available in a regular window. The app never replaces the saved Windows wallpaper.

## Updates

On Beta 3 or earlier, download the latest executable manually. On Beta 4 or newer, use the built-in updater. Right-click the tray icon and select **Check for updates**. Keep the executable in a folder you can write to. To update manually, quit orAI and replace the previous executable at the same path. [Update details](updates.md)

## Build

Use Node.js 22 with npm and the .NET 10 SDK. Windows targeting is enabled for cross-compilation. Run from the repository root.

```sh
npm ci
npm test
dotnet run --project tests/windows
npm run windows
```

Output is `windows/bin/Release/net10.0-windows/win-x64/publish/orAI.exe`. The build includes notices and credits in the extracted web directory. The app uses a local WebView2 virtual host and the same weather services as the Mac app. It stores the browser profile under `%LOCALAPPDATA%\orAI\WebView2` and display settings under `HKCU\Software\orAI`. Optional startup adds an orAI entry to the current user's Run key. Turn it off before moving the executable.

## Desktop acceptance checks

- Start without administrator rights. Confirm a single instance, live data, location search and the audio mixer.
- Switch between all three layouts. Check desktop icons, right-click, Win+D and the tray shortcut on Windows 10 and Windows 11 with raised desktop.
- Cover the work area and reveal it again. Check that audio continues and that drawing resumes.
- Connect a second monitor at a different scale. Enable mirroring and check alignment, a single audio stream and a clean secondary view. Disconnect it and check the primary display.
- Quit through the tray. Check that the original wallpaper and icons are visible.
