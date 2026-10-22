using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Serialization;
using System.Runtime.Loader;

if(args.Length==3 && args[0]=="--find-types") {
 using var m=ModuleDefinition.ReadModule(args[1]);foreach(var t in m.Types.Where(t=>t.FullName.IndexOf(args[2],StringComparison.OrdinalIgnoreCase)>=0)) {Console.WriteLine(t.FullName);foreach(var f in t.Fields)Console.WriteLine("  "+f.FullName);}return;
}
if(args.Length==2 && args[0]=="--culture") {
 var c=(System.Globalization.CultureInfo)System.Globalization.CultureInfo.GetCultureInfo(args[1]).Clone();
 var gregorian=c.OptionalCalendars.FirstOrDefault(x=>x is System.Globalization.GregorianCalendar);
 if(gregorian==null)throw new InvalidDataException("Gregorian calendar unavailable");c.DateTimeFormat.Calendar=gregorian;
 Console.WriteLine(JsonSerializer.Serialize(new{culture=c.Name,calendar=c.DateTimeFormat.Calendar.GetType().Name,strings=c.DateTimeFormat.MonthNames.Concat(c.DateTimeFormat.AbbreviatedMonthNames).Concat(c.DateTimeFormat.DayNames).Concat(c.DateTimeFormat.AbbreviatedDayNames).Concat(c.NumberFormat.NativeDigits).Append(c.DateTimeFormat.AMDesignator).Append(c.DateTimeFormat.PMDesignator).Distinct().Order()}));return;
}
if(args.Length==3 && args[0]=="--inspect-type") {
 using var module=ModuleDefinition.ReadModule(args[1]);
 var type=module.GetType(args[2]);
 foreach(var field in type.Fields)Console.WriteLine(field.FullName);
 foreach(var method in type.Methods) {
  Console.WriteLine(method.FullName);
  if(method.HasBody)foreach(var i in method.Body.Instructions)Console.WriteLine(i);
 }
 return;
}
if(args.Length!=6 && args.Length!=7) throw new ArgumentException("verified RU Managed directory, new output, enum name, value, culture, publishing locale, optional modern date-data culture");
var source=Path.GetFullPath(args[0]);var output=Path.GetFullPath(args[1]);var name=args[2];var id=int.Parse(args[3]);var cultureName=args[4];
var dateData=args.Length==7?System.Globalization.CultureInfo.GetCultureInfo(args[6]).DateTimeFormat:null;
if(id<=1000 || !System.Text.RegularExpressions.Regex.IsMatch(name,"^[A-Za-z]+VNRevival$"))throw new ArgumentException("Explicit unique custom identity required");
System.Globalization.CultureInfo.GetCultureInfo(cultureName);
if(Directory.Exists(output))throw new IOException("Refusing overwrite");
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
var pins=new Dictionary<string,string>{
 ["UnityEngine.dll"]="4073c9dc0953fc16af914b975040f7343f33f6a2ff1835beabce886466b10364",
 ["Assembly-CSharp.dll"]="7ae61f7a74d33f57b4da2a80dcfecd3d237a8a58efd3396daeee8b9d399fbf36",
 ["VnrFontRuntime.dll"]="bf565c3aff32d91652456228ed289d8969795e9674ace6a53b2e3f22655045bf"};
foreach(var p in pins)if(Hash(Path.Combine(source,p.Key))!=p.Value)throw new InvalidDataException("Unverified source: "+p.Key);
Directory.CreateDirectory(output);
IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> ts){foreach(var t in ts){yield return t;foreach(var n in Types(t.NestedTypes))yield return n;}}
string Body(MethodDefinition m){if(!m.HasBody)return "<none>";var ins=m.Body.Instructions;
 string Operand(object? o)=>o switch{null=>"",Instruction i=>"@"+ins.IndexOf(i),Instruction[] a=>string.Join(",",a.Select(i=>"@"+ins.IndexOf(i))),_=>o.ToString()??""};
 return string.Join("\n",ins.Select(i=>i.OpCode+" "+Operand(i.Operand)))+"\nEH:"+string.Join(";",m.Body.ExceptionHandlers.Select(e=>$"{e.HandlerType}:{ins.IndexOf(e.TryStart)}:{ins.IndexOf(e.TryEnd)}:{ins.IndexOf(e.HandlerStart)}:{ins.IndexOf(e.HandlerEnd)}:{e.CatchType}"));}
var changed=new List<string>();var resources=new Dictionary<string,string>();
foreach(var p in pins){
 using var m=ModuleDefinition.ReadModule(Path.Combine(source,p.Key));
 var methods=Types(m.Types).SelectMany(t=>t.Methods).ToArray();var before=methods.ToDictionary(x=>x,Body);
 var embedded=m.Resources.OfType<EmbeddedResource>().ToDictionary(r=>r.Name,r=>Convert.ToHexString(SHA256.HashData(r.GetResourceData())));
 if(p.Key=="UnityEngine.dll"){
   var fields=m.GetType("UnityEngine.SystemLanguage").Fields;
   if(fields.Any(f=>f.Name==name || f.HasConstant && Convert.ToInt32(f.Constant)==id))throw new InvalidDataException("Duplicate enum");
   var f=fields.Single(f=>f.Name=="RussianVNRevival" && Convert.ToInt32(f.Constant)==1000);f.Name=name;f.Constant=id;
 }else{
   var allowed=p.Key=="Assembly-CSharp.dll" ? new[]{"TextDatabase::ChangeCulture","InvestigationDatabase::CheckForLanguageExclusivity","TextDatabase::LocalizeVnrLiteral"} : new[]{"VnrFontRuntime::UpdateLanguage"};
   foreach(var key in allowed){
     var method=methods.Single(x=>x.DeclaringType.FullName+"::"+x.Name==key);
     var constant=method.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_I4 && Equals(i.Operand,1000));constant.Operand=id;
     if(key=="TextDatabase::ChangeCulture"){
       var ins=method.Body.Instructions;var first=ins[5];
       if(ins[0].OpCode!=OpCodes.Ldarg_1 || ins[2].Operand!=first || ins[3].OpCode!=OpCodes.Ldc_I4 || !Equals(ins[3].Operand,30) || ins[4].OpCode!=OpCodes.Starg)throw new InvalidDataException("Unexpected culture prefix");
       var getThread=(MethodReference)ins.First(i=>i.Operand is MethodReference r && r.Name=="get_CurrentThread").Operand;
       var getCulture=(MethodReference)ins.First(i=>i.Operand is MethodReference r && r.Name=="GetCultureInfo").Operand;
       var setCulture=(MethodReference)ins.First(i=>i.Operand is MethodReference r && r.Name=="set_CurrentCulture").Operand;
       ins.RemoveAt(4);ins.RemoveAt(3);var il=method.Body.GetILProcessor();
       var prefix=new List<Instruction>{Instruction.Create(OpCodes.Call,getThread),Instruction.Create(OpCodes.Ldstr,cultureName),Instruction.Create(OpCodes.Call,getCulture)};
       if(dateData!=null) {
         // Legacy Mono lacks Filipino culture data. Keep a supported numeric
         // culture and copy ordered standard date names from modern ICU;
         // no game translation wording is generated or changed.
         using var core=ModuleDefinition.ReadModule(Path.Combine(source,"mscorlib.dll"));
         var ci=core.GetType("System.Globalization.CultureInfo");var dt=core.GetType("System.Globalization.DateTimeFormatInfo");
         var local=new VariableDefinition(m.ImportReference(dt));method.Body.Variables.Add(local);method.Body.InitLocals=true;
         prefix.AddRange(new[]{Instruction.Create(OpCodes.Callvirt,m.ImportReference(ci.Methods.Single(x=>x.Name=="Clone" && x.Parameters.Count==0))),Instruction.Create(OpCodes.Castclass,m.ImportReference(ci)),Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Callvirt,m.ImportReference(ci.Methods.Single(x=>x.Name=="get_DateTimeFormat"))),Instruction.Create(OpCodes.Stloc,local)});
         foreach(string property in new[]{"MonthNames","AbbreviatedMonthNames","MonthGenitiveNames","AbbreviatedMonthGenitiveNames","DayNames","AbbreviatedDayNames"}) {
           var values=(string[])dateData.GetType().GetProperty(property)!.GetValue(dateData)!;
           prefix.Add(Instruction.Create(OpCodes.Ldloc,local));prefix.Add(Instruction.Create(OpCodes.Ldc_I4,values.Length));prefix.Add(Instruction.Create(OpCodes.Newarr,m.TypeSystem.String));
           for(int j=0;j<values.Length;j++)prefix.AddRange(new[]{Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Ldc_I4,j),Instruction.Create(OpCodes.Ldstr,values[j]),Instruction.Create(OpCodes.Stelem_Ref)});
           prefix.Add(Instruction.Create(OpCodes.Callvirt,m.ImportReference(dt.Methods.Single(x=>x.Name=="set_"+property))));
         }
         foreach(string property in new[]{"AMDesignator","PMDesignator","ShortDatePattern","LongDatePattern","ShortTimePattern","LongTimePattern","MonthDayPattern","YearMonthPattern","DateSeparator","TimeSeparator"})
           prefix.AddRange(new[]{Instruction.Create(OpCodes.Ldloc,local),Instruction.Create(OpCodes.Ldstr,(string)dateData.GetType().GetProperty(property)!.GetValue(dateData)!),Instruction.Create(OpCodes.Callvirt,m.ImportReference(dt.Methods.Single(x=>x.Name=="set_"+property)))});
       }
       prefix.Add(Instruction.Create(OpCodes.Callvirt,setCulture));prefix.Add(Instruction.Create(OpCodes.Ret));foreach(var i in prefix)il.InsertBefore(first,i);
     }
     changed.Add(method.FullName);
   }
   var actual=methods.Where(x=>before[x]!=Body(x)).Select(x=>x.FullName).ToArray();
   if(!actual.ToHashSet().SetEquals(changed.Where(k=>methods.Any(m=>m.FullName==k))))throw new InvalidDataException("Unexpected method edits");
 }
 var expected=methods.Select(x=>x.FullName+"\n"+Body(x)).ToArray();
 m.Write(Path.Combine(output,p.Key));using var rb=ModuleDefinition.ReadModule(Path.Combine(output,p.Key));
 var bodies=Types(rb.Types).SelectMany(t=>t.Methods).Select(x=>x.FullName+"\n"+Body(x)).ToArray();
 if(!expected.SequenceEqual(bodies))throw new InvalidDataException("Method readback differs");
 var afterResources=rb.Resources.OfType<EmbeddedResource>().ToDictionary(r=>r.Name,r=>Convert.ToHexString(SHA256.HashData(r.GetResourceData())));
 if(embedded.Count!=afterResources.Count || embedded.Any(x=>afterResources[x.Key]!=x.Value))throw new InvalidDataException("Embedded font data changed");
 foreach(var r in embedded)resources[p.Key+"/"+r.Key]=r.Value;
 if(p.Key=="UnityEngine.dll"){
   var oldFields=m.GetType("UnityEngine.SystemLanguage").Fields;var newFields=rb.GetType("UnityEngine.SystemLanguage").Fields;
   if(!oldFields.Select(f=>$"{f.Name}:{f.Constant}").SequenceEqual(newFields.Select(f=>$"{f.Name}:{f.Constant}")))throw new InvalidDataException("Enum readback differs");
 }
}
var context=new AssemblyLoadContext("locale-qa-enum",true);var enumType=context.LoadFromAssemblyPath(Path.Combine(output,"UnityEngine.dll")).GetType("UnityEngine.SystemLanguage",true)!;
var value=Enum.Parse(enumType,name);var serializer=new XmlSerializer(enumType);using var writer=new StringWriter();serializer.Serialize(writer,value);using var reader=new StringReader(writer.ToString());
if(Convert.ToInt32(serializer.Deserialize(reader))!=id)throw new InvalidDataException("Enum roundtrip failed");context.Unload();
var receipt=new{runtimeLocale=name,runtimeValue=id,culture=cultureName,dateDataCulture=args.Length==7?args[6]:null,publishingLocale=args[5],enumXmlRoundtrip=true,changedMethods=changed,embeddedFontResourcesExact=true,embeddedResourceCount=resources.Count,
 files=pins.Select(p=>new{path=p.Key,sourceSha256=p.Value,outputSha256=Hash(Path.Combine(output,p.Key))}),scope="Disposable locale QA. Original eight locale paths and investigation family unchanged; custom culture, literal and font activation gates configured only."};
File.WriteAllText(Path.Combine(output,"locale-qa-adapter.json"),JsonSerializer.Serialize(receipt,new JsonSerializerOptions{WriteIndented=true})+"\n");
Console.WriteLine(JsonSerializer.Serialize(receipt));
