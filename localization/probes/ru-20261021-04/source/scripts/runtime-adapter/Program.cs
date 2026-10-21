using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Serialization;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Dedicated enum identity also lets the game's existing XML settings serializer
// persist our locale without reusing Russian or another built-in language.
const int LocaleId = 1000;
const string LocaleName = "RussianVNRevival";
if (args.Length != 2 && args.Length != 3) throw new ArgumentException("input Managed directory, new output directory, optional disposable QA bridge DLL");
var source = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
if (Directory.Exists(output)) throw new IOException("Output already exists; refusing overwrite");
Directory.CreateDirectory(output);
string Hash(string p) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
if(Hash(Path.Combine(source,"Assembly-CSharp.dll"))!="cea2625276f2503b77c0b2d620f284288c3dce6d54726f8b38c184c3a81171b6" ||
   Hash(Path.Combine(source,"UnityEngine.dll"))!="5f3c9fdb48d95220acb924bc129eb56b4cff16757d1dcd68fdb8503af7eca51e")
    throw new InvalidDataException("Unreviewed source assembly version");

// Compare instruction graphs rather than byte offsets, which relocation changes.
string Body(MethodDefinition m) {
    if (!m.HasBody) return "<none>";
    var ins = m.Body.Instructions;
    string Operand(object? v) => v switch {
        null => "", Instruction i => "@"+ins.IndexOf(i),
        Instruction[] a => string.Join(",",a.Select(i=>"@"+ins.IndexOf(i))),
        _ => v.ToString() ?? ""
    };
    return string.Join("\n",ins.Select(i=>i.OpCode+" "+Operand(i.Operand)));
}
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> ts) {
    foreach(var t in ts) { yield return t; foreach(var n in Types(t.NestedTypes)) yield return n; }
}

var unityPath = Path.Combine(source,"UnityEngine.dll");
using(var unity = ModuleDefinition.ReadModule(unityPath)) {
    var language = unity.GetType("UnityEngine.SystemLanguage");
    if(language.Fields.Any(f=>f.Name==LocaleName || f.HasConstant && Convert.ToInt32(f.Constant)==LocaleId))
        throw new InvalidDataException("Locale identity already present");
    var added = new FieldDefinition(LocaleName,
        Mono.Cecil.FieldAttributes.Public|Mono.Cecil.FieldAttributes.Static|
        Mono.Cecil.FieldAttributes.Literal|Mono.Cecil.FieldAttributes.HasDefault,language);
    added.Constant=LocaleId;
    language.Fields.Add(added);
    unity.Write(Path.Combine(output,"UnityEngine.dll"));
}

var gamePath = Path.Combine(source,"Assembly-CSharp.dll");
var changedMethods = new HashSet<string>();
int comparedMethods;
using(var game = ModuleDefinition.ReadModule(gamePath)) {
    var originals = Types(game.Types).SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName,Body);
    var culture = game.GetType("TextDatabase").Methods.Single(m=>m.Name=="ChangeCulture");
    var il = culture.Body.GetILProcessor();
    var first = culture.Body.Instructions[0];
    foreach(var i in new[]{
        Instruction.Create(OpCodes.Ldarg_1), Instruction.Create(OpCodes.Ldc_I4,LocaleId),
        Instruction.Create(OpCodes.Bne_Un,first), Instruction.Create(OpCodes.Ldc_I4,30),
        Instruction.Create(OpCodes.Starg,culture.Parameters[0]) }) il.InsertBefore(first,i);
    changedMethods.Add(culture.FullName);

    // Keep the original English/Russian investigation family reachable for our
    // Russian locale. No case IDs, answers, branching data or images are edited.
    var investigation=game.GetType("InvestigationDatabase").Methods.Single(m=>m.Name=="CheckForLanguageExclusivity");
    var getLanguage = investigation.Body.Instructions.Single(i=>
        i.Operand is MethodReference r && r.DeclaringType.Name=="GameSettings" && r.Name=="get_Language");
    var next = getLanguage.Next;
    var ii=investigation.Body.GetILProcessor();
    foreach(var i in new[]{Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Ldc_I4,LocaleId),
        Instruction.Create(OpCodes.Bne_Un,next),Instruction.Create(OpCodes.Pop),Instruction.Create(OpCodes.Ldc_I4,30)})
        ii.InsertBefore(next,i);
    changedMethods.Add(investigation.FullName);
    if(args.Length==3) {
        using var bridge=ModuleDefinition.ReadModule(Path.GetFullPath(args[2]));
        var tick=bridge.GetType("PoliceProbeBridge").Methods.Single(m=>m.Name=="Tick");
        var update=game.GetType("InputManager").Methods.Single(m=>m.Name=="Update");
        update.Body.GetILProcessor().InsertBefore(update.Body.Instructions[0],
            Instruction.Create(OpCodes.Call,game.ImportReference(tick)));
        changedMethods.Add(update.FullName);
        File.Copy(args[2],Path.Combine(output,"PoliceProbeBridge.dll"));
    }
    game.Write(Path.Combine(output,"Assembly-CSharp.dll"));
    using var readback=ModuleDefinition.ReadModule(Path.Combine(output,"Assembly-CSharp.dll"));
    var methods=Types(readback.Types).SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName,Body);
    if(!originals.Keys.Order().SequenceEqual(methods.Keys.Order())) throw new InvalidDataException("Method inventory changed");
    var actual=originals.Keys.Where(k=>originals[k]!=methods[k]).ToHashSet();
    if(!actual.SetEquals(changedMethods)) throw new InvalidDataException("Unexpected method changes: "+string.Join(",",actual));
    comparedMethods=originals.Count;
}

// Check the real enum assembly through .NET's XML serializer. This exercises
// metadata/persistence only; game rendering and Unity Mono remain runtime QA.
var context = new AssemblyLoadContext("locale-enum-test",isCollectible:true);
var assembly=context.LoadFromAssemblyPath(Path.Combine(output,"UnityEngine.dll"));
var enumType=assembly.GetType("UnityEngine.SystemLanguage",throwOnError:true)!;
var enumValue=Enum.Parse(enumType,LocaleName);
if(Convert.ToInt32(enumValue)!=LocaleId) throw new InvalidDataException("Wrong enum identity");
var serializer=new XmlSerializer(enumType);
using var writer=new StringWriter();
serializer.Serialize(writer,enumValue);
using var reader=new StringReader(writer.ToString());
if(Convert.ToInt32(serializer.Deserialize(reader))!=LocaleId) throw new InvalidDataException("Enum XML roundtrip failed");
context.Unload();
var receipt=new {
    status="static-adapter-passed-runtime-pending", runtimeLocale=LocaleName, runtimeValue=LocaleId,
    publishingLocale="ru", displayName="Русский (VN Revival)",
    originalLanguagesPreserved=true, enumXmlRoundtrip=true, methodsCompared=comparedMethods,
    disposableQABridge=args.Length==3,
    qaBridgeSha256=args.Length==3 ? Hash(args[2]) : null,
    changedMethods=changedMethods.Order().ToArray(),
    files=new[]{"UnityEngine.dll","Assembly-CSharp.dll"}.Select(n=>new {
        path=n,sourceSha256=Hash(Path.Combine(source,n)),outputSha256=Hash(Path.Combine(output,n))}).ToArray()
};
var json=JsonSerializer.Serialize(receipt,new JsonSerializerOptions{WriteIndented=true});
File.WriteAllText(Path.Combine(output,"adapter-evidence.json"),json+"\n");
Console.WriteLine(json);
