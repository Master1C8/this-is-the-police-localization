import Foundation

enum LanguageCheckError: Error { case failed(String), injected }

@main
struct LanguageChecks {
    static let fm = FileManager.default
    static var checks = [String]()
    static func require(_ value: Bool, _ name: String) throws {
        guard value else { throw LanguageCheckError.failed(name) }
        checks.append(name)
    }
    static func rejects(_ name: String, _ body: () throws -> Void) throws {
        do { try body() } catch is InstallError { checks.append(name); return }
        throw LanguageCheckError.failed(name)
    }
    static func main() throws {
        let args = CommandLine.arguments
        let root = URL(fileURLWithPath: args[1]).standardizedFileURL
        let payload = root.appendingPathComponent("payload")
        let source = root.appendingPathComponent("source.app")
        let destination = root.appendingPathComponent("Applications/Game.app")
        let catalog = try LanguageCatalog.load(payload)
        let core = InstallerCore(destination: destination, runningProbe: { false })
        let ru = try catalog.package(for: "ru", at: payload), tr = try catalog.package(for: "tr", at: payload)
        let original = try InstallerCore.hash(source.appendingPathComponent("Contents/Resources/Data/resources.assets"))
        _ = try core.install(source: source, payload: payload, package: ru, library: catalog)
        let installedLibrary = destination.appendingPathComponent("Contents/Resources/VNRevivalLanguages")
        try require(try LanguageCatalog.load(installedLibrary).languages.count == 2, "All language packs installed regardless of active selection")
        try require(try InstallerCore.hash(destination.appendingPathComponent(ru.entries[0].path)) == ru.entries[0].outputSha256, "First selection actually applied")
        let before = try Data(contentsOf: destination.appendingPathComponent("manifest.json"))
        let failing = InstallerCore(destination: destination, fault: { if $0 == "after-library" { throw LanguageCheckError.injected } }, runningProbe: { false })
        do { _ = try failing.install(source: source, payload: payload, package: tr, library: catalog); throw LanguageCheckError.failed("Fault not reached") }
        catch LanguageCheckError.injected { checks.append("Failure after library copy reached") }
        try require(try Data(contentsOf: destination.appendingPathComponent("manifest.json")) == before, "Failed language switch retained prior selected language and complete app")
        _ = try core.install(source: source, payload: payload, package: tr, library: catalog)
        try require(try InstallerCore.hash(destination.appendingPathComponent(tr.entries[0].path)) == tr.entries[0].outputSha256, "Switch applied the other language rather than retaining the first")
        let saved = try Data(contentsOf: destination.appendingPathComponent("manifest.json"))
        let record = try JSONSerialization.jsonObject(with: saved) as! [String: Any]
        try require(record["siteLocale"] as? String == "tr" && record["runtimeLocale"] as? String == "TurkishVNRevival", "Selected site/runtime pair persisted in installed ownership receipt")
        _ = try core.install(source: source, payload: payload, package: tr, library: catalog)
        try require(try Data(contentsOf: destination.appendingPathComponent("manifest.json")) == saved, "Unchanged repeat after verified switch is idempotent")
        let updated = root.appendingPathComponent("updated-library")
        try fm.copyItem(at: payload, to: updated)
        let updatedManifestURL = updated.appendingPathComponent("manifests/ru.json")
        var updatedManifest = try JSONSerialization.jsonObject(with: Data(contentsOf: updatedManifestURL)) as! [String: Any]
        updatedManifest["version"] = "Updated inactive pack"
        try JSONSerialization.data(withJSONObject: updatedManifest).write(to: updatedManifestURL)
        let updatedCatalogURL = updated.appendingPathComponent("catalog.json")
        var updatedCatalog = try JSONSerialization.jsonObject(with: Data(contentsOf: updatedCatalogURL)) as! [String: Any]
        var updatedFiles = updatedCatalog["files"] as! [String: String]
        updatedFiles["manifests/ru.json"] = try InstallerCore.hash(updatedManifestURL); updatedCatalog["files"] = updatedFiles
        try JSONSerialization.data(withJSONObject: updatedCatalog).write(to: updatedCatalogURL)
        let newLibrary = try LanguageCatalog.load(updated)
        _ = try core.install(source: source, payload: updated, package: tr, library: newLibrary)
        try require(try LanguageCatalog.load(installedLibrary).fingerprint == newLibrary.fingerprint, "Inactive language update installed even when the active candidate is unchanged")
        try require(try InstallerCore.hash(destination.appendingPathComponent(tr.entries[0].path)) == tr.entries[0].outputSha256, "Library update preserved active-language output")
        // Return to the original library before subsequent failure controls.
        _ = try core.install(source: source, payload: payload, package: tr, library: catalog)
        try require(try Data(contentsOf: destination.appendingPathComponent("manifest.json")) == saved, "Original library restored after verified update")
        try require(try InstallerCore.hash(source.appendingPathComponent("Contents/Resources/Data/resources.assets")) == original, "Source remains unchanged through both installations and failed switch")
        let badBase = root.appendingPathComponent("bad-base")
        try fm.copyItem(at: payload, to: badBase)
        let manifestURL = badBase.appendingPathComponent("manifests/tr.json")
        var badManifest = try JSONSerialization.jsonObject(with: Data(contentsOf: manifestURL)) as! [String: Any]
        var entries = badManifest["entries"] as! [[String: Any]]
        entries[0]["baseOutputSha256"] = String(repeating: "0", count: 64); badManifest["entries"] = entries
        try JSONSerialization.data(withJSONObject: badManifest).write(to: manifestURL)
        let catalogURL = badBase.appendingPathComponent("catalog.json")
        var badCatalog = try JSONSerialization.jsonObject(with: Data(contentsOf: catalogURL)) as! [String: Any]
        var files = badCatalog["files"] as! [String: String]; files["manifests/tr.json"] = try InstallerCore.hash(manifestURL); badCatalog["files"] = files
        try JSONSerialization.data(withJSONObject: badCatalog).write(to: catalogURL)
        let validatedBadBase = try LanguageCatalog.load(badBase)
        let wrongBasePackage = try validatedBadBase.package(for: "tr", at: badBase)
        try rejects("Wrong intermediate hash rejected after actual base patch, with other catalog/source guards satisfied") {
            _ = try core.install(source: source, payload: badBase, package: wrongBasePackage, library: validatedBadBase)
        }
        try require(try Data(contentsOf: destination.appendingPathComponent("manifest.json")) == saved, "Intermediate failure preserved selected package")
        try rejects("Unknown selection rejected") { _ = try catalog.package(for: "unknown", at: payload) }
        let corrupt = root.appendingPathComponent("corrupt")
        try fm.copyItem(at: payload, to: corrupt)
        let input = try InstallerCore.safeFile(corrupt, tr.entries[0].payload)
        try Data([0, 1, 2]).write(to: input)
        try rejects("Corrupted non-active language prevents incomplete all-language installation") { _ = try LanguageCatalog.load(corrupt) }
        let altered = installedLibrary.appendingPathComponent(tr.entries[0].payload)
        try Data([9]).write(to: altered)
        try rejects("Modified installed library protected from replacement") { _ = try core.install(source: source, payload: payload, package: ru, library: catalog) }
        try require(try Data(contentsOf: altered) == Data([9]), "Unknown modification preserved")
        let receipt: [String: Any] = ["status": "pass", "checks": checks, "count": checks.count,
            "boundary": "Real system bspatch, installer filesystem transactions, catalog validation and language switching. Synthetic game contents replace Unity; runtime startup tested separately."]
        try JSONSerialization.data(withJSONObject: receipt, options: [.prettyPrinted,.sortedKeys]).write(to: root.appendingPathComponent("language-checks.json"))
        print("Passed \(checks.count) multilingual installer checks")
    }
}
