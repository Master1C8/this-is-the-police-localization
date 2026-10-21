import Foundation
import Vision
import ImageIO

// On-device text recognition is a candidate finder, never proof of no text.
let args=CommandLine.arguments
if args.count != 3 { fatalError("Usage: scan-image-text input.json output.jsonl") }
let input=try JSONSerialization.jsonObject(with: Data(contentsOf: URL(fileURLWithPath: args[1]))) as! [[String:Any]]
FileManager.default.createFile(atPath: args[2], contents: nil)
let output=try FileHandle(forWritingTo: URL(fileURLWithPath:args[2]))
for (index,item) in input.enumerated() {
    autoreleasepool {
        var result=item
        do {
            let request=VNRecognizeTextRequest()
            request.usesCPUOnly = true
            request.recognitionLevel = .accurate
            request.recognitionLanguages=["en-US"]
            request.usesLanguageCorrection=false
            request.minimumTextHeight=0.004
            let handler=VNImageRequestHandler(url:URL(fileURLWithPath:item["path"] as! String))
            try handler.perform([request])
            result["observations"]=(request.results ?? []).compactMap { observation -> [String:Any]? in
                guard let candidate=observation.topCandidates(1).first else {return nil}
                return ["text":candidate.string,"confidence":candidate.confidence,"rect":[observation.boundingBox.minX,observation.boundingBox.minY,observation.boundingBox.width,observation.boundingBox.height]]
            }
            result["status"]="scanned"
        } catch { result["status"]="error";result["error"]=String(describing:error) }
        let data=try! JSONSerialization.data(withJSONObject:result,options:[.sortedKeys])
        output.write(data);output.write(Data([10]))
    }
    if index % 100 == 0 {print("Processed \(index+1)/\(input.count)");fflush(stdout)}
}
try output.close()
