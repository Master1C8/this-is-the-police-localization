import Foundation

struct LanguageCatalog: Codable, Sendable {
    struct Language: Codable, Identifiable, Sendable {
        let siteLocale: String
        let runtimeLocale: String
        let displayName: String
        let manifest: String
        var id: String { siteLocale }
    }
    let schemaVersion: Int
    let languages: [Language]
    let files: [String: String]
    var fingerprint: String? = nil

    static func load(_ root: URL) throws -> Self {
        let file = try InstallerCore.safeFile(root, "catalog.json")
        var result = try JSONDecoder().decode(Self.self, from: Data(contentsOf: file))
        result.fingerprint = try InstallerCore.hash(file)
        try result.validate(at: root)
        return result
    }

    func validate(at root: URL) throws {
        guard schemaVersion == 1, !languages.isEmpty,
              Set(languages.map(\.siteLocale)).count == languages.count,
              Set(languages.map(\.runtimeLocale)).count == languages.count,
              Set(languages.map(\.manifest)).count == languages.count,
              !files.isEmpty, files["catalog.json"] == nil,
              try InstallerCore.hash(InstallerCore.safeFile(root, "catalog.json")) == fingerprint
        else { throw InstallError.invalidPayload }
        for (name, digest) in files {
            guard digest.count == 64, try InstallerCore.hash(InstallerCore.safeFile(root, name)) == digest else {
                throw InstallError.invalidPayload
            }
        }
        for language in languages {
            guard !language.displayName.isEmpty, files[language.manifest] != nil else { throw InstallError.invalidPayload }
            _ = try package(for: language.siteLocale, at: root)
        }
    }

    func package(for locale: String, at root: URL) throws -> PayloadManifest {
        guard let language = languages.first(where: { $0.siteLocale == locale }) else { throw InstallError.invalidPayload }
        let package = try PayloadManifest.load(root, manifest: language.manifest, locale: locale, runtime: language.runtimeLocale)
        guard package.entries.allSatisfy({ files[$0.payload] != nil && ($0.basePatch == nil || files[$0.basePatch!] == $0.basePatchSha256) }),
              package.licenseFiles.allSatisfy({ files["LICENSES/" + $0.key] == $0.value }) else { throw InstallError.invalidPayload }
        return package
    }
}
