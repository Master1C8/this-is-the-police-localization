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
    private static string bootMarker="";
    private static PoliceProbePump pump;
    private static int storyChoiceResult = -1;
    private static string storyBranch = "";
    private static TextQuest boundedQuest;
    private static string boundedQuestCallback = "";
    private static BacklogMessage boundedMessage;
    private static string messageStage = "";
    private static string messageEvents = "";
    private static string errorFixture = "";
    private static string vizorFixture = "native";
    private static object ReadField(object owner, string name) { return owner.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(owner); }
    private static string Local(string id) { return TextDatabase.GetLocalizedText(id); }
    private static VizorInfo NativeVizorInfo()
    {
        VizorInfo result=null;
        foreach(var info in Resources.FindObjectsOfTypeAll<VizorInfo>())
            if(info.name.EndsWith("(Clone)")) {if(result!=null)throw new Exception("Ambiguous native Vizor clone");result=info;}
        if(result==null)throw new Exception("Native Vizor clone absent");
        return result;
    }
    private static System.Collections.IEnumerator FreezeVizor(VizorInfo info)
    {
        yield return null;yield return null;yield return null;
        info.gameObject.SetActive(false);
    }
    private static void RequireReadyMenu()
    {
        if(SceneManager.GetActiveScene().name!="MainMenu" || !MainMenu.Initialized || IntroVideoMovie.IsPlaying || UnityEngine.Object.FindObjectOfType<StartupScreen>()!=null || StoryScenePlayer.IsPlaying)
            throw new Exception("Fixture requires settled MainMenu after startup/intro, with no story playing");
    }
    public static void Tick()
    {
        if(pump!=null)return;
        // The original InputManager may leave the scene after Startup. Keep
        // the QA observer alive independently; never change production input.
        var owner=new GameObject("VNRevivalTemporaryQAPump");
        UnityEngine.Object.DontDestroyOnLoad(owner);
        pump=owner.AddComponent<PoliceProbePump>();
    }
    public static void ProcessFrame()
    {
        ScreenshotProtocol.Observe();
        if (++frames % 15 != 0) return;
        string root = Environment.GetEnvironmentVariable("POLICE_PROBE_DIR");
        if (String.IsNullOrEmpty(root)) return;
        if(GameSettings.Current!=null) {
            // Unity's disk log can remain buffered until shutdown. Publish a
            // fresh game-thread marker instead of using log flushing as a
            // readiness dependency. No command or owner setting is changed.
            string marker="locale="+GameSettings.Current.Language+"\nruntimeValue="+(int)GameSettings.Current.Language+"\nculture="+System.Threading.Thread.CurrentThread.CurrentCulture.Name+"\nscene="+SceneManager.GetActiveScene().name+"\n";
            if(marker!=bootMarker) {File.WriteAllText(Path.Combine(root,"qa-runtime-ready.txt"),marker);bootMarker=marker;}
        }
        string request = Path.Combine(root, "qa-command.txt");
        if (!File.Exists(request)) return;
        string payload = File.ReadAllText(request).Trim();
        int separator=payload.IndexOf('|');
        // Legacy writers exposed a zero-length file before flushing payload.
        // Never consume or acknowledge an incomplete/non-correlatable request.
        if(separator!=32 || !System.Text.RegularExpressions.Regex.IsMatch(payload.Substring(0,separator),"^[0-9a-f]{32}$") || payload.Length==separator+1)return;
        string command=separator<0 ? payload : payload.Substring(separator+1);
        File.Delete(request);
        try
        {
            if (command.StartsWith("direction:")) { RequireReadyMenu(); DirectionContracts.Process(root,command); }
            else if (command.StartsWith("protocol:")) ScreenshotProtocol.Process(root,command);
            else if (command == "snapshot")
            {
                var s = new StringBuilder();
                s.AppendLine("locale=" + GameSettings.Current.Language);
                s.AppendLine("scene="+SceneManager.GetActiveScene().name);
                s.AppendLine("mainMenuInitialized="+MainMenu.Initialized+" introPlaying="+IntroVideoMovie.IsPlaying+" startupPresent="+(UnityEngine.Object.FindObjectOfType<StartupScreen>()!=null));
                s.AppendLine("languageCount="+TextDatabase.Instance.Languages.Length);
                foreach (var g in UnityEngine.Object.FindObjectsOfType<MainMenuGroup>())
                    s.AppendLine("group="+g.name);
                var key = typeof(UITextLocalizer).GetField("TextId", BindingFlags.NonPublic|BindingFlags.Instance);
                foreach (var l in UnityEngine.Object.FindObjectsOfType<UITextLocalizer>())
                    s.AppendLine("label="+key.GetValue(l)+"; object="+l.gameObject.name);
                File.WriteAllText(Path.Combine(root,"qa-state.txt"),s.ToString());
            }
            else if (command == "font-probe") FontProbe.Apply(root);
            else if (command == "extensions:contracts") { RequireReadyMenu(); ExtensionContracts.Run(root); }
            else if (command == "font-runtime:contracts") { RequireReadyMenu(); PersistentFontContracts.Run(root); }
            else if(command=="startup:skip")
            {
                var movie=UnityEngine.Object.FindObjectOfType<IntroVideoMovie>();
                if(UnityEngine.Object.FindObjectOfType<StartupScreen>()==null || movie==null || !IntroVideoMovie.IsPlaying)throw new Exception("Expected active native startup intro");
                movie.Skip();
            }
            else if(command=="story:S05")
            {
                RequireReadyMenu();
                if((int)GameSettings.Current.Language!=1000 || StoryScenePlayer.IsPlaying)throw new Exception("Expected custom locale and no active story");
                if(!GameManager.GameInitialized)GameManager.NewGame();
                storyChoiceResult=-1;storyBranch="";
                // Disposable renderer route: actual S05 callback value selects
                // the same branch resource as DayStartScreen. No campaign save.
                StoryScenePlayer.PlayScene("S05",delegate(int result) {
                    storyChoiceResult=result;
                    if(result!=1 && result!=2)throw new Exception("Unexpected S05 choice");
                    storyBranch=result==1 ? "S05-1" : "S05-2";
                    File.WriteAllText(Path.Combine(root,"qa-story-callback.txt"),"result="+result+" branch="+storyBranch);
                    StoryScenePlayer.PlayScene(storyBranch,null);
                });
            }
            else if(command=="story:skip")
            {
                var player=UnityEngine.Object.FindObjectOfType<StoryScenePlayer>();
                var scene=UnityEngine.Object.FindObjectOfType<StoryScene>();
                if(player==null || scene==null || (string)typeof(StoryScene).GetField("SceneId",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(scene)!="S05")throw new Exception("Expected active S05");
                player.Skip();
            }
            else if(command=="story:state")
            {
                var s=new StringBuilder();s.AppendLine("choiceResult="+storyChoiceResult+" branch="+storyBranch);
                s.AppendLine("isPlaying="+StoryScenePlayer.IsPlaying+" locale="+GameSettings.Current.Language+" scene="+SceneManager.GetActiveScene().name+" timeScale="+Time.timeScale);
                var owner=(StoryScenePlayer)typeof(StoryScenePlayer).GetField("instance",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
                if(owner==null)s.AppendLine("playerInstance=null");
                else {
                    s.AppendLine("playerInstance="+owner.GetInstanceID()+" enabled="+owner.enabled+" active="+owner.gameObject.activeInHierarchy);
                    foreach(var field in new string[]{"sceneId","current","request","eventRaised"})
                        s.AppendLine("player."+field+"="+typeof(StoryScenePlayer).GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(owner));
                }
                foreach(var scene in UnityEngine.Object.FindObjectsOfType<StoryScene>())
                    s.AppendLine("story="+typeof(StoryScene).GetField("SceneId",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(scene)+" showingChoice="+scene.IsShowingChoice+" finished="+scene.IsFinished);
                foreach(var text in UnityEngine.Object.FindObjectsOfType<TextMeshProUGUI>())
                    if(text.gameObject.activeInHierarchy && text.text.Length>0)
                        s.AppendLine("text="+text.text.Replace("\n","\\n")+" font="+(text.font==null ? "null" : text.font.name));
                File.WriteAllText(Path.Combine(root,"qa-story-state.txt"),s.ToString());
            }
            else if(command=="music:CD" || command=="music:Cassette")
            {
                RequireReadyMenu();
                GameManager.NewGame();GameManager.InitializeNewDay();
                GameManager.State.Day=command=="music:CD" ? GameParametersDatabase.Instance.SecondBlackoutEndDay : GameParametersDatabase.Instance.ComaEndDay;
                GameManager.State.Jack.ClearMusicLibrary();GameManager.State.Jack.InitializeNewDay();
                if(GameManager.State.Jack.UnlockedVinyls.Count==0)throw new Exception("Music fixture has no records");
                GameLevelManager.LoadLevel("MusicRoom",false);
            }
            else if(command=="special:map" || command=="special:map:baseline" || command=="special:map:english-extended")
            {
                RequireReadyMenu();
                if(command=="special:map:baseline") {
                    if(GameSettings.Current.Language!=SystemLanguage.English || TextDatabase.Instance.Languages.Length!=8)
                        throw new Exception("Baseline requires original English and eight source locales");
                } else if(command=="special:map:english-extended") {
                    if(GameSettings.Current.Language!=SystemLanguage.English || TextDatabase.Instance.Languages.Length!=9)
                        throw new Exception("Extended control requires English and nine locales");
                } else if((int)GameSettings.Current.Language!=1000)throw new Exception("Expected custom locale");
                GameManager.NewGame();GameManager.InitializeNewDay();
                // Native map and real window/card-list lifecycle; no save,
                // mission dispatch, officer selection or day-end callback.
                GameLevelManager.LoadLevel("Map",false);
            }
            else if(command.StartsWith("special:church:"))
            {
                if(SceneManager.GetActiveScene().name!="Map" || MapCardList.Instance==null || (int)GameSettings.Current.Language!=1000)
                    throw new Exception("Expected native map/card list in custom locale");
                string id=command.Substring("special:church:".Length);
                if(id!="CHURCH0002" && id!="CHURCH0004" && id!="CHURCH0005")throw new Exception("Unapproved church fixture");
                var assignment=new ChurchMission(ChurchDatabase.Instance[id],false);
                var window=DispatchWindowSingletone<ChurchMissionDispatchWindow>.Instance;
                window.Show(assignment);
                File.WriteAllText(Path.Combine(root,"qa-church-request.txt"),id);
            }
            else if(command=="special:church-state")
            {
                var window=DispatchWindow.CurrentDispatch as ChurchMissionDispatchWindow;
                if(SceneManager.GetActiveScene().name!="Map" || window==null || !window.IsOpen || !window.CompletelyOpen)
                    throw new Exception("Expected completely open native church dispatch window");
                string id=File.ReadAllText(Path.Combine(root,"qa-church-request.txt"));
                var text=(TextMeshProUGUI)typeof(DispatchWindow).GetField("Description",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(window);
                if(text.text!=TextDatabase.GetLocalizedText(id+"_TEXT"))throw new Exception("Native description differs from current localized table");
                text.ForceMeshUpdate();
                var s=new StringBuilder();s.AppendLine("id="+id+" locale="+GameSettings.Current.Language+" scene="+SceneManager.GetActiveScene().name);
                s.AppendLine("windowOpen="+window.IsOpen+" completelyOpen="+window.CompletelyOpen+" sent="+window.Sent);
                s.AppendLine("font="+text.font.name+" size="+text.fontSize+" rect="+text.rectTransform.rect);
                s.AppendLine("characters="+text.textInfo.characterCount+" lines="+text.textInfo.lineCount);
                s.AppendLine("text="+text.text.Replace("\n","\\n"));
                File.WriteAllText(Path.Combine(root,"qa-church-state.txt"),s.ToString());
            }
            else if(command=="special:textquest:show")
            {
                if(SceneManager.GetActiveScene().name!="Map" || MapCardList.Instance==null || (int)GameSettings.Current.Language!=1000)
                    throw new Exception("Expected initialized native map in custom locale");
                var window=BaseWindowSingleton<TextQuestWindow>.Instance;
                if(window.gameObject.activeInHierarchy)throw new Exception("Prior quest window has not finished closing");
                // One pinned source fixture; construct only in-memory models.
                // No mission dispatch, resource selection, SRM/outcome or save.
                var data=TextQuestDatabase.Instance["QUEST5001_1"];
                if(data.CallId!="CRIME5001")throw new Exception("Source fixture relation changed");
                var crime=new Crime();crime.Initialize(CrimeDatabase.Instance[data.CallId]);
                boundedQuest=new TextQuest(crime,data);boundedQuestCallback="";
                window.Show(boundedQuest,delegate(TextQuestAnswers answer) {
                    boundedQuestCallback=answer.ToString();
                    File.WriteAllText(Path.Combine(root,"qa-textquest-callback.txt"),boundedQuest.Id+"="+boundedQuestCallback);
                });
            }
            else if(command=="special:textquest:state")
            {
                var window=BaseWindowSingleton<TextQuestWindow>.Instance;
                if(boundedQuest==null || !window.IsOpen || !window.CompletelyOpen || (int)GameSettings.Current.Language!=1000)
                    throw new Exception("Expected completely open bounded quest fixture");
                var type=typeof(TextQuestWindow);
                var description=(TextMeshProUGUI)type.GetField("Description",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(window);
                var labels=(TextMeshProUGUI[])type.GetField("OptionTexts",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(window);
                var answers=(TextQuestAnswers[])type.GetField("answers",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(window);
                if(description.text!=boundedQuest.Description || answers.Length!=3 || labels.Length!=3)throw new Exception("Quest binding/count mismatch");
                var unique=new System.Collections.Generic.HashSet<TextQuestAnswers>(answers);
                if(unique.Count!=3)throw new Exception("Native randomized answers are not a permutation");
                var s=new StringBuilder();s.AppendLine("id="+boundedQuest.Id+" locale="+GameSettings.Current.Language+" callback="+boundedQuestCallback);
                s.AppendLine("description="+description.text.Replace("\n","\\n"));
                for(int i=0;i<3;i++) {
                    if(labels[i].text!=boundedQuest.GetAnswerText(answers[i]))throw new Exception("Answer text disagrees with semantic mapping");
                    s.AppendLine("option="+i+" semantic="+answers[i]+" text="+labels[i].text.Replace("\n","\\n")+" font="+labels[i].font.name);
                }
                File.WriteAllText(Path.Combine(root,"qa-textquest-state.txt"),s.ToString());
            }
            else if(command.StartsWith("special:textquest:choose:"))
            {
                var window=BaseWindowSingleton<TextQuestWindow>.Instance;
                if(boundedQuest==null || !window.IsOpen || !window.CompletelyOpen || boundedQuestCallback!="" || (int)GameSettings.Current.Language!=1000)
                    throw new Exception("Expected open, unconsumed bounded quest choice");
                string expected=command.Substring("special:textquest:choose:".Length);
                if(expected!="Right" && expected!="Neutral" && expected!="Wrong")throw new Exception("Unapproved quest choice");
                var answers=(TextQuestAnswers[])typeof(TextQuestWindow).GetField("answers",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(window);
                int selected=-1;
                for(int i=0;i<answers.Length;i++)if(answers[i].ToString()==expected) {if(selected!=-1)throw new Exception("Duplicate semantic choice");selected=i;}
                if(selected<0)throw new Exception("Semantic choice absent");
                // Real public window handler, native Close/OnClose and callback.
                // Physical pointer/button-event routing is a separate boundary.
                window.OnOptionSelected(selected);
                File.WriteAllText(Path.Combine(root,"qa-textquest-expected.txt"),boundedQuest.Id+"="+expected);
            }
            else if(command=="special:return-menu")
            {
                string scene=SceneManager.GetActiveScene().name;
                if((scene!="MusicRoom" && scene!="DayStart") || StoryScenePlayer.IsPlaying || ScreenFade.FullscreenMessageVisible)throw new Exception("Expected settled disposable music/day-start fixture");
                GameLevelManager.LoadLevel("MainMenu",false);
            }
            else if(command=="special:lcd:mode:open" || command=="special:lcd:mode:play")
            {
                var player=UnityEngine.Object.FindObjectOfType<CDPlayer>();
                if(SceneManager.GetActiveScene().name!="MusicRoom" || player==null || (int)GameSettings.Current.Language!=1000 || MusicManager.Instance.CurrentTime>=1f)throw new Exception("Expected native idle CD player and RU");
                bool open=command.EndsWith(":open");
                // Select the actual private mode branches, never set caption text.
                typeof(CDPlayer).GetField("isOpen",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(player,open);
                typeof(CDPlayer).GetField("isPlaying",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(player,!open);
                typeof(CDPlayer).GetMethod("UpdateLCD",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(player,null);
                var text=(TextMeshPro)ReadField(player,"LCDText");
                string fixture=open?"VNR_CODE_CDPlayer_UpdateLCD_open":"VNR_CODE_CDPlayer_UpdateLCD_playing_start";
                string expected=null;foreach(var row in VnrExtensionFixtureData.Rows)if(row.id==fixture)expected=row.target;
                if(expected==null || text.text!=expected || text.text.Length!=7)throw new Exception("Actual LCD mode differs from authored seven-character fixture");
                File.WriteAllText(Path.Combine(root,"qa-lcd-"+(open?"open":"play")+".txt"),"branch="+fixture+" text="+text.text+" length="+text.text.Length+" font="+text.font.name+" currentTime="+MusicManager.Instance.CurrentTime);
            }
            else if(command=="special:vizor:daystart")
            {
                RequireReadyMenu();
                if((int)GameSettings.Current.Language!=1000)throw new Exception("Expected custom RU");
                GameManager.NewGame();GameManager.State.Day=62;
                // Native DayStart.Awake increments to day 63 and initializes
                // the newspaper prefab. No GoToWork or checkpoint/save route.
                GameLevelManager.LoadLevel("DayStart",false);
            }
            else if(command=="special:vizor:boundary")
            {
                if(SceneManager.GetActiveScene().name!="DayStart" || GameManager.State.Day!=63)throw new Exception("Expected first native Vizor day 63");
                var button=UnityEngine.Object.FindObjectOfType<VizorButton>();
                if(button==null)throw new Exception("Native Vizor button absent");
                var property=typeof(VizorButton).GetProperty("ShouldShowVizor",BindingFlags.NonPublic|BindingFlags.Instance);
                var s=new StringBuilder();
                try {
                    foreach(int day in new int[]{62,63,177,178}) {
                        GameManager.State.Day=day;bool value=(bool)property.GetValue(button,null);
                        if(value!=(day>=63 && day<178))throw new Exception("Unexpected native visibility boundary");
                        s.AppendLine("day="+day+" visible="+value);
                    }
                } finally {GameManager.State.Day=63;}
                File.WriteAllText(Path.Combine(root,"qa-vizor-boundary.txt"),s.ToString());
            }
            else if(command=="special:vizor:open")
            {
                if(SceneManager.GetActiveScene().name!="DayStart" || GameManager.State.Day!=63)throw new Exception("Expected native day-start note");
                var button=UnityEngine.Object.FindObjectOfType<VizorButton>();
                if(button==null || !button.GetComponent<Button>().interactable || (bool)ReadField(button,"isOpen"))throw new Exception("Expected closed interactable native note button");
                button.GetComponent<Button>().onClick.Invoke();
            }
            else if(command.StartsWith("special:vizor:fixture:"))
            {
                if(SceneManager.GetActiveScene().name!="DayStart" || GameManager.State.Day!=63)throw new Exception("Expected native note scene");
                string fixture=command.Substring("special:vizor:fixture:".Length);
                if(fixture!="known" && fixture!="unknown" && fixture!="mafia-hidden")throw new Exception("Unapproved Vizor fixture");
                var info=NativeVizorInfo();
                if(info.gameObject.activeSelf)throw new Exception("Prior render-to-texture fixture not frozen");
                GameManager.State.CityHall.Loyalty=100;GameManager.State.Mafia.Loyalty=0;GameManager.State.Employees.TeamLoyalty=60;
                GameManager.State.Mafia.IsEliminated=fixture=="mafia-hidden";
                // The private setter is a verified single backing-field write;
                // bypass gameplay hiring/costs for this disposable state fixture.
                Employee snitch=null;
                if(fixture!="unknown") {
                    snitch=new Employee();snitch.Initialize("DET0002");
                    typeof(Employee).GetProperty("IsSnitch").GetSetMethod(true).Invoke(snitch,new object[]{true});
                    if(snitch.IsDead || snitch.IsFired || !snitch.IsSnitch)throw new Exception("Constructed snitch does not satisfy native HaveSnitch guards");
                }
                typeof(Snitch).GetProperty("CurrentSnitch").GetSetMethod(true).Invoke(GameManager.State.Employees.Snitch,new object[]{snitch});
                if(GameManager.State.Employees.Snitch.CanHireNewSnitch!=(fixture=="unknown"))throw new Exception("Snitch fixture not established");
                info.Initialize();
                // Worst-case authored proverb layout uses the real native
                // handwriting field and render-to-texture, not new artwork.
                ((TextMeshProUGUI)ReadField(info,"Message")).text=Local("VizorMessage7");
                vizorFixture=fixture;pump.StartCoroutine(FreezeVizor(info));
            }
            else if(command=="special:vizor:state")
            {
                if(SceneManager.GetActiveScene().name!="DayStart" || (int)GameSettings.Current.Language!=1000)throw new Exception("Expected RU note");
                var button=UnityEngine.Object.FindObjectOfType<VizorButton>();
                var info=NativeVizorInfo();
                if(button==null || !(bool)ReadField(button,"isOpen") || info.gameObject.activeSelf)throw new Exception("Expected opened native paper with frozen source canvas");
                var text=(TextMeshProUGUI)ReadField(info,"Message");
                bool matched=false;for(int i=1;i<=9;i++)if(text.text==Local("VizorMessage"+i))matched=true;
                if(!matched)throw new Exception("Note text differs from all nine authored proverbs");
                var s=new StringBuilder();s.AppendLine("fixture="+vizorFixture+" day="+GameManager.State.Day+" text="+text.text+" font="+text.font.name);
                bool mafia=((GameObject)ReadField(info,"MafiaRoot")).activeSelf;
                if(mafia==GameManager.State.Mafia.IsEliminated)throw new Exception("Mafia visibility differs from native state");
                s.AppendLine("mafiaVisible="+mafia);
                foreach(string field in new string[]{"CityHal","Mafia","PoliceStation"}) {
                    var rating=(VizorRating)ReadField(info,field);
                    bool unknown=((GameObject)ReadField(rating,"QuestionMark")).activeSelf;
                    int up=0,down=0;
                    foreach(var g in (GameObject[])ReadField(rating,"ThumbsUp"))if(g.activeSelf)up++;
                    foreach(var g in (GameObject[])ReadField(rating,"ThumbsDown"))if(g.activeSelf)down++;
                    s.AppendLine(field+" unknown="+unknown+" up="+up+" down="+down);
                    if(vizorFixture!="native") {
                        bool expectedUnknown=field=="PoliceStation" && vizorFixture=="unknown";
                        int expectedUp=field=="CityHal"?3:field=="Mafia"?0:2;
                        if(unknown!=expectedUnknown || up!=(expectedUnknown?0:expectedUp) || down!=(expectedUnknown?0:3-expectedUp))throw new Exception("Rating condition contract differs");
                    }
                }
                File.WriteAllText(Path.Combine(root,"qa-vizor-"+vizorFixture+"-state.txt"),s.ToString());
            }
            else if(command=="special:message:show")
            {
                if(SceneManager.GetActiveScene().name!="Map" || (int)GameSettings.Current.Language!=1000)throw new Exception("Expected native RU map");
                var window=BaseWindowSingleton<GenericMessageWindow>.Instance;
                if(window.gameObject.activeInHierarchy)throw new Exception("Prior message has not closed");
                var employee=GameManager.State.Employees.CurrentShift[0];
                int before=GameManager.State.Backlog.Count;
                messageEvents="";messageStage="initial";
                int id=window.Show(Local("SalaryTitle"),Local("SalarySender")," \n "+Local("SalaryMessage")+" \n ",new string[]{employee.Id},"Messages/LegalMoney",null,true,delegate {messageEvents+="first;";},Local("Continue"));
                if(GameManager.State.Backlog.Count!=before+1)throw new Exception("Backlog append count differs");
                boundedMessage=GameManager.State.Backlog[before];
                if(boundedMessage.Id!=id || !boundedMessage.Text.EndsWith("["+employee.Id+"]"))throw new Exception("Serialized employee ID missing in stored message");
            }
            else if(command=="special:message:state")
            {
                var window=BaseWindowSingleton<GenericMessageWindow>.Instance;
                if(boundedMessage==null || !window.IsOpen || !window.CompletelyOpen)throw new Exception("Expected fully open fixture message");
                string body=((TextMeshProUGUI)ReadField(window,"Message")).text;
                string close=((TextMeshProUGUI)ReadField(window,"CloseButtonText")).text;
                int count=((System.Collections.IList)ReadField(window,"cards")).Count;
                int expected=messageStage=="queued"?0:1;
                string expectedClose=messageStage=="initial"?Local("Continue"):Local("Close");
                if(body!=Local("SalaryMessage") || count!=expected || close!=expectedClose)throw new Exception("Trim/card/close-caption contract differs");
                File.WriteAllText(Path.Combine(root,"qa-message-"+messageStage+".txt"),"stage="+messageStage+" cards="+count+" events="+messageEvents+"\nbody="+body+"\nclose="+close+"\nstored="+boundedMessage.Text.Replace("\n","\\n"));
            }
            else if(command=="special:message:queue")
            {
                var window=BaseWindowSingleton<GenericMessageWindow>.Instance;
                if(messageStage!="initial" || !window.CompletelyOpen)throw new Exception("Expected initial message before queue");
                int result=window.Show(Local("SalaryTitle"),Local("SalarySender"),Local("SalaryMessage"),"Messages/LegalMoney",null,false,delegate {messageEvents+="second;";},Local("Retry"));
                if(result!=0)throw new Exception("Queued message unexpectedly saved");
                messageStage="queued";window.Close();
            }
            else if(command=="special:message:close")
            {
                var window=BaseWindowSingleton<GenericMessageWindow>.Instance;
                if(!window.CompletelyOpen)throw new Exception("Expected open message");
                window.Close();
            }
            else if(command=="special:message:reopen")
            {
                var window=BaseWindowSingleton<GenericMessageWindow>.Instance;
                if(boundedMessage==null || window.gameObject.activeInHierarchy || messageEvents!="first;second;")throw new Exception("Queued lifecycle not completed");
                // Exact native backlog forwarding boundary; no synthetic card parser.
                window.Show(boundedMessage.Title,boundedMessage.Sender,boundedMessage.Text,boundedMessage.ImagePath,boundedMessage.AudioPath,false,null);
                messageStage="reopened";
            }
            else if(command.StartsWith("special:error:show:"))
            {
                RequireReadyMenu();
                if((int)GameSettings.Current.Language!=1000 || ScreenFade.FullscreenMessageVisible)throw new Exception("Expected RU and no prior error");
                errorFixture=command.Substring("special:error:show:".Length);
                if(errorFixture!="SaveErrorMessage" && errorFixture!="LoadErrorMessage" && errorFixture!="LoadErrorMessageCorrupt")throw new Exception("Unapproved error fixture");
                string fixture=errorFixture;
                ScreenFade.ShowFullScreenMessage(Local(fixture),Local("Retry"),Local(fixture=="SaveErrorMessage"?"ContinueWithoutSave":"Continue"),delegate(int choice) {
                    // Storage I/O is deliberately replaced at this boundary.
                    File.WriteAllText(Path.Combine(root,"qa-error-"+fixture+"-choice-"+choice+".txt"),"choice="+choice+" branch="+(choice==0?"retry":fixture=="SaveErrorMessage"?"continue-without-save":"continue"));
                    ScreenFade.HideFullScreenMessage(delegate {ScreenFade.FadeIn();});
                });
            }
            else if(command=="special:error:diagnose:no-yo" || command=="special:error:diagnose:english" || command=="special:error:diagnose:restore")
            {
                var window=ScreenFade.GetFullScreenMessageWindow() as FullScreenMessageWindow;
                if(window==null || !window.CompletelyOpen || !ScreenFade.FullscreenMessageVisible || errorFixture!="LoadErrorMessageCorrupt")throw new Exception("Expected open bounded corruption fixture");
                var text=(TextMeshProUGUI)ReadField(window,"MessageText");
                // Temporary input isolation only; never save diagnostic wording.
                text.text=command.EndsWith(":no-yo")?Local(errorFixture).Replace('ё','е').Replace('Ё','Е'):command.EndsWith(":english")?"The save file is corrupted.":Local(errorFixture);
            }
            else if(command=="special:error:fonts:original" || command=="special:error:fonts:custom" || command=="special:error:layout")
            {
                var window=ScreenFade.GetFullScreenMessageWindow() as FullScreenMessageWindow;
                if(window==null || !window.CompletelyOpen || !ScreenFade.FullscreenMessageVisible || errorFixture!="LoadErrorMessageCorrupt")throw new Exception("Expected open bounded corruption fixture");
                if(command.EndsWith(":layout")) {
                    foreach(var text in window.GetComponentsInChildren<TMP_Text>(true))text.ForceMeshUpdate();
                    Canvas.ForceUpdateCanvases();
                } else {
                    // Same Russian strings and GameSettings locale; isolate only
                    // the font provider mapping in this disposable process.
                    var runtime=Assembly.Load("VnrFontRuntime").GetType("VnrFontRuntime");
                    runtime.GetMethod("UpdateLanguage").Invoke(null,new object[]{command.EndsWith(":original")?0:1000});
                }
            }
            else if(command=="special:error:render-state")
            {
                var window=ScreenFade.GetFullScreenMessageWindow() as FullScreenMessageWindow;
                if(window==null || !window.CompletelyOpen || !ScreenFade.FullscreenMessageVisible)throw new Exception("Expected native error window");
                var s=new StringBuilder();s.AppendLine("frame="+Time.frameCount+" locale="+GameSettings.Current.Language+" deltaTime="+Time.deltaTime+" timeScale="+Time.timeScale);
                foreach(var graphic in window.GetComponentsInChildren<Graphic>(true)) {
                    var renderer=graphic.canvasRenderer;
                    s.AppendLine("graphic="+graphic.transform.parent.name+"/"+graphic.name+" type="+graphic.GetType().Name+" active="+graphic.gameObject.activeInHierarchy+" enabled="+graphic.enabled+" depth="+graphic.depth+" cull="+renderer.cull+" alpha="+renderer.GetAlpha()+" color="+renderer.GetColor()+" materialCount="+renderer.materialCount);
                    var text=graphic as TMP_Text;
                    if(text!=null) {
                        byte min=255,max=0;foreach(var color in text.mesh.colors32){if(color.a<min)min=color.a;if(color.a>max)max=color.a;}
                        s.AppendLine("text="+text.text+" font="+text.font.name+" vertices="+text.mesh.vertexCount+" vertexAlpha="+min+".."+max+" bounds="+text.mesh.bounds);
                    }
                    for(int i=0;i<renderer.materialCount;i++) {
                        var material=renderer.GetMaterial(i);if(material==null){s.AppendLine("material=null");continue;}
                        s.AppendLine("material="+material.name+" shader="+material.shader.name+" queue="+material.renderQueue+" keywords="+String.Join(",",material.shaderKeywords));
                        foreach(string p in new string[]{"_Stencil","_StencilComp","_ColorMask","_ZWrite","_ZTestMode"})if(material.HasProperty(p))s.AppendLine(p+"="+material.GetFloat(p));
                        if(material.HasProperty("_ClipRect"))s.AppendLine("clip="+material.GetVector("_ClipRect"));
                    }
                }
                File.WriteAllText(Path.Combine(root,"qa-error-render-frame-"+Time.frameCount+".txt"),s.ToString());
            }
            else if(command=="special:error:state")
            {
                var window=ScreenFade.GetFullScreenMessageWindow() as FullScreenMessageWindow;
                if(window==null || !ScreenFade.FullscreenMessageVisible || !window.CompletelyOpen)throw new Exception("Expected fully open error window");
                var s=new StringBuilder();s.AppendLine("fixture="+errorFixture);
                foreach(string field in new string[]{"MessageText","Option1Text","Option2Text"}) {
                    var text=(TextMeshProUGUI)ReadField(window,field);s.AppendLine(field+"="+text.text+" active="+text.gameObject.activeInHierarchy+" enabled="+text.enabled+" color="+text.color+" canvasAlpha="+text.canvasRenderer.GetAlpha()+" characters="+text.textInfo.characterCount+" font="+text.font.name);
                    string expected=field=="MessageText"?Local(errorFixture):field=="Option1Text"?Local("Retry"):Local(errorFixture=="SaveErrorMessage"?"ContinueWithoutSave":"Continue");
                    if(text.text!=expected)throw new Exception("Error caption binding mismatch");
                    s.AppendLine("rendererCull="+text.canvasRenderer.cull+" meshVertices="+text.mesh.vertexCount);
                    var material=text.fontSharedMaterial;
                    s.AppendLine("material="+material.name+" shader="+material.shader.name+" renderQueue="+material.renderQueue);
                    foreach(string property in new string[]{"_ZTestMode","_ZWrite","_Stencil","_StencilComp","_ColorMask"})
                        if(material.HasProperty(property))s.AppendLine(property+"="+material.GetFloat(property));
                    var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);
                    s.AppendLine("corners="+corners[0]+";"+corners[2]+" rect="+text.rectTransform.rect);
                    Transform parent=text.transform;
                    for(int depth=0;parent!=null && depth<8;depth++,parent=parent.parent) {
                        var rect=parent as RectTransform;var cg=parent.GetComponent<CanvasGroup>();
                        s.AppendLine("parent="+parent.name+" active="+parent.gameObject.activeInHierarchy+" position="+parent.position+" scale="+parent.lossyScale+" rect="+(rect==null?"none":rect.rect.ToString())+" groupAlpha="+(cg==null?"none":cg.alpha.ToString()));
                    }
                }
                File.WriteAllText(Path.Combine(root,"qa-error-"+errorFixture+"-state.txt"),s.ToString());
            }
            else if(command=="special:error:choose:0" || command=="special:error:choose:1")
            {
                var window=ScreenFade.GetFullScreenMessageWindow() as FullScreenMessageWindow;
                if(window==null || !window.CompletelyOpen || !ScreenFade.FullscreenMessageVisible)throw new Exception("Expected open error choice");
                window.SelectOption(command.EndsWith(":0")?0:1);
            }
            else if(command=="special:resource-state")
            {
                if(SceneManager.GetActiveScene().name!="Map")throw new Exception("Expected native map");
                var s=new StringBuilder();
                foreach(var card in UnityEngine.Object.FindObjectsOfType<ResourceCard>()) {
                    s.AppendLine("card="+card.name+" resource="+(card.Resource==null ? "null" : card.Resource.GetType().Name));
                    foreach(var name in new string[]{"TimerOvelay","TimerOvelay2","Siren","Button"}) {
                        var value=(UnityEngine.Object)typeof(ResourceCard).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(card);
                        s.AppendLine(name+"="+(value==null ? "null" : value.name));
                    }
                }
                File.WriteAllText(Path.Combine(root,"qa-resource-state.txt"),s.ToString());
            }
            else if(command.StartsWith("capture:native:"))
            {
                int expected=Int32.Parse(Environment.GetEnvironmentVariable("POLICE_CAPTURE_RUNTIME_VALUE")??"1000");
                string locale=Environment.GetEnvironmentVariable("POLICE_CAPTURE_PUBLISHING_LOCALE")??"ru";
                if((int)GameSettings.Current.Language!=expected)throw new Exception("Native capture runtime locale mismatch");
                string name=command.Substring("capture:native:".Length);
                if(!System.Text.RegularExpressions.Regex.IsMatch(name,"^"+System.Text.RegularExpressions.Regex.Escape(locale)+@"-[0-9]{2}-[a-z0-9-]+\.png$"))throw new Exception("Invalid capture name");
                string path=Path.Combine(Path.Combine(root,"raw"),name);
                if(File.Exists(path))throw new Exception("Capture already exists");
                // Native rendered game buffer; no crop or OS-overlay removal.
                Application.CaptureScreenshot(path);
            }
            else if(command=="cover:show")
            {
                if(SceneManager.GetActiveScene().name!="MusicRoom" || MusicRoom.Instance==null || CoverWindow.Instance==null)throw new Exception("Not in native music room");
                CoverWindow.Instance.Show(0,null);
            }
            else if(command=="sample:lcd")
            {
                var player=UnityEngine.Object.FindObjectOfType<CDPlayer>();
                if(SceneManager.GetActiveScene().name!="MusicRoom" || player==null)throw new Exception("No active CD player");
                var text=(TextMeshPro)typeof(CDPlayer).GetField("LCDText",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(player);
                if(text.font==null || !text.font.name.StartsWith("LCDMonoWinTT"))throw new Exception("Unexpected LCD font role");
                // Freeze only this disposable caption updater. This proves the
                // actual 3D renderer, not final translated playback behavior.
                player.enabled=false;text.text=" ЁЖИКЪ ";
                Debug.Log("POLICE_LCD_SAMPLE renderer="+text.GetType().Name+" font="+text.font.name+" size="+text.fontSize);
            }
            else if(command=="sample:cassette")
            {
                if(SceneManager.GetActiveScene().name!="MusicRoom")throw new Exception("Not in music room");
                int n=0;
                foreach(var item in UnityEngine.Object.FindObjectsOfType<CassetteCoverWindowItem>())
                    foreach(var name in new string[]{"Title","Artist","Description"}) {
                        var text=(TextMeshPro)typeof(CassetteCoverWindowItem).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(item);
                        text.text=name=="Title" ? "Ёжик — «Щука»" : name=="Artist" ? "Йод, подъезд, съёмка" : "Проверка кириллицы: Ёжик и йод. Подъезд, съёмка, «Щука» — 0123456789. Перенос строк и пробелы. ЖЩЦЧШ, ёЁ, йЙ, ъЪ, ыЫ, ьЬ.";
                        Debug.Log("POLICE_CASSETTE_SAMPLE field="+name+" font="+text.font.name+" size="+text.fontSize);n++;
                    }
                if(n==0)throw new Exception("No active native cassette cover fields");
            }
            else if (command.StartsWith("picker:"))
            {
                var manager=UnityEngine.Object.FindObjectOfType<OptionsManager>();
                if(manager==null)throw new Exception("No native options manager");
                var list=(OptionsList)typeof(OptionsManager).GetField("Language",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(manager);
                if(list.Count!=9)throw new Exception("Expected nine initialized language items");
                if(command=="picker:english") {
                    list.CurrentIndex=1;list.PreviousItem();
                    if(GameSettings.Current.Language!=SystemLanguage.English)throw new Exception("Native value callback did not select English");
                } else if(command=="picker:custom") {
                    list.CurrentIndex=7;list.NextItem();
                    if((int)GameSettings.Current.Language!=1000)throw new Exception("Native value callback did not select custom locale");
                } else if(command=="picker:save") manager.SaveSettings();
                else if(command!="picker:state") throw new Exception("Unsupported picker command");
                File.WriteAllText(Path.Combine(root,"qa-picker.txt"),"count="+list.Count+" index="+list.CurrentIndex+" language="+GameSettings.Current.Language+" label="+list.CurrentItem);
            }
            else if(command=="minigame:DrBoyd" || command=="minigame:WildCorruptionist")
            {
                RequireReadyMenu();
                if(!GameManager.GameInitialized)GameManager.NewGame();
                GameLevelManager.LoadLevel(command.Substring(9),false);
            }
            else if(command=="sample:pixel")
            {
                int n=0;
                foreach(var text in UnityEngine.Object.FindObjectsOfType<TextMeshProUGUI>())
                    if(text.font!=null && text.font.name.StartsWith("Silkscreen")) {
                        // Match the current authored locale, not obsolete English
                        // captions that the real localizers have already replaced.
                        if(text.text==TextDatabase.GetLocalizedText("VNR_UI_level12_494_m_text")) {text.text="ЁЖИКЪ";n++;}
                        else if(text.text==TextDatabase.GetLocalizedText("VNR_UI_level13_270_m_text")) {text.text="ЙОДЪ";n++;}
                        else if(text.text==TextDatabase.GetLocalizedText("VNR_UI_level13_272_m_text")) {text.text="ЩЁЛК\nЦЧШЬ";n++;}
                        else if(text.text==TextDatabase.GetLocalizedText("VNR_UI_level13_287_m_text")) {text.text="ЁЖИК ЙОДЪ";n++;}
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
                if(command=="group:Options" || command=="group:OtherOptions")throw new Exception("Use click:Options then click:Others so native settings initialization runs");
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

public sealed class PoliceProbePump : MonoBehaviour
{
    private void Update() { PoliceProbeBridge.ProcessFrame(); }
}
