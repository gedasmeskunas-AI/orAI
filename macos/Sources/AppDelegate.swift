import AppKit
import Foundation

@MainActor
enum AppLanguage {
    static var current: String {
        get { UserDefaults.standard.string(forKey: "language") == "lt" ? "lt" : "en" }
        set { UserDefaults.standard.set(newValue, forKey: "language") }
    }
    static let english: [String: String] = {
        guard let file = Bundle.main.url(forResource: "en", withExtension: "json"),
              let data = try? Data(contentsOf: file),
              let labels = try? JSONDecoder().decode([String: String].self, from: data)
        else { return [:] }
        return labels
    }()
}

@MainActor
func tr(_ text: String) -> String {
    AppLanguage.current == "en" ? AppLanguage.english[text] ?? text : text
}

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, MenuBarControllerDelegate {
    private static let activateControlNotification = Notification.Name("org.oraiapp.activateControl")

    private enum PrefKey {
        static let desktopView = "desktopView"
        static let showOnAllScreens = "showOnAllScreens"
    }

    private let updates = Updates()
    func menuBarCheckUpdates() { updates.check(manual: true) }
    private let defaults = UserDefaults.standard
    private var webServer: LocalWebServer?
    private var windowManager: DesktopWindowManager?
    private var menuBarController: MenuBarController?
    private let hotkeyManager = HotkeyManager()
    private var singleInstanceObserver: NSObjectProtocol?

    private var desktopView: DesktopViewMode = .wallpaperCenter
    private var showOnAllScreens: Bool = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        if terminateIfAlreadyRunning() {
            return
        }

        NSApp.setActivationPolicy(.accessory)
        installMinimalEditMenu()
        loadPreferences()
        installSingleInstanceActivationObserver()

        guard let webRootURL = resolveWebRootDirectory() else {
            presentFatalAlert(
                title: tr("Nerasti programos vizualizacijos failai"),
                detail: tr("Aplankas Contents/Resources/web/ neegzistuoja. Perkompiliuokite programą su macos/build-macos.sh.")
            )
            NSApp.terminate(nil)
            return
        }

        do {
            let server = try LocalWebServer(rootDirectory: webRootURL)
            let port = try server.start(preferredPort: LocalWebServer.preferredPort)
            webServer = server
            NSLog("orAI: local server listening on http://127.0.0.1:%u", port)
        } catch {
            presentFatalAlert(
                title: tr("Nepavyko paleisti vietinio serverio"),
                detail: error.localizedDescription
            )
            NSApp.terminate(nil)
            return
        }

        guard let baseURL = webServer?.baseURL else {
            NSApp.terminate(nil)
            return
        }

        let menuBar = MenuBarController(
            desktopView: desktopView,
            showOnAllScreens: showOnAllScreens
        )
        menuBar.delegate = self
        menuBarController = menuBar

        let manager = DesktopWindowManager(
            baseURL: baseURL,
            desktopView: desktopView,
            showOnAllScreens: showOnAllScreens
        )

        manager.onTelemetryUpdate = { [weak self] telemetry in
            self?.menuBarController?.updateTelemetry(telemetry)
        }

        manager.onControlModeChanged = { [weak self] inControl in
            self?.menuBarController?.updateControlMode(inControl)
        }

        manager.onDesktopViewChangedFromWeb = { [weak self] newView in
            guard let self else { return }
            self.desktopView = newView
            self.defaults.set(newView.rawValue, forKey: PrefKey.desktopView)
            self.menuBarController?.updateDesktopView(newView)
        }

        manager.onLanguageChanged = { [weak self] language in
            self?.applyLanguage(language)
        }

        windowManager = manager
        manager.start()
        updates.stateChanged = { [weak menuBar] in menuBar?.updateState($0) }
        updates.start()

        hotkeyManager.register { [weak self] in
            self?.windowManager?.toggleControlMode()
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        if let singleInstanceObserver {
            DistributedNotificationCenter.default().removeObserver(singleInstanceObserver)
            self.singleInstanceObserver = nil
        }
        hotkeyManager.unregister()
        windowManager?.stop()
        webServer?.stop()
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool {
        false
    }

    // MARK: - Single-Instance Guard

    private func terminateIfAlreadyRunning() -> Bool {
        let bundleID = Bundle.main.bundleIdentifier ?? "org.oraiapp.desktop"
        let currentPID = NSRunningApplication.current.processIdentifier
        let otherInstances = NSRunningApplication
            .runningApplications(withBundleIdentifier: bundleID)
            .filter { $0.processIdentifier != currentPID && !$0.isTerminated }

        guard !otherInstances.isEmpty else {
            return false
        }

        DistributedNotificationCenter.default().postNotificationName(
            Self.activateControlNotification,
            object: nil,
            userInfo: nil,
            deliverImmediately: true
        )

        NSApp.terminate(nil)
        return true
    }

    private func installSingleInstanceActivationObserver() {
        singleInstanceObserver = DistributedNotificationCenter.default().addObserver(
            forName: Self.activateControlNotification,
            object: nil,
            queue: .main
        ) { [weak self] _ in
            MainActor.assumeIsolated {
                self?.windowManager?.enterControlMode()
            }
        }
    }

    // MARK: - Preferences & Resources

    private func loadPreferences() {
        defaults.register(defaults: [
            PrefKey.desktopView: DesktopViewMode.wallpaperCenter.rawValue,
            PrefKey.showOnAllScreens: false
        ])

        if let savedView = defaults.string(forKey: PrefKey.desktopView),
           let parsed = DesktopViewMode(fromRawOrQuery: savedView) {
            desktopView = parsed
        } else {
            desktopView = .wallpaperCenter
        }

        showOnAllScreens = defaults.bool(forKey: PrefKey.showOnAllScreens)
    }

    private func resolveWebRootDirectory() -> URL? {
        let fm = FileManager.default
        if let resourceURL = Bundle.main.resourceURL {
            let bundledWeb = resourceURL.appendingPathComponent("web", isDirectory: true)
            var isDir: ObjCBool = false
            if fm.fileExists(atPath: bundledWeb.path, isDirectory: &isDir), isDir.boolValue {
                return bundledWeb
            }
        }
        return nil
    }

    private func installMinimalEditMenu() {
        let mainMenu = NSMenu()

        let appMenuItem = NSMenuItem()
        let appMenu = NSMenu()
        appMenu.addItem(
            withTitle: tr("Išeiti iš orAI"),
            action: #selector(NSApplication.terminate(_:)),
            keyEquivalent: "q"
        )
        appMenuItem.submenu = appMenu
        mainMenu.addItem(appMenuItem)

        let editMenuItem = NSMenuItem()
        let editMenu = NSMenu(title: tr("Redaguoti"))
        editMenu.addItem(withTitle: tr("Atšaukti"), action: Selector(("undo:")), keyEquivalent: "z")
        editMenu.addItem(withTitle: tr("Pakartoti"), action: Selector(("redo:")), keyEquivalent: "Z")
        editMenu.addItem(.separator())
        editMenu.addItem(withTitle: tr("Iškirpti"), action: #selector(NSText.cut(_:)), keyEquivalent: "x")
        editMenu.addItem(withTitle: tr("Kopijuoti"), action: #selector(NSText.copy(_:)), keyEquivalent: "c")
        editMenu.addItem(withTitle: tr("Įklijuoti"), action: #selector(NSText.paste(_:)), keyEquivalent: "v")
        editMenu.addItem(withTitle: tr("Pažymėti viską"), action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")
        editMenuItem.submenu = editMenu
        mainMenu.addItem(editMenuItem)

        NSApp.mainMenu = mainMenu
    }

    private func presentFatalAlert(title: String, detail: String) {
        let alert = NSAlert()
        alert.alertStyle = .critical
        alert.messageText = title
        alert.informativeText = detail
        alert.addButton(withTitle: tr("Uždaryti"))
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
    }

    // MARK: - MenuBarControllerDelegate

    private func applyLanguage(_ language: String) {
        guard ["en", "lt"].contains(language), AppLanguage.current != language else { return }
        AppLanguage.current = language
        installMinimalEditMenu()
        menuBarController?.localize()
        windowManager?.setLanguage(language)
    }

    func menuBarDidSelectLanguage(_ language: String) {
        applyLanguage(language)
    }

    func menuBarDidTogglePlay() {
        windowManager?.togglePlay()
    }

    func menuBarDidToggleControlMode() {
        windowManager?.toggleControlMode()
    }

    func menuBarDidSelectDesktopView(_ view: DesktopViewMode) {
        desktopView = view
        defaults.set(view.rawValue, forKey: PrefKey.desktopView)
        windowManager?.setDesktopView(view)
    }

    func menuBarDidSelectLiveWeather() {
        windowManager?.selectLiveWeather()
    }

    func menuBarDidSelectPreset(_ presetId: String) {
        windowManager?.selectPreset(presetId)
    }

    func menuBarDidToggleShowOnAllScreens(_ enabled: Bool) {
        showOnAllScreens = enabled
        defaults.set(enabled, forKey: PrefKey.showOnAllScreens)
        windowManager?.setShowOnAllScreens(enabled)
    }

    func menuBarDidRequestQuit() {
        NSApp.terminate(nil)
    }
}
