import Foundation
import CryptoKit

@main
struct UpdateTests {
    static func main() throws {
        let key = P256.Signing.PrivateKey()
        let pub = key.publicKey.derRepresentation.base64EncodedString()
        let data = Data("abc".utf8)
        let hash = SHA256.hash(data:data).map { String(format:"%02x",$0) }.joined()
        func record(_ platform: String) throws -> Data {
            let text = "orAI|\(platform)|10|1.0.0-beta.10|3|\(hash)"
            let sig = try key.signature(for: Data(text.utf8)).derRepresentation
            return Data((text + "\n" + sig.base64EncodedString() + "\n").utf8)
        }
        let bytes = try record("mac")
        let info = try ReleaseInfo(bytes,key:pub)
        precondition(info.build == 10 && info.download.lastPathComponent == "orAI-macOS-universal.zip")
        try info.verify(data)
        let wrong = try record("android")
        precondition((try? ReleaseInfo(wrong,key:pub)) == nil)
        precondition((try? ReleaseInfo(bytes)) == nil)
        precondition((try? info.verify(Data("abd".utf8))) == nil)
        print("PASS signed version, platform, trust and SHA-256")
        let fm = FileManager.default
        let temp = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try fm.createDirectory(at: temp, withIntermediateDirectories:false)
        defer { try? fm.removeItem(at:temp) }
        let a = temp.appendingPathComponent("current.app")
        let b = temp.appendingPathComponent("staged.app")
        try fm.createDirectory(at:a,withIntermediateDirectories:false)
        try fm.createDirectory(at:b,withIntermediateDirectories:false)
        try data.write(to:b.appendingPathComponent("marker"))
        do { try ReleaseInfo.swap(a,b) { throw ReleaseInfo.Failure.invalid } }
        catch ReleaseInfo.Failure.invalid {}
        precondition(fm.fileExists(atPath:b.appendingPathComponent("marker").path))
        try ReleaseInfo.swap(a,b) {}
        precondition(fm.fileExists(atPath:a.appendingPathComponent("marker").path))
        print("PASS atomic replacement and rollback")
        if CommandLine.arguments.count == 3 {
            let release = try ReleaseInfo(Data(contentsOf:URL(fileURLWithPath:CommandLine.arguments[1])))
            try release.verify(Data(contentsOf:URL(fileURLWithPath:CommandLine.arguments[2])))
            print("PASS signed Mac ZIP \(release.version)")
        }
    }
}
