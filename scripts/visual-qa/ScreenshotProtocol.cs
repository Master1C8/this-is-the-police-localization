// Disposable game-thread capture fixture. Never ship this class in a mod/release.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class ScreenshotProtocol
{
    private static string stage = "menu";
    private static bool awaitingOpening;
    private static float openingTextAt = -1;
    private static bool frozenOpening;
    private static string openingObservation="";
    private static bool IntroSeekReady()
    {
        var intro=UnityEngine.Object.FindObjectOfType<IntroVideoMovie>();
        if(intro==null || !IntroVideoMovie.IsPlaying)return false;
        var player=(MoviePlayer)Field(intro,"currentPlayer");
        return player!=null && player.movie!=null && player.lengthSeconds>82f;
    }
    private static StaticInvestigation investigation;
    private static int ExpectedLocale { get { return Int32.Parse(Environment.GetEnvironmentVariable("POLICE_CAPTURE_RUNTIME_VALUE") ?? "1000"); } }
    private static string PublishingLocale { get { return Environment.GetEnvironmentVariable("POLICE_CAPTURE_PUBLISHING_LOCALE") ?? "ru"; } }
    private static object Field(object owner, string name)
    {
        for(Type t = owner.GetType(); t != null; t=t.BaseType) {
            var f=t.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly);
            if(f!=null)return f.GetValue(owner);
        }
        throw new Exception("Capture field absent: "+name);
    }
    private static void LocaleGuard()
    {
        if((int)GameSettings.Current.Language!=ExpectedLocale)throw new Exception("Capture runtime locale mismatch");
    }
    private static void SceneGuard(string expected)
    {
        LocaleGuard();
        if(SceneManager.GetActiveScene().name!=expected)throw new Exception("Expected capture scene "+expected);
    }
    private static void MenuGuard()
    {
        SceneGuard("MainMenu");
        if(!MainMenu.Initialized || IntroVideoMovie.IsPlaying || StoryScenePlayer.IsPlaying || UnityEngine.Object.FindObjectOfType<StartupScreen>()!=null)
            throw new Exception("Main menu not ready");
    }
    public static void Observe()
    {
        // The disposable fixture owns these seven scene states. A native pause
        // menu can obscure a ready shift without changing its roster markers.
        // Resume it through its real Close path, then wait for full disappearance.
        var pause=BaseWindowSingleton<PauseMenu>.Instance;
        if(pause!=null && pause.IsOpen) {
            string root=Environment.GetEnvironmentVariable("POLICE_PROBE_DIR");
            if(!String.IsNullOrEmpty(root))File.AppendAllText(Path.Combine(root,"qa-pause-overlay.log"),Time.realtimeSinceStartup+" native pause closed before guarded capture\n");
            pause.Close();
        }
        if(!awaitingOpening)return;
        var intro=UnityEngine.Object.FindObjectOfType<IntroVideoMovie>();
        if(intro==null || !IntroVideoMovie.IsPlaying)return;
        var subtitles=(SubtitlePlayer)Field(intro,"Subtitles");
        var current=(StorySceneData)Field(subtitles,"currentItem");
        string currentId=current==null ? "<none>" : current.Id;
        string expected=TextDatabase.GetLocalizedText("SCENE1677_TEXT");
        bool textReady=false;var visible=new List<string>();
        foreach(var text in UnityEngine.Object.FindObjectsOfType<TextMeshProUGUI>())
            if(text.gameObject.activeInHierarchy && !String.IsNullOrEmpty(text.text)) {
                visible.Add(text.text);if(text.text==expected)textReady=true;
            }
        string observation=currentId+"\t"+textReady;
        if(observation!=openingObservation) {
            string root=Environment.GetEnvironmentVariable("POLICE_PROBE_DIR");
            if(!String.IsNullOrEmpty(root))File.AppendAllText(Path.Combine(root,"opening-observation.tsv"),Time.realtimeSinceStartup+"\t"+((MoviePlayer)Field(intro,"currentPlayer")).videoTime+"\t"+observation+"\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(expected))+"\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(String.Join("\n",visible.ToArray())))+"\n");
            openingObservation=observation;
        }
        if(current==null || current.Id!="SCENE1677")return;
        // Native timeline, frames, animations and localizer render the target.
        // Slow down on arrival, then pause only after the real caption has settled.
        Time.timeScale=1f;
        if(openingTextAt<0)openingTextAt=Time.realtimeSinceStartup;
        if(textReady && Time.realtimeSinceStartup-openingTextAt>=1.0f) {
            // MoviePlayer.OnGUI draws the decoded framebuffer. Disabling the
            // component removes that drawing and can leave a black capture.
            // Its playhead uses deltaTime, so freeze time while retaining OnGUI.
            Time.timeScale=0f;
            ((AudioSource)Field(intro,"Audio")).Pause();intro.enabled=false;
            frozenOpening=true;awaitingOpening=false;
        }
    }
    public static void Process(string root,string command)
    {
        LocaleGuard();
        if(command=="protocol:state") { WriteState(root);return; }
        if(command=="protocol:test-pause-guard") {
            if(stage!="shift" || !Ready())throw new Exception("Pause guard control requires a ready unobscured shift");
            var pause=BaseWindowSingleton<PauseMenu>.Instance;
            if(pause==null)throw new Exception("Native pause menu unavailable for guard regression");
            pause.Open();
            if(Ready())throw new Exception("Pause overlay incorrectly accepted as capture-ready");
            Observe();
            File.WriteAllText(Path.Combine(root,"qa-pause-guard-test.json"),"{\"negativeControl\":\"native pause overlay rejected\",\"resume\":\"native Close called; controller must await unobscured positive control\"}");
            return;
        }
        if(command.StartsWith("protocol:capture:")) {
            if(!Ready())throw new Exception("Unknown/unready capture state; no screenshot");
            var shaper=Type.GetType("VNRevival.TextShaper, VnrFontRuntime",false);
            if(shaper!=null) {
                var method=shaper.GetMethod("GetUnmappedSpans");
                if(method!=null) {
                    var unknown=(string[])method.Invoke(null,null);
                    if(unknown.Length>0) {File.WriteAllLines(Path.Combine(root,"qa-unmapped-script-spans.txt"),unknown);throw new Exception("Unprepared native script spans; preserve evidence before extending the font map");}
                }
            }
            string name=command.Substring("protocol:capture:".Length);
            string pattern="^"+System.Text.RegularExpressions.Regex.Escape(PublishingLocale)+@"-[0-9]{2}-[a-z0-9-]+\.png$";
            if(!System.Text.RegularExpressions.Regex.IsMatch(name,pattern))throw new Exception("Invalid capture filename");
            string path=Path.Combine(Path.Combine(root,"raw"),name);
            if(File.Exists(path))throw new Exception("Refusing screenshot overwrite");
            if(stage!="opening")Time.timeScale=0f;
            WriteState(root);
            WriteGlyphEvidence(root,name);
            Application.CaptureScreenshot(path);return;
        }
        if(command=="protocol:opening") {
            SceneGuard("Startup");if(!IntroSeekReady())throw new Exception("Native intro video not seek-ready");
            stage="opening";openingTextAt=-1;frozenOpening=false;awaitingOpening=true;
            Time.timeScale=1f;
            var intro=UnityEngine.Object.FindObjectOfType<IntroVideoMovie>();
            var subtitles=(SubtitlePlayer)Field(intro,"Subtitles");
            // Native UpdateSubtitles advances only one item per frame and
            // cannot rewind its cursor when MoviePlayer seeks. Select the
            // exact original timed item before the native ShowNewItem path;
            // do not queue a dozen overlapping hide/show tweens after a seek.
            subtitles.Initialize("SINTRO");
            var data=(List<StorySceneData>)Field(subtitles,"data");
            int targetIndex=data.FindIndex(delegate(StorySceneData item){return item.Id=="SCENE1677";});
            if(targetIndex<0 || data.FindAll(delegate(StorySceneData item){return item.Id=="SCENE1677";}).Count!=1)throw new Exception("Original opening source identity changed");
            // EndTime=0 is the native until-next-item sentinel, not time zero.
            float sourceEnd=data[targetIndex].EndTime>0 ? data[targetIndex].EndTime : (targetIndex+1<data.Count ? data[targetIndex+1].StartTime : ((MoviePlayer)Field(intro,"currentPlayer")).lengthSeconds);
            if(data[targetIndex].StartTime>80.25f || sourceEnd<=80.25f)throw new Exception("Original opening source interval changed");
            typeof(SubtitlePlayer).GetField("currentIndex",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(subtitles,targetIndex-1);
            typeof(SubtitlePlayer).GetField("currentItem",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(subtitles,null);
            ((MoviePlayer)Field(intro,"currentPlayer")).videoTime=80.25f;
            ((AudioSource)Field(intro,"Audio")).time=80.25f;
            subtitles.UpdateSubtitles(80.25f);
            File.WriteAllText(Path.Combine(root,"qa-opening-fixture.txt"),"source=SINTRO\nitem=SCENE1677\nseek=80.25\nnativeIndex="+targetIndex+"\nstart="+data[targetIndex].StartTime+"\nrawEnd="+data[targetIndex].EndTime+"\neffectiveEnd="+sourceEnd+"\npath=Native Initialize and UpdateSubtitles; original source interval, wording and movie unchanged\n");
            return;
        }
        if(command=="protocol:menu") {
            if(stage!="opening" || !frozenOpening)throw new Exception("Expected captured native opening");
            var intro=UnityEngine.Object.FindObjectOfType<IntroVideoMovie>();
            if(intro==null || !IntroVideoMovie.IsPlaying)throw new Exception("Native intro missing");
            intro.enabled=true;((MoviePlayer)Field(intro,"currentPlayer")).enabled=true;intro.Skip();
            Time.timeScale=1f;stage="menu";return;
        }
        if(command=="protocol:newspapers") {
            MenuGuard();Time.timeScale=1f;UnityEngine.Random.InitState(1541);
            GameSettings.Current.Tutorial.IsEnabled=false;
            GameManager.NewGame();GameManager.InitializeNewDay();
            if(GameManager.State.Employees.Employees.Count<8)throw new Exception("Initial native roster not populated");
            GameManager.State.Day=15;
            stage="newspapers";GameLevelManager.LoadLevel("DayStart",false);return;
        }
        if(command=="protocol:shift") {
            SceneGuard("DayStart");if(!Ready())throw new Exception("Newspapers not settled");
            // A fixed capture roster, not a simulation of skipped campaign days.
            // Neutralize procedural absences/complaints only in disposable memory.
            GameManager.State.Employees.AbsentEmployees.Clear();
            foreach(var employee in GameManager.State.Employees.CurrentShift) {
                foreach(var name in new string[]{"IsDrunk","IsAbsentWitoutProperReason"})
                    typeof(Employee).GetProperty(name).GetSetMethod(true).Invoke(employee,new object[]{false});
                typeof(Employee).GetProperty("IsWorkingToday").GetSetMethod(true).Invoke(employee,new object[]{true});
                typeof(Employee).GetProperty("FamilyProblemSeverity").GetSetMethod(true).Invoke(employee,new object[]{0});
                typeof(Employee).GetProperty("Energy").GetSetMethod(true).Invoke(employee,new object[]{100});
            }
            Time.timeScale=1f;stage="shift";GameLevelManager.LoadLevel("ShiftStart",false);return;
        }
        if(command=="protocol:music") {
            SceneGuard("ShiftStart");if(!Ready())throw new Exception("Shift not ready");
            Time.timeScale=1f;stage="music";GameLevelManager.LoadLevel("MusicRoom",false);return;
        }
        if(command=="protocol:catalog-open") {
            SceneGuard("MusicRoom");
            if(MusicRoom.Instance==null || CatalogWindow.Instance==null)throw new Exception("Music room not initialized");
            Time.timeScale=1f;stage="catalog-cover";CatalogWindow.Instance.Open();return;
        }
        if(command=="protocol:catalog-expand") {
            SceneGuard("MusicRoom");
            if(!CatalogWindow.Instance.IsOpen || !CatalogWindow.Instance.CompletelyOpen || CatalogWindow.Instance.Pages.TurningPage || CatalogWindow.Instance.Pages.CurrentPageIndex!=0)
                throw new Exception("Expected settled catalog cover");
            stage="catalog";CatalogWindow.Instance.Pages.FlipToNextPage();return;
        }
        if(command=="protocol:map") {
            SceneGuard("MusicRoom");if(!Ready())throw new Exception("Catalog not ready");
            Time.timeScale=1f;stage="map";GameLevelManager.LoadLevel("Map",false);return;
        }
        if(command=="protocol:necklace") {
            SceneGuard("Map");if(!Ready())throw new Exception("Map not ready");
            Time.timeScale=1f;investigation=new StaticInvestigation();
            var data=InvestigationDatabase.Instance["INVEST0006"];investigation.Initialize(data);
            // Reproduce the video's existing solved sequence as a disposable
            // in-memory fixture; no mission outcomes, rewards or save writes.
            investigation.FramesFound.Clear();investigation.FramesOnTheWall.Clear();
            foreach(var frame in data.CorrectOrder) {investigation.FramesFound.Add(frame);investigation.FramesOnTheWall.Add(frame);}
            typeof(Investigation).GetProperty("SequenceIsSolved").GetSetMethod(true).Invoke(investigation,new object[]{true});
            investigation.NewFramesCount=0;stage="necklace-initializing";
            BaseWindowSingleton<InvestigationScreen>.Instance.Show(investigation,null);return;
        }
        if(command=="protocol:necklace-select") {
            SceneGuard("Map");var window=BaseWindowSingleton<InvestigationScreen>.Instance;
            if(window.Investigation!=investigation || !(bool)Field(window,"initialized"))throw new Exception("Investigation not initialized");
            var labels=(TextMeshProUGUI[])Field(window,"Witnesses");
            var toggle=labels[1].GetComponentInParent<Toggle>();if(toggle==null)throw new Exception("Necklace clue toggle absent");
            toggle.isOn=true;stage="necklace";return;
        }
        throw new Exception("Unsupported bounded capture command");
    }
    private static bool Ready()
    {
        var pause=BaseWindowSingleton<PauseMenu>.Instance;
        if(pause!=null && pause.gameObject.activeInHierarchy)return false;
        string scene=SceneManager.GetActiveScene().name;
        if(stage=="opening")return frozenOpening && IntroVideoMovie.IsPlaying;
        if(stage=="menu")return scene=="MainMenu" && MainMenu.Initialized && !IntroVideoMovie.IsPlaying && !StoryScenePlayer.IsPlaying && UnityEngine.Object.FindObjectOfType<StartupScreen>()==null;
        if(stage=="newspapers") {
            if(scene!="DayStart" || GameManager.State.Day!=16)return false;
            var screen=UnityEngine.Object.FindObjectOfType<NewspaperScreen>();
            if(screen==null || !((Button)Field(screen,"GoToWorkButton")).interactable)return false;
            var papers=(Newspaper[])Field(screen,"Newspapers");
            return papers.Length==3 && papers[0].gameObject.activeInHierarchy && papers[1].gameObject.activeInHierarchy && papers[2].gameObject.activeInHierarchy;
        }
        if(stage=="shift") {
            var window=UnityEngine.Object.FindObjectOfType<ShiftWindow>();
            int expected=GameManager.State.Employees.CurrentShift.Count;
            return scene=="ShiftStart" && expected>0 && window!=null && window.CompletelyOpen && ((Button)Field(window,"StartButton")).interactable && UnityEngine.Object.FindObjectsOfType<EmployeeCard>().Length==expected;
        }
        if(stage=="music")return scene=="MusicRoom" && MusicRoom.Instance!=null && CatalogWindow.Instance!=null;
        if(stage=="catalog-cover" || stage=="catalog") {
            var window=CatalogWindow.Instance;
            return scene=="MusicRoom" && window!=null && window.IsOpen && window.CompletelyOpen && !window.Pages.TurningPage && window.Pages.CurrentPageIndex==(stage=="catalog"?1:0);
        }
        if(stage=="map") {
            if(scene!="Map" || MapCardList.Instance==null || WindowManager.TopMostWindow!=null)return false;
            var expected=new HashSet<string>();var rendered=new HashSet<string>();
            foreach(var employee in GameManager.State.Employees.CurrentShift)
                if(employee.Type==ResourceTypes.Officer && employee.IsWorkingToday)expected.Add(employee.Id);
            foreach(var card in UnityEngine.Object.FindObjectsOfType<ResourceCard>()) {
                var employee=card.Resource as Employee;
                if(employee!=null && employee.Type==ResourceTypes.Officer)rendered.Add(employee.Id);
            }
            return expected.Count>0 && expected.SetEquals(rendered);
        }
        if(stage=="necklace-initializing" || stage=="necklace") {
            var window=BaseWindowSingleton<InvestigationScreen>.Instance;
            if(scene!="Map" || window==null || !window.IsOpen || !window.CompletelyOpen || window.Investigation!=investigation || !(bool)Field(window,"initialized"))return false;
            if(stage=="necklace-initializing")return true;
            return ((TextMeshProUGUI)Field(window,"Title")).text==TextDatabase.GetLocalizedText("INVEST0006_TITLE") && ((TextMeshProUGUI)Field(window,"ClueText")).text==TextDatabase.GetLocalizedText("INVEST0006_CLUE2");
        }
        return false;
    }
    private static void WriteGlyphEvidence(string root,string filename)
    {
        var lines=new StringBuilder();
        var missing=new List<string>();
        var shapeType=Type.GetType("VNRevival.TextShaper, VnrFontRuntime");
        var shape=shapeType==null?null:shapeType.GetMethod("Shape");
        lines.AppendLine("object\trtl\tlogicalBase64\tbufferCodepoints\tfontNamesBase64\tfontSize\trectWidth\trectHeight\talignment\tlineExtents");
        foreach(var text in UnityEngine.Object.FindObjectsOfType<TMP_Text>()) {
            if(!text.gameObject.activeInHierarchy || String.IsNullOrEmpty(text.text))continue;
            var buffer=(int[])Field(text,"m_char_buffer");var codes=new List<string>();
            if(buffer!=null)foreach(int cp in buffer){if(cp==0)break;codes.Add(cp.ToString("X4"));}
            // Legacy TMP silently mutates unreachable glyphs into spaces.
            // Compare the unchanged logical text's prepared buffer with its
            // native result, beyond mere source-font union coverage.
            string expected=shape==null?text.text:(string)shape.Invoke(null,new object[]{text.text});
            if(buffer!=null && expected.Length==codes.Count) {
                bool tag=false;
                for(int i=0;i<expected.Length;i++) {
                    char c=expected[i];if(c=='<')tag=true;
                    if(!tag && c>127 && !Char.IsWhiteSpace(c) && buffer[i]==32)
                        missing.Add(text.name+": U+"+((int)c).ToString("X4")+" replaced by space at "+i);
                    if(c=='>')tag=false;
                }
            }
            var fonts=new HashSet<string>();
            if(text.textInfo!=null && text.textInfo.characterInfo!=null)
                foreach(var info in text.textInfo.characterInfo)if(info.fontAsset!=null)fonts.Add(info.fontAsset.name);
            var rect=text.GetComponent<RectTransform>();
            var extents=new List<string>();
            if(text.textInfo!=null && text.textInfo.lineInfo!=null)
                for(int i=0;i<text.textInfo.lineCount;i++) {
                    var line=text.textInfo.lineInfo[i];
                    extents.Add(line.lineExtents.min.x.ToString(System.Globalization.CultureInfo.InvariantCulture)+":"+line.lineExtents.max.x.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
            lines.AppendLine(text.name.Replace("\t"," ")+"\t"+text.isRightToLeftText+"\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(text.text))+"\t"+String.Join(",",codes.ToArray())+"\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(String.Join("|",new List<string>(fonts).ToArray())))+"\t"+text.fontSize+"\t"+(rect==null?0:rect.rect.width)+"\t"+(rect==null?0:rect.rect.height)+"\t"+text.alignment+"\t"+String.Join(";",extents.ToArray()));
        }
        File.WriteAllText(Path.Combine(root,filename+".glyphs.tsv"),lines.ToString());
        if(missing.Count>0) {
            File.WriteAllLines(Path.Combine(root,filename+".missing-glyphs.txt"),missing.ToArray());
            throw new Exception("Native renderer replaced locale glyphs with spaces; frame rejected");
        }
    }

    private static void WriteState(string root)
    {
        var s=new StringBuilder();s.AppendLine("protocol=seven-screens-v1");
        s.AppendLine("locale="+GameSettings.Current.Language);s.AppendLine("runtimeValue="+(int)GameSettings.Current.Language);
        s.AppendLine("publishingLocale="+PublishingLocale);s.AppendLine("stage="+stage);s.AppendLine("ready="+Ready());
        s.AppendLine("scene="+SceneManager.GetActiveScene().name);s.AppendLine("width="+Screen.width);s.AppendLine("height="+Screen.height);
        s.AppendLine("timeScale="+Time.timeScale);s.AppendLine("day="+(GameManager.GameInitialized?GameManager.State.Day:-1));
        s.AppendLine("employeeCards="+UnityEngine.Object.FindObjectsOfType<EmployeeCard>().Length);
        s.AppendLine("resourceCards="+UnityEngine.Object.FindObjectsOfType<ResourceCard>().Length);
        s.AppendLine("storyPlaying="+StoryScenePlayer.IsPlaying);
        s.AppendLine("introSeekReady="+IntroSeekReady());
        var intro=UnityEngine.Object.FindObjectOfType<IntroVideoMovie>();
        if(intro!=null && IntroVideoMovie.IsPlaying) {
            var video=(MoviePlayer)Field(intro,"currentPlayer");var subtitles=(SubtitlePlayer)Field(intro,"Subtitles");
            var current=(StorySceneData)Field(subtitles,"currentItem");
            s.AppendLine("introVideoTime="+(video==null?-1:video.videoTime));
            s.AppendLine("introSubtitle="+(current==null?"null":current.Id));
        }
        var player=UnityEngine.Object.FindObjectOfType<StoryScenePlayer>();
        if(player!=null) {
            var request=(ResourceRequest)Field(player,"request");
            s.AppendLine("storyRequest="+(request==null?"null":request.isDone+" progress="+request.progress));
        }
        var story=UnityEngine.Object.FindObjectOfType<StoryScene>();
        if(story!=null) {
            var item=(StorySceneData)Field(story,"currentItem");
            s.AppendLine("storyId="+Field(story,"SceneId"));s.AppendLine("storyTime="+Field(story,"time"));
            s.AppendLine("storyItem="+(item==null?"null":item.Id));s.AppendLine("storyPaused="+Field(story,"isPaused"));
        }
        if(stage=="catalog" || stage=="catalog-cover")s.AppendLine("catalogPage="+CatalogWindow.Instance.Pages.CurrentPageIndex+" turning="+CatalogWindow.Instance.Pages.TurningPage);
        foreach(var text in UnityEngine.Object.FindObjectsOfType<TextMeshProUGUI>())
            if(text.gameObject.activeInHierarchy && !String.IsNullOrEmpty(text.text))s.AppendLine("text="+text.text.Replace("\n","\\n"));
        File.WriteAllText(Path.Combine(root,"qa-capture-state.txt"),s.ToString());
    }
}
