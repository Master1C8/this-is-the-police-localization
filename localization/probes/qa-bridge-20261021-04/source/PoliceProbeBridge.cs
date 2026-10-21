// Disposable QA bridge. Never include this assembly or Tick hook in a release.
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public static class PoliceProbeBridge
{
    private static int frames;
    public static void Tick()
    {
        if (++frames % 15 != 0) return;
        string root = Environment.GetEnvironmentVariable("POLICE_PROBE_DIR");
        if (String.IsNullOrEmpty(root)) return;
        string request = Path.Combine(root, "qa-command.txt");
        if (!File.Exists(request)) return;
        string payload = File.ReadAllText(request).Trim();
        int separator=payload.IndexOf('|');
        string command=separator<0 ? payload : payload.Substring(separator+1);
        File.Delete(request);
        try
        {
            if (command == "snapshot")
            {
                var s = new StringBuilder();
                s.AppendLine("locale=" + GameSettings.Current.Language);
                s.AppendLine("scene="+SceneManager.GetActiveScene().name);
                s.AppendLine("languageCount="+TextDatabase.Instance.Languages.Length);
                foreach (var g in UnityEngine.Object.FindObjectsOfType<MainMenuGroup>())
                    s.AppendLine("group="+g.name);
                var key = typeof(UITextLocalizer).GetField("TextId", BindingFlags.NonPublic|BindingFlags.Instance);
                foreach (var l in UnityEngine.Object.FindObjectsOfType<UITextLocalizer>())
                    s.AppendLine("label="+key.GetValue(l)+"; object="+l.gameObject.name);
                File.WriteAllText(Path.Combine(root,"qa-state.txt"),s.ToString());
            }
            else if (command == "font-probe") FontProbe.Apply(root);
            else if (command.StartsWith("picker:"))
            {
                var manager=UnityEngine.Object.FindObjectOfType<OptionsManager>();
                if(manager==null)throw new Exception("No native options manager");
                var list=(OptionsList)typeof(OptionsManager).GetField("Language",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(manager);
                if(list.Count!=9)throw new Exception("Expected nine initialized language items");
                if(command=="picker:english") {
                    list.CurrentIndex=1;list.PreviousItem();
                    if(GameSettings.Current.Language!=SystemLanguage.English)throw new Exception("Native value callback did not select English");
                    FontProbe.Restore();
                } else if(command=="picker:custom") {
                    list.CurrentIndex=7;list.NextItem();
                    if((int)GameSettings.Current.Language!=1000)throw new Exception("Native value callback did not select custom locale");
                    FontProbe.Apply(root);
                } else if(command=="picker:save") manager.SaveSettings();
                else if(command!="picker:state") throw new Exception("Unsupported picker command");
                File.WriteAllText(Path.Combine(root,"qa-picker.txt"),"count="+list.Count+" index="+list.CurrentIndex+" language="+GameSettings.Current.Language+" label="+list.CurrentItem);
            }
            else if(command=="minigame:DrBoyd" || command=="minigame:WildCorruptionist")
            {
                if(!GameManager.GameInitialized)GameManager.NewGame();
                GameLevelManager.LoadLevel(command.Substring(9),false);
            }
            else if(command=="sample:pixel")
            {
                int n=0;
                foreach(var text in UnityEngine.Object.FindObjectsOfType<TextMeshProUGUI>())
                    if(text.font!=null && text.font.name.StartsWith("Silkscreen")) {
                        if(text.text=="Game A") {text.text="ЁЖИКЪ";n++;}
                        else if(text.text=="Score") {text.text="ЙОДЪ";n++;}
                        else if(text.text=="Level\nCleared") {text.text="ЩЁЛК\nЦЧШЬ";n++;}
                        else if(text.text=="One Player Mode") {text.text="ЁЖИК ЙОДЪ";n++;}
                    }
                if(n==0)throw new Exception("No expected pixel-role source labels found");
                Debug.Log("POLICE_PIXEL_SAMPLE changed fields="+n);
            }
            else if (command.StartsWith("click:"))
            {
                string id = command.Substring(6);
                var key=typeof(UITextLocalizer).GetField("TextId",BindingFlags.NonPublic|BindingFlags.Instance);
                Button match=null;
                foreach(var l in UnityEngine.Object.FindObjectsOfType<UITextLocalizer>())
                    if ((string)key.GetValue(l)==id)
                    {
                        var b=l.GetComponentInParent<Button>();
                        if(b!=null && b.interactable && b.gameObject.activeInHierarchy)
                        {
                            if(match!=null && match!=b)throw new Exception("Ambiguous active button: "+id);
                            match=b;
                        }
                    }
                if(match==null)throw new Exception("No active button: "+id);
                match.onClick.Invoke();
            }
            else if (command.StartsWith("group:"))
            {
                var manager=UnityEngine.Object.FindObjectOfType<MainMenuGroupManager>();
                if(manager==null)throw new Exception("Not on main menu");
                manager.ShowGroup(command.Substring(6));
            }
            else throw new Exception("Unsupported QA command");
            File.WriteAllText(Path.Combine(root,"qa-result.txt"),"PASS "+payload);
            Debug.Log("POLICE_PROBE_BRIDGE PASS "+payload);
        }
        catch(Exception e)
        {
            File.WriteAllText(Path.Combine(root,"qa-result.txt"),"FAIL "+payload+" "+e);
            Debug.LogError("POLICE_PROBE_BRIDGE FAIL "+payload+" "+e);
        }
    }
}
