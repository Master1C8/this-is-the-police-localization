import Foundation
import Darwin

@main
struct CoreChecks {
    static func main() throws {
        let root = URL(fileURLWithPath: CommandLine.arguments[1]).standardizedFileURL
        let payload = root.appendingPathComponent("payload"), game = root.appendingPathComponent("source.app")
        let library = try LanguageCatalog.load(payload), package = try library.package(for: "ru", at: payload)
        let exe = game.appendingPathComponent("Contents/MacOS/Police")
        let saved = try Data(contentsOf: exe), attrs = try FileManager.default.attributesOfItem(atPath: exe.path)
        try FileManager.default.removeItem(at: exe)
        try FileManager.default.copyItem(at: URL(fileURLWithPath: "/bin/sleep"), to: exe)
        let child = Process(); child.executableURL = exe; child.arguments = ["60"]
        try child.run()
        var blocked = false
        do { _ = try InstallerCore().install(source: game, payload: payload, package: package, library: library) }
        catch InstallError.gameRunning { blocked = true }
        if child.isRunning { child.terminate() }; child.waitUntilExit()
        try saved.write(to: exe); try FileManager.default.setAttributes([.posixPermissions: attrs[.posixPermissions]!], ofItemAtPath: exe.path)
        guard blocked else { fatalError("Native process guard did not reject exact game executable") }
        let result = try InstallerCore().install(source: game, payload: payload, package: package, library: library)
        guard result == game else { fatalError("Native process guard positive control failed") }
        let record: [String: Any] = ["status": "pass", "checks": ["Native ps probe rejects exact running installed executable", "Same installation accepted after task-owned process exits and executable restored"], "boundary": "Real task-owned sleep executable temporarily replaces synthetic game executable at process-discovery boundary; no Unity rendering."]
        try JSONSerialization.data(withJSONObject: record, options: [.prettyPrinted, .sortedKeys]).write(to: root.appendingPathComponent("process-checks.json"))
        print("Passed 2 native process checks")
    }
}
