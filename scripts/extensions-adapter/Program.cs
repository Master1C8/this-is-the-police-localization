using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Extend only reviewed display bindings. Do not execute game or connector methods.
if (args.Length != 3) throw new ArgumentException("adapter-directory candidate-jsonl new-output-directory");
string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
var parent = Path.GetFullPath(args[0]);
var candidate = Path.GetFullPath(args[1]);
var output = Path.GetFullPath(args[2]);
if (Directory.Exists(output)) throw new IOException("Refusing to overwrite an adapter");
using var adapter = JsonDocument.Parse(File.ReadAllText(Path.Combine(parent,"adapter-evidence.json")));
var pinned = adapter.RootElement.GetProperty("files").EnumerateArray().Single(row => row.GetProperty("path").GetString()=="Assembly-CSharp.dll");
var input = Path.Combine(parent,"Assembly-CSharp.dll");
if (pinned.GetProperty("sourceSha256").GetString()!="cea2625276f2503b77c0b2d620f284288c3dce6d54726f8b38c184c3a81171b6" || Hash(input)!=pinned.GetProperty("outputSha256").GetString())
    throw new InvalidDataException("Unreviewed parent game assembly");
using var game = ModuleDefinition.ReadModule(input);
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> types) {
    foreach(var type in types) { yield return type; foreach(var nested in Types(type.NestedTypes)) yield return nested; }
}
var originalMethods = Types(game.Types).SelectMany(type=>type.Methods).ToArray();
string Body(MethodDefinition method, HashSet<Instruction>? omitted=null, Dictionary<Instruction,Instruction>? redirects=null) {
    if(!method.HasBody)return "<none>";
    var instructions=method.Body.Instructions.Where(instruction=>omitted==null || !omitted.Contains(instruction)).ToList();
    int Position(Instruction? instruction) => instruction==null ? instructions.Count : instructions.IndexOf(redirects!=null && redirects.TryGetValue(instruction,out var old) ? old : instruction);
    string Operand(object? value) => value switch {
        null=>"",Instruction instruction=>"@"+Position(instruction),Instruction[] branches=>string.Join(",",branches.Select(instruction=>"@"+Position(instruction))),_=>value.ToString()??""};
    var code=string.Join("\n",instructions.Select(instruction=>(instruction.Operand is Instruction ? instruction.OpCode.ToString().Replace(".s","") : instruction.OpCode.ToString())+" "+Operand(instruction.Operand)));
    return code+"\nEH:"+string.Join(";",method.Body.ExceptionHandlers.Select(handler=>handler.HandlerType+":"+handler.CatchType+":"+Position(handler.TryStart)+":"+Position(handler.TryEnd)+":"+Position(handler.HandlerStart)+":"+Position(handler.HandlerEnd)+":"+Position(handler.FilterStart)));
}
var before = originalMethods.ToDictionary(method=>method.FullName,method=>Body(method));
var db=game.GetType("TextDatabase");
var getInstance=db.Methods.Single(method=>method.Name=="get_Instance");
var getLanguage=db.Methods.Single(method=>method.Name=="get_CurrentLanguage");
var getText=db.Methods.Single(method=>method.Name=="GetLocalizedText");
var localizer=game.GetType("UITextLocalizer");
var localize=localizer.Methods.Single(method=>method.Name=="Localize");
if(db.Methods.Any(method=>method.Name=="LocalizeVnrLiteral") || localizer.Methods.Any(method=>method.Name=="ShouldLocalizeVnrUI"))
    throw new InvalidDataException("Bindings already installed");
MethodReference StringMethod(string name,TypeReference result,bool instance,params TypeReference[] parameters) {
    var method=new MethodReference(name,result,game.TypeSystem.String){HasThis=instance};
    foreach(var parameter in parameters)method.Parameters.Add(new ParameterDefinition(parameter));
    return method;
}
var replace=StringMethod("Replace",game.TypeSystem.String,true,game.TypeSystem.String,game.TypeSystem.String);
var equals=StringMethod("op_Equality",game.TypeSystem.Boolean,false,game.TypeSystem.String,game.TypeSystem.String);
var startsWith=StringMethod("StartsWith",game.TypeSystem.Boolean,true,game.TypeSystem.String);
var helper=new MethodDefinition("LocalizeVnrLiteral",MethodAttributes.Public|MethodAttributes.Static,game.TypeSystem.String);
helper.Parameters.Add(new ParameterDefinition("id",ParameterAttributes.None,game.TypeSystem.String));
helper.Parameters.Add(new ParameterDefinition("original",ParameterAttributes.None,game.TypeSystem.String));
helper.Parameters.Add(new ParameterDefinition("prefix",ParameterAttributes.None,game.TypeSystem.Boolean));
db.Methods.Add(helper);
var il=helper.Body.GetILProcessor();
var originalReturn=Instruction.Create(OpCodes.Ldarg_1);
var completeReturn=Instruction.Create(OpCodes.Ret);
foreach(var instruction in new[]{
    Instruction.Create(OpCodes.Call,getInstance),Instruction.Create(OpCodes.Callvirt,getLanguage),Instruction.Create(OpCodes.Ldc_I4,1000),
    Instruction.Create(OpCodes.Bne_Un,originalReturn),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,getText),
    Instruction.Create(OpCodes.Ldarg_2),Instruction.Create(OpCodes.Brfalse,completeReturn),Instruction.Create(OpCodes.Ldstr,"{0}"),
    Instruction.Create(OpCodes.Ldstr,""),Instruction.Create(OpCodes.Callvirt,replace),completeReturn,originalReturn,Instruction.Create(OpCodes.Ret)})il.Append(instruction);

// The existing component may be attached to a template that its owner replaces
// with a live name/body. Only swap the original EN/default RU values; leave live
// values alone, including during language changes. Existing native keys bypass.
var gate=new MethodDefinition("ShouldLocalizeVnrUI",MethodAttributes.Private,game.TypeSystem.Boolean);
localizer.Methods.Add(gate);
var textId=localizer.Fields.Single(field=>field.Name=="TextId");
var textField=localizer.Fields.Single(field=>field.Name=="Text");
var textData=game.GetType("TextData");
var texts=textData.Fields.Single(field=>field.Name=="Texts");
if(!texts.IsPublic)throw new InvalidDataException("Reviewed TextData array must be public");
var tryGet=(MethodReference)getText.Body.Instructions.Single(instruction=>instruction.Operand is MethodReference reference && reference.Name=="TryGetValue").Operand;
var unityEquals=(MethodReference)localize.Body.Instructions.Single(instruction=>instruction.Operand is MethodReference reference && reference.Name=="op_Equality").Operand;
var setter=(MethodReference)localize.Body.Instructions.Single(instruction=>instruction.Operand is MethodReference reference && reference.Name=="set_text").Operand;
var getter=new MethodReference("get_text",game.TypeSystem.String,setter.DeclaringType){HasThis=true};
gate.Body.InitLocals=true;
var dataLocal=new VariableDefinition(textData);var valuesLocal=new VariableDefinition(new ArrayType(game.TypeSystem.String));var currentLocal=new VariableDefinition(game.TypeSystem.String);
gate.Body.Variables.Add(dataLocal);gate.Body.Variables.Add(valuesLocal);gate.Body.Variables.Add(currentLocal);
var allow=Instruction.Create(OpCodes.Ldc_I4_1);var deny=Instruction.Create(OpCodes.Ldc_I4_0);
il=gate.Body.GetILProcessor();
foreach(var instruction in new[]{
    Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,textId),Instruction.Create(OpCodes.Brfalse,allow),
    Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,textId),Instruction.Create(OpCodes.Ldstr,"VNR_UI_"),Instruction.Create(OpCodes.Callvirt,startsWith),Instruction.Create(OpCodes.Brfalse,allow),
    Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,textField),Instruction.Create(OpCodes.Ldnull),Instruction.Create(OpCodes.Call,unityEquals),Instruction.Create(OpCodes.Brtrue,deny),
    Instruction.Create(OpCodes.Call,getInstance),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,textId),Instruction.Create(OpCodes.Ldloca,dataLocal),Instruction.Create(OpCodes.Callvirt,tryGet),Instruction.Create(OpCodes.Brfalse,deny),
    Instruction.Create(OpCodes.Ldloc,dataLocal),Instruction.Create(OpCodes.Ldfld,texts),Instruction.Create(OpCodes.Stloc,valuesLocal),Instruction.Create(OpCodes.Ldloc,valuesLocal),Instruction.Create(OpCodes.Brfalse,deny),
    Instruction.Create(OpCodes.Ldloc,valuesLocal),Instruction.Create(OpCodes.Ldlen),Instruction.Create(OpCodes.Conv_I4),Instruction.Create(OpCodes.Ldc_I4_8),Instruction.Create(OpCodes.Ble,deny),
    Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,textField),Instruction.Create(OpCodes.Callvirt,getter),Instruction.Create(OpCodes.Stloc,currentLocal),
    Instruction.Create(OpCodes.Ldloc,currentLocal),Instruction.Create(OpCodes.Ldloc,valuesLocal),Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Ldelem_Ref),Instruction.Create(OpCodes.Call,equals),Instruction.Create(OpCodes.Brtrue,allow),
    Instruction.Create(OpCodes.Ldloc,currentLocal),Instruction.Create(OpCodes.Ldloc,valuesLocal),Instruction.Create(OpCodes.Ldc_I4_8),Instruction.Create(OpCodes.Ldelem_Ref),Instruction.Create(OpCodes.Call,equals),Instruction.Create(OpCodes.Ret),
    allow,Instruction.Create(OpCodes.Ret),deny,Instruction.Create(OpCodes.Ret)})il.Append(instruction);

var omissions=new Dictionary<MethodDefinition,HashSet<Instruction>>();
var redirectMaps=new Dictionary<MethodDefinition,Dictionary<Instruction,Instruction>>();
void Record(MethodDefinition method,IEnumerable<Instruction> added,Instruction? first=null,Instruction? old=null) {
    if(!omissions.ContainsKey(method)){omissions[method]=new();redirectMaps[method]=new();}
    omissions[method].UnionWith(added);
    if(first!=null && old!=null)redirectMaps[method][first]=old;
}
var localizeFirst=localize.Body.Instructions[0];
var guard=new[]{Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,gate),Instruction.Create(OpCodes.Brtrue,localizeFirst),Instruction.Create(OpCodes.Ret)};
foreach(var instruction in guard)localize.Body.GetILProcessor().InsertBefore(localizeFirst,instruction);
Record(localize,guard);
var bindings=new List<object>();
foreach(var line in File.ReadLines(candidate)) {
    using var document=JsonDocument.Parse(line);var row=document.RootElement;
    var uid=row.GetProperty("uid").GetString()!;
    if(!uid.StartsWith("code:",StringComparison.Ordinal))continue;
    var identity=uid.Substring(5).Split('/')[0];var dot=identity.IndexOf('.');var typeName=identity.Substring(0,dot);var methodName=identity.Substring(dot+1);
    if(typeName is "GoGConnector" or "AssetServerConnector")throw new InvalidDataException("Forbidden connector scope");
    var literal=row.GetProperty("binding").GetProperty("originalLiteral").GetString()!;
    var kind=row.GetProperty("binding").GetProperty("kind").GetString();var prefix=kind=="prefix-concat-display";
    var target=row.GetProperty("target").GetString()!;
    if(prefix && (!target.EndsWith("{0}",StringComparison.Ordinal) || target.Split("{0}").Length!=2))throw new InvalidDataException("Prefix contract changed: "+uid);
    var family=Types(game.Types).Where(type=>type.FullName==typeName || type.FullName.StartsWith(typeName+"/<"+methodName+">",StringComparison.Ordinal));
    var matches=family.SelectMany(type=>type.Methods).Where(method=>method.HasBody && (method.DeclaringType.FullName!=typeName || method.Name==methodName))
        .SelectMany(method=>method.Body.Instructions.Where(instruction=>instruction.OpCode==OpCodes.Ldstr && (string)instruction.Operand==literal).Select(instruction=>(method,instruction))).ToArray();
    if(matches.Length!=1)throw new InvalidDataException("Literal binding not unique: "+uid+" matches="+matches.Length);
    var (owner,original)=matches[0];var body=owner.Body;var processor=body.GetILProcessor();
    var key=Instruction.Create(OpCodes.Ldstr,row.GetProperty("id").GetString()!);
    var flag=Instruction.Create(prefix?OpCodes.Ldc_I4_1:OpCodes.Ldc_I4_0);var call=Instruction.Create(OpCodes.Call,helper);
    // Branches/EH boundaries must enter the whole replacement expression.
    foreach(var instruction in body.Instructions) {
        if(instruction.Operand==original)instruction.Operand=key;
        if(instruction.Operand is Instruction[] branches)for(int index=0;index<branches.Length;index++)if(branches[index]==original)branches[index]=key;
    }
    foreach(var handler in body.ExceptionHandlers) {
        if(handler.TryStart==original)handler.TryStart=key;if(handler.TryEnd==original)handler.TryEnd=key;
        if(handler.HandlerStart==original)handler.HandlerStart=key;if(handler.HandlerEnd==original)handler.HandlerEnd=key;
        if(handler.FilterStart==original)handler.FilterStart=key;
    }
    processor.InsertBefore(original,key);processor.InsertAfter(original,flag);processor.InsertAfter(flag,call);
    Record(owner,new[]{key,flag,call},key,original);
    bindings.Add(new{uid,id=row.GetProperty("id").GetString(),owner=owner.FullName,kind,literalSha256=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(literal))).ToLowerInvariant()});
}
if(bindings.Count!=15)throw new InvalidDataException("Expected15 display bindings");
foreach(var method in originalMethods) {
    if(omissions.ContainsKey(method))foreach(var instruction in method.Body.Instructions)
        instruction.OpCode=instruction.OpCode.Code switch {
            Code.Br_S=>OpCodes.Br,Code.Brfalse_S=>OpCodes.Brfalse,Code.Brtrue_S=>OpCodes.Brtrue,
            Code.Beq_S=>OpCodes.Beq,Code.Bge_S=>OpCodes.Bge,Code.Bgt_S=>OpCodes.Bgt,Code.Ble_S=>OpCodes.Ble,Code.Blt_S=>OpCodes.Blt,
            Code.Bne_Un_S=>OpCodes.Bne_Un,Code.Bge_Un_S=>OpCodes.Bge_Un,Code.Bgt_Un_S=>OpCodes.Bgt_Un,Code.Ble_Un_S=>OpCodes.Ble_Un,Code.Blt_Un_S=>OpCodes.Blt_Un,
            Code.Leave_S=>OpCodes.Leave,_=>instruction.OpCode};
    var projected=omissions.TryGetValue(method,out var removed)?Body(method,removed,redirectMaps[method]):Body(method);
    if(projected!=before[method.FullName])throw new InvalidDataException("Original instruction projection differs: "+method.FullName);
    // Three inserted stack values are consumed by the helper; retain headroom.
    if(omissions.ContainsKey(method))method.Body.MaxStackSize+=4;
}
Directory.CreateDirectory(output);
var result=Path.Combine(output,"Assembly-CSharp.dll");game.Write(result);
using(var readback=ModuleDefinition.ReadModule(result)) {
    var inventory=Types(readback.Types).SelectMany(type=>type.Methods).Select(method=>method.FullName).ToHashSet();
    if(!inventory.SetEquals(originalMethods.Select(method=>method.FullName).Concat(new[]{helper.FullName,gate.FullName})))throw new InvalidDataException("Method inventory readback differs");
}
File.Copy(Path.Combine(parent,"UnityEngine.dll"),Path.Combine(output,"UnityEngine.dll"));
if(adapter.RootElement.TryGetProperty("disposableQABridge",out var bridgeFlag) && bridgeFlag.ValueKind==JsonValueKind.True)File.Copy(Path.Combine(parent,"PoliceProbeBridge.dll"),Path.Combine(output,"PoliceProbeBridge.dll"));
var receipt=new{status="static-adapter-created-runtime-pending",candidateSha256=Hash(candidate),parentAdapterEvidenceSha256=Hash(Path.Combine(parent,"adapter-evidence.json")),parentAssemblySha256=Hash(input),outputAssemblySha256=Hash(result),
    bindings,originalMethodInstructionProjectionExact=true,projectionIncludesExceptionTopology=true,shortBranchEncoding="Widened in modified methods; normalized control flow compared",originalMethodsCompared=originalMethods.Length,addedMethods=new[]{helper.FullName,gate.FullName},
    changedMethods=omissions.Keys.Select(method=>method.FullName).Order().ToArray(),
    originalLocales="Helper returns original literals unless actual TextDatabase.CurrentLanguage is1000. All old UI keys bypass supplemental gate. Runtime verification remains separate.",
    dynamicTemplateContract="Supplemental UI keys update only while text equals sourceEN or authoredRU default; owner-supplied live data is retained.",
    noGameOrNetworkOperationsExecuted=true,qaBridgePresent=File.Exists(Path.Combine(output,"PoliceProbeBridge.dll"))};
File.WriteAllText(Path.Combine(output,"extensions-evidence.json"),JsonSerializer.Serialize(receipt,new JsonSerializerOptions{WriteIndented=true})+"\n");
Console.WriteLine($"Bound15 reviewed code literals; added2 methods; original instruction projection exact across{originalMethods.Length} methods; runtime pending.");
