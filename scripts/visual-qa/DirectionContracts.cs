// Disposable native locale-switch regression. Never ship with the release.
using System;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;

public static class DirectionContracts {
    private static void LayoutContracts(string root) {
        var database=TextDatabase.Instance;var initial=database.CurrentLanguage;
        if((int)initial<1000)throw new Exception("Expected installed RTL locale");
        string script=TextDatabase.GetLocalizedText("INVEST0006_CLUE2");
        TMP_FontAsset font=null;
        foreach(var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())if(f.name=="Roboto-Regular SDF"){font=f;break;}
        if(font==null)throw new Exception("Native regular font unavailable");
        var output=new StringBuilder();int checks=0;var owned=new System.Collections.Generic.List<GameObject>();
        var native=new TextAlignmentOptions[]{TextAlignmentOptions.TopLeft,TextAlignmentOptions.Center,TextAlignmentOptions.BottomRight};
        var mirrored=new TextAlignmentOptions[]{TextAlignmentOptions.TopRight,TextAlignmentOptions.Center,TextAlignmentOptions.BottomLeft};
        var labels=new TextMeshProUGUI[3];
        try {
            var canvas=new GameObject("VNRTLLayoutContractCanvas");owned.Add(canvas);canvas.hideFlags=HideFlags.HideAndDontSave;
            canvas.AddComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            database.ApplyLanguageChange(SystemLanguage.English);
            for(int i=0;i<labels.Length;i++) {
                var go=new GameObject("VNRTLLayoutContract"+i,typeof(RectTransform));owned.Add(go);go.hideFlags=HideFlags.HideAndDontSave;
                go.transform.SetParent(canvas.transform,false);go.transform.localPosition=new Vector3(-10000,-10000,0);
                var rect=(RectTransform)go.transform;rect.sizeDelta=new Vector2(500,240);
                var text=go.AddComponent<TextMeshProUGUI>();labels[i]=text;text.font=font;text.fontSize=16;text.enableWordWrapping=true;text.alignment=native[i];text.text=script;
            }
            foreach(var language in database.Languages) {
                if((int)language>=1000)continue;
                database.ApplyLanguageChange(initial);
                for(int i=0;i<labels.Length;i++) {
                    var text=labels[i];text.text=script;text.ForceMeshUpdate();
                    if(!text.isRightToLeftText || text.alignment!=mirrored[i])throw new Exception("Native RTL geometry did not mirror "+native[i]);checks++;
                    text.ForceMeshUpdate();if(text.alignment!=mirrored[i])throw new Exception("Repeated native geometry toggled alignment");checks++;
                    output.AppendLine("rtl="+initial+"\toriginal="+native[i]+"\tactual="+text.alignment+"\tlines="+text.textInfo.lineCount);
                    text.text="07:15 / Ning He / 250";text.ForceMeshUpdate();
                    if(text.isRightToLeftText || text.alignment!=native[i])throw new Exception("Pure LTR dynamic value inherited RTL alignment");checks++;
                    text.text=script;text.ForceMeshUpdate();
                }
                database.ApplyLanguageChange(language);
                for(int i=0;i<labels.Length;i++) {
                    var text=labels[i];text.text="LANGUAGE";text.ForceMeshUpdate();
                    if(text.isRightToLeftText || text.alignment!=native[i])throw new Exception("Alignment/direction leaked into "+language);checks++;
                    output.AppendLine("native="+language+"\toriginal="+native[i]+"\tactual="+text.alignment+"\trtl="+text.isRightToLeftText);
                }
            }
            File.WriteAllText(Path.Combine(root,"qa-layout-contracts.json"),"{\"status\":\"pass\",\"checks\":"+checks+",\"nativeLanguages\":8,\"boundary\":\"Real native TMP geometry and TextDatabase language callbacks on three task-owned offscreen labels; picker UI not exercised\"}");
        } finally {
            for(int i=owned.Count-1;i>=0;i--)if(owned[i]!=null)UnityEngine.Object.DestroyImmediate(owned[i]);
            database.ApplyLanguageChange(initial);File.WriteAllText(Path.Combine(root,"qa-layout-contracts.tsv"),output.ToString());
        }
    }
    public static void Process(string root,string command) {
        if(command=="direction:layout-contracts") { LayoutContracts(root);return; }
        var groups=UnityEngine.Object.FindObjectOfType<MainMenuGroupManager>();
        var group=(MainMenuGroup)typeof(MainMenuGroupManager).GetField("currentGroup",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(groups);
        var animator=group==null?null:(Animator)typeof(MainMenuGroup).GetField("Animator",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(group);
        bool settled=animator!=null && animator.GetBool("IsVisible") && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=1;
        if(command=="direction:menu-state") {
            File.WriteAllText(Path.Combine(root,"qa-direction-menu.txt"),"group="+(group==null?"<none>":group.name)+"\nsettled="+settled+"\n");return;
        }
        if(group==null || group.name!="OtherOptions" || !settled)throw new Exception("Expected settled visible OtherOptions group");
        var manager=UnityEngine.Object.FindObjectOfType<OptionsManager>();
        if(manager==null)throw new Exception("Expected initialized native options menu");
        var list=(OptionsList)typeof(OptionsManager).GetField("Language",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(manager);
        if(list.Count!=9)throw new Exception("Expected eight native languages plus one installed language");
        if(command.StartsWith("direction:select:")) {
            int index=Int32.Parse(command.Substring("direction:select:".Length));
            if(index<0 || index>=list.Count)throw new Exception("Invalid native language index");
            list.CurrentIndex=index==0?1:index-1;
            if(index==0)list.PreviousItem();else list.NextItem();
            if(GameSettings.Current.Language!=TextDatabase.Instance.Languages[index])throw new Exception("Native picker callback selected wrong language");
        } else if(command=="direction:state") {
            var output=new StringBuilder();output.AppendLine("runtimeValue="+(int)GameSettings.Current.Language);output.AppendLine("runtimeLocale="+GameSettings.Current.Language);output.AppendLine("pickerIndex="+list.CurrentIndex);
            foreach(var text in UnityEngine.Object.FindObjectsOfType<TMP_Text>()) {
                if(!text.gameObject.activeInHierarchy || String.IsNullOrEmpty(text.text))continue;
                output.AppendLine("text="+Convert.ToBase64String(Encoding.UTF8.GetBytes(text.text))+"\t"+text.isRightToLeftText+"\t"+text.font.name);
                if((int)GameSettings.Current.Language<1000 && text.isRightToLeftText)throw new Exception("RTL direction leaked into native locale: "+text.name);
            }
            File.WriteAllText(Path.Combine(root,"qa-direction-state.txt"),output.ToString());
        } else if(command.StartsWith("direction:capture:")) {
            string file=command.Substring("direction:capture:".Length);
            if(!System.Text.RegularExpressions.Regex.IsMatch(file,@"^[a-z0-9-]+\.png$"))throw new Exception("Invalid capture filename");
            string path=Path.Combine(Path.Combine(root,"raw"),file);if(File.Exists(path))throw new Exception("Preserve earlier capture");
            Application.CaptureScreenshot(path);
        } else throw new Exception("Unknown direction command");
    }
}
