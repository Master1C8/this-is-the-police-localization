import Foundation
import Darwin

enum LanguageCheckError: Error { case failed(String), injected }

@main
struct LanguageChecks {
    static let fm = FileManager.default
    static var checks = [String]()
    static func require(_ value: Bool, _ name: String) throws {
        guard value else { throw LanguageCheckError.failed(name) }; checks.append(name)
    }
    static func rejects(_ expected: InstallError, _ name: String, _ body: () throws -> Void) throws {
        do { try body() } catch let e as InstallError {
            try require(String(describing: e) == String(describing: expected), name); return
        }
        throw LanguageCheckError.failed(name + ": accepted")
    }
    static func snapshot(_ root: URL) throws -> [String: String] {
        var out = [String: String]()
        for case let file as URL in fm.enumerator(at: root, includingPropertiesForKeys: [.isRegularFileKey])! {
            if try file.resourceValues(forKeys: [.isRegularFileKey]).isRegularFile == true {
                out[String(file.path.dropFirst(root.path.count + 1))] = try InstallerCore.hash(file)
            }
        }
        return out
    }
    static func main() throws {
        let args = CommandLine.arguments
        let root = URL(fileURLWithPath: args[1]).standardizedFileURL
        let payload = root.appendingPathComponent("payload"), game = root.appendingPathComponent("source.app")
        let catalog = try LanguageCatalog.load(payload)
        let ru = try catalog.package(for: "ru", at: payload), tr = try catalog.package(for: "tr", at: payload)
        if args.count == 4 {
            let child = InstallerCore(fault: { if $0 == args[3] { _exit(73) } }, runningProbe: { false })
            _ = try child.install(source: game, payload: payload, package: tr, library: catalog)
            throw LanguageCheckError.failed("Crash boundary not reached")
        }
        let original = try snapshot(game)
        let core = InstallerCore(runningProbe: { false })
        let metadata = game.appendingPathComponent(InstallerCore.metadata)
        let state = metadata.appendingPathComponent("state.json")
        try require(core.resolveInstallation(game, package: ru) == game, "Discover original installation")
        let result = try core.install(source: game, payload: payload, package: ru, library: catalog)
        try require(result == game, "First installation returns original game path")
        for e in ru.entries {
            try require(try InstallerCore.hash(game.appendingPathComponent(e.path)) == e.outputSha256, "Exact first selected output: " + e.path)
            if let old = e.sourceSha256 {
                try require(try InstallerCore.hash(metadata.appendingPathComponent("originals/" + e.path)) == old, "Exact original backup: " + e.path)
            } else { try require(!fm.fileExists(atPath: metadata.appendingPathComponent("originals/" + e.path).path), "New helper has no invented original backup") }
        }
        let backup = try snapshot(metadata.appendingPathComponent("originals"))
        try require(backup.count == ru.entries.filter { $0.sourceSha256 != nil }.count, "Backup contains only overwritten game files")
        let touched = Set(ru.entries.map(\.path))
        for (name, h) in original where !touched.contains(name) { try require(try InstallerCore.hash(game.appendingPathComponent(name)) == h, "Untouched original retained: " + name) }
        try require(!fm.fileExists(atPath: root.appendingPathComponent("Applications").path), "No separate game app created")
        try require(!fm.fileExists(atPath: game.appendingPathComponent("Contents/Resources/VNRevivalLanguages").path), "No unselected language library")
        let first = try snapshot(game)
        _ = try core.install(source: game, payload: payload, package: ru, library: catalog)
        try require(try snapshot(game) == first, "Verified first application is idempotent")
        try require(core.resolveInstallation(game, package: tr) == game, "Rediscover translated original for language switching")
        let mod = game.appendingPathComponent("owner-mod.txt")
        try "unrelated owner mod".write(to: mod, atomically: true, encoding: .utf8)
        let before = try snapshot(game)
        for boundary in ["after-stage-3", "before-publish", "after-file-0", "after-file-4", "after-publish"] {
            let failing = InstallerCore(fault: { if $0 == boundary { throw LanguageCheckError.injected } }, runningProbe: { false })
            do { _ = try failing.install(source: game, payload: payload, package: tr, library: catalog); throw LanguageCheckError.failed("Fault not reached: " + boundary) }
            catch LanguageCheckError.injected { }
            try require(try snapshot(game) == before, "Exception rollback retains exact prior language and backups: " + boundary)
        }
        for boundary in ["after-stage-3", "after-file-0", "after-file-4", "after-publish", "after-commit"] {
            let child = Process(); child.executableURL = URL(fileURLWithPath: args[0]); child.arguments = [root.path, "--crash", boundary]
            try child.run(); child.waitUntilExit()
            try require(child.terminationStatus == 73, "Real child interruption reached: " + boundary)
            var recovered = false
            let recovering = InstallerCore(fault: { point in
                if point == "after-stage-0" {
                    if boundary != "after-commit" {
                        guard try snapshot(game).filter({ !$0.key.hasPrefix(InstallerCore.metadata + "/transaction/") }) == before else { throw LanguageCheckError.failed("Previous files were not restored before new staging") }
                    } else {
                        for e in tr.entries { guard try InstallerCore.hash(game.appendingPathComponent(e.path)) == e.outputSha256 else { throw LanguageCheckError.failed("Committed translation lost") } }
                    }
                    recovered = true; throw LanguageCheckError.injected
                }
            }, runningProbe: { false })
            do { _ = try recovering.install(source: game, payload: payload, package: boundary == "after-commit" ? ru : tr, library: catalog) }
            catch LanguageCheckError.injected { }
            try require(recovered, "Recovery verified before retry work: " + boundary)
            _ = try core.install(source: game, payload: payload, package: ru, library: catalog)
            try require(try snapshot(game) == before, "Return to exact prior selected version after crash: " + boundary)
        }
        var probes = 0
        let race = InstallerCore(runningProbe: { probes += 1; return probes > 1 })
        try rejects(.gameRunning, "Game launch during staging rejected before first publication") {
            _ = try race.install(source: game, payload: payload, package: tr, library: catalog)
        }
        try require(try snapshot(game) == before, "Running guard preserves prior language")
        let lock = open(metadata.appendingPathComponent("lock").path, O_RDWR)
        guard lock >= 0, flock(lock, LOCK_EX | LOCK_NB) == 0 else { throw LanguageCheckError.failed("Lock fixture") }
        try rejects(.busy, "Concurrent installation lock rejects second writer") { _ = try core.install(source: game, payload: payload, package: tr, library: catalog) }
        _ = flock(lock, LOCK_UN); close(lock)
        _ = try core.install(source: game, payload: payload, package: tr, library: catalog)
        for e in tr.entries { try require(try InstallerCore.hash(game.appendingPathComponent(e.path)) == e.outputSha256, "Exact switched output: " + e.path) }
        try require(try snapshot(metadata.appendingPathComponent("originals")) == backup, "Language switch keeps immutable original backups")
        try require(try String(contentsOf: mod, encoding: .utf8) == "unrelated owner mod", "Unrelated mod preserved")
        let saved = try Data(contentsOf: state)
        let record = try JSONSerialization.jsonObject(with: saved) as! [String: Any]
        try require(record["siteLocale"] as? String == "tr" && record["runtimeLocale"] as? String == "TurkishVNRevival", "Selected locale/runtime pair persisted")
        _ = try core.install(source: game, payload: payload, package: tr, library: catalog)
        try require(try Data(contentsOf: state) == saved, "Repeat switch leaves state unchanged")
        let target = game.appendingPathComponent(tr.entries[0].path), good = try Data(contentsOf: target)
        try Data([9]).write(to: target)
        try rejects(.changedOwnedCopy, "Changed translation rejects replacement") { _ = try core.install(source: game, payload: payload, package: ru, library: catalog) }
        try require(try Data(contentsOf: target) == Data([9]), "Owner changes preserved on rejection")
        try good.write(to: target)
        let sourceBackup = metadata.appendingPathComponent("originals/" + tr.entries[0].path), originalBytes = try Data(contentsOf: sourceBackup)
        try Data([8]).write(to: sourceBackup)
        try rejects(.changedOwnedCopy, "Corrupt immutable backup rejects switch") { _ = try core.install(source: game, payload: payload, package: ru, library: catalog) }
        try originalBytes.write(to: sourceBackup)
        // Exact safe-path rejection with all identity/package checks satisfied.
        let stored = root.appendingPathComponent("saved-resource")
        try fm.moveItem(at: target, to: stored); try fm.createSymbolicLink(at: target, withDestinationURL: stored)
        try rejects(.unsafePath, "Symlink at modified game file rejected") { _ = try core.install(source: game, payload: payload, package: ru, library: catalog) }
        try fm.removeItem(at: target); try fm.moveItem(at: stored, to: target)
        _ = try core.install(source: game, payload: payload, package: ru, library: catalog)
        try require(try snapshot(game) == before, "Positive control succeeds after protected files restored")
        try rejects(.invalidPayload, "Unknown language rejects at selection boundary") { _ = try catalog.package(for: "missing", at: payload) }
        let bad = root.appendingPathComponent("bad-base-payload")
        try fm.copyItem(at: payload, to: bad)
        let badManifestURL = bad.appendingPathComponent("manifests/tr.json")
        var badManifest = try JSONSerialization.jsonObject(with: Data(contentsOf: badManifestURL)) as! [String: Any]
        var badEntries = badManifest["entries"] as! [[String: Any]]
        badEntries[0]["baseOutputSha256"] = String(repeating: "0", count: 64); badManifest["entries"] = badEntries
        try JSONSerialization.data(withJSONObject: badManifest).write(to: badManifestURL)
        let badCatalogURL = bad.appendingPathComponent("catalog.json")
        var badCatalog = try JSONSerialization.jsonObject(with: Data(contentsOf: badCatalogURL)) as! [String: Any]
        var badFiles = badCatalog["files"] as! [String: String]; badFiles["manifests/tr.json"] = try InstallerCore.hash(badManifestURL); badCatalog["files"] = badFiles
        try JSONSerialization.data(withJSONObject: badCatalog).write(to: badCatalogURL)
        let badLibrary = try LanguageCatalog.load(bad), badPackage = try badLibrary.package(for: "tr", at: bad)
        try rejects(.invalidPayload, "Incorrect intermediate output rejected after real base patch with valid catalog") {
            _ = try core.install(source: game, payload: bad, package: badPackage, library: badLibrary)
        }
        try require(try snapshot(game) == before, "Intermediate patch rejection retains complete prior state")
        let fresh = root.appendingPathComponent("first-install.app")
        for (name, digest) in original {
            let target = fresh.appendingPathComponent(name)
            try fm.createDirectory(at: target.deletingLastPathComponent(), withIntermediateDirectories: true)
            let input = touched.contains(name) ? metadata.appendingPathComponent("originals/" + name) : game.appendingPathComponent(name)
            try fm.copyItem(at: input, to: target)
            try require(try InstallerCore.hash(target) == digest, "Fresh vanilla control file: " + name)
        }
        let helper = fresh.appendingPathComponent(ru.entries.first { $0.sourceSha256 == nil }!.path)
        try Data([1]).write(to: helper)
        try rejects(.changedOwnedCopy, "Unknown preexisting helper preserved before metadata creation") {
            _ = try core.install(source: fresh, payload: payload, package: ru, library: catalog)
        }
        try require(try Data(contentsOf: helper) == Data([1]), "Foreign helper left byte-exact")
        try fm.removeItem(at: helper)
        let failedFirst = InstallerCore(fault: { if $0 == "after-file-4" { throw LanguageCheckError.injected } }, runningProbe: { false })
        do { _ = try failedFirst.install(source: fresh, payload: payload, package: ru, library: catalog); throw LanguageCheckError.failed("First failure not reached") }
        catch LanguageCheckError.injected { }
        let afterFailedFirst = try snapshot(fresh).filter { !$0.key.hasPrefix(InstallerCore.metadata + "/") }
        try require(afterFailedFirst == original, "First-install partial publication rolls back to exact vanilla files and removes new helper")
        _ = try core.install(source: fresh, payload: payload, package: ru, library: catalog)
        for e in ru.entries { try require(try InstallerCore.hash(fresh.appendingPathComponent(e.path)) == e.outputSha256, "Retry after first-install rollback: " + e.path) }
        let report: [String: Any] = ["status": "pass", "count": checks.count, "checks": checks,
            "boundary": "Real system bspatch, original-file backups, same-volume file replacement, flock and child-process crashes on small synthetic game resources. Unity, actual GOG resources and GUI are separate checks."]
        try JSONSerialization.data(withJSONObject: report, options: [.prettyPrinted, .sortedKeys]).write(to: root.appendingPathComponent("language-checks.json"))
        print("Passed \(checks.count) in-place macOS installer checks")
    }
}
