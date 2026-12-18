import Foundation
import CryptoKit

struct ReleaseInfo: Sendable {
    enum Failure: Error { case invalid, install }
    static let feed = URL(string: "https://raw.githubusercontent.com/gedasmeskunas-AI/orAI/main/updates/mac.txt")!
    static let publicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEBiG8kyXdVW4L6t9yCyx1JWmUc3P1x5DNjzso87CPB4LOIErmMJjPRviXlN3okx7VZ+fQSDVOlP9wVwLgT4ehSg=="
    let build: Int
    let version: String
    let size: Int
    let digest: String
    var download: URL { URL(string: "https://github.com/gedasmeskunas-AI/orAI/releases/download/v\(version)/orAI-macOS-universal.zip")! }

    init(_ data: Data, key: String = Self.publicKey) throws {
        let lines = String(decoding: data, as: UTF8.self).split(separator: "\n")
        guard data.count <= 1024, lines.count == 2, let spki = Data(base64Encoded: key),
              let der = Data(base64Encoded: String(lines[1])) else { throw Failure.invalid }
        let verifier = try P256.Signing.PublicKey(derRepresentation: spki)
        let signature = try P256.Signing.ECDSASignature(derRepresentation: der)
        guard verifier.isValidSignature(signature, for: Data(lines[0].utf8)) else { throw Failure.invalid }
        let f = lines[0].split(separator: "|", omittingEmptySubsequences: false).map(String.init)
        guard f.count == 6, f[0] == "orAI", f[1] == "mac",
              let number = Int(f[2]), (1...999999999).contains(number),
              f[3].range(of: #"^[0-9]+\.[0-9]+\.[0-9]+(-beta\.[0-9]+)?$"#, options: .regularExpression) != nil,
              let bytes = Int(f[4]), (1...200000000).contains(bytes),
              f[5].range(of: "^[0-9a-f]{64}$", options: .regularExpression) != nil else { throw Failure.invalid }
        build = number
        version = f[3]
        size = bytes
        digest = f[5]
    }

    func verify(_ data: Data) throws {
        guard data.count == size,
              SHA256.hash(data: data).map({String(format:"%02x",$0)}).joined() == digest else { throw Failure.invalid }
    }

    private static func run(_ tool: String, _ arguments: [String]) throws {
        let process = Process()
        process.executableURL = URL(fileURLWithPath: tool)
        process.arguments = arguments
        try process.run()
        process.waitUntilExit()
        guard process.terminationStatus == 0 else { throw Failure.install }
    }

    static func swap(_ current: URL, _ next: URL, launch: () throws -> Void) throws {
        // Both bundles are on the same volume. A failed swap leaves the original intact.
        guard renamex_np(current.path, next.path, UInt32(RENAME_SWAP)) == 0 else { throw Failure.install }
        do { try launch() }
        catch {
            guard renamex_np(current.path, next.path, UInt32(RENAME_SWAP)) == 0 else { throw Failure.install }
            throw error
        }
    }

    func install(_ archive: URL, at current: URL) throws {
        let fm = FileManager.default
        let work = current.deletingLastPathComponent().appendingPathComponent(".orAI-\(UUID().uuidString)")
        try fm.createDirectory(at: work, withIntermediateDirectories: false, attributes: [.posixPermissions: 0o700])
        let next = work.appendingPathComponent("orAI.app")
        var cleanup = true
        defer { if cleanup { try? fm.removeItem(at: work) } }
        let zip = work.appendingPathComponent("update.zip")
        try fm.copyItem(at: archive, to: zip)
        try verify(Data(contentsOf: zip, options: .mappedIfSafe))
        try Self.run("/usr/bin/ditto", ["-x", "-k", zip.path, work.path])
        guard let info = Bundle(url: next), info.bundleIdentifier == "org.oraiapp.desktop",
              info.object(forInfoDictionaryKey:"CFBundleVersion") as? String == String(build)
        else { throw Failure.invalid }
        try Self.run("/usr/bin/codesign", ["--verify", "--deep", "--strict", next.path])
        try Self.swap(current, next) {
            let restart = Process()
            restart.executableURL = current.appendingPathComponent("Contents/MacOS/orAI")
            restart.arguments = ["--updated", String(getpid())]
            do { try restart.run() } catch { cleanup = false; throw error }
        }
    }
}
