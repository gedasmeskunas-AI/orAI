import AppKit
import Foundation
import ServiceManagement

struct AtmospherePresetOption: Sendable {
    let id: String
    let title: String

    static let all: [AtmospherePresetOption] = [
        AtmospherePresetOption(id: "calm-sun", title: "Giedra ramybė"),
        AtmospherePresetOption(id: "summer-heat", title: "Vasaros kaitra"),
        AtmospherePresetOption(id: "morning-fog", title: "Rūko rytas"),
        AtmospherePresetOption(id: "fine-drizzle", title: "Smulki dulksna"),
        AtmospherePresetOption(id: "heavy-downpour", title: "Smarki liūtis"),
        AtmospherePresetOption(id: "freezing-rain", title: "Lijundra ir šerkšnas"),
        AtmospherePresetOption(id: "hail-squall", title: "Krušos škvalas"),
        AtmospherePresetOption(id: "arctic-freeze", title: "Speigas ir snygis"),
        AtmospherePresetOption(id: "geomagnetic-aurora", title: "Geomagnetinė audra"),
        AtmospherePresetOption(id: "night-storm", title: "Naktinė audra")
    ]
}

@MainActor
protocol MenuBarControllerDelegate: AnyObject {
    func menuBarDidSelectLanguage(_ language: String)
    func menuBarDidTogglePlay()
    func menuBarDidToggleControlMode()
    func menuBarDidSelectDesktopView(_ view: DesktopViewMode)
    func menuBarDidSelectLiveWeather()
    func menuBarDidSelectPreset(_ presetId: String)
    func menuBarDidToggleShowOnAllScreens(_ enabled: Bool)
    func menuBarCheckUpdates()
    func menuBarDidRequestQuit()
}

@MainActor
final class MenuBarController: NSObject, NSMenuDelegate {
    weak var delegate: MenuBarControllerDelegate?

    private let statusItem: NSStatusItem
    private let menu: NSMenu

    private let statusHeaderItem = NSMenuItem(title: "", action: nil, keyEquivalent: "")
    private let playToggleItem = NSMenuItem(title: "", action: #selector(handleTogglePlay), keyEquivalent: "")
    private let controlModeItem = NSMenuItem(title: "", action: #selector(handleToggleControlMode), keyEquivalent: "")

    private let cleanViewItem = NSMenuItem(title: "", action: #selector(handleSelectCleanView), keyEquivalent: "")
    private let centerViewItem = NSMenuItem(title: "", action: #selector(handleSelectCenterView), keyEquivalent: "")
    private let hudViewItem = NSMenuItem(title: "", action: #selector(handleSelectHudView), keyEquivalent: "")

    private let scenariosMenu = NSMenu(title: "Greiti scenarijai")
    private let liveWeatherItem = NSMenuItem(title: "", action: #selector(handleSelectLiveWeather), keyEquivalent: "")
    private var presetMenuItems: [String: NSMenuItem] = [:]

    private let allScreensItem = NSMenuItem(title: "", action: #selector(handleToggleAllScreens), keyEquivalent: "")
    private let launchAtLoginItem = NSMenuItem(title: "", action: #selector(handleToggleLaunchAtLogin), keyEquivalent: "")
    private let checkItem = NSMenuItem(title: "", action: #selector(handleUpdates), keyEquivalent: "")
    @objc private func handleUpdates() { delegate?.menuBarCheckUpdates() }
    func updateState(_ state: String?) {
        checkItem.isEnabled = state == nil
        checkItem.title = state ?? tr("Tikrinti atnaujinimus")
    }
    private let quitItem = NSMenuItem(title: "", action: #selector(handleQuit), keyEquivalent: "q")

    private let languages = NSMenuItem(title: "", action: nil, keyEquivalent: "")
    private let source = NSMenuItem(title: "", action: #selector(openWeatherSource), keyEquivalent: "")
    private let scenariosItem = NSMenuItem(title: "", action: nil, keyEquivalent: "")
    private var section = NSMenuItem(title: "", action: nil, keyEquivalent: "")

    private var telemetry = AtmosphereTelemetry()
    private var isControlMode: Bool = false
    private var desktopView: DesktopViewMode
    private var showOnAllScreens: Bool

    init(
        desktopView: DesktopViewMode,
        showOnAllScreens: Bool
    ) {
        self.desktopView = desktopView
        self.showOnAllScreens = showOnAllScreens

        self.statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        self.menu = NSMenu(title: "orAI")

        super.init()
        buildMenu()
        configureStatusButton()
        localize()
    }

    func updateTelemetry(_ telemetry: AtmosphereTelemetry) {
        self.telemetry = telemetry
        refreshMenuState()
    }

    func updateControlMode(_ isControlMode: Bool) {
        self.isControlMode = isControlMode
        refreshMenuState()
    }

    func updateDesktopView(_ view: DesktopViewMode) {
        self.desktopView = view
        refreshMenuState()
    }

    // MARK: - Setup

    private func configureStatusButton() {
        guard let button = statusItem.button else { return }
        button.imagePosition = .imageOnly
        button.toolTip = "orAI"
        updateStatusIcon(isPlaying: false)
        statusItem.menu = menu
    }

    private func updateStatusIcon(isPlaying: Bool) {
        guard let button = statusItem.button else { return }
        let symbolName = isPlaying ? "waveform.circle.fill" : "waveform"
        let description = isPlaying ? tr("orAI - groja") : "orAI"
        let config = NSImage.SymbolConfiguration(pointSize: 15, weight: .medium)
        if let image = NSImage(systemSymbolName: symbolName, accessibilityDescription: description)?.withSymbolConfiguration(config) {
            image.isTemplate = true
            button.image = image
        } else {
            button.title = "orAI"
        }
    }

    private func buildMenu() {
        menu.delegate = self
        menu.autoenablesItems = false

        statusHeaderItem.isEnabled = false
        menu.addItem(statusHeaderItem)
        source.target = self
        menu.addItem(source)

        playToggleItem.target = self
        menu.addItem(playToggleItem)

        controlModeItem.target = self
        menu.addItem(controlModeItem)

        menu.addItem(.separator())

        if #available(macOS 14.0, *) {
            section = NSMenuItem.sectionHeader(title: tr("Darbalaukio vaizdas"))
        }
        section.isEnabled = false
        menu.addItem(section)

        cleanViewItem.target = self
        centerViewItem.target = self
        hudViewItem.target = self
        menu.addItem(cleanViewItem)
        menu.addItem(centerViewItem)
        menu.addItem(hudViewItem)

        liveWeatherItem.target = self
        scenariosMenu.addItem(liveWeatherItem)
        scenariosMenu.addItem(.separator())

        for preset in AtmospherePresetOption.all {
            let item = NSMenuItem(title: preset.title, action: #selector(handleSelectPreset(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = preset.id
            presetMenuItems[preset.id] = item
            scenariosMenu.addItem(item)
        }
        scenariosItem.submenu = scenariosMenu
        menu.addItem(scenariosItem)

        menu.addItem(.separator())

        allScreensItem.target = self
        launchAtLoginItem.target = self

        let choices = NSMenu()
        for (code, label) in [("en", "English"), ("lt", "Lietuvių")] {
            let item = NSMenuItem(title: label, action: #selector(selectLanguage(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = code
            choices.addItem(item)
        }
        languages.submenu = choices
        menu.addItem(languages)
        menu.addItem(allScreensItem)
        menu.addItem(launchAtLoginItem)

        menu.addItem(.separator())

        checkItem.target = self
        menu.addItem(checkItem)
        quitItem.target = self
        menu.addItem(quitItem)
    }

    @objc private func selectLanguage(_ sender: NSMenuItem) {
        if let code = sender.representedObject as? String { delegate?.menuBarDidSelectLanguage(code) }
    }

    func localize() {
        languages.title = tr("Kalba")
        languages.submenu?.title = languages.title
        for item in languages.submenu?.items ?? [] {
            item.state = item.representedObject as? String == AppLanguage.current ? .on : .off
        }
        source.title = tr("Orų duomenys · Open-Meteo")
        section.title = tr("Darbalaukio vaizdas")
        scenariosItem.title = tr("Greiti scenarijai")
        scenariosMenu.title = scenariosItem.title
        for preset in AtmospherePresetOption.all { presetMenuItems[preset.id]?.title = tr(preset.title) }
        cleanViewItem.title = tr("Tik švari vizualizacija (Fokusas)")
        centerViewItem.title = tr("Centrinis macOS vaizdas (be fono)")
        hudViewItem.title = tr("Kompaktiškas rodiklis kampe")
        liveWeatherItem.title = tr("Gyvi orai (reali prognozė)")
        allScreensItem.title = tr("Rodyti visuose ekranuose")
        launchAtLoginItem.title = tr("Paleisti prisijungus prie Mac")
        if checkItem.isEnabled { updateState(nil) }
        quitItem.title = tr("Išeiti iš orAI")
        refreshMenuState()
    }

    // MARK: - NSMenuDelegate

    func menuWillOpen(_ menu: NSMenu) {
        refreshLaunchAtLoginState()
    }

    // MARK: - State Rendering

    private func refreshMenuState() {
        updateStatusIcon(isPlaying: telemetry.isPlaying)

        let statusText = formatStatusSummary(telemetry)
        statusHeaderItem.title = statusText
        statusItem.button?.toolTip = telemetry.locationName.isEmpty
            ? "orAI"
            : "orAI - \(statusText)"

        playToggleItem.title = telemetry.isPlaying ? tr("Pristabdyti garsą") : tr("Groti atmosferą")
        controlModeItem.title = isControlMode
            ? tr("Grįžti į darbalaukį (Esc)")
            : tr("Atverti reguliavimą (Cmd+Shift+O)")

        cleanViewItem.state = (desktopView == .wallpaperClean) ? .on : .off
        centerViewItem.state = (desktopView == .wallpaperCenter) ? .on : .off
        hudViewItem.state = (desktopView == .wallpaperHud) ? .on : .off

        let isSimulation = (telemetry.source == "simulation")
        liveWeatherItem.state = isSimulation ? .off : .on
        for (presetId, item) in presetMenuItems {
            item.state = (isSimulation && telemetry.presetId == presetId) ? .on : .off
        }

        allScreensItem.state = showOnAllScreens ? .on : .off

        refreshLaunchAtLoginState()
    }

    private func formatStatusSummary(_ telemetry: AtmosphereTelemetry) -> String {
        guard !telemetry.locationName.isEmpty else {
            return tr("Kraunama atmosfera...")
        }

        var parts: [String] = [telemetry.locationName]

        if let temp = telemetry.temperature {
            let normalized = abs(temp) < 0.05 ? 0.0 : temp
            parts.append(String(format: "%.1f°C", normalized))
        }

        let cover = telemetry.surfaceCoverLabelLt.trimmingCharacters(in: .whitespacesAndNewlines)
        let season = telemetry.seasonLabelLt.trimmingCharacters(in: .whitespacesAndNewlines)
        if !cover.isEmpty && cover != tr("Sausa danga") {
            parts.append(cover)
        } else if !season.isEmpty {
            parts.append(season)
        }

        if !telemetry.soundLabelLt.isEmpty {
            parts.append(telemetry.soundLabelLt)
        } else if !telemetry.conditionLabel.isEmpty {
            parts.append(telemetry.conditionLabel)
        }

        return parts.joined(separator: " · ")
    }

    private func refreshLaunchAtLoginState() {
        let status = SMAppService.mainApp.status
        launchAtLoginItem.state = (status == .enabled) ? .on : .off
    }

    // MARK: - Actions

    @objc private func openWeatherSource() {
        if let url = URL(string: "https://open-meteo.com/") { NSWorkspace.shared.open(url) }
    }

    @objc private func handleTogglePlay() {
        delegate?.menuBarDidTogglePlay()
    }

    @objc private func handleToggleControlMode() {
        delegate?.menuBarDidToggleControlMode()
    }

    @objc private func handleSelectCleanView() {
        desktopView = .wallpaperClean
        refreshMenuState()
        delegate?.menuBarDidSelectDesktopView(.wallpaperClean)
    }

    @objc private func handleSelectCenterView() {
        desktopView = .wallpaperCenter
        refreshMenuState()
        delegate?.menuBarDidSelectDesktopView(.wallpaperCenter)
    }

    @objc private func handleSelectHudView() {
        desktopView = .wallpaperHud
        refreshMenuState()
        delegate?.menuBarDidSelectDesktopView(.wallpaperHud)
    }

    @objc private func handleSelectLiveWeather() {
        delegate?.menuBarDidSelectLiveWeather()
    }

    @objc private func handleSelectPreset(_ sender: NSMenuItem) {
        guard let presetId = sender.representedObject as? String else { return }
        delegate?.menuBarDidSelectPreset(presetId)
    }

    @objc private func handleToggleAllScreens() {
        showOnAllScreens.toggle()
        refreshMenuState()
        delegate?.menuBarDidToggleShowOnAllScreens(showOnAllScreens)
    }

    @objc private func handleToggleLaunchAtLogin() {
        let service = SMAppService.mainApp
        let currentlyEnabled = (service.status == .enabled)

        do {
            if currentlyEnabled {
                try service.unregister()
            } else {
                try service.register()
            }
        } catch {
            NSLog("orAI: SMAppService toggle failed: %@", error.localizedDescription)
            let alert = NSAlert()
            alert.alertStyle = .informational
            alert.messageText = tr("Nepavyko pakeisti automatinio paleidimo")
            alert.informativeText = tr("Jei programa paleista be Apple kūrėjo parašo arba iš laikino aplanko, pridėkite ją prie Prisijungimo elementų per Sistemos nustatymus (Bendrieji - Prisijungimo elementai).") + "\n\n" + error.localizedDescription
            alert.addButton(withTitle: tr("Gerai"))
            NSApp.activate(ignoringOtherApps: true)
            alert.runModal()
        }

        refreshLaunchAtLoginState()
    }

    @objc private func handleQuit() {
        delegate?.menuBarDidRequestQuit()
    }
}
