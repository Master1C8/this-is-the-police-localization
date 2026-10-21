import Foundation
import Darwin

enum TestFailure: Error { case assertion(String), injected }

@main
struct CoreChecks {
    static let fm = FileManager.default
    static var passed = [String]()
    static func check(_ value: Bool, _ name: String) throws {
        guard value else { throw TestFailure.assertion(name) }
        passed.append(name)
    }
    static func snapshot(_ root: URL) throws -> [String: String] {
        var result = [String: String]()
        let enumeration = fm.enumerator(at:root, includingPropertiesForKeys:[.isRegularFileKey])!
        for case let file as URL in enumeration {
            if try file.resourceValues(forKeys:[.isRegularFileKey]).isRegularFile == true {
                result[String(file.path.dropFirst(root.path.count+1))] = try InstallerCore.hash(file)
            }
        }
        return result
    }
    static func expect(_ expected: InstallError, _ label: String, _ block: () throws -> Void) throws {
        do { try block(); throw TestFailure.assertion(label+": accepted") }
        catch let error as InstallError {
            try check(String(describing:error) == String(describing:expected), label)
        }
    }
    static func makeLegacy(_ app: URL) throws {
        let path = app.appendingPathComponent("manifest.json")
        var value = try JSONSerialization.jsonObject(with:Data(contentsOf:path)) as! [String:Any]
        value["candidateSha256"] = String(repeating:"0",count:64)
        try JSONSerialization.data(withJSONObject:value,options:[.sortedKeys]).write(to:path,options:.atomic)
    }
    static func checkRunningGuard(_ root: URL, source: URL, payload: URL, package: PayloadManifest) throws {
        // A task-owned sleep executable replaces the game only at the process probe boundary.
        let app=root.appendingPathComponent("Applications/Running.app")
        let binary=app.appendingPathComponent("Contents/MacOS/Police")
        try fm.createDirectory(at:binary.deletingLastPathComponent(),withIntermediateDirectories:true)
        try fm.copyItem(at:URL(fileURLWithPath:"/bin/sleep"),to:binary)
        let process=Process(); process.executableURL=binary; process.arguments=["60"]
        try process.run()
        defer { if process.isRunning { process.terminate() }; process.waitUntilExit() }
        try expect(.gameRunning,"native process probe rejects exact running destination executable") {
            _ = try InstallerCore(destination:app).install(source:source,payload:payload,package:package)
        }
        process.terminate(); process.waitUntilExit()
        try expect(.foreignDestination,"same destination after process exit passes running guard and preserves unowned folder") {
            _ = try InstallerCore(destination:app).install(source:source,payload:payload,package:package)
        }
    }
    static func main() throws {
        let args = Array(CommandLine.arguments.dropFirst())
        if args.first == "--crash" {
            let boundary=args[1], root=URL(fileURLWithPath:args[2]), payload=URL(fileURLWithPath:args[3])
            let package=try PayloadManifest.load(payload)
            let core=InstallerCore(destination:root.appendingPathComponent("Applications/Localized.app"), fault:{
                if $0 == boundary { _exit(73) }
            })
            _ = try core.install(source:root.appendingPathComponent("source/This Is the Police.app"),payload:payload,package:package)
            throw TestFailure.assertion("Crash boundary not reached")
        }
        guard args.count == 2 else { throw TestFailure.assertion("fixture and payload required") }
        let root=URL(fileURLWithPath:args[0]).standardizedFileURL
        let payload=URL(fileURLWithPath:args[1]).standardizedFileURL
        let source=root.appendingPathComponent("source/This Is the Police.app")
        let destination=root.appendingPathComponent("Applications/Localized.app")
        let package=try PayloadManifest.load(payload)
        let before=try snapshot(source)
        let core=InstallerCore(destination:destination)
        try check(core.resolveInstallation(source,package:package)==source,"matching source positive control")
        let result=try core.install(source:source,payload:payload,package:package)
        try check(result==destination,"first installation published separate app")
        for entry in package.entries {
            try check(try InstallerCore.hash(destination.appendingPathComponent(entry.path))==entry.outputSha256,"exact output "+entry.path)
        }
        try check(try snapshot(source)==before,"source unchanged after first installation")
        let first=try snapshot(destination)
        _ = try core.install(source:source,payload:payload,package:package)
        try check(try snapshot(destination)==first,"repeat after verified first postcondition is unchanged")
        try checkRunningGuard(root,source:source,payload:payload,package:package)
        try makeLegacy(destination)
        let preLaunchRace=try snapshot(destination)
        var probes=0
        let launchRace=InstallerCore(destination:destination,runningProbe:{ probes += 1; return probes>1 })
        try expect(.gameRunning,"launch during staging rejected before publication") {
            _ = try launchRace.install(source:source,payload:payload,package:package)
        }
        try check(probes==2,"both initial and pre-publication running checks executed")
        try check(try snapshot(destination)==preLaunchRace,"launch during staging preserves previous app")
        _ = try core.install(source:source,payload:payload,package:package)
        let extra=destination.appendingPathComponent("owner-added-file.txt")
        try "keep".write(to:extra,atomically:true,encoding:.utf8)
        try expect(.foreignDestination,"modified owned copy protected") { _ = try core.install(source:source,payload:payload,package:package) }
        try check((try String(contentsOf:extra,encoding:.utf8))=="keep","unknown file retained")
        try fm.removeItem(at:extra)
        let foreign=root.appendingPathComponent("Applications/Foreign.app")
        try fm.createDirectory(at:foreign,withIntermediateDirectories:false)
        try "foreign".write(to:foreign.appendingPathComponent("sentinel"),atomically:true,encoding:.utf8)
        try expect(.foreignDestination,"unowned destination protected") {
            _ = try InstallerCore(destination:foreign).install(source:source,payload:payload,package:package)
        }
        try check(try String(contentsOf:foreign.appendingPathComponent("sentinel"),encoding:.utf8)=="foreign","foreign contents retained")
        let victim=source.appendingPathComponent("Contents/Resources/Data/level5")
        let saved=root.appendingPathComponent("level5-saved")
        try fm.moveItem(at:victim,to:saved)
        try fm.createSymbolicLink(at:victim,withDestinationURL:saved)
        try expect(.unsafePath,"source patch symlink rejected at safe path boundary") {
            _ = try core.install(source:source,payload:payload,package:package)
        }
        try fm.removeItem(at:victim); try fm.moveItem(at:saved,to:victim)
        let badPayload=root.appendingPathComponent("corrupt-payload")
        try fm.copyItem(at:payload,to:badPayload)
        try Data([0,1,2]).write(to:badPayload.appendingPathComponent(package.entries[0].payload))
        try expect(.invalidPayload,"corrupt patch rejected before installation") { _ = try PayloadManifest.load(badPayload) }
        let unknown=root.appendingPathComponent("Applications/.vn-revival-staging-unrelated")
        try fm.createDirectory(at:unknown,withIntermediateDirectories:false)
        try "keep".write(to:unknown.appendingPathComponent("unique.txt"),atomically:true,encoding:.utf8)
        for boundary in ["after-file-3","after-backup","after-publish"] {
            try makeLegacy(destination)
            let old=try snapshot(destination)
            let child=Process()
            child.executableURL=URL(fileURLWithPath:CommandLine.arguments[0])
            child.arguments=["--crash",boundary,root.path,payload.path]
            try child.run(); child.waitUntilExit()
            try check(child.terminationStatus==73,"real child interruption at "+boundary)
            let journal=root.appendingPathComponent("Applications/.vnrevival-police-transaction.json")
            try check(fm.fileExists(atPath:journal.path),"durable journal retained at "+boundary)
            if boundary=="after-backup" {
                try check(!fm.fileExists(atPath:destination.path),"backup boundary actually reached before publish")
                var restored=false
                let recovering=InstallerCore(destination:destination,fault:{ point in
                    if point=="after-file-0" {
                        guard try snapshot(destination)==old else { throw TestFailure.assertion("prior app was not restored before retry work") }
                        restored=true; throw TestFailure.injected
                    }
                })
                do { _ = try recovering.install(source:source,payload:payload,package:package) }
                catch TestFailure.injected { }
                try check(restored,"interrupted backup restored before subsequent staging")
                try check(try snapshot(destination)==old,"failed retry retained restored previous app")
            }
            _ = try core.install(source:source,payload:payload,package:package)
            try check(try snapshot(destination)==first,"recovery result byte-exact at "+boundary)
            try check(!fm.fileExists(atPath:journal.path),"journal retired after reconciled "+boundary)
        }
        try check(try String(contentsOf:unknown.appendingPathComponent("unique.txt"),encoding:.utf8)=="keep","name-matching unrelated staging preserved")
        try check(try snapshot(source)==before,"source still unchanged after failures and recovery")
        let record:[String:Any]=["status":"pass","checks":passed,"count":passed.count,
            "fixture":root.path,"payload":payload.path,"boundary":"Real system bspatch, real local filesystem and child-process interruption. Fixture omits unrelated game art; GUI, full source-app copy and actual game launch not exercised.",
            "postPublishFailure":"Published verified new app retained; recovery reconciles old backup. This is a publish boundary, not rollback across an already published app."]
        let output=root.appendingPathComponent("core-checks.json")
        try JSONSerialization.data(withJSONObject:record,options:[.prettyPrinted,.sortedKeys]).write(to:output)
        print("Passed \(passed.count) installer core checks; receipt: \(output.path)")
    }
}
