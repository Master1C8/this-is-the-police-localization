using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
if(args.Length!=2 || Directory.Exists(args[1]))throw new ArgumentException("assembly, fresh output directory");
var assembly=Assembly.LoadFile(Path.GetFullPath(args[0]));Directory.CreateDirectory(args[1]);var files=new Dictionary<string,string>();
foreach(var name in assembly.GetManifestResourceNames()) {
 if(!name.StartsWith("VNRevival.Fonts.") && name!="VNRevival.ShapingMap")throw new InvalidDataException(name);
 var basename=name=="VNRevival.ShapingMap"?"shaping-map.tsv":name.Substring("VNRevival.Fonts.".Length);
 if(Path.GetFileName(basename)!=basename)throw new InvalidDataException(name);
 using var stream=assembly.GetManifestResourceStream(name)!;using var memory=new MemoryStream();stream.CopyTo(memory);var data=memory.ToArray();
 File.WriteAllBytes(Path.Combine(args[1],basename),data);files.Add(name,Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant());
}
File.WriteAllText(Path.Combine(args[1],"resources.json"),JsonSerializer.Serialize(files,new JsonSerializerOptions{WriteIndented=true})+"\n");
Console.WriteLine(files.Count);
