// Reference-video inspection only. Native final game captures are never resized.
import Foundation
import AVFoundation
import AppKit

guard CommandLine.arguments.count == 4 else { fatalError("Usage: extract-reference-video video output-directory step-seconds") }
let source = URL(fileURLWithPath: CommandLine.arguments[1])
let output = URL(fileURLWithPath: CommandLine.arguments[2], isDirectory: true)
let step = Double(CommandLine.arguments[3])!
guard step > 0, !FileManager.default.fileExists(atPath: output.path) else { fatalError("Positive step and new output directory required") }
try FileManager.default.createDirectory(at: output, withIntermediateDirectories: true)
let asset = AVURLAsset(url: source)
let generator = AVAssetImageGenerator(asset: asset)
generator.appliesPreferredTrackTransform = true
generator.maximumSize = CGSize(width: 768, height: 768)
generator.requestedTimeToleranceBefore = .zero
generator.requestedTimeToleranceAfter = .zero
let duration = CMTimeGetSeconds(asset.duration)
var records: [[String: Any]] = []
for t in stride(from: 0.0, to: duration, by: step) {
    var actual = CMTime.zero
    let cg = try generator.copyCGImage(at: CMTime(seconds: t, preferredTimescale: 600), actualTime: &actual)
    let name = String(format: "frame-%06.1f.png", t)
    let image = NSBitmapImageRep(cgImage: cg)
    try image.representation(using: .png, properties: [:])!.write(to: output.appendingPathComponent(name), options: .withoutOverwriting)
    records.append(["requestedSeconds": t, "actualSeconds": CMTimeGetSeconds(actual), "file": name, "width": cg.width, "height": cg.height])
}
let manifest: [String: Any] = ["source": source.path, "durationSeconds": duration, "stepSeconds": step, "purpose": "Reference identification only; not final localization evidence", "frames": records]
try JSONSerialization.data(withJSONObject: manifest, options: [.prettyPrinted, .sortedKeys]).write(to: output.appendingPathComponent("frames.json"))
print("Duration \(duration)s; extracted \(records.count) reference frames to \(output.path)")
