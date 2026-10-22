using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

bool explicitHash=args.Length==5 && args[3]=="--expected-assembly-sha256";
if(args.Length!=3 && !(args.Length==4 && args[3]=="--source-baseline") && !explicitHash)throw new ArgumentException("verified-assembly bridge-dll new-output-folder [--source-baseline | --expected-assembly-sha256 exact-hash]");
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
bool baseline=args.Length==4;
string expected=baseline ? "cea2625276f2503b77c0b2d620f284288c3dce6d54726f8b38c184c3a81171b6" : "7ae61f7a74d33f57b4da2a80dcfecd3d237a8a58efd3396daeee8b9d399fbf36";
if(explicitHash) {
    if(!System.Text.RegularExpressions.Regex.IsMatch(args[4],"^[0-9a-f]{64}$"))throw new ArgumentException("Exact lower-case source SHA256 required");
    expected=args[4];
}
if(Hash(args[0])!=expected)throw new InvalidDataException("Unexpected pinned assembly");
if(Directory.Exists(args[2]))throw new IOException("Output exists");
using var game=ModuleDefinition.ReadModule(args[0]);using var bridge=ModuleDefinition.ReadModule(args[1]);
if(game.AssemblyReferences.Any(r=>r.Name.Contains("Probe")))throw new InvalidDataException("QA hook already present");
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> ts){foreach(var t in ts){yield return t;foreach(var n in Types(t.NestedTypes))yield return n;}}
string Body(MethodDefinition m,bool omitFirst=false){
 if(!m.HasBody)return "<none>";
 var code=m.Body.Instructions.Skip(omitFirst?1:0).ToList();
 int Pos(Instruction? i)=>i==null?code.Count:code.IndexOf(i);
 string Operand(object? o)=>o switch{null=>"",Instruction i=>"@"+Pos(i),Instruction[] a=>string.Join(",",a.Select(i=>"@"+Pos(i))),_=>o.ToString()??""};
 return string.Join("\n",code.Select(i=>i.OpCode+" "+Operand(i.Operand)))+"\nEH:"+string.Join(";",m.Body.ExceptionHandlers.Select(h=>h.HandlerType+":"+h.CatchType+":"+Pos(h.TryStart)+":"+Pos(h.TryEnd)+":"+Pos(h.HandlerStart)+":"+Pos(h.HandlerEnd)+":"+Pos(h.FilterStart)));
}
var methods=Types(game.Types).SelectMany(t=>t.Methods).ToArray();var before=methods.ToDictionary(m=>m.FullName,m=>Body(m));
var update=game.GetType("InputManager").Methods.Single(m=>m.Name=="Update");
var tick=bridge.GetType("PoliceProbeBridge").Methods.Single(m=>m.Name=="Tick");
update.Body.GetILProcessor().InsertBefore(update.Body.Instructions[0],Instruction.Create(OpCodes.Call,game.ImportReference(tick)));
Directory.CreateDirectory(args[2]);var output=Path.Combine(args[2],"Assembly-CSharp.dll");game.Write(output);
using(var back=ModuleDefinition.ReadModule(output)){
 var after=Types(back.Types).SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName);
 if(!before.Keys.Order().SequenceEqual(after.Keys.Order()))throw new InvalidDataException("Method inventory changed");
 foreach(var m in methods)if(before[m.FullName]!=Body(after[m.FullName],m==update))throw new InvalidDataException("Release instruction projection changed: "+m.FullName);
 var first=after[update.FullName].Body.Instructions[0];
 if(first.OpCode!=OpCodes.Call || first.Operand.ToString()!=tick.FullName)throw new InvalidDataException("Wrong disposable hook");
}
File.Copy(args[1],Path.Combine(args[2],"PoliceProbeBridge.dll"));
var receipt=new{status="single-disposable-hook-verified-runtime-pending",mustNotShip=true,sourceBaseline=baseline,releaseAssemblySha256=Hash(args[0]),outputAssemblySha256=Hash(output),bridgeSha256=Hash(args[1]),originalMethodsCompared=methods.Length,releaseInstructionProjectionExact=true,changedMethod=update.FullName};
File.WriteAllText(Path.Combine(args[2],"qa-hook-evidence.json"),JsonSerializer.Serialize(receipt,new JsonSerializerOptions{WriteIndented=true})+"\n");
Console.WriteLine(JsonSerializer.Serialize(receipt));
