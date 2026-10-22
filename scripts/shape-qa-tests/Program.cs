using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if(args.Length!=3)throw new ArgumentException("compiled font runtime, original Managed directory, new report path");
var path=Path.GetFullPath(args[0]);var managed=Path.GetFullPath(args[1]);if(File.Exists(args[2]))throw new IOException("Preserve prior test report");
AssemblyLoadContext.Default.Resolving+=(context,name)=>{var file=Path.Combine(managed,name.Name+".dll");return File.Exists(file)?context.LoadFromAssemblyPath(file):null;};
var assembly=AssemblyLoadContext.Default.LoadFromAssemblyPath(path);var type=assembly.GetType("VNRevival.TextShaper",true)!;var shape=type.GetMethod("Shape")!;
string Shape(string text)=>(string)shape.Invoke(null,new object[]{text})!;
using var map=assembly.GetManifestResourceStream("VNRevival.ShapingMap")!;using var reader=new StreamReader(map);var header=reader.ReadLine()!.Split('\t');var spans=new Dictionary<string,string>();
while(reader.ReadLine() is string line){var fields=line.Split('\t');if(fields[0]=="S")spans.Add(Encoding.UTF8.GetString(Convert.FromBase64String(fields[1])),Encoding.UTF8.GetString(Convert.FromBase64String(fields[2])));}
var passed=new List<string>();void Check(string name,string input,string expected){var actual=Shape(input);if(actual!=expected)throw new InvalidDataException(name+" failed");passed.Add(name);}
Check("pure Latin name remains LTR","Sonic","Sonic");Check("pure numeric date/version remains LTR","123/45 1.1.3.0","123/45 1.1.3.0");
Check("pure Persian digits remain LTR","۱۲۳/۴۵","۱۲۳/۴۵");
if(header[2]=="1"){
 var span=spans.First(x=>x.Key.Length>=3 && !x.Key.Any(char.IsWhiteSpace));
 Check("known native span uses complete contextual glyph mapping",span.Key,span.Value);
 Check("mixed Latin name and numeric runs compensated once",span.Key+" Sonic 123/45",span.Value+" 54/321 cinoS");
 Check("RTL label separator stays before numeric version",span.Key+": 1.1.3.0",span.Value+": 0.3.1.1");
 Check("RTL label separator and Latin name stay separated",span.Key+", Sonic",span.Value+", cinoS");
 Check("numeric percent stays in its LTR run",span.Key+" 86%",span.Value+" %68");
 Check("mixed Persian digits compensated once",span.Key+" ۱۲۳/۴۵",span.Value+" ۵۴/۳۲۱");
 Check("supported rich-text tags remain byte exact","<b>"+span.Key+" Sonic</b>","<b>"+span.Value+" cinoS</b>");
 Check("prepared PUA input is not shaped or compensated twice",span.Value+" cinoS",span.Value+" cinoS");
 string unknown=span.Key+span.Key;while(spans.ContainsKey(unknown))unknown+=span.Key;
 Check("unknown span is preserved instead of guessed",unknown,unknown);
 var pending=(string[])type.GetMethod("GetUnmappedSpans")!.Invoke(null,null)!;if(!pending.Contains(unknown))throw new InvalidDataException("Unknown span was not recorded for capture rejection");passed.Add("unknown span reaches capture-rejection evidence");
}
var report=new{status="pass",fontRuntimeSha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(),tests=passed,scope="Actual compiled legacy shaping assembly and embedded map on.NET8. Does not replace or prove Unity Mono, atlas loading, native wrapping, clipping or image review."};File.WriteAllText(args[2],JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n");Console.WriteLine(JsonSerializer.Serialize(new{report.status,tests=passed.Count,report.fontRuntimeSha256}));
