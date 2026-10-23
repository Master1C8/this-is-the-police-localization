using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.Json;
if(args.Length!=2)throw new ArgumentException("macOS assembly, Windows assembly");
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> ts){foreach(var t in ts){yield return t;foreach(var n in Types(t.NestedTypes))yield return n;}}
string Body(MethodDefinition m){
 if(!m.HasBody)return "<none>";
 var ins=m.Body.Instructions;
 string Operand(object? o)=>o switch{null=>"",Instruction i=>"@"+ins.IndexOf(i),Instruction[] a=>string.Join(",",a.Select(i=>"@"+ins.IndexOf(i))),_=>o.ToString()??""};
 return string.Join("\n",ins.Select(i=>i.OpCode+" "+Operand(i.Operand)))+"\nlocals:"+string.Join(",",m.Body.Variables.Select(v=>v.VariableType.FullName))+"\nEH:"+string.Join(";",m.Body.ExceptionHandlers.Select(e=>$"{e.HandlerType}:{ins.IndexOf(e.TryStart)}:{ins.IndexOf(e.TryEnd)}:{ins.IndexOf(e.HandlerStart)}:{ins.IndexOf(e.HandlerEnd)}:{e.CatchType}"));
}
using var a=ModuleDefinition.ReadModule(args[0]);using var b=ModuleDefinition.ReadModule(args[1]);
var left=Types(a.Types).SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName,Body);
var right=Types(b.Types).SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName,Body);
Console.WriteLine(JsonSerializer.Serialize(new{macMethods=left.Count,windowsMethods=right.Count,macOnly=left.Keys.Except(right.Keys).ToArray(),windowsOnly=right.Keys.Except(left.Keys).ToArray(),changed=left.Keys.Intersect(right.Keys).Where(k=>left[k]!=right[k]).ToArray()},new JsonSerializerOptions{WriteIndented=true}));
