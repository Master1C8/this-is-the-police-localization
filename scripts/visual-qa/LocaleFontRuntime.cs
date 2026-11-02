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
    public float pointSize; public float capHeight; public float ascender; public float descender;
    public float catalogScale;
    public int atlasSize;
}

// Locale-scoped runtime assets. Original serialized fonts and atlases stay intact.
public static class VnrFontRuntime {
    private const string Prefix="VNRevival.Fonts.";
    private static readonly Dictionary<string,VnrFontRecord> records=new Dictionary<string,VnrFontRecord>();
    private static readonly Dictionary<TMP_FontAsset,TMP_FontAsset> replacements=new Dictionary<TMP_FontAsset,TMP_FontAsset>();
    private static readonly Dictionary<TMP_FontAsset,TMP_FontAsset> originals=new Dictionary<TMP_FontAsset,TMP_FontAsset>();
    private static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
    private static readonly Dictionary<TMP_Text,float[]> catalogSizes=new Dictionary<TMP_Text,float[]>();
    private static readonly Dictionary<TMP_Text,bool> catalogWrapping=new Dictionary<TMP_Text,bool>();
    private static readonly Dictionary<TMP_Text,float[]> cardTitleSizes=new Dictionary<TMP_Text,float[]>();
    private static readonly Dictionary<TMP_Text,UnityEngine.UI.LayoutElement> badgeLayouts=new Dictionary<TMP_Text,UnityEngine.UI.LayoutElement>();
    private static readonly HashSet<TMP_Text> addedBadgeLayouts=new HashSet<TMP_Text>();
    private static readonly Dictionary<TMP_Text,float[]> badgeLayoutSizes=new Dictionary<TMP_Text,float[]>();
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
        int baseRecords=0;
        foreach(var key in pending.Keys) {
            if(!key.StartsWith("*:",StringComparison.Ordinal))baseRecords++;
            else if(!pending.ContainsKey(key.Substring(2)))throw new IOException("Unknown fallback face: "+key);
        }
        if(baseRecords!=16 || !pending.ContainsKey("*"))throw new IOException("Expected fifteen original records and one locale fallback");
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
        if(!records.TryGetValue(source.name,out record))record=records["*"];
        var glyphs=record.glyphs!=null && record.glyphs.Length>0 ? record.glyphs : new TMP_Glyph[]{record.glyph};
        foreach(var glyph in glyphs)if(glyph==null)throw new IOException("Missing glyph: "+source.name);
        Texture2D texture;
        if(!textures.TryGetValue(record.atlas,out texture)) {
            if(record.atlasSize>SystemInfo.maxTextureSize)throw new IOException("Locale atlas exceeds native GPU texture limit");
            texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!texture.LoadImage(ReadResource(record.atlas)))throw new IOException("Invalid font PNG: "+record.atlas);
            texture.hideFlags=HideFlags.HideAndDontSave;textures.Add(record.atlas,texture);
        }
        var punctuation=UnityEngine.Object.Instantiate(source);
        punctuation.hideFlags=HideFlags.HideAndDontSave;
        punctuation.name=(String.IsNullOrEmpty(record.familyName) ? source.name+" VN Revival punctuation" : record.familyName+" for "+source.name);
        texture.name=punctuation.name+" Atlas";
        var info=new FaceInfo();
        foreach(var field in typeof(FaceInfo).GetFields())field.SetValue(info,field.GetValue(source.fontInfo));
        if(record.pointSize>0) {
            info.PointSize=record.pointSize;info.Scale=1;info.Baseline=0;
            info.CapHeight=record.capHeight;info.Ascender=record.ascender;info.Descender=record.descender;
            info.LineHeight=Mathf.Max(record.pointSize*1.2f,record.ascender-record.descender);
        }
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
        if(record.name!="*" && !record.name.StartsWith("*:",StringComparison.Ordinal)) {
            // The shared record is reached only after all existing glyphs and
            // fallback routes. Build it without recursively cloning this face.
            target.fallbackFontAssets.Add(CreateShared(source));
        }
        target.ReadFontDefinition();
        Debug.Log("VNR_FONT created="+source.name);
        return target;
    }
    public static void ApplyTo(TMP_Text text) {
        if(text==null)return;
        // Native labels are reused when switching out of the installed locale.
        // Restore adapter-owned direction even before their next geometry pass.
        if(!active)VNRevival.TextShaper.RestoreDirection(text);
        var next=ResolveFont(text.font);
        if(next!=text.font)text.font=next;
        // Resource cards keep a fixed header rectangle. Let native TMP fit
        // long localized unit names inside it instead of drawing over edges.
        float[] header;
        bool resourceTitle=text.name=="Title" && text.GetComponentInParent<ResourceCard>()!=null;
        bool buttonLabel=text.name=="Text" && text.GetComponentInParent<UnityEngine.UI.Button>()!=null;
        var localizer=text.GetComponent<UITextLocalizer>();
        bool badgeTitle=localizer!=null && (string)typeof(UITextLocalizer).GetField("TextId",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(localizer)=="Badges";
        // Native title uses preferred-width layout, so auto-size alone never
        // sees a finite budget. Bound its child to the existing window width
        // minus the native title padding; preserve wording, anchors and panel.
        if(active && badgeTitle && text.transform.parent!=null && text.transform.parent.parent!=null) {
            var group=text.transform.parent.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            var window=text.transform.parent.parent as RectTransform;
            if(group!=null && window!=null && window.rect.width>0) {
                UnityEngine.UI.LayoutElement layout;
                if(!badgeLayouts.TryGetValue(text,out layout)) {
                    layout=text.GetComponent<UnityEngine.UI.LayoutElement>();
                    if(layout==null){layout=text.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();addedBadgeLayouts.Add(text);}
                    badgeLayouts.Add(text,layout);
                    badgeLayoutSizes.Add(text,new float[]{layout.minWidth,layout.preferredWidth,layout.flexibleWidth});
                }
                layout.minWidth=0;layout.preferredWidth=Mathf.Max(1,window.rect.width-group.padding.horizontal);layout.flexibleWidth=0;
            }
        } else if(badgeLayouts.ContainsKey(text)) {
            var layout=badgeLayouts[text];var size=badgeLayoutSizes[text];
            layout.minWidth=size[0];layout.preferredWidth=size[1];layout.flexibleWidth=size[2];
            if(addedBadgeLayouts.Remove(text))UnityEngine.Object.Destroy(layout);
            badgeLayouts.Remove(text);badgeLayoutSizes.Remove(text);
        }
        if(active && (resourceTitle || buttonLabel || badgeTitle)) {
            if(!cardTitleSizes.TryGetValue(text,out header)) {
                header=new float[]{text.fontSize,text.fontSizeMin,text.fontSizeMax,text.enableAutoSizing?1:0};cardTitleSizes.Add(text,header);
            }
            text.fontSizeMax=header[0];text.fontSizeMin=Mathf.Min(resourceTitle?8:16,header[0]);text.enableAutoSizing=true;
        } else if(cardTitleSizes.TryGetValue(text,out header)) {
            text.enableAutoSizing=header[3]>0;text.fontSizeMin=header[1];text.fontSizeMax=header[2];text.fontSize=header[0];
        }
        // Keep the fixed native three-record page and its prices. Arabic's
        // font has larger vertical metrics than the Latin condensed face.
        // Apply an explicit, corpus-bound card scale, never edit wording or
        // crop a screenshot. Restore original sizes when leaving this locale.
        var item=text.GetComponentInParent<CatalogItem>();
        bool card=item!=null && text.GetComponentInParent<ConfirmationMessage>()==null && text!=CatalogField(item,"Price") && text!=CatalogField(item,"PriceCrossed");
        float scale=active && loaded && records["*"].catalogScale>0 ? records["*"].catalogScale : 1;
        float[] original;
        if(card && scale!=1) {
            if(!catalogSizes.TryGetValue(text,out original)) {original=new float[]{text.fontSize,text.fontSizeMin,text.fontSizeMax};catalogSizes.Add(text,original);}
            text.fontSizeMin=original[1]*scale;text.fontSizeMax=original[2]*scale;text.fontSize=original[0]*scale;
        } else if(catalogSizes.TryGetValue(text,out original)) {
            text.fontSizeMin=original[1];text.fontSizeMax=original[2];text.fontSize=original[0];
        }
        // Title/by is a horizontal native row even when no metric scale is
        // requested. Wrapping its title can put the third heading above its card.
        if(card && active && text==CatalogField(item,"Title")) {
            if(!catalogWrapping.ContainsKey(text))catalogWrapping.Add(text,text.enableWordWrapping);
            text.enableWordWrapping=false;
        } else {
            bool wrapping;if(catalogWrapping.TryGetValue(text,out wrapping))text.enableWordWrapping=wrapping;
        }
    }
    private static TMP_Text CatalogField(CatalogItem item,string name) {
        return (TMP_Text)typeof(CatalogItem).GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(item);
    }
    public static void UpdateLanguage(int language) {
        active=language==LOCALE_ID;
        if(active && !(System.Threading.Thread.CurrentThread.CurrentCulture.DateTimeFormat.Calendar is System.Globalization.GregorianCalendar)) {
            // Localize native month/day names without changing the story's
            // Gregorian dates into Hijri, Persian or Buddhist calendar dates.
            var culture=(System.Globalization.CultureInfo)System.Threading.Thread.CurrentThread.CurrentCulture.Clone();
            System.Globalization.Calendar gregorian=null;
            foreach(var calendar in culture.OptionalCalendars)if(calendar is System.Globalization.GregorianCalendar){gregorian=calendar;break;}
            if(gregorian==null)throw new IOException("Gregorian calendar unavailable for game dates");
            culture.DateTimeFormat.Calendar=gregorian;System.Threading.Thread.CurrentThread.CurrentCulture=culture;
        }
        if(active)LoadRecords();
        foreach(var text in Resources.FindObjectsOfTypeAll<TMP_Text>())ApplyTo(text);
        Debug.Log("VNR_FONT locale="+language+" active="+active+" cloned="+replacements.Count);
    }

    private static readonly Dictionary<Material,TMP_FontAsset> shared=new Dictionary<Material,TMP_FontAsset>();
    private static TMP_FontAsset CreateShared(TMP_FontAsset source) {
        TMP_FontAsset cached;if(shared.TryGetValue(source.material,out cached))return cached;
        // A temporary name chooses the wildcard record. No serialized asset is
        // altered; the cache guarantees one construction per source material.
        var seed=UnityEngine.Object.Instantiate(source);
        seed.name=records.ContainsKey("*:"+source.name) ? "*:"+source.name : "VNRevivalSharedSeed";
        seed.fallbackFontAssets=new List<TMP_FontAsset>();
        var result=ResolveFont(seed);
        // This game's legacy TMP searches direct fallbacks only. Return the
        // actual additive glyph asset, not a wrapper whose second-level
        // fallback contains it (that silently replaces ș/ț with spaces).
        var additive=result.fallbackFontAssets[0];
        originals[additive]=source;
        shared.Add(source.material,additive);return additive;
    }
}
