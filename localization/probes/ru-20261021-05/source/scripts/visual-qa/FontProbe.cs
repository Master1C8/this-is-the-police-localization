using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;

[Serializable]
public class FontProbeRecord {
    public string name; public string atlas; public TMP_Glyph glyph;
    public TMP_Glyph[] glyphs; public string familyName; public float spread;
}

// QA-only bounded font candidate. All original serialized atlases remain intact.
public static class FontProbe
{
    private static Dictionary<TMP_FontAsset,TMP_FontAsset> replacements=new Dictionary<TMP_FontAsset,TMP_FontAsset>();
    public static void Apply(string root)
    {
        if((int)GameSettings.Current.Language!=1000)throw new Exception("Not our custom locale");
        string folder=Path.Combine(root,"font-probe");
        var records=new Dictionary<string,FontProbeRecord>();
        foreach(string p in Directory.GetFiles(folder,"*.json")) {
            if(Path.GetFileName(p)=="index.json" || Path.GetFileName(p).EndsWith("-index.json"))continue;
            var r=JsonUtility.FromJson<FontProbeRecord>(File.ReadAllText(p));
            records.Add(r.name,r);
        }
        int created=0;
        foreach(var source in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()) {
            FontProbeRecord r;
            if(!records.TryGetValue(source.name,out r) || replacements.ContainsKey(source))continue;
            var target=UnityEngine.Object.Instantiate(source);
            target.name=source.name+" VN Revival probe";
            var punctuation=UnityEngine.Object.Instantiate(source);
            punctuation.name=String.IsNullOrEmpty(r.familyName) ? source.name+" VN Revival punctuation" : r.familyName+" for "+source.name;
            var info=new FaceInfo();
            foreach(var f in typeof(FaceInfo).GetFields())f.SetValue(info,f.GetValue(source.fontInfo));
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!texture.LoadImage(File.ReadAllBytes(Path.Combine(folder,r.atlas))))throw new Exception("PNG load failed");
            texture.name=punctuation.name+" Atlas";
            info.AtlasWidth=texture.width;info.AtlasHeight=texture.height;
            if(!String.IsNullOrEmpty(r.familyName))info.Name=r.familyName;
            var glyphs=r.glyphs!=null && r.glyphs.Length>0 ? r.glyphs : new TMP_Glyph[]{r.glyph};
            foreach(var glyph in glyphs) {
                info.Ascender=Mathf.Max(info.Ascender,glyph.yOffset);
                info.Descender=Mathf.Min(info.Descender,glyph.yOffset-glyph.height);
            }
            info.LineHeight=Mathf.Max(info.LineHeight,info.Ascender-info.Descender);
            punctuation.AddFaceInfo(info);punctuation.AddGlyphInfo(glyphs);
            punctuation.atlas=texture;punctuation.material=new Material(source.material);
            punctuation.material.mainTexture=texture;
            punctuation.material.SetFloat("_TextureWidth",texture.width);
            punctuation.material.SetFloat("_TextureHeight",texture.height);
            if(r.spread>0)punctuation.material.SetFloat("_GradientScale",r.spread+1);
            punctuation.fallbackFontAssets=new List<TMP_FontAsset>();
            punctuation.ReadFontDefinition();
            target.fallbackFontAssets=new List<TMP_FontAsset>{punctuation};
            if(source.fallbackFontAssets!=null)target.fallbackFontAssets.AddRange(source.fallbackFontAssets);
            target.ReadFontDefinition();replacements.Add(source,target);created++;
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
        Debug.Log("POLICE_FONT_PROBE applied cloned fonts="+replacements.Count+" new fonts="+created+" text objects="+count);
    }

    public static void Restore()
    {
        foreach(var text in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
            foreach(var pair in replacements)
                if(text.font==pair.Value) {text.font=pair.Key;break;}
        Debug.Log("POLICE_FONT_PROBE restored original font bindings");
    }
}
