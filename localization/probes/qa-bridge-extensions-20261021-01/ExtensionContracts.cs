using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using TMPro;

[Serializable] public class VnrExtensionFixture {
    public string id; public string source; public string target;
    public string original; public string value; public bool prefix; public bool ui;
}
[Serializable] public class VnrExtensionFixtures { public VnrExtensionFixture[] rows; }
[Serializable] public class VnrExtensionReport {
    public string status; public int languages; public int codeChecks; public int uiChecks;
    public int codeFixtures; public int uiFixtures; public string error;
    public bool restoredLanguage; public string boundary;
}

// Disposable native-Mono contract checks. Never call developer/network methods.
public static class ExtensionContracts {
    private static void Check(bool value,string id,string rule) {
        if(!value)throw new Exception(id+": "+rule);
    }
    public static void Run(string root) {
        var fixtures=JsonUtility.FromJson<VnrExtensionFixtures>(File.ReadAllText(Path.Combine(root,"extension-contract-fixtures.json")));
        var report=new VnrExtensionReport();
        report.status="running";
        report.boundary="Real generated helpers and UITextLocalizer executed in Unity Mono. Temporary inactive TMP objects test behavior; serialized prefab association is separately verified by binary readback. No original developer/network operations or campaign progression executed.";
        var database=TextDatabase.Instance;var initial=database.CurrentLanguage;
        var literal=typeof(TextDatabase).GetMethod("LocalizeVnrLiteral",BindingFlags.Public|BindingFlags.Static);
        var textField=typeof(UITextLocalizer).GetField("Text",BindingFlags.NonPublic|BindingFlags.Instance);
        var idField=typeof(UITextLocalizer).GetField("TextId",BindingFlags.NonPublic|BindingFlags.Instance);
        Check(literal!=null,"helper","generated method missing");
        try {
            foreach(var fixture in fixtures.rows)if(fixture.ui)report.uiFixtures++;else report.codeFixtures++;
            Check(report.uiFixtures==47 && report.codeFixtures==15,"fixtures","expected47UI15code");
            foreach(var language in database.Languages) {
                database.ApplyLanguageChange(language);report.languages++;
                bool custom=(int)language==1000;
                foreach(var fixture in fixtures.rows) {
                    if(!fixture.ui) {
                        string result=(string)literal.Invoke(null,new object[]{fixture.id,fixture.original,fixture.prefix});
                        string expected=custom ? (fixture.prefix ? fixture.target.Replace("{0}","") : fixture.target) : fixture.original;
                        Check(result==expected,fixture.id,"literal locale branch");report.codeChecks++;
                        if(fixture.prefix) {
                            Check(result+fixture.value==String.Format(custom?fixture.target:fixture.source,fixture.value),fixture.id,"prefix and dynamic value composition");
                            report.codeChecks++;
                        }
                        continue;
                    }
                    var go=new GameObject("VNRExtensionContract",typeof(RectTransform),typeof(CanvasRenderer));
                    go.hideFlags=HideFlags.HideAndDontSave;go.SetActive(false);
                    try {
                        var text=go.AddComponent<TextMeshProUGUI>();var localizer=go.AddComponent<UITextLocalizer>();
                        textField.SetValue(localizer,text);idField.SetValue(localizer,fixture.id);
                        string expected=custom ? fixture.target : fixture.source;
                        text.text=fixture.source;localizer.Localize();Check(text.text==expected,fixture.id,"source to active locale");report.uiChecks++;
                        localizer.Localize();Check(text.text==expected,fixture.id,"unchanged repeat");report.uiChecks++;
                        text.text=fixture.target;localizer.Localize();Check(text.text==expected,fixture.id,"RU to active locale");report.uiChecks++;
                        string live="__VNR_LIVE_"+fixture.id;
                        Check(live!=fixture.source && live!=fixture.target,fixture.id,"negative control distinct from defaults");
                        text.text=live;localizer.Localize();Check(text.text==live,fixture.id,"preserve owner-assigned live value");report.uiChecks++;
                        idField.SetValue(localizer,"VNR_CODE_VersionNumberObject_Awake");localizer.Localize();
                        Check(text.text==TextDatabase.GetLocalizedText("VNR_CODE_VersionNumberObject_Awake"),fixture.id,"non-UI-prefix follows original Localize path");report.uiChecks++;
                        text.text=live;idField.SetValue(localizer,"VNR_UI_MISSING_CONTRACT_KEY");localizer.Localize();
                        Check(text.text==live,fixture.id,"missing supplemental key preserves live value");report.uiChecks++;
                        idField.SetValue(localizer,fixture.id);textField.SetValue(localizer,null);localizer.Localize();report.uiChecks++;
                    } finally { UnityEngine.Object.DestroyImmediate(go); }
                }
            }
            Check(report.languages==9,"languages","expected nine exact runtime slots");
            Check(report.uiChecks==47*9*7,"UI count","all controls must execute");
            report.status="pass";
        } catch(Exception error) {
            report.status="fail";report.error=error.GetType().Name+": "+error.Message;throw;
        } finally {
            database.ApplyLanguageChange(initial);report.restoredLanguage=database.CurrentLanguage==initial;
            File.WriteAllText(Path.Combine(root,"extension-contract-results.json"),JsonUtility.ToJson(report,true));
        }
    }
}
