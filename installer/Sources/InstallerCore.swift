import Foundation
import CryptoKit
import Darwin

struct PayloadEntry: Codable, Sendable {
    let path: String
    let operation: String
    let payload: String
    let sourceSha256: String?
    let outputSha256: String
    let patchSha256: String?
}

struct PayloadManifest: Codable, Sendable {
    struct Identity: Codable, Sendable {
        let executableSha256: String
        let globalGameManagersSha256: String
    }
    let schemaVersion: Int
    let game: String
    let version: String
    let siteLocale: String
    let runtimeLocale: String
    let candidateSha256: String
    let entries: [PayloadEntry]
    let licenseFiles: [String: String]
    let sourceAppIdentity: Identity

    static func load(_ root: URL) throws -> Self {
        let value = try JSONDecoder().decode(Self.self, from: Data(contentsOf: root.appendingPathComponent("manifest.json")))
        let paths = ["resources.assets", "level5", "level12", "level13", "level18", "level20",
                     "Managed/UnityEngine.dll", "Managed/Assembly-CSharp.dll", "Managed/VnrFontRuntime.dll"]
            .map { "Contents/Resources/Data/" + $0 }
        guard value.schemaVersion == 1, value.game == "This Is the Police", value.siteLocale == "ru",
              value.runtimeLocale == "RussianVNRevival", value.entries.count == paths.count,
              Set(value.entries.map(\.path)) == Set(paths) else { throw InstallError.invalidPayload }
        for entry in value.entries {
            guard entry.operation == (entry.sourceSha256 == nil ? "new-file" : "bspatch"),
                  entry.payload.split(separator: "/").allSatisfy({ !$0.isEmpty && $0 != "." && $0 != ".." }),
                  !entry.payload.hasPrefix("/"), entry.outputSha256.count == 64 else { throw InstallError.invalidPayload }
            let file = try InstallerCore.safeFile(root, entry.payload)
            guard try InstallerCore.hash(file) == (entry.patchSha256 ?? entry.outputSha256) else { throw InstallError.invalidPayload }
        }
        guard Set(value.licenseFiles.keys) == Set(["PressStart2P-OFL.txt", "PressStart2P-FONTLOG.txt", "PressStart2P-provenance.json", "manifest.json"]) else { throw InstallError.invalidPayload }
        for (name, digest) in value.licenseFiles {
            guard try InstallerCore.hash(InstallerCore.safeFile(root, "LICENSES/"+name)) == digest else { throw InstallError.invalidPayload }
        }
        return value
    }
}

enum InstallError: LocalizedError {
    case invalidPayload, unsupportedGame, unsafePath, foreignDestination, changedOwnedCopy, busy, interrupted, gameRunning
    var errorDescription: String? {
        switch self {
        case .invalidPayload: "The translation package is damaged."
        case .unsupportedGame: "Choose the original GOG macOS version 1.1.3.0 of This Is the Police."
        case .unsafePath: "The selected folder contains an unsafe link."
        case .foreignDestination: "The destination belongs to another application and will be preserved."
        case .changedOwnedCopy: "The existing localized copy has changed and will be preserved."
        case .busy: "Another installation is already running."
        case .interrupted: "An interrupted installation needs recovery before continuing."
        case .gameRunning: "Close the localized game before updating it."
        }
    }
}

struct InstallerCore {
    static let uniqueID = "VNRevival.ThisIsThePolice"
    let destination: URL
    var fault: ((String) throws -> Void)? = nil
    var runningProbe: (() throws -> Bool)? = nil
    private let fm = FileManager.default
    init(destination: URL = FileManager.default.homeDirectoryForCurrentUser
        .appendingPathComponent("Applications/This Is the Police VN Revival.app"),
         fault: ((String) throws -> Void)? = nil, runningProbe: (() throws -> Bool)? = nil) {
        self.destination = destination
        self.fault = fault
        self.runningProbe = runningProbe
    }

    private func assertNotRunning() throws {
        if let runningProbe {
            if try runningProbe() { throw InstallError.gameRunning }
            return
        }
        let process = Process(), pipe = Pipe()
        process.executableURL = URL(fileURLWithPath:"/bin/ps")
        process.arguments = ["-axo","command="]
        process.standardOutput = pipe
        try process.run()
        let data = pipe.fileHandleForReading.readDataToEndOfFile()
        process.waitUntilExit()
        guard process.terminationStatus == 0 else { throw InstallError.busy }
        let expected = destination.appendingPathComponent("Contents/MacOS/Police").path
        let commands = String(decoding:data,as:UTF8.self).split(separator:"\n")
        if commands.contains(where: { $0 == expected || $0.hasPrefix(expected+" ") }) { throw InstallError.gameRunning }
    }

    static func hash(_ file: URL) throws -> String {
        let handle = try FileHandle(forReadingFrom: file)
        defer { try? handle.close() }
        var digest = SHA256()
        while let part = try handle.read(upToCount: 1_048_576), !part.isEmpty { digest.update(data: part) }
        return digest.finalize().map { String(format: "%02x", $0) }.joined()
    }

    static func safeFile(_ root: URL, _ relative: String) throws -> URL {
        guard !relative.hasPrefix("/"), !relative.split(separator: "/").contains("..") else { throw InstallError.unsafePath }
        let result = root.appendingPathComponent(relative)
        var cursor = root.standardizedFileURL
        guard cursor.resolvingSymlinksInPath() == cursor else { throw InstallError.unsafePath }
        for part in relative.split(separator: "/") {
            cursor.appendPathComponent(String(part))
            let attrs = try? FileManager.default.attributesOfItem(atPath: cursor.path)
            guard attrs?[.type] as? FileAttributeType != .typeSymbolicLink else { throw InstallError.unsafePath }
        }
        return result
    }

    func resolveInstallation(_ selected: URL, package: PayloadManifest) -> URL? {
        let candidates = [selected, selected.appendingPathComponent("This Is the Police.app")]
        return candidates.first { (try? validateSource($0, package: package)) != nil }
    }

    func detectInstallation(package: PayloadManifest) -> URL? {
        [URL(fileURLWithPath: "/Applications/This Is the Police.app"),
         fm.homeDirectoryForCurrentUser.appendingPathComponent("Applications/This Is the Police.app")]
            .compactMap { resolveInstallation($0, package: package) }.first
    }

    private func validateSource(_ app: URL, package: PayloadManifest) throws {
        guard app.standardizedFileURL != destination.standardizedFileURL,
              !fm.fileExists(atPath:app.appendingPathComponent("manifest.json").path),
              !fm.fileExists(atPath:app.appendingPathComponent("Contents/Resources/VNRevivalLicenses").path),
              try Self.hash(Self.safeFile(app, "Contents/MacOS/Police")) == package.sourceAppIdentity.executableSha256,
              try Self.hash(Self.safeFile(app, "Contents/Resources/Data/globalgamemanagers")) == package.sourceAppIdentity.globalGameManagersSha256 else {
            throw InstallError.unsupportedGame
        }
        for entry in package.entries {
            let path = try Self.safeFile(app, entry.path)
            if let expected = entry.sourceSha256 {
                guard try Self.hash(path) == expected else { throw InstallError.unsupportedGame }
            } else if fm.fileExists(atPath: path.path) { throw InstallError.unsupportedGame }
        }
    }

    private struct Ownership: Codable {
        let uniqueID: String
        let candidateSha256: String
        let files: [String: String]
    }
    private struct Journal: Codable {
        let token: String
        let destination: String
        let staging: String
        let backup: String
        var ready: Bool
    }

    private func tree(_ root: URL) throws -> [String: String] {
        guard let enumerator = fm.enumerator(at: root, includingPropertiesForKeys: [.isRegularFileKey, .isSymbolicLinkKey]) else {
            throw InstallError.unsafePath
        }
        var values: [String: String] = [:]
        for case let file as URL in enumerator {
            let relative = String(file.path.dropFirst(root.path.count+1))
            if relative == "manifest.json" { continue }
            let attrs = try file.resourceValues(forKeys: [.isRegularFileKey, .isSymbolicLinkKey])
            if attrs.isSymbolicLink == true {
                values[relative] = "symlink:" + (try fm.destinationOfSymbolicLink(atPath: file.path))
            } else if attrs.isRegularFile == true { values[relative] = try Self.hash(file) }
        }
        return values
    }

    private func ownership(_ root: URL) throws -> Ownership {
        _ = try Self.safeFile(root, "manifest.json")
        let value = try JSONDecoder().decode(Ownership.self, from: Data(contentsOf: root.appendingPathComponent("manifest.json")))
        guard value.uniqueID == Self.uniqueID, try tree(root) == value.files else { throw InstallError.changedOwnedCopy }
        return value
    }

    private func write<T: Encodable>(_ value: T, _ path: URL) throws {
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.sortedKeys]
        try encoder.encode(value).write(to: path, options: .atomic)
    }

    private func recover(_ journalURL: URL) throws {
        guard fm.fileExists(atPath: journalURL.path) else { return }
        let j = try JSONDecoder().decode(Journal.self, from: Data(contentsOf: journalURL))
        let parent = destination.deletingLastPathComponent()
        let stage = URL(fileURLWithPath: j.staging), backup = URL(fileURLWithPath: j.backup)
        guard j.destination == destination.path,
              stage == parent.appendingPathComponent(".vn-revival-staging-"+j.token),
              backup == parent.appendingPathComponent(".vn-revival-backup-"+j.token),
              UUID(uuidString: j.token) != nil else { throw InstallError.interrupted }
        if fm.fileExists(atPath: stage.path) {
            let marker = stage.appendingPathComponent("owner-token")
            guard (try? String(contentsOf: marker, encoding: .utf8)) == j.token,
                  stage.resolvingSymlinksInPath() == stage else { throw InstallError.interrupted }
        }
        if fm.fileExists(atPath: backup.path) {
            _ = try ownership(backup)
            if !fm.fileExists(atPath: destination.path) { try fm.moveItem(at: backup, to: destination) }
            else { _ = try ownership(destination); try fm.removeItem(at: backup) }
        }
        if fm.fileExists(atPath: stage.path) { try fm.removeItem(at: stage) }
        try fm.removeItem(at: journalURL)
    }

    func install(source: URL, payload: URL, package: PayloadManifest) throws -> URL {
        try assertNotRunning()
        let parent = destination.deletingLastPathComponent()
        guard parent.resolvingSymlinksInPath() == parent else { throw InstallError.unsafePath }
        try fm.createDirectory(at: parent, withIntermediateDirectories: true)
        let lockURL = parent.appendingPathComponent(".vnrevival-police.lock")
        _ = try Self.safeFile(parent, lockURL.lastPathComponent)
        let descriptor = open(lockURL.path, O_CREAT | O_RDWR | O_NOFOLLOW, S_IRUSR | S_IWUSR)
        guard descriptor >= 0 else { throw InstallError.busy }
        defer { close(descriptor) }
        guard flock(descriptor, LOCK_EX | LOCK_NB) == 0 else { throw InstallError.busy }
        defer { flock(descriptor, LOCK_UN) }
        let journalURL = parent.appendingPathComponent(".vnrevival-police-transaction.json")
        _ = try Self.safeFile(parent, journalURL.lastPathComponent)
        try recover(journalURL)
        try validateSource(source, package: package)
        if fm.fileExists(atPath: destination.path) {
            guard let owned = try? ownership(destination) else { throw InstallError.foreignDestination }
            if owned.candidateSha256 == package.candidateSha256 { return destination }
        }
        let token = UUID().uuidString
        let stage = parent.appendingPathComponent(".vn-revival-staging-"+token)
        let backup = parent.appendingPathComponent(".vn-revival-backup-"+token)
        var journal = Journal(token:token, destination:destination.path, staging:stage.path, backup:backup.path, ready:false)
        try write(journal, journalURL)
        try fm.createDirectory(at: stage, withIntermediateDirectories: false)
        try token.write(to:stage.appendingPathComponent("owner-token"), atomically:true, encoding:.utf8)
        let stagedApp = stage.appendingPathComponent("Game.app")
        do {
            try fm.copyItem(at: source, to: stagedApp)
            try validateSource(stagedApp, package:package)
            for (index, entry) in package.entries.enumerated() {
                let target = try Self.safeFile(stagedApp, entry.path)
                let input = try Self.safeFile(payload, entry.payload)
                guard try Self.hash(input) == (entry.patchSha256 ?? entry.outputSha256) else { throw InstallError.invalidPayload }
                let generated = stage.appendingPathComponent("patched-"+String(index))
                if entry.operation == "bspatch" {
                    let process = Process()
                    process.executableURL = URL(fileURLWithPath:"/usr/bin/bspatch")
                    process.arguments = [target.path, generated.path, input.path]
                    try process.run(); process.waitUntilExit()
                    guard process.terminationStatus == 0 else { throw InstallError.invalidPayload }
                } else { try fm.copyItem(at:input, to:generated) }
                guard try Self.hash(generated) == entry.outputSha256 else { throw InstallError.invalidPayload }
                if fm.fileExists(atPath:target.path) { try fm.removeItem(at:target) }
                try fm.moveItem(at:generated, to:target)
                try fault?("after-file-"+String(index))
            }
            let licenses = stagedApp.appendingPathComponent("Contents/Resources/VNRevivalLicenses")
            try fm.createDirectory(at:licenses,withIntermediateDirectories:false)
            for (name, digest) in package.licenseFiles {
                let file = try Self.safeFile(payload,"LICENSES/"+name)
                guard try Self.hash(file) == digest else { throw InstallError.invalidPayload }
                try fm.copyItem(at:file,to:licenses.appendingPathComponent(name))
            }
            let receipt = Ownership(uniqueID:Self.uniqueID, candidateSha256:package.candidateSha256, files:try tree(stagedApp))
            try write(receipt, stagedApp.appendingPathComponent("manifest.json"))
            journal.ready = true; try write(journal, journalURL)
            try assertNotRunning()
            if fm.fileExists(atPath:destination.path) {
                _ = try ownership(destination)
                try fm.moveItem(at:destination, to:backup)
            }
            try fault?("after-backup")
            try fm.moveItem(at:stagedApp, to:destination)
            try fault?("after-publish")
            _ = try ownership(destination)
            try recover(journalURL)
            return destination
        } catch {
            // The original game is never written. Keep recovery failures explicit.
            do { try recover(journalURL) } catch { throw InstallError.interrupted }
            throw error
        }
    }
}
