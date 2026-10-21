using Mono.Cecil;
using System.Text.Json;

// A formatting replay is a static consumer-contract check, never a Unity runtime test.
if (args.Length == 2 && args[0] == "--format-fixtures")
{
    using var fixtures = JsonDocument.Parse(File.ReadAllText(args[1]));
    var outputs = new List<object>();
    foreach (var fixture in fixtures.RootElement.EnumerateArray())
    {
        var input = fixture.GetProperty("text").GetString()!;
        var kind = fixture.GetProperty("kind").GetString();
        string output;
        if (kind == "story-speaker")
        {
            // StoryTextField.UpdateText, non-narrating path; valid inputs require a colon.
            var parts = input.Split(new char[] { ':', '：' }, 2);
            if (parts.Length != 2) throw new InvalidDataException("Missing speaker colon");
            output = $"<b>{parts[0].ToUpper()}:</b>{parts[1]}";
        }
        else
        {
            var values = fixture.GetProperty("arguments").EnumerateArray()
                .Select(value => value.ValueKind == JsonValueKind.Number
                    ? (object)value.GetInt32() : value.GetString()!).ToArray();
            output = string.Format(input, values);
        }
        outputs.Add(new { id = fixture.GetProperty("id").GetString(), output });
    }
    Console.WriteLine(JsonSerializer.Serialize(outputs, new JsonSerializerOptions { WriteIndented = true }));
    return;
}

// Read metadata only. Never load or execute the game assembly or emit a patched DLL.
if (args.Length != 2)
    throw new ArgumentException("Usage: ConsumerInspect assembly-path exact-type-or-type::method-or-body:type::method");
using var assembly = AssemblyDefinition.ReadAssembly(args[0]);
var target = args[1];
if (target.StartsWith("meta:", StringComparison.Ordinal))
{
    var names = target.Substring(5).Split(',').ToHashSet();
    if (names.Overlaps(new[] { "GoGConnector", "AssetServerConnector" }))
        throw new ArgumentException("Credential integration metadata is outside this tool's scope");
    var types = assembly.MainModule.Types.Where(t => names.Contains(t.Name)).ToArray();
    if (types.Length != names.Count) throw new ArgumentException("An exact requested type is absent");
    Console.WriteLine(JsonSerializer.Serialize(types.Select(t => new {
        name = t.FullName, parent = t.BaseType?.FullName,
        fields = t.Fields.Select(f => new { name = f.Name, type = f.FieldType.FullName, access = f.Attributes.ToString(), constant = f.HasConstant ? f.Constant : null }),
        methods = t.Methods.Select(m => new { name = m.FullName, access = m.Attributes.ToString() })
    }), new JsonSerializerOptions { WriteIndented = true }));
    return;
}
IEnumerable<TypeDefinition> Walk(TypeDefinition type)
{
    yield return type;
    foreach (var child in type.NestedTypes)
        foreach (var descendant in Walk(child)) yield return descendant;
}
bool InLocalHierarchy(TypeDefinition type, string ancestor)
{
    var seen = new HashSet<string>();
    TypeDefinition? current = type;
    while (current != null && seen.Add(current.FullName))
    {
        if (current.FullName == ancestor) return true;
        current = current.BaseType == null ? null : assembly.MainModule.GetType(current.BaseType.GetElementType().FullName);
    }
    return false;
}
var matches = new List<object>();
foreach (var type in assembly.MainModule.Types.SelectMany(Walk))
{
    if (type.Name is "GoGConnector" or "AssetServerConnector") continue;
    foreach (var method in type.Methods.Where(method => method.HasBody))
    {
        bool bodyRequested = target.StartsWith("body:", StringComparison.Ordinal) &&
            (type.FullName + "::" + method.Name == target.Substring(5) || type.FullName == target.Substring(5));
        bodyRequested |= target.StartsWith("display:", StringComparison.Ordinal) &&
            InLocalHierarchy(type, target.Substring(8)) &&
            new[] { "get_Title", "get_Description", "get_Name" }.Contains(method.Name);
        var hits = method.Body.Instructions.Where(instruction =>
            (target.StartsWith("writes:", StringComparison.Ordinal) &&
             instruction.OpCode == Mono.Cecil.Cil.OpCodes.Stfld &&
             instruction.Operand is FieldReference field &&
             field.DeclaringType.FullName+"::"+field.Name == target.Substring(7)) ||
            (instruction.Operand is MethodReference reference &&
            (reference.DeclaringType.FullName + "::" + reference.Name == target ||
             reference.DeclaringType.FullName == target ||
             reference.DeclaringType is GenericInstanceType generic &&
             generic.GenericArguments.Any(argument => argument.FullName == target)))).ToArray();
        if (hits.Length == 0 && !bodyRequested) continue;
        matches.Add(new {
            type = type.FullName,
            method = method.FullName,
            hits = hits.Select(hit => hit.Offset).ToArray(),
            // Limit output to the actual matched method, not unrelated connector code.
            instructions = method.Body.Instructions.Select(instruction => new {
                offset = instruction.Offset,
                op = instruction.OpCode.ToString(),
                operand = instruction.Operand is Mono.Cecil.Cil.Instruction[] destinations
                    ? string.Join(",", destinations.Select(destination=>"IL_"+destination.Offset.ToString("x4")))
                    : instruction.Operand?.ToString()
            }).ToArray()
        });
    }
}
Console.WriteLine(JsonSerializer.Serialize(new { target, assembly = assembly.Name.FullName, matches },
    new JsonSerializerOptions { WriteIndented = true }));
