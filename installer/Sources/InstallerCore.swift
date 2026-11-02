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
    let basePatch: String?
    let basePatchSha256: String?
    let baseOutputSha256: String?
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

    func fingerprint() throws -> String {
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.sortedKeys]
        return SHA256.hash(data: try encoder.encode(self)).map { String(format: "%02x", $0) }.joined()
    }

    static func load(_ root: URL, manifest: String = "manifest.json", locale: String = "ru", runtime: String = "RussianVNRevival") throws -> Self {
        let value = try JSONDecoder().decode(Self.self, from: Data(contentsOf: InstallerCore.safeFile(root, manifest)))
        let paths = ["resources.assets", "level5", "level12", "level13", "level18", "level20",
                     "Managed/UnityEngine.dll", "Managed/Assembly-CSharp.dll", "Managed/VnrFontRuntime.dll"]
            .map { "Contents/Resources/Data/" + $0 }
        guard [1, 2].contains(value.schemaVersion), value.game == "This Is the Police", value.siteLocale == locale,
              value.runtimeLocale == runtime, value.entries.count == paths.count,
              Set(value.entries.map(\.path)) == Set(paths) else { throw InstallError.invalidPayload }
        for entry in value.entries {
            guard entry.operation == (entry.sourceSha256 == nil ? "new-file" : "bspatch"),
                  entry.payload.split(separator: "/").allSatisfy({ !$0.isEmpty && $0 != "." && $0 != ".." }),
                  !entry.payload.hasPrefix("/"), entry.outputSha256.count == 64 else { throw InstallError.invalidPayload }
            let file = try InstallerCore.safeFile(root, entry.payload)
            guard try InstallerCore.hash(file) == (entry.patchSha256 ?? entry.outputSha256) else { throw InstallError.invalidPayload }
            if let base = entry.basePatch {
                guard entry.operation == "bspatch", entry.baseOutputSha256?.count == 64,
                      try InstallerCore.hash(InstallerCore.safeFile(root, base)) == entry.basePatchSha256 else { throw InstallError.invalidPayload }
            } else if entry.basePatchSha256 != nil || entry.baseOutputSha256 != nil { throw InstallError.invalidPayload }
        }
        if value.schemaVersion == 1 {
            guard Set(value.licenseFiles.keys) == Set(["PressStart2P-OFL.txt", "PressStart2P-FONTLOG.txt", "PressStart2P-provenance.json", "manifest.json"]) else { throw InstallError.invalidPayload }
        } else if value.licenseFiles.isEmpty { throw InstallError.invalidPayload }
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
        case .changedOwnedCopy: "An installed translation or backup has changed and will be preserved."
        case .busy: "Another installation is already running."
        case .interrupted: "An interrupted installation needs recovery before continuing."
        case .gameRunning: "Close This Is the Police before installing or changing language."
        }
    }
}

struct InstallerCore {
    static let uniqueID = "VNRevival.ThisIsThePolice.InPlace.v1"
    static let metadata = ".vnrevival-police"
    var fault: ((String) throws -> Void)? = nil
    var runningProbe: (() throws -> Bool)? = nil
    private let fm = FileManager.default

    private struct Marker: Codable { let uniqueID: String; let gamePath: String }
    private struct Originals: Codable { let files: [String: String]; let added: [String] }
    private struct Ownership: Codable {
        let uniqueID: String
        let siteLocale: String
        let runtimeLocale: String
        let packageSha256: String
        let files: [String: String]
    }
    private struct Journal: Codable {
        let token: String
        let gamePath: String
        let before: [String: String]
        let after: [String: String]
        var committed: Bool
    }

    private func assertNotRunning(_ game: URL) throws {
        if let runningProbe { if try runningProbe() { throw InstallError.gameRunning }; return }
        let process = Process(), pipe = Pipe()
        process.executableURL = URL(fileURLWithPath: "/bin/ps")
        process.arguments = ["-axo", "command="]; process.standardOutput = pipe
        try process.run()
        let data = pipe.fileHandleForReading.readDataToEndOfFile(); process.waitUntilExit()
        guard process.terminationStatus == 0 else { throw InstallError.busy }
        let expected = game.appendingPathComponent("Contents/MacOS/Police").path
        if String(decoding: data, as: UTF8.self).split(separator: "\n").contains(where: { $0 == expected || $0.hasPrefix(expected + " ") }) {
            throw InstallError.gameRunning
        }
    }
    static func hash(_ file: URL) throws -> String {
        // Foundation FileHandle reads accumulate autoreleased NSData on a long
        // background installation. Multi-GB game inventories must stay bounded.
        let descriptor = open(file.path, O_RDONLY | O_NOFOLLOW)
        guard descriptor >= 0 else { throw POSIXError(POSIXErrorCode(rawValue: errno) ?? .EIO) }
        defer { close(descriptor) }
        let buffer = UnsafeMutableRawPointer.allocate(byteCount: 1_048_576, alignment: 16)
        defer { buffer.deallocate() }
        var digest = SHA256()
        while true {
            let count = Darwin.read(descriptor, buffer, 1_048_576)
            if count < 0 {
                if errno == EINTR { continue }
                throw POSIXError(POSIXErrorCode(rawValue: errno) ?? .EIO)
            }
            if count == 0 { break }
            digest.update(bufferPointer: UnsafeRawBufferPointer(start: buffer, count: count))
        }
        return digest.finalize().map { String(format: "%02x", $0) }.joined()
    }

    static func safeFile(_ root: URL, _ relative: String) throws -> URL {
        guard !relative.isEmpty, !relative.hasPrefix("/"), relative.split(separator: "/", omittingEmptySubsequences: false).allSatisfy({ !$0.isEmpty && $0 != "." && $0 != ".." }) else { throw InstallError.unsafePath }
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


    private func read<T: Decodable>(_ type: T.Type, _ file: URL) throws -> T {
        _ = try Self.safeFile(file.deletingLastPathComponent(), file.lastPathComponent)
        return try JSONDecoder().decode(type, from: Data(contentsOf: file))
    }
    private func write<T: Encodable>(_ value: T, _ file: URL) throws {
        let encoder = JSONEncoder(); encoder.outputFormatting = [.sortedKeys]
        try encoder.encode(value).write(to: file, options: .atomic)
    }
    private func exists(_ file: URL) -> Bool { fm.fileExists(atPath: file.path) }
    private func identity(_ game: URL, _ package: PayloadManifest) throws {
        guard try Self.hash(Self.safeFile(game, "Contents/MacOS/Police")) == package.sourceAppIdentity.executableSha256,
              try Self.hash(Self.safeFile(game, "Contents/Resources/Data/globalgamemanagers")) == package.sourceAppIdentity.globalGameManagersSha256,
              !exists(game.appendingPathComponent("manifest.json")) else { throw InstallError.unsupportedGame }
    }
    private func marker(_ game: URL) throws {
        let value = try read(Marker.self, Self.safeFile(game, Self.metadata + "/owner.json"))
        guard value.uniqueID == Self.uniqueID, value.gamePath == game.path else { throw InstallError.foreignDestination }
    }
    func resolveInstallation(_ selected: URL, package: PayloadManifest) -> URL? {
        [selected.standardizedFileURL, selected.appendingPathComponent("This Is the Police.app").standardizedFileURL].first { game in
            do {
                try identity(game, package)
                if exists(game.appendingPathComponent(Self.metadata)) { try marker(game) }
                return true
            } catch { return false }
        }
    }
    func detectInstallation(package: PayloadManifest) -> URL? {
        [URL(fileURLWithPath: "/Applications/This Is the Police.app"), fm.homeDirectoryForCurrentUser.appendingPathComponent("Applications/This Is the Police.app")]
            .compactMap { resolveInstallation($0, package: package) }.first
    }
    private func matches(_ game: URL, _ files: [String: String]) throws {
        for (name, digest) in files {
            guard try Self.hash(Self.safeFile(game, name)) == digest else { throw InstallError.changedOwnedCopy }
        }
    }
    private func allowed(_ name: String, _ package: PayloadManifest) -> Bool {
        package.entries.contains { $0.path == name } || name == Self.metadata + "/state.json" || name.hasPrefix(Self.metadata + "/licenses/")
    }
    private func replace(_ source: URL, _ target: URL) throws {
        try fm.createDirectory(at: target.deletingLastPathComponent(), withIntermediateDirectories: true)
        guard Darwin.rename(source.path, target.path) == 0 else { throw POSIXError(POSIXErrorCode(rawValue: errno) ?? .EIO) }
    }
    private func recover(_ game: URL, _ package: PayloadManifest) throws {
        let transaction = try Self.safeFile(game, Self.metadata + "/transaction")
        guard exists(transaction) else { return }
        let journalFile = try Self.safeFile(transaction, "journal.json")
        // A transaction without a durable journal has not published any game file.
        if !exists(journalFile) {
            let token = try String(contentsOf: Self.safeFile(transaction, "owner-token"), encoding: .utf8)
            guard UUID(uuidString: token) != nil else { throw InstallError.interrupted }
            try fm.removeItem(at: transaction); return
        }
        let j = try read(Journal.self, journalFile)
        guard j.gamePath == game.path, UUID(uuidString: j.token) != nil,
              try String(contentsOf: Self.safeFile(transaction, "owner-token"), encoding: .utf8) == j.token,
              Set(j.before.keys).union(j.after.keys).allSatisfy({ allowed($0, package) }) else { throw InstallError.interrupted }
        let paths = Set(j.before.keys).union(j.after.keys).sorted()
        // Check all paths before recovery writes; preserve unexpected user changes.
        for name in paths {
            let file = try Self.safeFile(game, name)
            if exists(file) {
                let digest = try Self.hash(file)
                if j.committed {
                    guard digest == j.after[name] else { throw InstallError.changedOwnedCopy }
                } else {
                    guard digest == j.before[name] || digest == j.after[name] else { throw InstallError.changedOwnedCopy }
                }
            } else if j.committed && j.after[name] != nil { throw InstallError.changedOwnedCopy }
        }
        if j.committed { try matches(game, j.after) }
        else {
            for name in j.before.keys {
                guard try Self.hash(Self.safeFile(transaction, "previous/" + name)) == j.before[name] else { throw InstallError.interrupted }
            }
            for (index, name) in paths.enumerated() {
                let target = try Self.safeFile(game, name)
                if let old = j.before[name] {
                    if exists(target), try Self.hash(target) == old { continue }
                    let temp = transaction.appendingPathComponent("restore-" + String(index))
                    if exists(temp) { try fm.removeItem(at: temp) }
                    try fm.copyItem(at: Self.safeFile(transaction, "previous/" + name), to: temp)
                    try replace(temp, target)
                } else if exists(target) { try fm.removeItem(at: target) }
            }
        }
        try fm.removeItem(at: transaction)
    }
    private func originals(_ game: URL, _ package: PayloadManifest) throws -> Originals {
        let root = try Self.safeFile(game, Self.metadata)
        let index = try Self.safeFile(root, "originals.json")
        let required = Dictionary(uniqueKeysWithValues: package.entries.compactMap { e in e.sourceSha256.map { (e.path, $0) } })
        let added = package.entries.filter { $0.sourceSha256 == nil }.map(\.path).sorted()
        if exists(index) {
            let value = try read(Originals.self, index)
            guard value.files == required, value.added == added else { throw InstallError.unsupportedGame }
            try matches(root, Dictionary(uniqueKeysWithValues: value.files.map { ("originals/" + $0.key, $0.value) }))
            return value
        }
        // Backups are immutable; an interrupted backup copy can be completed only
        // when every already-written file has the exact supported original bytes.
        for (name, digest) in required {
            let source = try Self.safeFile(game, name), target = try Self.safeFile(root, "originals/" + name)
            guard try Self.hash(source) == digest else { throw InstallError.unsupportedGame }
            if exists(target) {
                guard try Self.hash(target) == digest else { throw InstallError.changedOwnedCopy }
            } else {
                try fm.createDirectory(at: target.deletingLastPathComponent(), withIntermediateDirectories: true)
                try fm.copyItem(at: source, to: target)
                guard try Self.hash(target) == digest else { throw InstallError.changedOwnedCopy }
            }
        }
        for name in added { guard !exists(try Self.safeFile(game, name)) else { throw InstallError.changedOwnedCopy } }
        let value = Originals(files: required, added: added); try write(value, index); return value
    }
    func install(source: URL, payload: URL, package: PayloadManifest, library: LanguageCatalog? = nil) throws -> URL {
        let game = source.standardizedFileURL
        if let library { try library.validate(at: payload) }
        try assertNotRunning(game); try identity(game, package)
        let root = try Self.safeFile(game, Self.metadata)
        if exists(root) { try marker(game) }
        else {
            // Validate every original and new-file collision before creating metadata.
            for e in package.entries {
                let file = try Self.safeFile(game, e.path)
                if let digest = e.sourceSha256 { guard try Self.hash(file) == digest else { throw InstallError.unsupportedGame } }
                else if exists(file) { throw InstallError.changedOwnedCopy }
            }
            try fm.createDirectory(at: root, withIntermediateDirectories: false)
            try write(Marker(uniqueID: Self.uniqueID, gamePath: game.path), root.appendingPathComponent("owner.json"))
        }
        let lock = try Self.safeFile(root, "lock")
        let fd = open(lock.path, O_CREAT | O_RDWR | O_NOFOLLOW, S_IRUSR | S_IWUSR)
        guard fd >= 0 else { throw InstallError.busy }; defer { close(fd) }
        guard flock(fd, LOCK_EX | LOCK_NB) == 0 else { throw InstallError.busy }; defer { flock(fd, LOCK_UN) }
        try recover(game, package)
        let originals = try originals(game, package)
        let fingerprint = try package.fingerprint()
        let stateFile = try Self.safeFile(root, "state.json")
        var oldFiles = [String: String]()
        if exists(stateFile) {
            let old = try read(Ownership.self, stateFile)
            guard old.uniqueID == Self.uniqueID,
                  Set(old.files.keys).isSuperset(of: Set(package.entries.map(\.path))),
                  old.files.keys.allSatisfy({ allowed($0, package) && $0 != Self.metadata + "/state.json" }) else { throw InstallError.changedOwnedCopy }
            try matches(game, old.files); oldFiles = old.files
            if old.siteLocale == package.siteLocale && old.packageSha256 == fingerprint { return game }
        } else {
            try matches(game, originals.files)
            for name in originals.added { guard !exists(try Self.safeFile(game, name)) else { throw InstallError.changedOwnedCopy } }
        }
        let transaction = try Self.safeFile(root, "transaction")
        try fm.createDirectory(at: transaction, withIntermediateDirectories: false)
        let token = UUID().uuidString
        try token.write(to: transaction.appendingPathComponent("owner-token"), atomically: true, encoding: .utf8)
        do {
            var next = [String: String]()
            for (index, entry) in package.entries.enumerated() {
                let output = try Self.safeFile(transaction, "staged/" + entry.path)
                try fm.createDirectory(at: output.deletingLastPathComponent(), withIntermediateDirectories: true)
                let input = try Self.safeFile(payload, entry.payload)
                guard try Self.hash(input) == (entry.patchSha256 ?? entry.outputSha256) else { throw InstallError.invalidPayload }
                if entry.operation == "bspatch" {
                    var src = try Self.safeFile(root, "originals/" + entry.path)
                    if let base = entry.basePatch {
                        let intermediate = transaction.appendingPathComponent("base-" + String(index))
                        let baseFile = try Self.safeFile(payload, base)
                        guard try Self.hash(baseFile) == entry.basePatchSha256 else { throw InstallError.invalidPayload }
                        try patch(src, baseFile, intermediate)
                        guard try Self.hash(intermediate) == entry.baseOutputSha256 else { throw InstallError.invalidPayload }
                        src = intermediate
                    }
                    try patch(src, input, output)
                } else { try fm.copyItem(at: input, to: output) }
                guard try Self.hash(output) == entry.outputSha256 else { throw InstallError.invalidPayload }
                next[entry.path] = entry.outputSha256
                try fault?("after-stage-" + String(index))
            }
            for (name, digest) in package.licenseFiles {
                let relative = Self.metadata + "/licenses/" + name
                let target = try Self.safeFile(transaction, "staged/" + relative)
                try fm.createDirectory(at: target.deletingLastPathComponent(), withIntermediateDirectories: true)
                let input = try Self.safeFile(payload, "LICENSES/" + name)
                guard try Self.hash(input) == digest else { throw InstallError.invalidPayload }
                try fm.copyItem(at: input, to: target); next[relative] = digest
            }
            let stateName = Self.metadata + "/state.json"
            let newState = try Self.safeFile(transaction, "staged/" + stateName)
            try fm.createDirectory(at: newState.deletingLastPathComponent(), withIntermediateDirectories: true)
            try write(Ownership(uniqueID: Self.uniqueID, siteLocale: package.siteLocale, runtimeLocale: package.runtimeLocale,
                                packageSha256: fingerprint, files: next), newState)
            next[stateName] = try Self.hash(newState)
            var before = oldFiles
            if exists(stateFile) { before[stateName] = try Self.hash(stateFile) }
            if oldFiles.isEmpty { before.merge(originals.files) { a, _ in a } }
            let paths = Set(before.keys).union(next.keys).sorted()
            for name in paths {
                let file = try Self.safeFile(game, name)
                if let expected = before[name] {
                    guard try Self.hash(file) == expected else { throw InstallError.changedOwnedCopy }
                    let saved = try Self.safeFile(transaction, "previous/" + name)
                    try fm.createDirectory(at: saved.deletingLastPathComponent(), withIntermediateDirectories: true)
                    try fm.copyItem(at: file, to: saved)
                    guard try Self.hash(saved) == expected else { throw InstallError.changedOwnedCopy }
                } else if exists(file) { throw InstallError.changedOwnedCopy }
            }
            var j = Journal(token: token, gamePath: game.path, before: before, after: next, committed: false)
            let journal = transaction.appendingPathComponent("journal.json")
            try write(j, journal)
            try fault?("before-publish"); try assertNotRunning(game)
            // Per-file atomic replacement with durable rollback across files.
            // state.json is published last; a crash before committed restores before.
            let publication = paths.filter { $0 != stateName } + [stateName]
            for (index, name) in publication.enumerated() {
                let target = try Self.safeFile(game, name)
                if let expected = before[name] { guard try Self.hash(target) == expected else { throw InstallError.changedOwnedCopy } }
                else if exists(target) { throw InstallError.changedOwnedCopy }
                if next[name] != nil { try replace(Self.safeFile(transaction, "staged/" + name), target) }
                else if exists(target) { try fm.removeItem(at: target) }
                try fault?("after-file-" + String(index))
            }
            try fault?("after-publish"); try matches(game, next)
            j.committed = true; try write(j, journal)
            try fault?("after-commit")
            try recover(game, package)
            return game
        } catch {
            do { try recover(game, package) } catch { throw InstallError.interrupted }
            throw error
        }
    }
    private func patch(_ source: URL, _ patch: URL, _ output: URL) throws {
        let process = Process(); process.executableURL = URL(fileURLWithPath: "/usr/bin/bspatch")
        process.arguments = [source.path, output.path, patch.path]
        try process.run(); process.waitUntilExit()
        guard process.terminationStatus == 0 else { throw InstallError.invalidPayload }
    }
}
