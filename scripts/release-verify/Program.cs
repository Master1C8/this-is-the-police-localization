using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

if(args.Length!=5)throw new ArgumentException("original-Managed tested-QA-Managed release-Managed font-runtime-evidence output-receipt");
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
var original=Path.GetFullPath(args[0]);var qa=Path.GetFullPath(args[1]);var release=Path.GetFullPath(args[2]);var receipt=Path.GetFullPath(args[4]);
if(File.Exists(receipt))throw new IOException("Receipt already exists");
if(Hash(Path.Combine(original,"Assembly-CSharp.dll"))!="cea2625276f2503b77c0b2d620f284288c3dce6d54726f8b38c184c3a81171b6")throw new InvalidDataException("Original version changed");
foreach(var name in new[]{"UnityEngine.dll","VnrFontRuntime.dll"})if(Hash(Path.Combine(qa,name))!=Hash(Path.Combine(release,name)))throw new InvalidDataException("Tested payload differs: "+name);
if(File.Exists(Path.Combine(release,"PoliceProbeBridge.dll")))throw new InvalidDataException("QA bridge file in release");
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> types){foreach(var t in types){yield return t;foreach(var n in Types(t.NestedTypes))yield return n;}}
Dictionary<string,MethodDefinition> Methods(ModuleDefinition module)=>Types(module.Types).SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName,m=>m);
string Body(MethodDefinition m,bool omitQa=false){
 if(!m.HasBody)return "<none>";
 var code=m.Body.Instructions.Where(i=>!(omitQa && i.OpCode==OpCodes.Call && i.Operand is MethodReference r && r.DeclaringType.FullName=="PoliceProbeBridge" && r.Name=="Tick")).ToList();
 int Pos(Instruction? i)=>i==null?code.Count:code.IndexOf(i);
 string Operand(object? value)=>value switch {null=>"",Instruction i=>"@"+Pos(i),Instruction[] a=>string.Join(",",a.Select(i=>"@"+Pos(i))),_=>value.ToString()??""};
 return string.Join("\n",code.Select(i=>(i.Operand is Instruction?i.OpCode.ToString().Replace(".s",""):i.OpCode.ToString())+" "+Operand(i.Operand)))+"\nEH:"+string.Join(";",m.Body.ExceptionHandlers.Select(h=>h.HandlerType+":"+h.CatchType+":"+Pos(h.TryStart)+":"+Pos(h.TryEnd)+":"+Pos(h.HandlerStart)+":"+Pos(h.HandlerEnd)+":"+Pos(h.FilterStart)));
}
using var old=ModuleDefinition.ReadModule(Path.Combine(original,"Assembly-CSharp.dll"));
using var tested=ModuleDefinition.ReadModule(Path.Combine(qa,"Assembly-CSharp.dll"));
using var delivered=ModuleDefinition.ReadModule(Path.Combine(release,"Assembly-CSharp.dll"));
using var fonts=ModuleDefinition.ReadModule(Path.Combine(release,"VnrFontRuntime.dll"));
var om=Methods(old);var qm=Methods(tested);var rm=Methods(delivered);
if(!qm.Keys.Order().SequenceEqual(rm.Keys.Order()) || rm.Count!=12988)throw new InvalidDataException("Tested/release method inventory differs");
var input="System.Void InputManager::Update()";
foreach(var key in qm.Keys)if(Body(qm[key],key==input)!=Body(rm[key]))throw new InvalidDataException("Tested method differs beyond QA hook: "+key);
if(Body(om[input])!=Body(rm[input]))throw new InvalidDataException("Original input processing not restored exactly");
foreach(var module in new[]{delivered,fonts}){
 if(module.AssemblyReferences.Any(r=>r.Name.Contains("Probe")))throw new InvalidDataException("QA assembly reference in release");
 if(module.GetTypeReferences().Any(t=>t.FullName.Contains("PoliceProbeBridge") || t.FullName.Contains("FontProbe") || t.FullName.Contains("ExtensionContracts")))throw new InvalidDataException("QA type reference in release");
}
var changed=om.Keys.Where(key=>Body(om[key])!=Body(rm[key])).Order().ToArray();
var extra=rm.Keys.Except(om.Keys).Order().ToArray();
if(changed.Length!=15 || extra.Length!=2)throw new InvalidDataException("Expected15 changed original methods and2 display helpers");
using var expected=JsonDocument.Parse(File.ReadAllText(args[3]));
if(Hash(Path.Combine(release,"VnrFontRuntime.dll"))!=expected.RootElement.GetProperty("dllSha256").GetString())throw new InvalidDataException("Font runtime differs from build manifest");
var resources=fonts.Resources.OfType<EmbeddedResource>().ToDictionary(r=>r.Name,r=>Convert.ToHexString(SHA256.HashData(r.GetResourceData())).ToLowerInvariant());
if(resources.Count!=30)throw new InvalidDataException("Font resource count differs");
foreach(var item in expected.RootElement.GetProperty("embeddedFiles").EnumerateObject())if(!resources.TryGetValue("VNRevival.Fonts."+item.Name,out var digest) || digest!=item.Value.GetString())throw new InvalidDataException("Embedded font bytes differ: "+item.Name);
var evidence=new{status="release-static-equivalence-passed; final-unhooked-runtime-pending",originalMethods=om.Count,testedAndReleaseMethods=rm.Count,testedMethodsEquivalentExceptRemovedQaTick=true,originalInputManagerRestored=true,changedOriginalMethods=changed,addedDisplayHelpers=extra,qaFilesAndReferencesAbsent=true,embeddedFontResourcesExact=resources.Count,fontRuntimeSha256=Hash(Path.Combine(release,"VnrFontRuntime.dll")),files=new[]{"Assembly-CSharp.dll","UnityEngine.dll","VnrFontRuntime.dll"}.ToDictionary(n=>n,n=>Hash(Path.Combine(release,n))),testedQaAssemblySha256=Hash(Path.Combine(qa,"Assembly-CSharp.dll")),candidateSha256=expected.RootElement.GetProperty("candidateSha256").GetString(),boundary="Static IL/control-flow/EH equivalence and exact runtime DLL/resources. Native QA hook removed. Does not prove execution of the final unhooked package."};
File.WriteAllText(receipt,JsonSerializer.Serialize(evidence,new JsonSerializerOptions{WriteIndented=true})+"\n");
Console.WriteLine($"Release15 original method changes,2display helpers;12988methods match tested QA except removed Tick. InputManager exact original; no QA files/references;30embedded resources exact.");
