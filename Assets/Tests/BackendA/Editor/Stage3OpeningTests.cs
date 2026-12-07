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

public sealed class Stage3OpeningTests
{
    [SetUp] public void SaveProfile()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3OpeningTests),7);
    [TearDown] public void RestoreProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage3OpeningTests));
    static Type OpeningType=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage3Opening")).First(t=>t!=null);
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    [Test] public void ImportedSheetAndBannerUseOriginalPixelsAndUniformScale()
    {
        var settings=Resources.Load<ScriptableObject>("Stage3OpeningSettings");Assert.IsNotNull(settings);
        var frames=Field<Sprite[]>(settings,"characterFrames");Assert.AreEqual(12,frames.Length);
        foreach(var f in frames)
        {
            Assert.AreEqual(new Vector2(362,362),f.rect.size);Assert.AreEqual(100,f.pixelsPerUnit);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(f));
            Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
        }
        Assert.AreEqual(4,Field<Sprite[]>(settings,"meetingFrames").Length);Assert.IsNotNull(Field<Texture2D>(settings,"tutorialBubble"));
    }
    [Test] public void EveryFrameKeepsItsVisibleFeetCenteredAndGrounded()
    {
        var settings=Resources.Load<ScriptableObject>("Stage3OpeningSettings");
        var frames=Field<Sprite[]>(settings,"characterFrames");
        var sheet=new Texture2D(2,2);
        try
        {
            Assert.IsTrue(ImageConversion.LoadImage(sheet,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(frames[0]))));
            var pixels=sheet.GetPixels32();
            foreach(var frame in frames)
            {
                int minX=362,maxX=-1,minY=362;
                // 원본 발 영역의 실제 불투명 픽셀을 측정한다. 임포터의 하드코딩 배열과 비교하지 않는다.
                for(int y=0;y<87;y++)for(int x=0;x<362;x++)
                {
                    if(pixels[((int)frame.rect.y+y)*sheet.width+(int)frame.rect.x+x].a<=180)continue;
                    minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);
                }
                Assert.GreaterOrEqual(maxX,minX,frame.name);
                Assert.AreEqual((minX+maxX+1)*.5f,frame.pivot.x,.01f,frame.name+" 발 중심");
                Assert.AreEqual(minY,frame.pivot.y,.01f,frame.name+" 접지선");
            }
        }
        finally { Object.DestroyImmediate(sheet); }
    }
    [Test] public void SelectingChapterDoesNotInventClearRewards()
    {
        var session=new GameSession(123);
        Assert.IsTrue(session.StartSelectedChapter(3));Assert.AreEqual(3,session.ChapterNumber);
        Assert.AreEqual(123,session.Wallet);Assert.AreEqual(0,session.CompletedOrders);
        Assert.IsFalse(session.StartSelectedChapter(3));
    }
    [UnityTest] public IEnumerator SelectionPlaysPortraitDialogueAndKeepsPreparedOrders()
    {
        yield return new EnterPlayMode();
        yield return SelectAndCheck();
        yield return new ExitPlayMode();
    }
    static IEnumerator SelectAndCheck()
    {
        yield return SceneManager.LoadSceneAsync("Stage_Select");
        yield return null;
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && Flow.Instance!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.TrySelectStage(3),$"scene={SceneManager.GetActiveScene().name}, unlocked={Flow.Instance.IsStageUnlocked(3)}, introduction={Flow.Instance.StageIntroductionPending}, pending={Flow.Instance.IsStage3OpeningPending}, switching={Flow.Instance.IsSwitchingScene}");Assert.IsFalse(Flow.Instance.TrySelectStage(3));
        yield return CheckOpening(false);
    }
    [UnityTest] public IEnumerator DirectEntrySkipAndReentryRestoreState()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Stage3_Start");
        yield return CheckOpening(true);
        int oldToken=Flow.Instance.Session.RunId;
        Assert.IsTrue(Flow.Instance.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.TrySelectStage(3));
        Assert.IsFalse(Flow.Instance.CompleteStage3Opening(oldToken));
        yield return CheckOpening(true);
        yield return new ExitPlayMode();
    }
    static IEnumerator CheckOpening(bool skip)
    {
        yield return Until(()=>GameObject.Find("Stage3Chef")!=null && Stage1Run.Instance!=null && Stage1Run.Instance.Batch!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        var flow=Flow.Instance;var run=Stage1Run.Instance;int token=flow.Session.RunId;
        var actor=GameObject.Find("Stage3Chef").GetComponent<SpriteRenderer>();
        var player=GameObject.Find("Player").GetComponent<SpriteRenderer>();
        double remaining=flow.Session.RemainingSeconds;long wallet=flow.Session.Wallet;
        var batch=run.Batch;
        var orderIds=batch.OrderIds.ToArray();
        Assert.AreEqual(3,flow.Session.ChapterNumber);Assert.AreEqual(1,batch.BatchNumber);
        Assert.AreEqual(3,orderIds.Length);Assert.IsFalse(flow.CanAcceptActions);
        Assert.IsTrue(GameplayLoadingBridge.IsLoading);Assert.AreEqual(0,Time.timeScale);
        Assert.IsFalse(GameplayLoadingBridge.CanAdvanceBackgroundCooking(false));
        Assert.IsFalse(player.enabled);Assert.IsFalse(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsFalse(flow.CompleteStage3Opening(token-1));
        Assert.AreEqual(actor.transform.localScale.x,actor.transform.localScale.y);
        var opening=Object.FindFirstObjectByType(OpeningType);
        if(skip)OpeningType.GetMethod("Skip").Invoke(opening,null);
        else
        {
            var settings=Resources.Load<ScriptableObject>("Stage3OpeningSettings");
            var frames=Field<Sprite[]>(settings,"characterFrames");
            Assert.AreEqual(2f,Field<float>(settings,"meetingLeadInSeconds"));
            yield return Until(()=>GameObject.Find("OpeningFade").GetComponent<Image>().color.a==0);
            float revealTime=Time.unscaledTime;
            var meeting=GameObject.Find("Stage3Meeting").GetComponent<Image>();
            var seen=new System.Collections.Generic.HashSet<Sprite>();
            Assert.IsNull(GameObject.Find("Dialogue"),"회의실이 밝아진 직후에는 말풍선 없이 상황을 보여준다.");
            while(GameObject.Find("Dialogue")==null && Time.unscaledTime-revealTime<3f)
            {
                seen.Add(meeting.sprite);
                Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);
                Assert.AreEqual(1,run.Batch.BatchNumber);
                yield return null;
            }
            Assert.IsNotNull(GameObject.Find("Dialogue"));
            Assert.GreaterOrEqual(Time.unscaledTime-revealTime,1.9f);
            Assert.Greater(seen.Count,1,"대사 대기 중에도 회의실 애니메이션은 계속 재생한다.");
            foreach(var line in new[]{"요즘 이 가게가 뜨고 있는 것 같네?","장난 좀 한 번 쳐봐야겠어 흐흐흐..."})
            {
                yield return Until(()=>GameObject.Find("Dialogue")!=null && GameObject.Find("Dialogue").GetComponent<Text>().text==line);
                StagePortraitAssertions.Shows("Dialogue","라이벌 대표",line.Contains("요즘")?"01_curious":"02_scheming");
                Assert.IsNotNull(GameObject.Find("Stage3Meeting"));
                Capture(line.Contains("요즘")?"MeetingFirst":"MeetingSecond");
                Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);Assert.AreEqual(1,run.Batch.BatchNumber);
                CollectionAssert.AreEqual(orderIds,run.Batch.OrderIds);
            }
            int row=0;
            foreach(var line in new[]{"오늘은 뭔가 불길한 예감이 드는걸...","에이, 뭔일 있겠어?","오늘 하루도 열심히 해보자!"})
            {
                yield return Until(()=>GameObject.Find("Dialogue")!=null && GameObject.Find("Dialogue").GetComponent<Text>().text==line);
                Assert.IsNull(GameObject.Find("Stage3Meeting"));
                Assert.AreSame(frames[row*4],actor.sprite);
                StagePortraitAssertions.Shows("Dialogue","버거 셰프",row==0?"01_foreboding":row==1?"02_reassuring":"자신감 넘치는 버거 셰프-4");
                Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);Assert.AreEqual(1,run.Batch.BatchNumber);
                CollectionAssert.AreEqual(orderIds,run.Batch.OrderIds);
                Capture("Chef"+row);row++;
            }

        }
        yield return CheckTitleUntilGameplay(flow,skip);
        yield return null;
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.IsTrue(flow.CanAcceptActions);
        Assert.AreEqual(1,Time.timeScale);Assert.IsTrue(player.enabled);Assert.IsTrue(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsTrue(Camera.main.GetComponents<Behaviour>().Single(b=>b.GetType().Name=="CinemachineBrain").enabled);
        Assert.AreSame(batch,run.Batch);Assert.AreEqual(1,run.Batch.BatchNumber);
        CollectionAssert.AreEqual(orderIds,run.Batch.OrderIds,"오프닝이 끝나도 준비한 주문을 다시 생성하지 않는다.");
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.IsFalse(flow.CompleteStage3Opening(token));
        Assert.AreEqual(1,run.Batch.BatchNumber);Assert.IsNull(Object.FindFirstObjectByType(OpeningType));
        if(!skip)Capture("OrdersReady");
    }
    static IEnumerator CheckTitleUntilGameplay(Flow flow,bool skip)
    {
        bool wasVisible=false;
        int appearances=0;
        yield return Until(()=>{
            var title=GameObject.Find("Stage3Banner");
            if(title!=null && !wasVisible)
            {
                appearances++;
                var banner=title.GetComponent<Image>();
                var reference=Resources.Load<ScriptableObject>("Stage2OpeningSettings");
                Assert.AreEqual(new Vector2(.5f,1),banner.rectTransform.anchorMin);
                Assert.AreEqual(new Vector2(.5f,1),banner.rectTransform.pivot);
                Assert.AreEqual(Field<Vector2>(reference,"bannerPosition"),banner.rectTransform.anchoredPosition);
                Assert.AreEqual(Field<Vector2>(reference,"bannerSize"),banner.rectTransform.sizeDelta);
                var referenceSprite = Field<Sprite>(reference, "stageBanner");
                Assert.AreSame(referenceSprite, banner.sprite);
                Assert.IsFalse(banner.enabled, "원본 배너에 그려진 Stage 2 문구는 표시하지 않는다.");
                var artwork = title.GetComponentsInChildren<RawImage>();
                Assert.IsNotEmpty(artwork);
                Assert.IsTrue(artwork.All(piece => piece.texture == referenceSprite.texture && !piece.raycastTarget));
                Assert.IsNull(GameObject.Find("Dialogue"),"마지막 오프닝 대사가 끝난 뒤 제목을 표시한다.");
                var number = title.transform.Find("StageBannerNumber").GetComponent<Text>();
                var subtitle = title.transform.Find("StageBannerTitle").GetComponent<Text>();
                Assert.AreEqual("STAGE 3", number.text);
                Assert.AreEqual("드리우는 그림자", subtitle.text);
                foreach (var label in new[] { number, subtitle })
                {
                    Assert.AreSame(Field<Font>(reference, "dialogueFont"), label.font);
                    Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width);
                    Assert.LessOrEqual(label.preferredHeight, label.rectTransform.rect.height);
                }
                Capture("Banner");
            }
            wasVisible=title!=null;
            Assert.IsNull(GameObject.Find("Stage3TitleCanvas"),"규칙 안내에서 오프닝 제목을 다시 띄우지 않는다.");
            return !flow.IsStage3OpeningPending && flow.CanAcceptActions;
        });
        Assert.AreEqual(skip?0:1,appearances,"전체 재생에서 제목을 한 번만 표시한다.");
        Assert.IsNull(GameObject.Find("Stage3Banner"));
    }
    static void Capture(string name)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage3OpeningValidation/"+name+".png",1280,720});
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+60;
        while(!condition() && Time.realtimeSinceStartup<end) {TutorialTestActions.ClickBriefingIfVisible();yield return null;}
        Assert.IsTrue(condition(),"3번 오프닝 대기 시간 초과");
    }
}
