using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 4) throw new ArgumentException("input Assembly-CSharp.dll, pinned SHA256, output DLL, registered runtime value");
string Hash(string p) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
if (Hash(args[0]) != args[1] || File.Exists(args[2])) throw new IOException("Input changed or output exists");
int locale = int.Parse(args[3]);
if (locale < 1000 || locale > 1023) throw new InvalidDataException("Unregistered locale");
using var module = ModuleDefinition.ReadModule(args[0]);
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> types) {
    foreach (var t in types) { yield return t; foreach (var n in Types(t.NestedTypes)) yield return n; }
}
string Body(MethodDefinition m) {
    if (!m.HasBody) return "<none>";
    var ins = m.Body.Instructions;
    string Operand(object? o) => o switch {
        null => "", Instruction i => "@" + ins.IndexOf(i),
        Instruction[] a => string.Join(",", a.Select(i => "@" + ins.IndexOf(i))), _ => o.ToString() ?? ""
    };
    return string.Join("\n", ins.Select(i => i.OpCode + " " + Operand(i.Operand)));
}
var methods = Types(module.Types).SelectMany(t => t.Methods).ToArray();
var before = methods.ToDictionary(m => m.FullName, Body);
var settings = module.GetType("GameSettings");
var setter = settings.Methods.Single(m => m.Name == "set_Current");
var ins = setter.Body.Instructions;
if (ins.Count != 3 || ins[0].OpCode != OpCodes.Ldarg_0 || ins[1].OpCode != OpCodes.Stsfld || ins[2].OpCode != OpCodes.Ret)
    throw new InvalidDataException("Unexpected settings publication boundary");
var field = settings.Fields.Single(f => f.Name == "language" && f.FieldType.FullName == "UnityEngine.SystemLanguage");
var il = setter.Body.GetILProcessor(); var first = ins[0];
foreach (var i in new[] {
    Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Brfalse, first),
    Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldc_I4, locale), Instruction.Create(OpCodes.Stfld, field)
}) il.InsertBefore(first, i);
setter.Body.MaxStackSize = Math.Max(setter.Body.MaxStackSize, 2);
module.Write(args[2]);
using var readback = ModuleDefinition.ReadModule(args[2]);
var after = Types(readback.Types).SelectMany(t => t.Methods).ToDictionary(m => m.FullName, Body);
if (!before.Keys.ToHashSet().SetEquals(after.Keys) || before.Keys.Where(k => before[k] != after[k]).Single() != setter.FullName)
    throw new InvalidDataException("Unexpected method changes");
var final = readback.GetType("GameSettings").Methods.Single(m => m.Name == "set_Current").Body.Instructions;
if (final.Count != 8 || final[3].OpCode != OpCodes.Ldc_I4 || !Equals(final[3].Operand, locale))
    throw new InvalidDataException("Language override readback failed");
File.WriteAllText(args[2] + ".json", JsonSerializer.Serialize(new {
    runtimeValue = locale, inputSha256 = args[1], outputSha256 = Hash(args[2]),
    changedMethod = setter.FullName, otherMethodBodiesExact = true,
    boundary = "Set the selected locale when native settings become current, before startup consumers. Existing saves/settings files are not edited. Native language setter and all original locale branches retained."
}, new JsonSerializerOptions { WriteIndented = true }) + "\n");
