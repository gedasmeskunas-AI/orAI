import AppKit

@MainActor
final class Updates {
    private let defaults = UserDefaults.standard
    private var checking = false
    private var timer: Timer?
    var stateChanged: ((String?) -> Void)?

    func start() {
        timer = Timer.scheduledTimer(withTimeInterval: 3600, repeats: true) { [weak self] _ in
            Task { @MainActor in self?.check(manual: false) }
        }
        check(manual: false)
    }

    private func show(_ title: String, detail: String = "", action: String? = nil) -> Bool {
        let alert = NSAlert()
        alert.messageText = title
        alert.informativeText = detail
        if let action {
            alert.addButton(withTitle: action)
            alert.addButton(withTitle: tr("Vėliau")).keyEquivalent = "\r"
            alert.buttons[0].keyEquivalent = ""
        } else {
            alert.addButton(withTitle: tr("Uždaryti"))
        }
        NSApp.activate(ignoringOtherApps: true)
        return alert.runModal() == .alertFirstButtonReturn
    }

    func check(manual: Bool) {
        let age = Date().timeIntervalSince1970 - defaults.double(forKey: "updateCheck")
        guard !checking, manual || !(0..<86400).contains(age) else { return }
        checking = true
        stateChanged?(tr("Tikrinama..."))
        Task {
            defer { checking = false; stateChanged?(nil) }
            var installing = false
            do {
                let request = URLRequest(url: ReleaseInfo.feed, cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: 18)
                let (data, response) = try await URLSession.shared.data(for: request)
                guard (response as? HTTPURLResponse)?.statusCode == 200,
                      let raw = Bundle.main.object(forInfoDictionaryKey:"CFBundleVersion") as? String,
                      let installed = Int(raw) else { throw ReleaseInfo.Failure.invalid }
                let info = try ReleaseInfo(data)
                defaults.set(Date().timeIntervalSince1970, forKey: "updateCheck")
                guard info.build > installed else {
                    if manual { _ = show(tr("Įdiegta naujausia versija."), detail: "orAI · \(info.version)") }
                    return
                }
                guard show(tr("Yra nauja „orAI“ versija") + " " + info.version,
                           detail: tr("Programa atsisiųs naują versiją ir pasileis iš naujo. Nustatymai išliks."),
                           action: tr("Atnaujinti")) else { return }
                installing = true
                stateChanged?(tr("Atsisiunčiama..."))
                let (zip, result) = try await URLSession.shared.download(from: info.download)
                defer { try? FileManager.default.removeItem(at: zip) }
                guard (result as? HTTPURLResponse)?.statusCode == 200 else { throw ReleaseInfo.Failure.invalid }
                let current = Bundle.main.bundleURL
                try await Task.detached { try info.install(zip, at: current) }.value
                NSApp.terminate(nil)
            } catch {
                if installing {
                    if show(tr("Nepavyko įdiegti atnaujinimo. Atsisiųskite jį iš „GitHub“."), action: tr("Atverti leidimus")) {
                        NSWorkspace.shared.open(URL(string: "https://github.com/gedasmeskunas-AI/orAI/releases")!)
                    }
                } else if manual { _ = show(tr("Nepavyko patikrinti atnaujinimų. Bandykite dar kartą vėliau.")) }
            }
        }
    }
}
