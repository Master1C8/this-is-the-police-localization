import Foundation

@main
struct MultilingualFixture {
    static func main() throws {
        let a = CommandLine.arguments
        precondition(a.count == 5)
        let game = URL(fileURLWithPath: a[1]).standardizedFileURL
        let payload = URL(fileURLWithPath: a[2]).standardizedFileURL
        let output = URL(fileURLWithPath: a[3]).standardizedFileURL
        let fm = FileManager.default
        precondition(!fm.fileExists(atPath: output.path))
        try fm.createDirectory(at: output, withIntermediateDirectories: true)
        let library = try LanguageCatalog.load(payload)
        let locales = a[4] == "all" ? library.languages.map(\.siteLocale) : a[4].split(separator: ",").map(String.init)
        // File identity and modification time detect copying or edits without hashing
        // unrelated gigabytes of art. Exact hashes cover every changed file/backup.
        var untouched = [String: [String]]()
        let paths = Set(try library.package(for: locales[0], at: payload).entries.map(\.path))
        for case let file as URL in fm.enumerator(at: game, includingPropertiesForKeys: [.isRegularFileKey])! {
            let name = String(file.path.dropFirst(game.path.count + 1))
            if name.hasPrefix(InstallerCore.metadata + "/") || paths.contains(name) { continue }
            let attrs = try fm.attributesOfItem(atPath: file.path)
            if attrs[.type] as? FileAttributeType == .typeRegular {
                untouched[name] = [String(describing: attrs[.size]!), String(describing: attrs[.systemFileNumber]!), String(describing: attrs[.modificationDate]!)]
            }
        }
        var results = [[String: Any]]()
        for locale in locales {
            let package = try library.package(for: locale, at: payload)
            let start = Date()
            let installed = try InstallerCore().install(source: game, payload: payload, package: package, library: library)
            precondition(installed == game)
            for e in package.entries {
                let actual = try InstallerCore.hash(game.appendingPathComponent(e.path)); precondition(actual == e.outputSha256)
                if let original = e.sourceSha256 { let saved = try InstallerCore.hash(game.appendingPathComponent(InstallerCore.metadata + "/originals/" + e.path)); precondition(saved == original) }
            }
            for (name, values) in untouched {
                let attrs = try fm.attributesOfItem(atPath: game.appendingPathComponent(name).path)
                precondition(values == [String(describing: attrs[.size]!), String(describing: attrs[.systemFileNumber]!), String(describing: attrs[.modificationDate]!)], "Unselected original changed: " + name)
            }
            precondition(!fm.fileExists(atPath: game.appendingPathComponent("Contents/Resources/VNRevivalLanguages").path))
            let state = try JSONSerialization.jsonObject(with: Data(contentsOf: game.appendingPathComponent(InstallerCore.metadata + "/state.json"))) as! [String: Any]
            precondition(state["siteLocale"] as? String == locale && state["runtimeLocale"] as? String == package.runtimeLocale)
            results.append(["locale": locale, "outputsExact": true, "originalBackupsExact": true, "sameGamePath": true, "unchangedFileIdentities": untouched.count, "seconds": Date().timeIntervalSince(start)])
            print("Installed and verified \(locale) directly in \(game.path)")
        }
        let receipt: [String: Any] = ["status": "pass", "installedGame": game.path, "catalogSha256": library.fingerprint!, "results": results,
            "boundary": "Real GOG game resources, system bspatch, per-file backups, in-place publication and unselected file identities. Does not launch Unity or exercise GUI."]
        try JSONSerialization.data(withJSONObject: receipt, options: [.prettyPrinted, .sortedKeys]).write(to: output.appendingPathComponent("install-checks.json"))
    }
}
