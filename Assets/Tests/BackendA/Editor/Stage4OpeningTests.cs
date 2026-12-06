using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class Stage4OpeningTests
{
    [UnityTearDown] public IEnumerator LeavePlayMode() { if(Application.isPlaying)yield return new ExitPlayMode(); }
    [SetUp] public void SaveProfile()=>TutorialTestActions.BeginSavedProfile(nameof(Stage4OpeningTests),15);
    [TearDown] public void RestoreProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage4OpeningTests));
    static Type OpeningType=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage3Opening")).First(t=>t!=null);
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    [Test] public void ImportedFramesAndBannersAreConnected()
    {
        var settings=Resources.Load<ScriptableObject>("Stage4OpeningSettings");Assert.IsNotNull(settings);
        var frames=Field<Sprite[]>(settings,"characterFrames");Assert.AreEqual(24,frames.Length);
        string discoveryPath=AssetDatabase.GetAssetPath(frames[0]).Normalize(System.Text.NormalizationForm.FormC);
        StringAssert.EndsWith("쿠킹런 셰프 8프레임 포즈 시트.png",discoveryPath);
        for(int i=0;i<8;i++)Assert.AreEqual(AssetDatabase.GetAssetPath(frames[0]),AssetDatabase.GetAssetPath(frames[i]));
        var heights=Field<float[]>(settings,"frameHeights");Assert.AreEqual(24,heights.Length);
        foreach(var f in frames) {
            Assert.IsNotNull(f);Assert.Greater(f.pivot.y,0);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(f));
            Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
        }
        Assert.IsNotNull(Field<Sprite>(settings,"stageBanner"));
        Assert.IsNotNull(Field<Sprite>(settings,"disturbedIngredients"));
        Assert.IsNotNull(Field<AudioClip>(settings,"orderSound"));
    }
    [Test] public void OriginalPixelsKeepFeetGroundedAndVisibleHeightConsistent()
    {
        var settings=Resources.Load<ScriptableObject>("Stage4OpeningSettings");
        var frames=Field<Sprite[]>(settings,"characterFrames");var heights=Field<float[]>(settings,"frameHeights");
        for(int i=0;i<frames.Length;i++) {
            var frame=frames[i];var sheet=new Texture2D(2,2);
            try {
                ImageConversion.LoadImage(sheet,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(frame)));
                var pixels=sheet.GetPixels32();int w=(int)frame.rect.width,h=(int)frame.rect.height;
                int minY=h,maxY=-1,minX=w,maxX=-1;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                    if(pixels[((int)frame.rect.y+y)*sheet.width+(int)frame.rect.x+x].a<=180)continue;
                    minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
                    Assert.IsTrue(x>0 && x<w-1 && y>0 && y<h-1,frame.name+" 셀 경계 잘림");
                }
                for(int y=minY;y<=minY+(maxY-minY)*.12f;y++)for(int x=0;x<w;x++)
                    if(pixels[((int)frame.rect.y+y)*sheet.width+(int)frame.rect.x+x].a>180){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);}
                Assert.AreEqual(minY,frame.pivot.y,.01f,frame.name);
                Assert.AreEqual((minX+maxX+1)*.5f,frame.pivot.x,.01f,frame.name);
                Assert.AreEqual(maxY-minY+1,heights[i],.01f,frame.name);
            } finally { Object.DestroyImmediate(sheet); }
        }
    }
    [UnityTest] public IEnumerator SelectionPlaysAllPosesAndStartsOneOrderBatch()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return SelectAndCheck();
        yield return new ExitPlayMode();
    }
    static IEnumerator SelectAndCheck()
    {
        yield return SceneManager.LoadSceneAsync("Stage_Select");
        yield return null;
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && Flow.Instance!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.TrySelectStage(4),$"scene={SceneManager.GetActiveScene().name}, unlocked={Flow.Instance.IsStageUnlocked(4)}, introduction={Flow.Instance.StageIntroductionPending}, pending={Flow.Instance.IsStage3OpeningPending}, switching={Flow.Instance.IsSwitchingScene}");Assert.IsFalse(Flow.Instance.TrySelectStage(4));
        yield return CheckOpening(false);
    }
    [UnityTest] public IEnumerator DirectEntrySkipAndReentryRestoreState()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Stage4_Start");
        yield return CheckOpening(true);
        int oldToken=Flow.Instance.Session.RunId;
        Assert.IsTrue(Flow.Instance.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.TrySelectStage(4));
        Assert.IsFalse(Flow.Instance.CompleteStage3Opening(oldToken));
        yield return CheckOpening(true);
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator SkipDuringIngredientCutRestoresState()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Stage4_Start");
        yield return CheckOpening(true,true);
        yield return new ExitPlayMode();
    }
    static IEnumerator CheckOpening(bool skip,bool skipDuringCut=false)
    {
        yield return Until(()=>GameObject.Find("Stage3Chef")!=null && Stage1Run.Instance!=null && Stage1Run.Instance.Batch!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        var flow=Flow.Instance;var run=Stage1Run.Instance;int token=flow.Session.RunId;
        var actor=GameObject.Find("Stage3Chef").GetComponent<SpriteRenderer>();
        var player=GameObject.Find("Player").GetComponent<SpriteRenderer>();
        double remaining=flow.Session.RemainingSeconds;long wallet=flow.Session.Wallet;
        Assert.AreEqual(4,flow.Session.ChapterNumber);Assert.AreEqual(0,run.Batch.BatchNumber);
        Assert.AreEqual(0,run.Batch.OrderIds.Length);Assert.IsFalse(flow.CanAcceptActions);
        Assert.IsTrue(GameplayLoadingBridge.IsLoading);Assert.AreEqual(0,Time.timeScale);
        Assert.IsFalse(GameplayLoadingBridge.CanAdvanceBackgroundCooking(false));
        Assert.IsFalse(player.enabled);Assert.IsFalse(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsFalse(flow.CompleteStage3Opening(token-1));
        Assert.AreEqual(actor.transform.localScale.x,actor.transform.localScale.y);
        var opening=Object.FindFirstObjectByType(OpeningType);
        Vector3 playerPosition=player.transform.position;
        Vector3? positionAtHandoff=null;
        void ReadHandoffPosition()
        {
            positionAtHandoff=player.transform.position;
            flow.Stage3OpeningCompleting-=ReadHandoffPosition;
        }
        // 완료 이벤트에서 읽으면 잠금 해제 후 물리 엔진이 이동한 양을 포함하지 않는다.
        flow.Stage3OpeningCompleting+=ReadHandoffPosition;
        bool knownPlayer=player.sprite.texture.name=="Player_Sprite_0";
        Vector3 playerFoot=player.transform.TransformPoint(new Vector3(
            player.sprite.bounds.min.x+player.sprite.bounds.size.x*(knownPlayer?150f/295f:.5f),
            player.sprite.bounds.min.y+player.sprite.bounds.size.y*(knownPlayer?32f/295f:0),0));
        Assert.Less(Vector3.Distance(playerFoot,actor.transform.position),.001f,"연출과 실제 플레이어의 접지점이 같아야 한다.");
        if(skipDuringCut)yield return Until(()=>GameObject.Find("Stage3Meeting")!=null);
        if(skip)OpeningType.GetMethod("Skip").Invoke(opening,null);
        else
        {
            var seen=new System.Collections.Generic.HashSet<Sprite>();
            var frames=Field<Sprite[]>(Resources.Load<ScriptableObject>("Stage4OpeningSettings"),"characterFrames");
            string[] lines={"어? 햄버거 재료들이 왜 이러지...?","이게 어떻게 된 일이지...","그 사람 짓이 분명해!","어디 한번 해보자는 거지?","마주치기만 해봐라...","앗, 주문!","이런 장난에 우리 가게가 망할 줄 알고??","좋아, 제대로 보여주겠어!"};
            int lineIndex=0;string last="";Vector3 foot=actor.transform.position;
            float deadline=Time.realtimeSinceStartup+60;
            bool bannerSeen=false,pullbackSeen=false,reactionSeen=false,ingredientsSeen=false;
            float closeSize=Camera.main.orthographicSize,previousSize=closeSize;
            while(flow.IsStage3OpeningPending && Time.realtimeSinceStartup<deadline) {
                if(seen.Add(actor.sprite) && (actor.sprite==frames[6] || actor.sprite==frames[7]))
                    Capture(actor.sprite==frames[6]?"Discovery7":"Discovery8");
                Assert.AreEqual(foot,actor.transform.position);
                Assert.AreNotSame(frames[3],actor.sprite,"팔을 벌리는 발견 자세는 재생하지 않는다.");
                Assert.AreNotSame(frames[4],actor.sprite,"기본 자세에서 곧바로 고민으로 연결한다.");
                Assert.AreNotSame(frames[8],actor.sprite,"확신 시트의 첫 팔 교차 프레임은 생략한다.");
                var cut=GameObject.Find("Stage3Meeting");
                if(cut!=null) {
                    Assert.AreEqual(1,lineIndex,"재료 컷은 첫 대사 직후에만 나온다.");
                    Assert.IsNull(GameObject.Find("Dialogue"));
                    Assert.AreSame(Field<Sprite>(Resources.Load<ScriptableObject>("Stage4OpeningSettings"),"disturbedIngredients"),cut.GetComponent<Image>().sprite);
                    if(!ingredientsSeen && GameObject.Find("OpeningFade").GetComponent<Image>().color.a<.01f) {
                        Capture("DisturbedIngredients");ingredientsSeen=true;
                    }
                }
                var notice=GameObject.Find("Stage4DiscoveryExclamation");
                if(notice!=null) {
                    Assert.AreEqual(0,lineIndex,"느낌표는 첫 대사 전에만 나타난다.");
                    Assert.IsNull(GameObject.Find("Dialogue"));
                    Assert.AreSame(frames[2],actor.sprite);
                    Assert.IsNotNull(notice.GetComponent<SpriteRenderer>().sprite);
                    if(!reactionSeen)Capture("DiscoveryReaction");reactionSeen=true;
                }
                Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);Assert.AreEqual(0,run.Batch.BatchNumber);
                Assert.IsFalse(flow.CanAcceptActions);
                var text=GameObject.Find("Dialogue")?.GetComponent<Text>();
                if(text!=null && text.text!=last) {
                    Assert.Less(lineIndex,lines.Length);Assert.AreEqual(lines[lineIndex++],text.text);
                    if(lineIndex==1) StagePortraitAssertions.Shows("Dialogue","버거 셰프","01_shocked");
                    if(lineIndex==3) StagePortraitAssertions.Shows("Dialogue","버거 셰프","03_angry");
                    last=text.text;Capture("Dialogue"+lineIndex);
                }
                var banner=GameObject.Find("Stage4Banner");
                if(banner!=null) {
                    bannerSeen=true;
                    var rect=banner.GetComponent<RectTransform>();
                    var reference=Resources.Load<ScriptableObject>("Stage2OpeningSettings");
                    Assert.AreEqual(new Vector2(.5f,1),rect.anchorMin);
                    Assert.AreEqual(new Vector2(.5f,1),rect.pivot);
                    Assert.AreEqual(Field<Vector2>(reference,"bannerPosition"),rect.anchoredPosition);
                    Assert.AreEqual(Field<Vector2>(reference,"bannerSize"),rect.sizeDelta);
                    Assert.AreEqual(closeSize,Camera.main.orthographicSize,.001f,"팻말 표시 중 카메라 고정");
                    if(last!="banner") {Assert.AreEqual(8,lineIndex);Capture("Banner");last="banner";}
                }
                else if(bannerSeen) {
                    Assert.GreaterOrEqual(Camera.main.orthographicSize,previousSize-.001f);
                    if(!pullbackSeen && Camera.main.orthographicSize>closeSize+.2f) {
                        Capture("CameraPullback");pullbackSeen=true;
                    }
                }
                previousSize=Camera.main.orthographicSize;
                yield return null;
            }
            Assert.AreEqual(8,lineIndex);Assert.AreEqual(21,seen.Count);
            Assert.IsTrue(ingredientsSeen);Assert.IsTrue(reactionSeen);Assert.IsTrue(bannerSeen);Assert.IsTrue(pullbackSeen,"팻말 종료 후 카메라가 실제로 뒤로 빠져야 한다.");

        }
        yield return Until(()=>!flow.IsStage3OpeningPending);
        yield return null;
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.IsTrue(flow.CanAcceptActions);
        Assert.IsTrue(positionAtHandoff.HasValue);
        Assert.Less(Vector3.Distance(playerPosition,positionAtHandoff.Value),.001f,"인계 시 본체 위치가 시작점과 같다.");
        Assert.IsNull(GameObject.Find("Stage4DiscoveryExclamation"));
        Assert.IsNull(GameObject.Find("Stage3Meeting"));
        Assert.AreEqual(1,Time.timeScale);Assert.IsTrue(player.enabled);Assert.IsTrue(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsTrue(Camera.main.GetComponents<Behaviour>().Single(b=>b.GetType().Name=="CinemachineBrain").enabled);
        Assert.AreEqual(1,run.Batch.BatchNumber);Assert.AreEqual(3,run.Batch.OrderIds.Length);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.IsFalse(flow.CompleteStage3Opening(token));
        Assert.AreEqual(1,run.Batch.BatchNumber);Assert.IsNull(Object.FindFirstObjectByType(OpeningType));
        if(!skip)Capture("OrdersReady");
    }
    static void Capture(string name)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage4OpeningValidation/"+name+".png",1280,720});
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+60;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"4번 오프닝 대기 시간 초과");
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
