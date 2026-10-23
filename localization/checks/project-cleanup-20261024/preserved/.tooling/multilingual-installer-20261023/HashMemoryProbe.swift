import Foundation
import CryptoKit
import Darwin
@main struct Probe {
 static func main() throws {
  let a=CommandLine.arguments;let file=URL(fileURLWithPath:a[2]);var output=""
  for _ in 0..<Int(a[3])! {
   var digest=SHA256()
   if a[1]=="old" {
    let h=try FileHandle(forReadingFrom:file)
    while let part=try h.read(upToCount:1048576),!part.isEmpty {digest.update(data:part)}
    try h.close()
   } else {
    let fd=open(file.path,O_RDONLY|O_NOFOLLOW);guard fd>=0 else {throw POSIXError(.EIO)}
    let buffer=UnsafeMutableRawPointer.allocate(byteCount:1048576,alignment:16)
    while true {
     let n=Darwin.read(fd,buffer,1048576)
     if n<0 {throw POSIXError(.EIO)}
     if n==0 {break}
     digest.update(bufferPointer:UnsafeRawBufferPointer(start:buffer,count:n))
    }
    buffer.deallocate();close(fd)
   }
   output=digest.finalize().map {String(format:"%02x",$0)}.joined()
  }
  print(output)
 }
}
