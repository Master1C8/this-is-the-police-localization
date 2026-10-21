using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;

[Serializable]
public class FontProbeRecord { public string name; public string atlas; public TMP_Glyph glyph; }

// QA-only bounded font candidate. All original serialized atlases remain intact.
public static class FontProbe
{
    private static bool applied;
    public static void Apply(string root)
    {
        if(applied)throw new Exception("Font probe already applied");
        if((int)GameSettings.Current.Language!=1000)throw new Exception("Not our custom locale");
        string folder=Path.Combine(root,"font-probe");
        var records=new Dictionary<string,FontProbeRecord>();
        foreach(string p in Directory.GetFiles(folder,"*.json")) {
            if(Path.GetFileName(p)=="index.json")continue;
            var r=JsonUtility.FromJson<FontProbeRecord>(File.ReadAllText(p));
            records.Add(r.name,r);
        }
        var replacements=new Dictionary<TMP_FontAsset,TMP_FontAsset>();
        foreach(var source in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()) {
            FontProbeRecord r;
            if(!records.TryGetValue(source.name,out r))continue;
            var target=UnityEngine.Object.Instantiate(source);
            target.name=source.name+" VN Revival probe";
            var punctuation=UnityEngine.Object.Instantiate(source);
            punctuation.name=source.name+" VN Revival punctuation";
            var info=new FaceInfo();
            foreach(var f in typeof(FaceInfo).GetFields())f.SetValue(info,f.GetValue(source.fontInfo));
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!texture.LoadImage(File.ReadAllBytes(Path.Combine(folder,r.atlas))))throw new Exception("PNG load failed");
            texture.name=punctuation.name+" Atlas";
            info.AtlasWidth=texture.width;info.AtlasHeight=texture.height;
            punctuation.AddFaceInfo(info);punctuation.AddGlyphInfo(new TMP_Glyph[]{r.glyph});
            punctuation.atlas=texture;punctuation.material=new Material(source.material);
            punctuation.material.mainTexture=texture;
            punctuation.material.SetFloat("_TextureWidth",texture.width);
            punctuation.material.SetFloat("_TextureHeight",texture.height);
            punctuation.fallbackFontAssets=new List<TMP_FontAsset>();
            punctuation.ReadFontDefinition();
            target.fallbackFontAssets=new List<TMP_FontAsset>{punctuation};
            if(source.fallbackFontAssets!=null)target.fallbackFontAssets.AddRange(source.fallbackFontAssets);
            target.ReadFontDefinition();replacements.Add(source,target);
        }
        foreach(var target in replacements.Values)
            for(int i=0;i<target.fallbackFontAssets.Count;i++) {
                TMP_FontAsset other;
                if(replacements.TryGetValue(target.fallbackFontAssets[i],out other))target.fallbackFontAssets[i]=other;
            }
        int count=0;
        foreach(var text in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>()) {
            TMP_FontAsset font;
            if(text.font!=null && replacements.TryGetValue(text.font,out font)) {text.font=font;count++;}
        }
        applied=true;Debug.Log("POLICE_FONT_PROBE applied cloned fonts="+replacements.Count+" text objects="+count);
    }
}
