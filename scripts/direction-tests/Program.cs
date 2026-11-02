using System.Text;
using VNRevival;
int checks=0;
void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
int[] Buffer(string value)=>value.Select(c=>(int)c).Append(0).ToArray();
using var map=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("VNRevival.ShapingMap")!;
using var reader=new StreamReader(map);reader.ReadLine();string scriptText="";
while(reader.ReadLine() is string line){var row=line.Split('\t');if(row[0]=="S"){scriptText=Encoding.UTF8.GetString(Convert.FromBase64String(row[1]));if(scriptText.Length>=3)break;}}
Check(scriptText.Length>=3,"prepared script positive control exists");
var target=new TMPro.TMP_Text();
VnrFontRuntime.Active=true;
TextShaper.PrepareBuffer(target,Buffer(scriptText));Check(target.isRightToLeftText,"positive control must enable RTL");
VnrFontRuntime.Active=false;
var english=Buffer("LANGUAGE");Check(ReferenceEquals(TextShaper.PrepareBuffer(target,english),english),"native geometry input unchanged");Check(!target.isRightToLeftText,"official language must restore original direction");
VnrFontRuntime.Active=true;TextShaper.PrepareBuffer(target,Buffer(scriptText));
VnrFontRuntime.Active=false;typeof(TextShaper).GetMethod("RestoreDirection")!.Invoke(null,new object[]{target});Check(!target.isRightToLeftText,"language event restores direction before geometry");
VnrFontRuntime.Active=true;TextShaper.PrepareBuffer(target,Buffer(scriptText));TextShaper.PrepareBuffer(target,Buffer("LANGUAGE"));Check(!target.isRightToLeftText,"pure Latin in RTL locale stays LTR");
TextShaper.PrepareBuffer(target,Buffer(scriptText));VnrFontRuntime.Active=false;TextShaper.PrepareBuffer(target,null);Check(!target.isRightToLeftText,"null geometry still releases owned state");
var nativeRtl=new TMPro.TMP_Text{isRightToLeftText=true};VnrFontRuntime.Active=true;TextShaper.PrepareBuffer(nativeRtl,Buffer("English"));Check(!nativeRtl.isRightToLeftText,"active direction control");VnrFontRuntime.Active=false;TextShaper.PrepareBuffer(nativeRtl,english);Check(nativeRtl.isRightToLeftText,"preserve true native direction");
var untouched=new TMPro.TMP_Text{isRightToLeftText=true};TextShaper.PrepareBuffer(untouched,english);Check(untouched.isRightToLeftText,"unowned native state untouched");
VnrFontRuntime.Active=true;TextShaper.SetText(target,scriptText);Check(target.isRightToLeftText,"SetText positive control");VnrFontRuntime.Active=false;TextShaper.SetText(target,"LANGUAGE");Check(!target.isRightToLeftText && target.text=="LANGUAGE","SetText restores native direction and logical text");
foreach(var original in Enum.GetValues<TMPro.TextAlignmentOptions>()) {
 var label=new TMPro.TMP_Text{alignment=original};int value=(int)original;
 var mirrored=(TMPro.TextAlignmentOptions)(value%4==0?value+2:value%4==2?value-2:value);
 VnrFontRuntime.Active=true;TextShaper.PrepareBuffer(label,Buffer(scriptText));
 Check(label.alignment==mirrored,"legacy alignment mirror: "+original);
 TextShaper.PrepareBuffer(label,Buffer(scriptText));Check(label.alignment==mirrored,"repeat geometry must not toggle alignment: "+original);
 TextShaper.PrepareBuffer(label,Buffer("07:15 / Ning He / 250"));Check(!label.isRightToLeftText && label.alignment==original,"pure LTR value restores alignment: "+original);
 TextShaper.SetText(label,scriptText);Check(label.alignment==mirrored,"SetText mirrors: "+original);
 VnrFontRuntime.Active=false;TextShaper.PrepareBuffer(label,null);Check(label.alignment==original,"null native geometry restores alignment: "+original);
}
var changed=new TMPro.TMP_Text{alignment=TMPro.TextAlignmentOptions.TopLeft};
VnrFontRuntime.Active=true;TextShaper.SetText(changed,scriptText);changed.alignment=TMPro.TextAlignmentOptions.BottomLeft;
TextShaper.PrepareBuffer(changed,Buffer(scriptText));Check(changed.alignment==TMPro.TextAlignmentOptions.BottomRight,"native layout update gets its own vertical-preserving mirror");
VnrFontRuntime.Active=false;TextShaper.RestoreDirection(changed);Check(changed.alignment==TMPro.TextAlignmentOptions.BottomLeft,"restore latest observed native layout");
VnrFontRuntime.Active=true;TextShaper.SetText(changed,scriptText);changed.alignment=TMPro.TextAlignmentOptions.Center;
VnrFontRuntime.Active=false;TextShaper.RestoreDirection(changed);Check(changed.alignment==TMPro.TextAlignmentOptions.Center,"preserve unobserved native alignment change on exit");
var unowned=new TMPro.TMP_Text{alignment=TMPro.TextAlignmentOptions.BottomRight};TextShaper.RestoreDirection(unowned);Check(unowned.alignment==TMPro.TextAlignmentOptions.BottomRight,"unowned native alignment unchanged");
Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new{status="pass",checks,boundary="Canonical shaper code with TMP property stubs; does not prove Unity rendering or native locale callbacks."}));
public static class VnrFontRuntime {public static bool Active;}
namespace TMPro {
public enum TextAlignmentOptions {TopLeft=0,Top=1,TopRight=2,TopJustified=3,Left=4,Center=5,Right=6,Justified=7,BottomLeft=8,Bottom=9,BottomRight=10,BottomJustified=11,BaselineLeft=12,Baseline=13,BaselineRight=14,BaselineJustified=15,MidlineLeft=16,Midline=17,MidlineRight=18,MidlineJustified=19,CaplineLeft=20,Capline=21,CaplineRight=22,CaplineJustified=23}
public class TMP_Text {public bool isRightToLeftText;public string text="";public TextAlignmentOptions alignment;}}
