using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.Text.Json;
if(args.Length!=4)throw new ArgumentException("source game assembly, exact SHA256, compiled font runtime, new output directory");
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
if(Hash(args[0])!=args[1] || Directory.Exists(args[3]))throw new InvalidDataException("Source differs or output exists");
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> ts){foreach(var t in ts){yield return t;foreach(var n in Types(t.NestedTypes))yield return n;}}
string Body(MethodDefinition m,int skip=0){if(!m.HasBody)return "<none>";var ins=m.Body.Instructions.Skip(skip).ToList();string O(object? o)=>o switch{null=>"",Instruction i=>"@"+ins.IndexOf(i),Instruction[] a=>string.Join(",",a.Select(i=>"@"+ins.IndexOf(i))),_=>o.ToString()??""};return string.Join("\n",ins.Select(i=>i.OpCode+" "+O(i.Operand)))+"\nEH:"+string.Join(";",m.Body.ExceptionHandlers.Select(e=>$"{e.HandlerType}:{ins.IndexOf(e.TryStart)}:{ins.IndexOf(e.TryEnd)}:{ins.IndexOf(e.HandlerStart)}:{ins.IndexOf(e.HandlerEnd)}:{e.CatchType}"));}
using var game=ModuleDefinition.ReadModule(args[0]);using var runtime=ModuleDefinition.ReadModule(args[2]);var prepare=game.ImportReference(runtime.GetType("VNRevival.TextShaper").Methods.Single(x=>x.Name=="PrepareBuffer"));
var methods=Types(game.Types).SelectMany(t=>t.Methods).ToArray();var before=methods.ToDictionary(m=>m, m=>Body(m));var changed=new HashSet<string>();var charBuffer=game.GetType("TMPro.TMP_Text").Fields.Single(x=>x.Name=="m_char_buffer");
foreach(var type in new[]{"TMPro.TextMeshProUGUI","TMPro.TextMeshPro"}){
 var method=game.GetType(type).Methods.Single(x=>x.Name=="SetArraySizes");if(method.Parameters.Count!=1 || method.Parameters[0].ParameterType.FullName!="System.Int32[]")throw new InvalidDataException("Geometry boundary changed");
 if(method.Body.Instructions.Any(i=>i.Operand is MethodReference r && r.DeclaringType.FullName=="VNRevival.TextShaper"))throw new InvalidDataException("Already hooked");
 var first=method.Body.Instructions[0];var added=new[]{Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Call,prepare),Instruction.Create(OpCodes.Starg,method.Parameters[0]),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Stfld,charBuffer)};
 foreach(var i in added)method.Body.GetILProcessor().InsertBefore(first,i);
 if(Body(method,added.Length)!=before[method])throw new InvalidDataException("Original geometry body changed");changed.Add(method.FullName);
}
if(!methods.Where(m=>before[m]!=Body(m)).Select(m=>m.FullName).ToHashSet().SetEquals(changed))throw new InvalidDataException("Unexpected method edit");
var expected=methods.Select(m=>m.FullName+"\n"+Body(m)).ToArray();Directory.CreateDirectory(args[3]);var output=Path.Combine(args[3],"Assembly-CSharp.dll");game.Write(output);using var readback=ModuleDefinition.ReadModule(output);if(!expected.SequenceEqual(Types(readback.Types).SelectMany(t=>t.Methods).Select(m=>m.FullName+"\n"+Body(m))))throw new InvalidDataException("Readback differs");
var receipt=new{sourceAssemblySha256=args[1],outputAssemblySha256=Hash(output),fontRuntimeSha256=Hash(args[2]),methodsCompared=methods.Length,originalGeometryProjectionExact=true,readbackExact=true,changedMethods=changed,scope="Both native TMP geometry inputs; source logical text and original renderer bodies unchanged"};File.WriteAllText(Path.Combine(args[3],"font-qa-adapter.json"),JsonSerializer.Serialize(receipt,new JsonSerializerOptions{WriteIndented=true})+"\n");Console.WriteLine(JsonSerializer.Serialize(receipt));
