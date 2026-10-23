using System;
using System.IO;
using System.IO.Compression;
public static class VnrPatch {
 public static void Extract(string payload,string output) {
  using(var archive=ZipFile.OpenRead(payload)) {
   if(archive.Entries.Count!=1 || archive.GetEntry("file")==null)throw new InvalidDataException("Invalid compressed helper");
   using(var input=archive.GetEntry("file").Open())using(var dest=new FileStream(output,FileMode.CreateNew,FileAccess.Write))input.CopyTo(dest);
  }
 }
 public static void Apply(string source,string patch,string output) {
  using(var archive=ZipFile.OpenRead(patch))
  using(var ctrl=new BinaryReader(archive.GetEntry("control").Open()))
  using(var extra=archive.GetEntry("literal").Open())
  using(var input=File.OpenRead(source))
  using(var dest=new FileStream(output,FileMode.CreateNew,FileAccess.Write)) {
   var buffer=new byte[1048576];
   while(true) {
    int kind=ctrl.BaseStream.ReadByte();if(kind<0)break;
    long offset=ctrl.ReadInt64(),length=ctrl.ReadInt64();
    if(length<0 || offset<0 || (kind!=0 && kind!=1))throw new InvalidDataException("Invalid patch control");
    Stream read=kind==0?(Stream)input:extra;
    if(kind==0){if(offset>input.Length-length)throw new InvalidDataException("Patch exceeds original");input.Position=offset;}
    while(length>0){int count=read.Read(buffer,0,(int)Math.Min(length,buffer.Length));if(count<=0)throw new EndOfStreamException();dest.Write(buffer,0,count);length-=count;}
   }
   if(extra.ReadByte()!=-1)throw new InvalidDataException("Unused patch literals");
  }
 }
}
