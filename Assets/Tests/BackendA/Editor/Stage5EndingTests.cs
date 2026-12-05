using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Flow=CookAndRun.Progression.GameFlowController;
using Object=UnityEngine.Object;

public sealed class Stage5EndingTests
{
    [UnityTearDown] public IEnumerator LeavePlayMode() { if(Application.isPlaying)yield return new ExitPlayMode(); }
    static Type EndingType=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage5Ending")).First(t=>t!=null);
    static ScriptableObject Settings=>Resources.Load<ScriptableObject>("Stage5EndingSettings");
    static T Field<T>(object o,string key)=>(T)o.GetType().GetField(key,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    static string Phase()=> (string)EndingType.GetProperty("Phase").GetValue(Object.FindFirstObjectByType(EndingType));
    static void Skip()=>EndingType.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(EndingType),null);
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage5EndingTests),0);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage5EndingTests));

    [UnityTest] public IEnumerator PreviewGameViewRendersWorld()
    {
        if(Application.isBatchMode)Assert.Ignore("실제 Game View 검증은 GUI 에디터에서 실행한다.");
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        Application.runInBackground=true;
        var load=SceneManager.LoadSceneAsync("Kitchen");
        while(!load.isDone)yield return null;
        yield return Until(()=>Flow.Instance!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.BeginEditorCutscenePreview(5));
        yield return Until(()=>Phase()=="Announcement" && GameObject.Find("Stage5EndingFade").GetComponent<Image>().color.a<.01f);
        var gameView=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
        gameView.Show();gameView.Focus();
        yield return null;yield return null;yield return new WaitForEndOfFrame();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        try {
            System.IO.Directory.CreateDirectory("Documentation/Stage5EndingValidation");
            System.IO.File.WriteAllBytes("Documentation/Stage5EndingValidation/GameView.png",shot.EncodeToPNG());
            var pixels=shot.GetPixels32();
            int visible=0;
            // 하단 절반은 말풍선을 제외한 주방/캐릭터 영역이다. 수동 Camera.Render 대신 최종 Game View를 검사한다.
            for(int i=0;i<shot.width*shot.height/2;i++)if(pixels[i].r>40 || pixels[i].g>40 || pixels[i].b>40)visible++;
            Assert.Greater(visible,shot.width*shot.height*.15f,"말풍선 아래 주방과 캐릭터가 검은 화면으로 가려졌다.");
        } finally {Object.Destroy(shot);}
        Skip();yield return Until(()=>!Flow.Instance.IsEndingPending && !GameplayLoadingBridge.IsTransitionActive);
        yield return new ExitPlayMode();
    }

    [Test] public void LatestSheetsHaveCorrectCountsGroundPivotsAndFixedScale()
    {
        Assert.IsNotNull(Settings);
        foreach(var pair in new[]{("chef",8),("rival",8),("homeChef",8),("hostReaction",2)})
        {
            var frames=Field<Sprite[]>(Settings,pair.Item1);Assert.AreEqual(pair.Item2,frames.Length);
            string path=AssetDatabase.GetAssetPath(frames[0]);StringAssert.Contains("/Stage5/ending/",path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
            Assert.AreEqual(1,frames.Select(f=>f.pixelsPerUnit).Distinct().Count());
            var texture=new Texture2D(2,2);
            try {
                ImageConversion.LoadImage(texture,System.IO.File.ReadAllBytes(path));var pixels=texture.GetPixels32();
                foreach(var sprite in frames) {
                    int bottom=(int)sprite.rect.height;
                    for(int y=0;y<sprite.rect.height;y++)for(int x=0;x<sprite.rect.width;x++)
                        if(pixels[((int)sprite.rect.y+y)*texture.width+(int)sprite.rect.x+x].a>180)bottom=Math.Min(bottom,y);
                    Assert.AreEqual(bottom,sprite.pivot.y,.01f);
                }
            } finally {Object.DestroyImmediate(texture);}
        }
        foreach(var name in new[]{"evidence","firstNews","closureNews"}) {
            var sprite=Field<Sprite>(Settings,name);Assert.AreEqual(1024,sprite.rect.width);Assert.AreEqual(1536,sprite.rect.height);
        }
        Assert.AreEqual("좋아, 오늘도 시작해볼까?",EndingType.GetField("FinalLine").GetRawConstantValue());
        Assert.IsNotNull(Field<AudioClip>(Settings,"orderSound"));
    }

    [UnityTest] public IEnumerator FullEndingKeepsClockAndMoneyAndEndsOnSmile()
    {if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();yield return Full();yield return new ExitPlayMode();}
    static IEnumerator Full()
    {
        yield return Prepare();var flow=Flow.Instance;string saved=PlayerPrefs.GetString(PlayerProgressStore.DefaultKey,"");
        int completions=0;Action<ChapterResult> ended=r=>completions++;flow.ChapterEnded+=ended;
        Assert.IsTrue(flow.BeginEditorCutscenePreview(5));int token=flow.Session.RunId;
        long wallet=flow.Session.Wallet;double seconds=flow.Session.RemainingSeconds;
        var stages=new List<string>();var captured=new HashSet<string>();double smileAt=-1,fadeAt=-1,evidenceAt=-1,sendAt=-1;
        float playbackSeconds=0,phaseStarted=0; // OS 일시 중단은 실제 연출과 같은 unscaled 프레임 시간으로 제외한다.
        try {
            while(flow.IsStage5EndingPending && playbackSeconds<140) {
                playbackSeconds+=Time.unscaledDeltaTime;
                Assert.IsFalse(flow.CanAcceptActions);Assert.IsTrue(flow.IsClockSuspended);
                Assert.AreEqual(seconds,flow.Session.RemainingSeconds);Assert.AreEqual(wallet,flow.Session.Wallet);
                string phase=Phase();if(stages.Count==0 || stages.Last()!=phase){stages.Add(phase);phaseStarted=playbackSeconds;}
                var f=GameObject.Find("Stage5EndingFade")?.GetComponent<Image>();
                if(f!=null && f.color.a<.05f && phase!="Entry" && playbackSeconds-phaseStarted>.15f && captured.Add(phase)) {
                    Capture(phase);if(phase=="Evidence")Capture("EvidencePortrait",720,1280);
                    if(phase=="Refusal") {
                        var a=GameObject.Find("Stage5EndingChef").GetComponent<SpriteRenderer>();
                        var b=GameObject.Find("Stage5EndingRival").GetComponent<SpriteRenderer>();
                        Assert.IsFalse(a.flipX);Assert.IsFalse(b.flipX);Assert.Less(a.transform.position.x,b.transform.position.x);
                        Assert.AreEqual(a.transform.position.y,b.transform.position.y,.001f);
                    }
                }
                if(phase=="Evidence" && GameObject.Find("Stage5EndingCard")!=null && f!=null && f.color.a<=.001f && evidenceAt<0)evidenceAt=playbackSeconds;
                if(phase=="Send") {
                    if(sendAt<0)sendAt=playbackSeconds;
                    Assert.IsTrue(GameObject.Find("Stage5EndingCard")!=null,"첫 휴대폰 화면에서 바로 전송해야 한다.");
                }
                if(phase=="Refusal")Assert.IsFalse(GameObject.Find("Stage5EndingHost").GetComponent<SpriteRenderer>().enabled);
                if(phase=="FinalSmile") {
                    if(smileAt<0)smileAt=playbackSeconds;
                    Assert.AreEqual("좋아, 오늘도 시작해볼까?",GameObject.Find("Stage5EndingDialogue").GetComponent<Text>().text);
                    StagePortraitAssertions.Shows("Stage5EndingDialogue","버거 셰프","03_peaceful");
                    Assert.AreSame(Field<Sprite[]>(Settings,"homeChef")[7],GameObject.Find("Stage5EndingChef").GetComponent<SpriteRenderer>().sprite);
                }
                if(phase=="FinalFade" && fadeAt<0)fadeAt=playbackSeconds;
                yield return null;
            }
            Assert.IsFalse(flow.IsStage5EndingPending,"최종 엔딩 시간 초과");
            Assert.That(fadeAt-smileAt,Is.GreaterThanOrEqualTo(1.95), "Stages="+string.Join(",",stages)+"; phase="+Phase()+"; skip="+Field<bool>(Object.FindFirstObjectByType(EndingType),"skip"));
            Assert.That(playbackSeconds-fadeAt,Is.GreaterThanOrEqualTo(1.7));
            Assert.That(sendAt-evidenceAt,Is.InRange(1.95,2.2),"휴대폰이 켜진 뒤 약 2초 후 전송");
            Assert.IsFalse(stages.Contains("HostReaction"));
            string[] expected={"Announcement","Refusal","Evidence","Send","RivalReaction","FirstNews","DaysLater","ClosureNews","ClosedStore","Home","OrderNotice","FinalSmile","FinalFade"};
            CollectionAssert.AreEqual(expected,stages.Where(s=>expected.Contains(s)).ToArray());
            yield return Until(()=>!GameplayLoadingBridge.IsTransitionActive);
            Assert.AreEqual(1,completions);Assert.IsTrue(flow.Session.LastResult.Passed);
            Assert.AreEqual(1,(int)EndingType.GetProperty("OrderNotificationCount").GetValue(Object.FindFirstObjectByType(EndingType)));
            Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(saved,PlayerPrefs.GetString(PlayerProgressStore.DefaultKey,""));
            Assert.IsFalse(flow.CompleteStage5Ending(token));Assert.IsNull(GameObject.Find("Stage5EndingWorld"));
            var button=GameObject.Find("ReturnToTitle");Assert.IsNotNull(button);Capture("Finished");
            button.GetComponent<Button>().onClick.Invoke();yield return Until(()=>!flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            Assert.IsNull(GameObject.Find("Stage5EndingReturnCanvas"));Assert.IsFalse(flow.IsEndingPending);
        } finally {flow.ChapterEnded-=ended;}
    }

    [UnityTest] public IEnumerator SkipAtEachSectionCleansUpAndCanReplay()
    {if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();yield return SkipSections();yield return new ExitPlayMode();}
    static IEnumerator SkipSections()
    {
        yield return Prepare();var s=Settings;string original=JsonUtility.ToJson(s);var flow=Flow.Instance;
        int events=0;Action<ChapterResult> ended=r=>events++;flow.ChapterEnded+=ended;
        try {
            foreach(var field in s.GetType().GetFields())if(field.FieldType==typeof(float))field.SetValue(s,field.Name=="charactersPerSecond"?100000f:field.Name=="homeHeight"?.36f:.04f);
            foreach(var line in Field<Array>(s,"lines"))line.GetType().GetField("seconds").SetValue(line,.04f);
            int previous=-1;
            foreach(string phase in new[]{"Entry","Evidence","DaysLater","Home","FinalSmile"}) {
                Assert.IsTrue(flow.BeginEditorCutscenePreview(5));int token=flow.Session.RunId;Assert.AreNotEqual(previous,token);previous=token;
                Assert.IsFalse(flow.CompleteStage5Ending(token-1));
                yield return Until(()=>Phase()==phase);
                Skip();Skip();yield return Until(()=>!flow.IsEndingPending && !GameplayLoadingBridge.IsTransitionActive);
                Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsNull(GameObject.Find("Stage5EndingCanvas"));
                Assert.IsNull(GameObject.Find("Stage5EndingWorld"));Assert.IsNotNull(Camera.main);
                Assert.IsFalse(flow.CompleteStage5Ending(token));
                Assert.AreEqual(1,Object.FindObjectsByType(EndingType,FindObjectsSortMode.None).Length);
            }
            Assert.AreEqual(5,events);
        } finally {JsonUtility.FromJsonOverwrite(original,s);flow.ChapterEnded-=ended;}
    }

    [UnityTest] public IEnumerator RivalWinBypassesEndingAndThreeRoomWinPlaysEnding()
    {if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();yield return Outcomes();yield return new ExitPlayMode();}
    static IEnumerator Outcomes()
    {
        yield return Prepare();var flow=Flow.Instance;flow.BeginEditorCutscenePreview(0);
        foreach(bool won in new[]{false,true}) {
            var session=new GameSession(0,false,ChapterRules.CreateDefaults());
            Assert.IsTrue(session.PrepareSelectedChapter(5));
            Assert.IsTrue(session.ConfigureRivalTiming(won?108:.05,won?72:.05));
            Assert.IsTrue(session.StartChapter());
            typeof(Flow).GetProperty("Session").SetValue(flow,session);
            typeof(Flow).GetProperty("HasRun").SetValue(flow,true);
            typeof(Flow).GetProperty("Stage1Mode").SetValue(flow,true);
            if(won) {
                for(int room=1;room<=3;room++) {
                    Assert.IsTrue(flow.RecordStudioEncounter(session.RunId,room));
                    Assert.IsTrue(flow.ResolveStudioEncounter(session.RunId,room,true));
                    Assert.IsTrue(flow.TrySettleStudioOrder(room,new OrderOutcome(session.RunId,5,"win-"+room,0)));
                }
                flow.PublishStage1Settlement();
            }
            yield return Until(()=>session.State==CookAndRun.Progression.SessionState.Result);
            if(won) {
                Assert.IsTrue(flow.IsStage5EndingPending);yield return Until(()=>Phase()=="Announcement");Skip();
                yield return Until(()=>!flow.IsEndingPending && !GameplayLoadingBridge.IsTransitionActive);
            } else {
                Assert.IsFalse(flow.IsStage5EndingPending);Assert.IsFalse(session.LastResult.Passed);
                Assert.IsFalse(flow.CompleteStage5Ending(session.RunId));Assert.IsNull(GameObject.Find("Stage5EndingCanvas"));
            }
        }
    }

    [UnityTest] public IEnumerator ReenterDuringPlaybackDoesNotLeaveCameraOrLock()
    {if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();yield return Reenter();yield return new ExitPlayMode();}
    static IEnumerator Reenter()
    {
        yield return Prepare();var flow=Flow.Instance;Assert.IsTrue(flow.BeginEditorCutscenePreview(5));
        yield return Until(()=>Phase()=="Announcement");Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>!flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsFalse(flow.IsEndingPending);Assert.IsNull(GameObject.Find("Stage5EndingWorld"));Assert.IsNotNull(Camera.main);
        Assert.IsTrue(flow.BeginEditorCutscenePreview(5));yield return Until(()=>Phase()=="Announcement");
        var ending=(Behaviour)Object.FindFirstObjectByType(EndingType);ending.enabled=false;yield return null;
        Assert.IsFalse(flow.IsEndingPending);Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsNull(GameObject.Find("Stage5EndingWorld"));
        ending.enabled=true;yield return null;Assert.IsFalse(flow.IsEndingPending);
    }
    static IEnumerator Prepare()
    {
        Application.runInBackground=true;var load=SceneManager.LoadSceneAsync("Stage_Select");
        while(!load.isDone)yield return null;yield return null;
        yield return Until(()=>Flow.Instance!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+25;while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"5번 엔딩 대기 시간 초과");
    }
    static void Capture(string name,int width=1280,int height=720)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage5EndingValidation/"+name+".png",width,height});
    }
}
