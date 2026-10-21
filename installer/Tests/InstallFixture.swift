import Foundation

@main
struct InstallFixture {
    static func snapshot(_ root: URL) throws -> [String:String] {
        let enumerator=FileManager.default.enumerator(at:root,includingPropertiesForKeys:[.isRegularFileKey,.isSymbolicLinkKey])!
        var result=[String:String]()
        for case let file as URL in enumerator {
            let relative=String(file.path.dropFirst(root.path.count+1))
            let flags=try file.resourceValues(forKeys:[.isRegularFileKey,.isSymbolicLinkKey])
            if flags.isSymbolicLink == true { result[relative]="symlink:" + (try FileManager.default.destinationOfSymbolicLink(atPath:file.path)) }
            else if flags.isRegularFile == true { result[relative]=try InstallerCore.hash(file) }
        }
        return result
    }
    static func main() throws {
        let args=Array(CommandLine.arguments.dropFirst())
        precondition(args.count==3)
        // Relative file URLs retain a base URL and fail the core's exact URL
        // equality guard despite naming the same safe absolute path.
        let source=URL(fileURLWithPath:args[0]).standardizedFileURL
        let payload=URL(fileURLWithPath:args[1]).standardizedFileURL
        let output=URL(fileURLWithPath:args[2]).standardizedFileURL
        let project=URL(fileURLWithPath:FileManager.default.currentDirectoryPath)
        precondition(output.path.hasPrefix(project.appendingPathComponent("localization/candidates/").path+"/"))
        precondition(!FileManager.default.fileExists(atPath:output.path))
        let package=try PayloadManifest.load(payload)
        let sourceBefore=try snapshot(source)
        let app=output.appendingPathComponent("This Is the Police VN Revival.app")
        _ = try InstallerCore(destination:app).install(source:source,payload:payload,package:package)
        let installed=try snapshot(app), sourceAfter=try snapshot(source)
        precondition(sourceBefore==sourceAfter,"Original installation changed")
        let changed=Set(package.entries.map(\.path))
        for (name,digest) in sourceBefore {
            if !changed.contains(name) { precondition(installed[name]==digest,"Unselected original file changed: "+name) }
        }
        for entry in package.entries { precondition(installed[entry.path]==entry.outputSha256) }
        for (name,digest) in package.licenseFiles { precondition(installed["Contents/Resources/VNRevivalLicenses/"+name]==digest) }
        let expectedExtras=Set(["manifest.json"]+package.entries.filter { $0.sourceSha256==nil }.map(\.path)+package.licenseFiles.keys.map { "Contents/Resources/VNRevivalLicenses/"+$0 })
        precondition(Set(installed.keys).subtracting(sourceBefore.keys)==expectedExtras)
        precondition(Set(sourceBefore.keys).subtracting(installed.keys).isEmpty)
        let record:[String:Any]=["status":"pass","scope":"Actual full original app copied and patched by installer core into isolated canonical fixture; no GUI opened and no game launched", "source":source.path,"installedApp":app.path,"sourceFiles":sourceBefore.count,"installedFiles":installed.count,"sourceUnchanged":true,"allUnselectedOriginalFilesExact":true,"allPayloadOutputsExact":true,"fontLicensesDeliveredExact":true,"sourceInventory":sourceBefore,"installedInventory":installed,"payloadManifestSha256":try InstallerCore.hash(payload.appendingPathComponent("manifest.json"))]
        let data=try JSONSerialization.data(withJSONObject:record,options:[.prettyPrinted,.sortedKeys])
        try data.write(to:output.appendingPathComponent("full-install-readback.json"))
        print("Full app fixture passed: \(sourceBefore.count) source files, \(installed.count) installed files; original unchanged.")
    }
}
