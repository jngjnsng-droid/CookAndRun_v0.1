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
using Flow=CookAndRun.Progression.GameFlowController;
using Object=UnityEngine.Object;
using SessionState=CookAndRun.Progression.SessionState;

public sealed class Stage2EndingTests
{
    [UnityTearDown] public IEnumerator StopPlay() { if(Application.isPlaying)yield return new ExitPlayMode(); }
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage2EndingTests),3);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage2EndingTests));
    static Type EndingType=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage2Ending")).First(t=>t!=null);
    static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);
    [Test] public void OriginalSpritesHaveStablePixelsAndSeparateCards()
    {
        var settings=Resources.Load<ScriptableObject>("Stage2EndingSettings");Assert.IsNotNull(settings);
        var frames=Field<Sprite[]>(settings,"characterFrames");Assert.AreEqual(12,frames.Length);
        foreach(var frame in frames){Assert.AreEqual(new Vector2(362,362),frame.rect.size);Assert.AreEqual(100,frame.pixelsPerUnit);}
        var cards=Field<Sprite[]>(settings,"reviewCards");Assert.AreEqual(3,cards.Length);
        CollectionAssert.AreEqual(new[]{"Review_01_Panda","Review_02_Sparrow","Review_03_Quokka"},cards.Select(s=>s.name));
        foreach(var sprite in new[]{frames[0],cards[0],Field<Sprite>(settings,"phoneScreen")})
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
            Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
        }
    }
    [UnityTest] public IEnumerator FullEndingShowsThreeReviewsThenCommitsSuccessOnce()
    {yield return new EnterPlayMode();yield return Journey(0);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator SkipDuringReturnStillLoadsKitchenAndCommitsOnce()
    {yield return new EnterPlayMode();yield return Journey(1);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator SkipDuringReviewsRestoresCameraAndUi()
    {yield return new EnterPlayMode();yield return Journey(2);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator MissingOptionalPhoneAndSoundsStillCompletes()
    {yield return new EnterPlayMode();yield return Journey(3);yield return new ExitPlayMode();}
    static IEnumerator StartRun()
    {
        yield return SceneManager.LoadSceneAsync("Stage2_Start");
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && GameObject.Find("WakeChef")!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        var opening=GameObject.Find("Stage2Opening").GetComponents<MonoBehaviour>().First(b=>b.GetType().Name=="Stage2Opening");
        opening.GetType().GetMethod("Skip").Invoke(opening,null);
        yield return Until(()=>Flow.Instance.CanAcceptActions && Stage1Run.Instance.Batch.BatchNumber==1);
        Assert.IsTrue(Stage1Run.Instance.IsSchool);
        // 이 연출 검사는 도착 뒤 봉투를 준비한다. 빈 가방 출발 버튼 제한을 우회해 학교 씬만 로드한다.
        Assert.IsTrue(Flow.Instance.LoadGameplayScene(Stage1Run.Instance.DeliveryScene));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage2_Delivery" && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && Object.FindFirstObjectByType<SchoolDeliveryController>()?.BriefingOpen==true);
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();
        school.ConfirmBriefing();school.enabled=false;
        yield return Until(()=>Flow.Instance.CanAcceptActions);
    }
    static IEnumerator Journey(int mode)
    {
        yield return StartRun();
        var flow=Flow.Instance;var run=Stage1Run.Instance;int token=run.AttemptToken,completed=0;
        flow.ChapterEnded+=r=>completed++;
        var settings=Resources.Load<ScriptableObject>("Stage2EndingSettings");
        var phoneArt=Field<Sprite>(settings,"phoneScreen");var cardSound=Field<AudioClip>(settings,"cardSound");var surpriseSound=Field<AudioClip>(settings,"surpriseSound");
        if(mode==3)
        {
            settings.GetType().GetField("phoneScreen").SetValue(settings,null);
            settings.GetType().GetField("cardSound").SetValue(settings,null);
            settings.GetType().GetField("surpriseSound").SetValue(settings,null);
        }
        try
        {
            for(int n=0;n<3;n++)
            {
                Assert.IsFalse(flow.IsStage2EndingPending);
                int index=n%3;var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[index]);string bag="stage2-ending-"+n;
                Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bag,contents=order.expected},token));
                Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(order.orderId,bag,order.required,run.Batch.Delivery.Revision,true,
                    r=>run.Settle(r,run.Batch.Rooms[index],token),null,out var result,out var reason,
                    order.payment==DeliveryPayment.Cash?(int?)(order.cashReceived-order.displayPrice):null),reason);
                flow.PublishStage1Settlement();
            }
            Assert.IsTrue(flow.IsStageClearPending);Assert.IsTrue(flow.ConfirmStageClear(token));
            Assert.IsTrue(flow.IsStage2EndingPending);Assert.IsFalse(flow.IsStage1EndingPending);Assert.IsFalse(flow.CanAcceptActions);
            Assert.IsFalse(flow.IsStageCleared(2));Assert.AreEqual(1,completed);
            Assert.IsFalse(run.NextBatch());Assert.AreEqual(0,Time.timeScale);Assert.IsFalse(flow.CompleteStage2Ending(token-1));
            long wallet=flow.Session.Wallet;double remaining=flow.Session.RemainingSeconds;
            yield return Until(()=>GameObject.Find("Stage2EndingCanvas")!=null);
            var ending=Object.FindFirstObjectByType(EndingType);
            if(mode==1)EndingType.GetMethod("Skip").Invoke(ending,null);
            else
            {
                yield return Until(()=>GameObject.Find("Stage2EndingChef")!=null);
                var actor=GameObject.Find("Stage2EndingChef").GetComponent<SpriteRenderer>();
                Assert.AreEqual(actor.transform.localScale.x,actor.transform.localScale.y);
                Assert.IsFalse(GameObject.Find("Player").GetComponent<SpriteRenderer>().enabled);
                Assert.IsFalse(run.hud.GetComponent<Canvas>().enabled);Assert.IsFalse(run.hud.resultPanel.activeInHierarchy);
                if(mode==0)
                {
                    yield return Until(()=>GameObject.Find("Stage2EndingDialogue")!=null && GameObject.Find("Stage2EndingDialogue").GetComponent<Text>().text=="정신없이 일만 하다 보니까 리뷰를 챙겨보지 못했네…");Capture("CheckPhone");
                    yield return Until(()=>GameObject.Find("Stage2EndingDialogue")!=null && GameObject.Find("Stage2EndingDialogue").GetComponent<Text>().text=="어…? 리뷰가 이렇게 많이?!");
                    StagePortraitAssertions.Shows("Stage2EndingDialogue","버거 셰프","02_review_surprise");Capture("Surprised");
                }
                if(mode!=3)
                {
                    yield return Until(()=>GameObject.Find("Stage2ReviewPhone")!=null);
                    Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);Assert.AreEqual(1,completed);
                    Assert.IsNull(GameObject.Find("Stage2EndingSpeech"));
                    Assert.IsNotNull(GameObject.Find("ReviewViewport").GetComponent<RectMask2D>());
                    if(mode==2)EndingType.GetMethod("Skip").Invoke(ending,null);
                    else
                    {
                        for(int i=1;i<=3;i++)
                        {
                            int number=i;
                            yield return Until(()=>GameObject.Find("ReviewCard"+number)!=null && GameObject.Find("ReviewCard"+number).GetComponent<Image>().color.a>=.99f);
                            Assert.AreEqual(3,flow.Session.CompletedOrders);Assert.AreEqual(wallet,flow.Session.Wallet);
                            Assert.IsTrue(GameObject.Find("ReviewCard"+i).GetComponent<Image>().preserveAspect);
                            Assert.AreEqual(0,GameObject.Find("ReviewViewport").GetComponentsInChildren<Text>().Length);
                            Capture("Review"+i);
                            if(i==2){Capture("Review4x3",1024,768);Capture("ReviewPortrait",720,1280);}
                        }
                        var frames=Field<Sprite[]>(settings,"characterFrames");
                        yield return Until(()=>actor.sprite==frames[9] && GameObject.Find("Stage2EndingDialogue")!=null && GameObject.Find("Stage2EndingDialogue").GetComponent<Text>().text=="좋아! 앞으로 이렇게만 하자!");Capture("Resolve");
                        yield return Until(()=>actor.sprite==frames[11]);Capture("Cheer");Assert.AreEqual(actor.transform.localScale.x,actor.transform.localScale.y);
                    }
                }
            }
            yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
            Assert.AreEqual(1,completed);Assert.AreEqual(wallet,flow.Session.Wallet);
            Assert.IsTrue(flow.IsStageCleared(2));
            Assert.IsFalse(flow.CompleteStage2Ending(token));Assert.IsFalse(flow.TryClearStage2());
            Assert.IsNull(GameObject.Find("Stage2EndingCanvas"));
            if(mode==0)Capture("Success");
        }
        finally
        {
            settings.GetType().GetField("phoneScreen").SetValue(settings,phoneArt);
            settings.GetType().GetField("cardSound").SetValue(settings,cardSound);
            settings.GetType().GetField("surpriseSound").SetValue(settings,surpriseSound);
        }
    }
    [UnityTest] public IEnumerator BelowTargetTimeExpiryUsesFailureWithoutEnding()
    {
        yield return new EnterPlayMode();yield return StartRun();yield return FailureJourney();yield return new ExitPlayMode();
    }
    static IEnumerator FailureJourney()
    {
        var flow=Flow.Instance;
        Assert.IsFalse(flow.TryClearStage2());flow.Session.AdvanceTime(flow.Session.RemainingSeconds);
        yield return null;
        Assert.IsFalse(flow.IsStage2EndingPending);Assert.IsFalse(flow.Session.LastResult.Passed);Assert.IsFalse(flow.IsStageCleared(2));
    }
    [UnityTest] public IEnumerator SuccessfulTimeExpiryDefersResultAndClearRecordUntilEnding()
    {yield return new EnterPlayMode();yield return StartRun();yield return TimeoutJourney();yield return new ExitPlayMode();}
    static IEnumerator TimeoutJourney()
    {
        var flow=Flow.Instance;int token=flow.Session.RunId,ended=0;
        flow.ChapterEnded+=r=>ended++;
        var rules=flow.Session.CurrentRules;
        for(int i=0;i<rules.CompletedOrderTarget;i++)
            Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(token,2,"timeout-success-"+i,rules.RevenueTarget)));
        // 정산 알림 전 시간 종료 경로도 성공 결과를 즉시 노출하지 않아야 한다.
        flow.Session.AdvanceTime(flow.Session.RemainingSeconds-.001);
        yield return Until(()=>flow.IsStage2EndingPending);
        Assert.AreEqual(SessionState.Result,flow.Session.State);Assert.AreEqual(0,ended);Assert.IsFalse(flow.IsStageCleared(2));
        Assert.IsFalse(flow.ContinueFromResult());
        yield return Until(()=>GameObject.Find("Stage2EndingCanvas")!=null);
        EndingType.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(EndingType),null);
        yield return Until(()=>!flow.IsStage2EndingPending && SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
        Assert.IsTrue(flow.IsStageCleared(2));Assert.IsNull(GameObject.Find("Stage2EndingCanvas"));
    }
    static void Capture(string name,int width=1280,int height=720)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage2EndingValidation/"+name+".png",width,height});
    }
    static IEnumerator Until(Func<bool> condition)
    {
        Func<bool> ready=()=>condition() && !(Stage1Run.Instance?.IsSchool==true && SceneManager.GetActiveScene().name=="Kitchen" &&
            !Flow.Instance.IsStage2OpeningPending && !Flow.Instance.IsEndingPending && !Stage1Run.Instance.Ended && !Stage1Run.Instance.SchoolCookingBriefingSeen);
        float end=Time.realtimeSinceStartup+60;
        while(!ready() && Time.realtimeSinceStartup<end){TutorialTestActions.ClickBriefingIfVisible();yield return null;}
        Assert.IsTrue(ready(),"2번 엔딩 대기 시간 초과 · "+SceneManager.GetActiveScene().name);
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
