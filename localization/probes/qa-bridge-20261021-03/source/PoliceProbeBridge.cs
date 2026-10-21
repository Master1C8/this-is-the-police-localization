// Disposable QA bridge. Never include this assembly or Tick hook in a release.
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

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
        string command = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (command == "snapshot")
            {
                var s = new StringBuilder();
                s.AppendLine("locale=" + GameSettings.Current.Language);
                foreach (var g in UnityEngine.Object.FindObjectsOfType<MainMenuGroup>())
                    s.AppendLine("group="+g.name);
                var key = typeof(UITextLocalizer).GetField("TextId", BindingFlags.NonPublic|BindingFlags.Instance);
                foreach (var l in UnityEngine.Object.FindObjectsOfType<UITextLocalizer>())
                    s.AppendLine("label="+key.GetValue(l)+"; object="+l.gameObject.name);
                File.WriteAllText(Path.Combine(root,"qa-state.txt"),s.ToString());
            }
            else if (command == "font-probe") FontProbe.Apply(root);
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
            File.WriteAllText(Path.Combine(root,"qa-result.txt"),"PASS "+command);
            Debug.Log("POLICE_PROBE_BRIDGE PASS "+command);
        }
        catch(Exception e)
        {
            File.WriteAllText(Path.Combine(root,"qa-result.txt"),"FAIL "+command+" "+e);
            Debug.LogError("POLICE_PROBE_BRIDGE FAIL "+command+" "+e);
        }
    }
}
