using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;

[Serializable]
public class VnrFontRecord {
    public string name; public string atlas; public TMP_Glyph glyph;
    public TMP_Glyph[] glyphs; public string familyName; public float spread;
}

// Locale-scoped runtime assets. Original serialized fonts and atlases stay intact.
public static class VnrFontRuntime {
    private const string Prefix="VNRevival.Fonts.";
    private static readonly Dictionary<string,VnrFontRecord> records=new Dictionary<string,VnrFontRecord>();
    private static readonly Dictionary<TMP_FontAsset,TMP_FontAsset> replacements=new Dictionary<TMP_FontAsset,TMP_FontAsset>();
    private static readonly Dictionary<TMP_FontAsset,TMP_FontAsset> originals=new Dictionary<TMP_FontAsset,TMP_FontAsset>();
    private static bool loaded;
    private static bool active;
    public static bool Active { get { return active; } }
    public static int CloneCount { get { return replacements.Count; } }

    private static byte[] ReadResource(string name) {
        using(var input=typeof(VnrFontRuntime).Assembly.GetManifestResourceStream(Prefix+name)) {
            if(input==null)throw new IOException("Missing packaged font resource: "+name);
            using(var output=new MemoryStream()) {var buffer=new byte[8192];int count;while((count=input.Read(buffer,0,buffer.Length))>0)output.Write(buffer,0,count);return output.ToArray();}
        }
    }
    private static void LoadRecords() {
        if(loaded)return;
        var pending=new Dictionary<string,VnrFontRecord>();
        foreach(string resource in typeof(VnrFontRuntime).Assembly.GetManifestResourceNames()) {
            if(!resource.StartsWith(Prefix,StringComparison.Ordinal) || !resource.EndsWith(".json",StringComparison.Ordinal))continue;
            string file=resource.Substring(Prefix.Length);
            var record=JsonUtility.FromJson<VnrFontRecord>(System.Text.Encoding.UTF8.GetString(ReadResource(file)));
            if(record==null || String.IsNullOrEmpty(record.name) || String.IsNullOrEmpty(record.atlas))
                throw new IOException("Invalid packaged font record: "+file);
            pending.Add(record.name,record);
        }
        if(pending.Count!=15)throw new IOException("Expected fifteen packaged font records");
        foreach(var item in pending)records.Add(item.Key,item.Value);
        loaded=true;
    }
    public static TMP_FontAsset ResolveFont(TMP_FontAsset source) {
        if(source==null)return source;
        TMP_FontAsset original;
        if(originals.TryGetValue(source,out original))return active ? source : original;
        if(!active)return source;
        LoadRecords();
        TMP_FontAsset target;
        if(replacements.TryGetValue(source,out target))return target;
        VnrFontRecord record;
        if(!records.TryGetValue(source.name,out record))return source;
        var glyphs=record.glyphs!=null && record.glyphs.Length>0 ? record.glyphs : new TMP_Glyph[]{record.glyph};
        foreach(var glyph in glyphs)if(glyph==null)throw new IOException("Missing glyph: "+source.name);
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!texture.LoadImage(ReadResource(record.atlas)))throw new IOException("Invalid font PNG: "+record.atlas);
        texture.hideFlags=HideFlags.HideAndDontSave;
        var punctuation=UnityEngine.Object.Instantiate(source);
        punctuation.hideFlags=HideFlags.HideAndDontSave;
        punctuation.name=(String.IsNullOrEmpty(record.familyName) ? source.name+" VN Revival punctuation" : record.familyName+" for "+source.name);
        texture.name=punctuation.name+" Atlas";
        var info=new FaceInfo();
        foreach(var field in typeof(FaceInfo).GetFields())field.SetValue(info,field.GetValue(source.fontInfo));
        info.AtlasWidth=texture.width;info.AtlasHeight=texture.height;
        if(!String.IsNullOrEmpty(record.familyName))info.Name=record.familyName;
        foreach(var glyph in glyphs) {info.Ascender=Mathf.Max(info.Ascender,glyph.yOffset);info.Descender=Mathf.Min(info.Descender,glyph.yOffset-glyph.height);}
        info.LineHeight=Mathf.Max(info.LineHeight,info.Ascender-info.Descender);
        punctuation.AddFaceInfo(info);punctuation.AddGlyphInfo(glyphs);punctuation.atlas=texture;
        punctuation.material=new Material(source.material);
        punctuation.material.hideFlags=HideFlags.HideAndDontSave;
        punctuation.material.mainTexture=texture;
        punctuation.material.SetFloat("_TextureWidth",texture.width);punctuation.material.SetFloat("_TextureHeight",texture.height);
        if(record.spread>0)punctuation.material.SetFloat("_GradientScale",record.spread+1);
        punctuation.fallbackFontAssets=new List<TMP_FontAsset>();punctuation.ReadFontDefinition();
        target=UnityEngine.Object.Instantiate(source);
        target.hideFlags=HideFlags.HideAndDontSave;target.name=source.name+" VN Revival";
        target.fallbackFontAssets=new List<TMP_FontAsset>{punctuation};
        // Register before following fallback links: native chains may contain cycles.
        replacements.Add(source,target);originals.Add(target,source);
        if(source.fallbackFontAssets!=null)
            foreach(var fallback in source.fallbackFontAssets)target.fallbackFontAssets.Add(ResolveFont(fallback));
        target.ReadFontDefinition();
        Debug.Log("VNR_FONT created="+source.name);
        return target;
    }
    public static void ApplyTo(TMP_Text text) {
        if(text==null)return;
        var next=ResolveFont(text.font);
        if(next!=text.font)text.font=next;
    }
    public static void UpdateLanguage(int language) {
        active=language==1000;
        if(active)LoadRecords();
        foreach(var text in Resources.FindObjectsOfTypeAll<TMP_Text>())ApplyTo(text);
        Debug.Log("VNR_FONT locale="+language+" active="+active+" cloned="+replacements.Count);
    }
}
