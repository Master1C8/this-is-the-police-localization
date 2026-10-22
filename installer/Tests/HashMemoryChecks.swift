import Foundation
import CryptoKit

@main
struct HashMemoryChecks {
    static func main() throws {
        let args = CommandLine.arguments
        let file = URL(fileURLWithPath: args[2]); var output = ""
        for _ in 0..<Int(args[3])! {
            if args[1] == "baseline" {
                let handle = try FileHandle(forReadingFrom: file)
                var digest = SHA256()
                while let part = try handle.read(upToCount: 1_048_576), !part.isEmpty { digest.update(data: part) }
                try handle.close()
                output = digest.finalize().map { String(format: "%02x", $0) }.joined()
            } else { output = try InstallerCore.hash(file) }
        }
        print(output)
    }
}
