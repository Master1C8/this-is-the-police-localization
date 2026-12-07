using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.Text.Json;
bool linux = args.Length == 6 && args[5] == "--linux";
if (args.Length != 5 && !linux)
    throw new ArgumentException("Usage: original-donor.dll localized-donor.dll original-target.dll output.dll target-sha256 [--linux]");
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
if(Hash(args[2])!=args[4] || File.Exists(args[3]))throw new IOException("Target assembly changed or output exists");
using var original=ModuleDefinition.ReadModule(args[0]);using var localized=ModuleDefinition.ReadModule(args[1]);using var win=ModuleDefinition.ReadModule(args[2]);
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> ts){foreach(var t in ts){yield return t;foreach(var n in Types(t.NestedTypes))yield return n;}}
string TypeKey(TypeReference t)=>t switch{GenericParameter g=>(g.Type==GenericParameterType.Method?"!!":"!")+g.Position,GenericInstanceType g=>g.ElementType.FullName+"<"+string.Join(",",g.GenericArguments.Select(TypeKey))+">",ByReferenceType b=>TypeKey(b.ElementType)+"&",ArrayType a=>TypeKey(a.ElementType)+"[]",_=>t.FullName};
string Body(MethodDefinition m){if(!m.HasBody)return "<none>";var ins=m.Body.Instructions;
 string O(object? o)=>o switch{null=>"",MethodReference r=>TypeKey(r.ReturnType)+" "+TypeKey(r.DeclaringType)+"::"+r.Name+"("+string.Join(",",r.Parameters.Select(p=>TypeKey(p.ParameterType)))+")",Instruction i=>"@"+ins.IndexOf(i),Instruction[] a=>string.Join(",",a.Select(i=>"@"+ins.IndexOf(i))),_=>o.ToString()??""};
 return string.Join("\n",ins.Select(i=>i.OpCode+" "+O(i.Operand)))+"\nlocals:"+string.Join(",",m.Body.Variables.Select(v=>v.VariableType.FullName))+"\nEH:"+string.Join(";",m.Body.ExceptionHandlers.Select(e=>$"{e.HandlerType}:{ins.IndexOf(e.TryStart)}:{ins.IndexOf(e.TryEnd)}:{ins.IndexOf(e.HandlerStart)}:{ins.IndexOf(e.HandlerEnd)}:{e.CatchType}"));}
var ot=Types(original.Types).ToDictionary(t=>t.FullName);var lt=Types(localized.Types).ToDictionary(t=>t.FullName);var wt=Types(win.Types).ToDictionary(t=>t.FullName);
if(original.Assembly.Name.Name=="UnityEngine"){
 if(!ot.Keys.ToHashSet().SetEquals(lt.Keys))throw new InvalidDataException("Localized Unity type changes");
 foreach(var t in ot.Values){var l=lt[t.FullName];if(!t.Methods.Select(m=>m.FullName+Body(m)).SequenceEqual(l.Methods.Select(m=>m.FullName+Body(m))))throw new InvalidDataException("Unexpected Unity method edit");if(t.FullName!="UnityEngine.SystemLanguage"&&!t.Fields.Select(f=>f.FullName).SequenceEqual(l.Fields.Select(f=>f.FullName)))throw new InvalidDataException("Unexpected Unity field edit");}
 var src=ot["UnityEngine.SystemLanguage"];var loc=lt[src.FullName];var target=wt[src.FullName];
 var added=loc.Fields.Where(f=>!src.Fields.Any(x=>x.FullName==f.FullName)).ToArray();
 if(added.Length!=1||!added[0].HasConstant||!added[0].Name.EndsWith("VNRevival")||target.Fields.Any(f=>f.Name==added[0].Name||f.HasConstant&&Equals(f.Constant,added[0].Constant)))throw new InvalidDataException("Invalid locale enum delta");
 var methodsBefore=wt.Values.SelectMany(t=>t.Methods).Select(m=>m.FullName+"`"+m.GenericParameters.Count+Body(m)).ToArray();
 target.Fields.Add(new FieldDefinition(added[0].Name,added[0].Attributes,target){Constant=added[0].Constant});
 Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[3]))!);win.Write(args[3]);using var check=ModuleDefinition.ReadModule(args[3]);
 var checkedMethods=Types(check.Types).SelectMany(t=>t.Methods).Select(m=>m.FullName+"`"+m.GenericParameters.Count+Body(m)).ToArray();
 if(!methodsBefore.SequenceEqual(checkedMethods))throw new InvalidDataException("Windows Unity methods changed");
 File.WriteAllText(args[3]+".json",JsonSerializer.Serialize(new{inputSha256=Hash(args[2]),outputSha256=Hash(args[3]),addedEnum=added[0].Name,windowsMethodsPreserved=methodsBefore.Length,readbackExact=true}));return;
}
if (!ot.Keys.ToHashSet().SetEquals(lt.Keys) || (!linux && !ot.Keys.ToHashSet().SetEquals(wt.Keys)))
    throw new InvalidDataException("Type inventory mismatch");
var om=ot.Values.SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName);var lm=lt.Values.SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName);var wm=wt.Values.SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName);
if (om.Keys.Except(lm.Keys).Any() || (!linux && !om.Keys.ToHashSet().SetEquals(wm.Keys)))
    throw new InvalidDataException("Original method inventory mismatch");
var before=wm.ToDictionary(p=>p.Key,p=>Body(p.Value));var changed=lm.Keys.Where(k=>!om.ContainsKey(k)||Body(om[k])!=Body(lm[k])).ToArray();
foreach (var key in changed)
{
    if (om.TryGetValue(key, out var donor))
    {
        if (!wm.TryGetValue(key, out var target) || Body(donor) != Body(target))
            throw new InvalidDataException("Localization overlaps a platform-specific method: " + key);
    }
    else if (wm.ContainsKey(key) || !wt.ContainsKey(lm[key].DeclaringType.FullName))
        throw new InvalidDataException("Localized helper conflicts with a target method or type: " + key);
}
TypeReference T(TypeReference t){if(wt.TryGetValue(t.FullName,out var own))return own;return win.ImportReference(t);}
foreach(var k in changed.Where(k=>!om.ContainsKey(k))){var src=lm[k];if(src.HasGenericParameters)throw new InvalidDataException("Generic helper unsupported");var dst=new MethodDefinition(src.Name,src.Attributes,T(src.ReturnType)){ImplAttributes=src.ImplAttributes};foreach(var p in src.Parameters)dst.Parameters.Add(new ParameterDefinition(p.Name,p.Attributes,T(p.ParameterType)));wt[src.DeclaringType.FullName].Methods.Add(dst);wm[k]=dst;}
foreach(var k in changed){var src=lm[k];var dst=wm[k];if(!src.HasBody)throw new InvalidDataException("Bodyless localization");var body=new MethodBody(dst){InitLocals=src.Body.InitLocals,MaxStackSize=src.Body.MaxStackSize};dst.Body=body;
 var vars=new Dictionary<VariableDefinition,VariableDefinition>();foreach(var v in src.Body.Variables){var nv=new VariableDefinition(T(v.VariableType));body.Variables.Add(nv);vars[v]=nv;}
 var map=src.Body.Instructions.ToDictionary(i=>i,i=>Instruction.Create(OpCodes.Nop));foreach(var i in src.Body.Instructions)body.Instructions.Add(map[i]);
 foreach(var i in src.Body.Instructions){var n=map[i];n.OpCode=i.OpCode;n.Operand=i.Operand switch{
 null=>null,Instruction b=>map[b],Instruction[] bs=>bs.Select(b=>map[b]).ToArray(),VariableDefinition v=>vars[v],ParameterDefinition p=>dst.Parameters[p.Index],
 MethodReference m=>wm.TryGetValue(m.FullName,out var own)?own:win.ImportReference(m),
 FieldReference f=>wt.TryGetValue(f.DeclaringType.FullName,out var own)?own.Fields.Single(x=>x.FullName==f.FullName):win.ImportReference(f),
 TypeReference t=>T(t),CallSite=>throw new InvalidDataException("Unsupported callsite"),_=>i.Operand};}
 Instruction? I(Instruction? i)=>i==null?null:map[i];foreach(var e in src.Body.ExceptionHandlers)body.ExceptionHandlers.Add(new ExceptionHandler(e.HandlerType){CatchType=e.CatchType==null?null:T(e.CatchType),TryStart=I(e.TryStart),TryEnd=I(e.TryEnd),HandlerStart=I(e.HandlerStart),HandlerEnd=I(e.HandlerEnd),FilterStart=I(e.FilterStart)});
 if(Body(src)!=Body(dst))throw new InvalidDataException("Cloned body differs: "+k);
}
var addedFields=new List<string>();foreach(var type in lt.Values){var orig=ot[type.FullName];foreach(var f in type.Fields.Where(f=>!orig.Fields.Any(x=>x.FullName==f.FullName))){if(type.FullName!="UnityEngine.SystemLanguage"||!f.HasConstant||!f.Name.EndsWith("VNRevival"))throw new InvalidDataException("Unapproved new field");var n=new FieldDefinition(f.Name,f.Attributes,T(f.FieldType)){Constant=f.Constant};wt[type.FullName].Fields.Add(n);addedFields.Add(f.FullName);}}
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[3]))!);win.Write(args[3]);using var rb=ModuleDefinition.ReadModule(args[3]);var after=Types(rb.Types).SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName,Body);
if (!after.Keys.ToHashSet().SetEquals(wm.Keys)) throw new InvalidDataException("Target methods changed during assembly write");
foreach(var k in after.Keys){var expected=changed.Contains(k)?Body(lm[k]):before[k];if(after[k]!=expected)throw new InvalidDataException("Output method differs: "+k);}
File.WriteAllText(args[3]+".json",JsonSerializer.Serialize(new{inputSha256=Hash(args[2]),outputSha256=Hash(args[3]),changedMethods=changed,addedFields,unchangedWindowsMethods=before.Count-changed.Count(before.ContainsKey),readbackExact=true},new JsonSerializerOptions{WriteIndented=true}));
