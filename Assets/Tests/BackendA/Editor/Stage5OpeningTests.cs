using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Progression;
using Flow=CookAndRun.Progression.GameFlowController;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class Stage5OpeningTests
{
    [UnityTearDown] public IEnumerator LeavePlayMode() { if(Application.isPlaying)yield return new ExitPlayMode(); }
    [SetUp] public void SaveProfile()=>TutorialTestActions.BeginSavedProfile(nameof(Stage5OpeningTests),0);
    [TearDown] public void RestoreProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage5OpeningTests));
    static Type OpeningType=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage5Opening")).First(t=>t!=null);
    static T Field<T>(object obj,string name)=>(T)obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(obj);
    static string Phase(Object obj)=>(string)OpeningType.GetProperty("Phase").GetValue(obj);
    static ScriptableObject Settings=>Resources.Load<ScriptableObject>("Stage5OpeningSettings");
    [Test] public void ImportedFramesHaveFixedSheetScaleAndGroundContact()
    {
        Assert.IsNotNull(Settings);
        foreach(var item in new[]{("host",8),("chef",8),("rival",8),("chefMotion",18),("rivalMotion",18)}) {
            var frames=Field<Sprite[]>(Settings,item.Item1);Assert.AreEqual(item.Item2,frames.Length);
            var texture=new Texture2D(2,2);
            try {
                ImageConversion.LoadImage(texture,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(frames[0])));
                var pixels=texture.GetPixels32();
                foreach(var f in frames) {
                    Assert.IsNotNull(f);Assert.AreEqual(frames[0].pixelsPerUnit,f.pixelsPerUnit);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(f));
                    Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
                    Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
                    int bottom=(int)f.rect.height;
                    for(int y=0;y<f.rect.height;y++)for(int x=0;x<f.rect.width;x++)
                        if(pixels[((int)f.rect.y+y)*texture.width+(int)f.rect.x+x].a>180)bottom=Math.Min(bottom,y);
                    Assert.AreEqual(bottom,f.pivot.y,.01f,f.name);
                }
            } finally{Object.DestroyImmediate(texture);}
        }
    }
    [UnityTest] public IEnumerator HostIntroductionIsIndependentOfEarlierStages()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return HostIntroductionIsIndependentOfEarlierStagesBody();
        yield return new ExitPlayMode();
    }
    static IEnumerator HostIntroductionIsIndependentOfEarlierStagesBody()
    {
        Flow.EnsureExists().BeginEditorCutscenePreview(0);
        yield return SceneManager.LoadSceneAsync("Stage5_Start");
        yield return Until(()=>GameObject.Find("Stage5Host")!=null && Flow.Instance!=null && Flow.Instance.Session!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        var flow=Flow.Instance;
        Assert.AreEqual(5,flow.Session.ChapterNumber);Assert.IsFalse(flow.IsStageCleared(4));
        double seconds=flow.Session.RemainingSeconds;
        foreach(var line in new[]{"요즘 핫한 두 가게의 대결!","여기서 승리한 가게는 더 많은 인기를 차지하게 될 텐데요~?","과연 어느 가게가 승리하게 될지...","지금부터 시작합니다!"}) {
            yield return Until(()=>GameObject.Find("Stage5Dialogue")!=null && GameObject.Find("Stage5Dialogue").GetComponent<Text>().text==line);
            Assert.IsFalse(flow.CanAcceptActions);Assert.AreEqual(seconds,flow.Session.RemainingSeconds,.001);
            Capture("Host"+Array.IndexOf(new[]{"요즘 핫한 두 가게의 대결!","여기서 승리한 가게는 더 많은 인기를 차지하게 될 텐데요~?","과연 어느 가게가 승리하게 될지...","지금부터 시작합니다!"},line));
        }
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
        Assert.IsNull(GameObject.Find("Stage5World"));
    }
    [UnityTest] public IEnumerator CompletionSignalIsOnceAndDoesNotCreateLegacyOrders()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return CompletionSignalIsOnceAndDoesNotCreateLegacyOrdersBody();
        yield return new ExitPlayMode();
    }
    static IEnumerator CompletionSignalIsOnceAndDoesNotCreateLegacyOrdersBody()
    {
        Flow.EnsureExists().BeginEditorCutscenePreview(0);
        yield return SceneManager.LoadSceneAsync("Stage5_Start");
        yield return Until(()=>GameObject.Find("Stage5Host")!=null && Flow.Instance!=null && Flow.Instance.Session!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        var flow=Flow.Instance;int token=flow.Session.RunId,started=0,legacyOrders=0;
        Action onStart=()=>started++;Action onLegacy=()=>legacyOrders++;
        flow.Stage5OpeningCompleted+=onStart;flow.Stage3OpeningCompleting+=onLegacy;
        try {
            Assert.IsFalse(flow.CompleteStage5Opening(token-1));
            Assert.IsTrue(flow.CompleteStage5Opening(token));Assert.IsFalse(flow.CompleteStage5Opening(token));
            Assert.AreEqual(1,started);Assert.AreEqual(0,legacyOrders);Assert.IsTrue(flow.CanAcceptActions);
        } finally {flow.Stage5OpeningCompleted-=onStart;flow.Stage3OpeningCompleting-=onLegacy;}
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
    }
    [UnityTest] public IEnumerator FullOpeningWithoutAnyPriorClear()
    {
        if(Field<Sprite>(Settings,"kitchen")==null)Assert.Ignore("대결 주방 원본 미연결: 배경이 제공되면 전체 경로를 검증한다.");
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return FullOpeningWithoutAnyPriorClearBody();
        yield return new ExitPlayMode();
    }
    static IEnumerator FullOpeningWithoutAnyPriorClearBody()
    {
        Flow.EnsureExists().BeginEditorCutscenePreview(0);
        yield return SceneManager.LoadSceneAsync("Stage5_Start");
        yield return Until(()=>Object.FindFirstObjectByType(OpeningType)!=null && GameObject.Find("Stage5Host")!=null);
        var opening=Object.FindFirstObjectByType(OpeningType);var flow=Flow.Instance;
        int count=0;flow.Stage5OpeningCompleted+=()=>count++;int token=flow.Session.RunId;
        double seconds=flow.Session.RemainingSeconds;long wallet=flow.Session.Wallet;
        float start=Time.realtimeSinceStartup;
        string[] expected={"요즘 핫한 두 가게의 대결!","여기서 승리한 가게는 더 많은 인기를 차지하게 될 텐데요~?","과연 어느 가게가 승리하게 될지...","지금부터 시작합니다!","이 많은 사람들 앞에서 망신을 당해도 괜찮겠나?","약속이나 잊지 마세요.","제가 이기면, 우리 가게는 더 이상 건드리지 않는 겁니다.","흥. 이길 수 있다면 말이지.","그럼, 실력으로 보여드리죠!"};
        string[] portraits={"01_introduction","02_suspense","02_suspense","03_announcement",
            "01_sneer","01_firm","03_resolved","01_sneer","02_confident"};
        int index=0;string last="";bool walked=false,arrived=false;float darkestWalk=0;
        var chef=GameObject.Find("Stage5Chef").GetComponent<SpriteRenderer>();var rival=GameObject.Find("Stage5Rival").GetComponent<SpriteRenderer>();
        Vector3 chefScale=chef.transform.localScale,rivalScale=rival.transform.localScale;
        float deadline=Time.realtimeSinceStartup+60;
        while(!flow.IsStage5OpeningReady && Time.realtimeSinceStartup<deadline) {
            Assert.IsFalse(flow.CanAcceptActions);Assert.AreEqual(0,Time.timeScale);
            Assert.AreEqual(seconds,flow.Session.RemainingSeconds,.001);Assert.AreEqual(wallet,flow.Session.Wallet);
            Assert.AreEqual(chefScale,chef.transform.localScale);Assert.AreEqual(rivalScale,rival.transform.localScale);
            Assert.AreEqual(chef.transform.position.y,rival.transform.position.y,.001);Assert.IsFalse(chef.flipX);Assert.IsFalse(rival.flipX);
            var text=GameObject.Find("Stage5Dialogue")?.GetComponent<Text>();
            if(text!=null && last!=text.text)
            {
                Assert.Less(index,expected.Length);Assert.AreEqual(expected[index],text.text);
                string speaker=index<4?"사회자":index==4 || index==7?"라이벌 대표":"버거 셰프";
                StagePortraitAssertions.Shows("Stage5Dialogue",speaker,portraits[index]);
                last=text.text;
                index++;
                Capture("Line"+index);
            }
            if(Phase(opening)=="Pan" || Phase(opening)=="Confrontation" || Phase(opening)=="Walk") {
                var bounds=GameObject.Find("Stage5Backdrop").GetComponent<SpriteRenderer>().bounds;
                var c=Camera.main;Assert.GreaterOrEqual(c.transform.position.x-c.orthographicSize*c.aspect,bounds.min.x-.001);
                Assert.LessOrEqual(c.transform.position.x+c.orthographicSize*c.aspect,bounds.max.x+.001);
                Assert.GreaterOrEqual(c.transform.position.y-Mathf.Min(c.orthographicSize,bounds.extents.y),bounds.min.y-.001);
                Assert.LessOrEqual(c.transform.position.y+Mathf.Min(c.orthographicSize,bounds.extents.y),bounds.max.y+.001);
                if(Phase(opening)=="Confrontation")Assert.Less(chef.transform.position.x,rival.transform.position.x);
                if(Phase(opening)=="Walk" && !walked){walked=true;Capture("Walk");}
            }
            if(Phase(opening)=="Walk")darkestWalk=Mathf.Max(darkestWalk,Field<Image>(opening,"fade").color.a);
            if(Phase(opening)=="Arrival") {
                arrived=true;
                Assert.AreEqual(Field<Sprite[]>(Settings,"chef")[7],chef.sprite);
                Assert.AreEqual(Field<Sprite[]>(Settings,"rival")[7],rival.sprite);
            }
            yield return null;
        }
        Assert.IsTrue(arrived);Assert.Greater(darkestWalk,.95f);
        Assert.AreEqual(1f,Camera.main.rect.height,.001f);
        Assert.IsTrue(flow.IsStage5OpeningReady);Assert.AreEqual(9,index);Assert.IsTrue(walked);
        Assert.That(Time.realtimeSinceStartup-start,Is.InRange(35,48));
        Assert.AreEqual(1,count);Assert.IsFalse(flow.CompleteStage5Opening(token));Assert.IsFalse(flow.CompleteStage5Opening(token-1));
        yield return null;
        Assert.IsTrue(flow.CanAcceptActions);Assert.AreEqual(1,Time.timeScale);
        Assert.IsNull(GameObject.Find("Stage5Host"));Assert.IsNull(GameObject.Find("Stage5CutsceneCanvas"));
        var run = CookAndRun.Delivery.Stage1Run.Instance;
        if(run != null && run.hud != null) Assert.IsFalse(run.hud.GetComponent<Canvas>().enabled, "독립 오프닝 프리뷰에 본편 HUD가 겹치면 안 된다.");
        var finalBounds=GameObject.Find("Stage5Backdrop").GetComponent<SpriteRenderer>().bounds;
        Assert.AreEqual(Mathf.Lerp(finalBounds.min.x,finalBounds.max.x,Field<float>(Settings,"chefStartX")),chef.transform.position.x,.001);
        Assert.AreEqual(Mathf.Lerp(finalBounds.min.x,finalBounds.max.x,Field<float>(Settings,"rivalStartX")),rival.transform.position.x,.001);
        Assert.Less(chef.transform.position.x,0);Assert.Greater(rival.transform.position.x,0);Capture("Ready");
        var cameraPosition=Camera.main.transform.position;
        Camera.main.transform.position=new Vector3(rival.transform.position.x,cameraPosition.y,cameraPosition.z);
        Capture("RivalReady");Camera.main.transform.position=cameraPosition;
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
        Assert.IsNull(GameObject.Find("Stage5World"));
    }
    [UnityTest] public IEnumerator SkipAndReenterUseFreshToken()
    {
        if(Field<Sprite>(Settings,"kitchen")==null)Assert.Ignore("대결 주방 원본 미연결");
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return SkipAndReenterUseFreshTokenBody();
        yield return new ExitPlayMode();
    }
    static IEnumerator SkipAndReenterUseFreshTokenBody()
    {int oldToken=-1;
        foreach(string phase in new[]{"Host","Walk","Arrival"}) {
            Flow.EnsureExists().BeginEditorCutscenePreview(0);
        yield return SceneManager.LoadSceneAsync("Stage5_Start");
            yield return Until(()=>Object.FindFirstObjectByType(OpeningType)!=null && Phase(Object.FindFirstObjectByType(OpeningType))==phase);
            var flow=Flow.Instance;int token=flow.Session.RunId;
            Assert.AreNotEqual(oldToken,token);Assert.IsFalse(flow.CompleteStage5Opening(oldToken));
            var opening=Object.FindFirstObjectByType(OpeningType);OpeningType.GetMethod("Skip").Invoke(opening,null);
            yield return Until(()=>flow.IsStage5OpeningReady);
            yield return null;
            Assert.IsTrue(flow.CanAcceptActions);Assert.IsNull(GameObject.Find("Stage5Host"));Assert.IsNull(GameObject.Find("Stage5CutsceneCanvas"));
            oldToken=token;Assert.IsTrue(flow.ReturnToStageSelection());
            yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            Assert.IsNull(GameObject.Find("Stage5World"));
        }
    }
    [UnityTest] public IEnumerator GameViewActuallyRendersDialogue()
    {
        if(Application.isBatchMode)Assert.Ignore("실제 Game View 검증은 -batchmode 없이 실행한다(WaitForEndOfFrame 필요).");
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return CheckGameViewDialogue();
        yield return new ExitPlayMode();
    }
    static IEnumerator CheckGameViewDialogue()
    {
        Application.runInBackground=true;
        Flow.EnsureExists().BeginEditorCutscenePreview(0);
        yield return SceneManager.LoadSceneAsync("Stage5_Start");
        foreach(var who in new[]{"사회자", "대표"}) {
            string expected=who=="사회자"?"요즘 핫한 두 가게의 대결!":"이 많은 사람들 앞에서 망신을 당해도 괜찮겠나?";
            yield return Until(()=>GameObject.Find("Stage5Dialogue")?.GetComponent<Text>().text==expected);
            StagePortraitAssertions.Shows("Stage5Dialogue",who=="사회자"?who:"라이벌 대표",
                who=="사회자"?"01_introduction":"01_sneer");
            yield return null;yield return null;yield return null;
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            Assert.IsNotNull(shot);
            try {
                System.IO.Directory.CreateDirectory("Documentation/Stage5OpeningValidation");
                System.IO.File.WriteAllBytes("Documentation/Stage5OpeningValidation/GameView-"+who+".png",shot.EncodeToPNG());
                var panel=(RectTransform)GameObject.Find("Stage5Speech").transform;
                var sample=RectTransformUtility.WorldToScreenPoint(null,panel.TransformPoint(
                    new Vector3(panel.rect.xMax-25,panel.rect.center.y,0)));
                var pixel=shot.GetPixel(Mathf.RoundToInt(sample.x),Mathf.RoundToInt(sample.y));
                Assert.Greater(pixel.r,.8f);
                Assert.Greater(pixel.g,.7f);
                Assert.Greater(pixel.b,.52f,"Game View에 크림색 대사창이 렌더링되어야 한다.");
            } finally {Object.Destroy(shot);}
        }
        Assert.IsTrue(Flow.Instance.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !GameplayLoadingBridge.IsTransitionActive);
    }
    static void Capture(string name)
    {
        var t=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        t.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage5OpeningValidation/"+name+".png",1280,720});
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float deadline=Time.realtimeSinceStartup+65;
        while(!condition() && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsTrue(condition(),"5번 오프닝 대기 시간 초과");
    }
}

internal static class StagePortraitAssertions
{
    internal static void Shows(string labelName, string speakerName, string textureName)
    {
        var label = GameObject.Find(labelName);
        Assert.IsNotNull(label);
        var panel = label.transform.parent;
        Assert.AreEqual(0f, ((RectTransform)panel).anchorMin.y);
        Assert.AreEqual(speakerName, panel.Find("Speaker").GetComponent<UnityEngine.UI.Text>().text);
        var portrait = panel.Find("ChefPortrait").GetComponent<UnityEngine.UI.RawImage>();
        Assert.IsTrue(portrait.isActiveAndEnabled);
        Assert.IsNotNull(portrait.texture);
        Assert.AreEqual(textureName.Normalize(), portrait.texture.name.Normalize());
    }
}
