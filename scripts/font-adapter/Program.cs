using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

if(args.Length!=3)throw new ArgumentException("extensions-adapter font-runtime-directory new-output-directory");
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
var parent=Path.GetFullPath(args[0]);var runtime=Path.GetFullPath(args[1]);var output=Path.GetFullPath(args[2]);
if(Directory.Exists(output))throw new IOException("Output already exists");
using var parentEvidence=JsonDocument.Parse(File.ReadAllText(Path.Combine(parent,"extensions-evidence.json")));
using var runtimeEvidence=JsonDocument.Parse(File.ReadAllText(Path.Combine(runtime,"font-runtime-evidence.json")));
var input=Path.Combine(parent,"Assembly-CSharp.dll");var helperPath=Path.Combine(runtime,"VnrFontRuntime.dll");
if(Hash(input)!=parentEvidence.RootElement.GetProperty("outputAssemblySha256").GetString() ||
   Hash(helperPath)!=runtimeEvidence.RootElement.GetProperty("dllSha256").GetString())throw new InvalidDataException("Input fingerprints differ");
using var game=ModuleDefinition.ReadModule(input);using var helper=ModuleDefinition.ReadModule(helperPath);
if(game.AssemblyReferences.Any(r=>r.Name=="VnrFontRuntime"))throw new InvalidDataException("Font hooks already installed");
if(helper.AssemblyReferences.Any(r=>r.Name.Contains("Probe")))throw new InvalidDataException("QA dependency in font runtime");
var embedded=helper.Resources.OfType<EmbeddedResource>().ToDictionary(r=>r.Name,r=>Convert.ToHexString(SHA256.HashData(r.GetResourceData())).ToLowerInvariant());
foreach(var item in runtimeEvidence.RootElement.GetProperty("embeddedFiles").EnumerateObject())
 if(!embedded.TryGetValue("VNRevival.Fonts."+item.Name,out var digest) || digest!=item.Value.GetString())throw new InvalidDataException("Embedded resource differs: "+item.Name);
if(embedded.Count!=30)throw new InvalidDataException("Unexpected embedded font resource inventory");
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> types) {foreach(var t in types){yield return t;foreach(var n in Types(t.NestedTypes))yield return n;}}
string Body(MethodDefinition m,HashSet<Instruction>? omitted=null,Dictionary<Instruction,Instruction>? redirects=null) {
 if(!m.HasBody)return "<none>";
 var code=m.Body.Instructions.Where(i=>omitted==null || !omitted.Contains(i)).ToList();
 int Pos(Instruction? i)=>i==null?code.Count:code.IndexOf(redirects!=null && redirects.TryGetValue(i,out var old)?old:i);
 string Operand(object? v)=>v switch {null=>"",Instruction i=>"@"+Pos(i),Instruction[] a=>string.Join(",",a.Select(i=>"@"+Pos(i))),_=>v.ToString()??""};
 return string.Join("\n",code.Select(i=>(i.Operand is Instruction?i.OpCode.ToString().Replace(".s",""):i.OpCode.ToString())+" "+Operand(i.Operand)))+"\nEH:"+string.Join(";",m.Body.ExceptionHandlers.Select(h=>h.HandlerType+":"+h.CatchType+":"+Pos(h.TryStart)+":"+Pos(h.TryEnd)+":"+Pos(h.HandlerStart)+":"+Pos(h.HandlerEnd)+":"+Pos(h.FilterStart)));
}
var methods=Types(game.Types).SelectMany(t=>t.Methods).ToArray();var before=methods.ToDictionary(m=>m.FullName,m=>Body(m));
var removed=new Dictionary<MethodDefinition,HashSet<Instruction>>();var maps=new Dictionary<MethodDefinition,Dictionary<Instruction,Instruction>>();
MethodReference Import(string name)=>game.ImportReference(helper.GetType("VnrFontRuntime").Methods.Single(m=>m.Name==name));
void Before(MethodDefinition m,Instruction anchor,Instruction[] added,bool redirect) {
 if(!removed.ContainsKey(m)){removed[m]=new();maps[m]=new();}
 if(redirect) {
  foreach(var i in m.Body.Instructions) {if(i.Operand==anchor)i.Operand=added[0];if(i.Operand is Instruction[] a)for(int k=0;k<a.Length;k++)if(a[k]==anchor)a[k]=added[0];}
  foreach(var h in m.Body.ExceptionHandlers) {if(h.TryStart==anchor)h.TryStart=added[0];if(h.TryEnd==anchor)h.TryEnd=added[0];if(h.HandlerStart==anchor)h.HandlerStart=added[0];if(h.HandlerEnd==anchor)h.HandlerEnd=added[0];if(h.FilterStart==anchor)h.FilterStart=added[0];}
  maps[m][added[0]]=anchor;
 }
 foreach(var i in added)m.Body.GetILProcessor().InsertBefore(anchor,i);
 removed[m].UnionWith(added);m.Body.MaxStackSize+=2;
}
var db=game.GetType("TextDatabase");var change=db.Methods.Single(m=>m.Name=="ApplyLanguageChange");var language=db.Methods.Single(m=>m.Name=="get_CurrentLanguage");
foreach(var ret in change.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray())
 Before(change,ret,new[]{Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,language),Instruction.Create(OpCodes.Call,Import("UpdateLanguage"))},true);
foreach(var name in new[]{"TMPro.TextMeshProUGUI","TMPro.TextMeshPro"}) {
 var enable=game.GetType(name).Methods.Single(m=>m.Name=="OnEnable");
 foreach(var ret in enable.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray())Before(enable,ret,new[]{Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,Import("ApplyTo"))},true);
}
var setter=game.GetType("TMPro.TMP_Text").Methods.Single(m=>m.Name=="set_font");
Before(setter,setter.Body.Instructions[0],new[]{Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Call,Import("ResolveFont")),Instruction.Create(OpCodes.Starg,setter.Parameters[0])},false);
foreach(var m in methods) {
 var projected=removed.TryGetValue(m,out var omit)?Body(m,omit,maps[m]):Body(m);
 if(projected!=before[m.FullName])throw new InvalidDataException("Original instruction projection changed: "+m.FullName);
}
Directory.CreateDirectory(output);var result=Path.Combine(output,"Assembly-CSharp.dll");game.Write(result);
using(var back=ModuleDefinition.ReadModule(result)) {
 var inventory=Types(back.Types).SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName,m=>m);
 if(!inventory.Keys.Order().SequenceEqual(before.Keys.Order()))throw new InvalidDataException("Method inventory changed");
 foreach(var m in methods)if(Body(inventory[m.FullName])!=Body(m))throw new InvalidDataException("Readback graph differs: "+m.FullName);
}
File.Copy(helperPath,Path.Combine(output,"VnrFontRuntime.dll"));
File.Copy(Path.Combine(parent,"UnityEngine.dll"),Path.Combine(output,"UnityEngine.dll"));
if(File.Exists(Path.Combine(parent,"PoliceProbeBridge.dll")))File.Copy(Path.Combine(parent,"PoliceProbeBridge.dll"),Path.Combine(output,"PoliceProbeBridge.dll"));
var receipt=new {status="static-font-hooks-passed-runtime-pending",candidateSha256=runtimeEvidence.RootElement.GetProperty("candidateSha256").GetString(),parentAssemblySha256=Hash(input),outputAssemblySha256=Hash(result),fontRuntimeSha256=Hash(helperPath),parentEvidenceSha256=Hash(Path.Combine(parent,"extensions-evidence.json")),runtimeEvidenceSha256=Hash(Path.Combine(runtime,"font-runtime-evidence.json")),originalMethodsCompared=methods.Length,originalInstructionProjectionExact=true,readbackGraphExact=true,changedMethods=removed.Keys.Select(m=>m.FullName).Order().ToArray(),qaBridgePresent=File.Exists(Path.Combine(output,"PoliceProbeBridge.dll")),fontRuntimeHasQAReferences=false};
File.WriteAllText(Path.Combine(output,"font-adapter-evidence.json"),JsonSerializer.Serialize(receipt,new JsonSerializerOptions{WriteIndented=true})+"\n");
Console.WriteLine(JsonSerializer.Serialize(receipt));
