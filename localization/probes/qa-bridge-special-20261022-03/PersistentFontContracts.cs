using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;

[Serializable] public class VnrPersistentFontReport {
    public string status; public string error; public int mappedObjects; public int originalLanguages;
    public int latePrefabTypes; public int checks; public bool restoredLanguage; public int clones;
    public string boundary;
}
public static class PersistentFontContracts {
    private static void Check(bool condition,string message,VnrPersistentFontReport report) {
        if(!condition)throw new Exception(message);report.checks++;
    }
    public static void Run(string root) {
        var report=new VnrPersistentFontReport { status="running",boundary="Real TextDatabase language-change, TMP font setter and 2D/3D OnEnable hooks. Temporary task-owned objects model serialized late prefab fonts. No FontProbe.Apply calls, no campaign or developer/network operations." };
        var runtime=Type.GetType("VnrFontRuntime, VnrFontRuntime",true);
        var active=runtime.GetProperty("Active");var count=runtime.GetProperty("CloneCount");
        var resolve=runtime.GetMethod("ResolveFont");
        var database=TextDatabase.Instance;var initial=database.CurrentLanguage;
        var owned=new List<GameObject>();TMP_FontAsset unsupported=null;
        try {
            Check((int)initial==1000 && (bool)active.GetValue(null,null),"Automatic custom startup activation missing",report);
            database.ApplyLanguageChange(SystemLanguage.English);
            var before=new Dictionary<TMP_Text,TMP_FontAsset>();
            var fontStates=new Dictionary<TMP_FontAsset,TMP_FontAsset[]>();
            foreach(var text in Resources.FindObjectsOfTypeAll<TMP_Text>())if(text.font!=null) {
                Check(!text.font.name.EndsWith(" VN Revival",StringComparison.Ordinal),"Original font not restored",report);
                before[text]=text.font;
                if(!fontStates.ContainsKey(text.font))fontStates[text.font]=text.font.fallbackFontAssets==null ? null : text.font.fallbackFontAssets.ToArray();
            }
            database.ApplyLanguageChange(initial);
            foreach(var pair in before)if(pair.Key.font!=pair.Value) {
                report.mappedObjects++;Check(pair.Key.font.name==pair.Value.name+" VN Revival","Unexpected mapped font",report);
            }
            Check(report.mappedObjects>0,"No existing TMP objects mapped",report);
            TMP_FontAsset source=null;
            foreach(var font in fontStates.Keys)if(font.name=="Roboto-Black SDF"){source=font;break;}
            Check(source!=null,"Expected original black face unavailable",report);
            Check(resolve.Invoke(null,new object[]{null})==null,"Null font control",report);
            unsupported=UnityEngine.Object.Instantiate(source);unsupported.name="VNR_Unmapped_Contract_Face";
            Check((TMP_FontAsset)resolve.Invoke(null,new object[]{unsupported})==unsupported,"Unknown face changed",report);
            var field=typeof(TMP_Text).GetField("m_fontAsset",BindingFlags.NonPublic|BindingFlags.Instance);
            Check(field!=null,"Serialized font field unavailable",report);
            foreach(bool ui in new bool[]{true,false}) {
                var go=new GameObject("VNRLatePrefabContract");go.hideFlags=HideFlags.HideAndDontSave;go.SetActive(false);owned.Add(go);
                TMP_Text text=ui ? (TMP_Text)go.AddComponent<TextMeshProUGUI>() : go.AddComponent<TextMeshPro>();
                field.SetValue(text,source); // Simulate serialized prefab data, bypassing property setter.
                go.SetActive(true);
                Check(text.font!=source && text.font.name==source.name+" VN Revival","Late native OnEnable did not map font",report);
                text.font=unsupported;Check(text.font==unsupported,"Unsupported live assignment changed",report);
                text.font=source;Check(text.font!=source,"Live font setter did not map source",report);
                int stable=(int)count.GetValue(null,null);text.font=source;
                Check((int)count.GetValue(null,null)==stable,"Repeated assignment creates extra clones",report);
                database.ApplyLanguageChange(SystemLanguage.English);Check(text.font==source,"Late object original reference not restored",report);
                text.font=source;Check(text.font==source,"Original-language setter modified font",report);
                database.ApplyLanguageChange(initial);Check(text.font!=source,"Custom reactivation missing",report);
                report.latePrefabTypes++;
            }
            foreach(var language in database.Languages)if((int)language!=1000) {
                database.ApplyLanguageChange(language);report.originalLanguages++;
                Check(!(bool)active.GetValue(null,null),"Font runtime active for original language",report);
                foreach(var pair in before)Check(pair.Key.font==pair.Value,"Original language reference differs",report);
            }
            foreach(var pair in fontStates) {
                var current=pair.Key.fallbackFontAssets;
                if(pair.Value==null)Check(current==null,"Original null fallback changed",report);
                else {
                    Check(current!=null && current.Count==pair.Value.Length,"Original fallback count changed",report);
                    for(int i=0;i<pair.Value.Length;i++)Check(current[i]==pair.Value[i],"Original fallback reference changed",report);
                }
            }
            Check(report.originalLanguages==8 && report.latePrefabTypes==2,"Coverage counts differ",report);
            report.clones=(int)count.GetValue(null,null);report.status="pass";
        } catch(Exception error) {report.status="fail";report.error=error.GetType().Name+": "+error.Message;throw;}
        finally {
            foreach(var go in owned)if(go!=null)UnityEngine.Object.DestroyImmediate(go);
            if(unsupported!=null)UnityEngine.Object.DestroyImmediate(unsupported);
            database.ApplyLanguageChange(initial);report.restoredLanguage=database.CurrentLanguage==initial;
            File.WriteAllText(Path.Combine(root,"persistent-font-contract-results.json"),JsonUtility.ToJson(report,true));
        }
    }
}
