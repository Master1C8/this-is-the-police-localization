import Foundation

@main
struct MultilingualFixture {
    static func snapshot(_ root: URL) throws -> [String: String] {
        let files = FileManager.default.enumerator(at: root, includingPropertiesForKeys: [.isRegularFileKey,.isSymbolicLinkKey])!
        var result = [String: String]()
        for case let file as URL in files {
            let key = String(file.path.dropFirst(root.path.count + 1))
            let flags = try file.resourceValues(forKeys: [.isRegularFileKey,.isSymbolicLinkKey])
            if flags.isSymbolicLink == true { result[key] = "symlink:" + (try FileManager.default.destinationOfSymbolicLink(atPath: file.path)) }
            else if flags.isRegularFile == true { result[key] = try InstallerCore.hash(file) }
        }
        return result
    }
    static func main() throws {
        let args = CommandLine.arguments
        precondition(args.count == 5 || (args.count == 6 && args[5] == "--resume"))
        let source = URL(fileURLWithPath: args[1]).standardizedFileURL
        let payload = URL(fileURLWithPath: args[2]).standardizedFileURL
        let output = URL(fileURLWithPath: args[3]).standardizedFileURL
        let catalog = try LanguageCatalog.load(payload)
        let locales = args[4] == "all" ? catalog.languages.map(\.siteLocale) : args[4].split(separator: ",").map(String.init)
        let resuming = args.count == 6
        precondition(resuming || !FileManager.default.fileExists(atPath: output.path))
        let original = try snapshot(source), destination = output.appendingPathComponent("This Is the Police VN Revival.app")
        var results = [[String: Any]]()
        for locale in locales {
            let package = try catalog.package(for: locale, at: payload)
            _ = try InstallerCore(destination: destination).install(source: source, payload: payload, package: package, library: catalog)
            let installed = try snapshot(destination)
            for entry in package.entries { precondition(installed[entry.path] == entry.outputSha256) }
            let selected = Set(package.entries.map(\.path))
            for (name,digest) in original where !selected.contains(name) { precondition(installed[name] == digest, "Original file changed: " + name) }
            let installedLibrary = destination.appendingPathComponent("Contents/Resources/VNRevivalLanguages")
            let delivered = try LanguageCatalog.load(installedLibrary)
            precondition(delivered.fingerprint == catalog.fingerprint && delivered.languages.count == catalog.languages.count)
            let record = try JSONSerialization.jsonObject(with: Data(contentsOf: destination.appendingPathComponent("manifest.json"))) as! [String: Any]
            precondition(record["siteLocale"] as? String == locale && record["runtimeLocale"] as? String == package.runtimeLocale)
            results.append(["locale": locale, "outputsExact": true, "allLanguagePacksInstalled": true, "selectedPairPersisted": true, "unselectedSourceFilesExact": true])
            print("Installed and verified \(locale) (\(results.count)/\(locales.count))")
        }
        let sourceAfter = try snapshot(source)
        precondition(sourceAfter == original, "Source installation changed")
        let receipt: [String: Any] = ["status": "pass", "source": source.path, "installedApp": destination.path, "catalogSha256": catalog.fingerprint!, "sourceUnchanged": true, "sourceInventory": original, "sourceFileCount": original.count, "resumedExistingOwnedCopy": resuming, "results": results,
            "boundary": "Real installer core, actual game inputs and system bspatch; all unchanged source files and all installed locale payloads verified. Does not launch Unity or test GUI."]
        try JSONSerialization.data(withJSONObject: receipt, options: [.prettyPrinted,.sortedKeys]).write(to: output.appendingPathComponent("install-checks.json"))
    }
}
