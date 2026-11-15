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
using SessionState=CookAndRun.Progression.SessionState;
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class Stage1EndingTests
{
    [SetUp] public void SaveProfile()=>TutorialTestActions.BeginSavedProfile(nameof(Stage1EndingTests),3);
    [TearDown] public void RestoreProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage1EndingTests));
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    [Test] public void AssetsHaveStableScaleFootPivotsAndMatchingPhoneBounds()
    {
        var settings=Resources.Load<ScriptableObject>("Stage1EndingSettings");Assert.IsNotNull(settings);
        var frames=Field<Sprite[]>(settings,"characterFrames");Assert.AreEqual(12,frames.Length);
        for(int i=0;i<12;i++)
        {
            Assert.AreEqual(new Vector2(362,362),frames[i].rect.size);Assert.AreEqual(100,frames[i].pixelsPerUnit);
            Assert.AreEqual(180,frames[i].pivot.x,.01f);Assert.AreEqual(i<4?40:i<8?39:56,frames[i].pivot.y,.01f);
        }
        var before=Field<Sprite>(settings,"phoneBefore");var after=Field<Sprite>(settings,"phoneAfter");
        Assert.AreEqual(before.rect.size,after.rect.size);Assert.AreEqual(before.pivot,after.pivot);
        foreach(var sprite in new[]{frames[0],before})
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
            Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
        }
    }
    [UnityTest] public IEnumerator ThreeSettlementsGateEndingAndCompletionIsExactlyOnce()
    {
        yield return new EnterPlayMode();
        yield return Gates();
        yield return new ExitPlayMode();
    }
    static IEnumerator Gates()
    {
        yield return SceneManager.LoadSceneAsync("Stage_Select");yield return null;
        var flow=Flow.EnsureExists();Assert.IsTrue(flow.StartStage1Session(20000));
        int token=flow.Session.RunId;int ended=0;flow.ChapterEnded+=r=>ended++;
        Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(token,1,"one",20000)));flow.PublishStage1Settlement();
        Assert.IsFalse(flow.IsStage1EndingPending,"목표만 달성한 첫 주문에서는 종료 금지");
        Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(token,1,"two",0)));flow.PublishStage1Settlement();
        Assert.IsFalse(flow.IsStage1EndingPending);
        Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(token,1,"three",0)));flow.PublishStage1Settlement();
        Assert.IsTrue(flow.IsStage1EndingPending);Assert.IsFalse(flow.CanAcceptActions);Assert.AreEqual(0,Time.timeScale);
        Assert.IsFalse(flow.TryClearStage1());Assert.IsFalse(flow.CompleteStage1Ending(token-1));
        Assert.IsFalse(flow.TrySettleStage1Order(new OrderOutcome(token,1,"four",8000)));
        long wallet=flow.Session.Wallet;
        Assert.IsTrue(flow.CompleteStage1Ending(token));Assert.IsFalse(flow.CompleteStage1Ending(token));
        Assert.AreEqual(1,ended);Assert.AreEqual(wallet,flow.Session.Wallet);Assert.IsTrue(flow.IsStageCleared(1));
    }
    [UnityTest] public IEnumerator ThreeAccurateOrdersStartEndingRegardlessOfLegacyRevenueTarget()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Stage_Select");yield return null;
        var flow=Flow.EnsureExists();Assert.IsTrue(flow.StartStage1Session(20000));
        for(int i=0;i<3;i++)
        {
            Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(flow.Session.RunId,1,"short-"+i,5000)));
            flow.PublishStage1Settlement();
        }
        Assert.IsTrue(flow.IsStage1EndingPending);Assert.IsFalse(flow.CanAcceptActions);
        Assert.IsNull(flow.Session.LastResult);
        Assert.IsTrue(flow.CompleteStage1Ending(flow.Session.RunId));Assert.IsTrue(flow.Session.LastResult.Passed);
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator FullEndingReturnsToKitchenAndShowsReviewWhileClockIsStopped()
    {
        yield return new EnterPlayMode();yield return Journey(false);yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator SkipStillReturnsToKitchenAndCompletesOnce()
    {
        yield return new EnterPlayMode();yield return Journey(true);yield return new ExitPlayMode();
    }
    static IEnumerator Journey(bool skip)
    {
        yield return SceneManager.LoadSceneAsync("Stage1_Delivery");
        yield return Until(()=>Stage1Run.Instance!=null && Stage1Run.Instance.Batch!=null && Flow.Instance.CanAcceptActions);
        var run=Stage1Run.Instance;var flow=Flow.Instance;int token=run.AttemptToken;
        var ids=run.Batch.OrderIds.ToArray();
        for(int i=0;i<3;i++)
        {
            var order=run.Batch.Delivery.ReadOrder(ids[i]);
            string bagId="ending-bag-"+i;
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bagId,contents=order.expected},token));
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(order.orderId,bagId,order.required,
                run.Batch.Delivery.Revision,true,r=>run.Settle(r,run.Batch.Rooms[i],token),null,out var result,out var reason),reason);
            flow.PublishStage1Settlement();
        }
        Assert.IsTrue(run.Batch.AllCompleted);Assert.IsTrue(flow.IsStage1EndingPending);Assert.IsFalse(run.NextBatch());
        long wallet=flow.Session.Wallet;double remaining=flow.Session.RemainingSeconds;
        yield return Until(()=>GameObject.Find("Stage1EndingCanvas")!=null);
        Assert.IsFalse(run.hud.clear.gameObject.activeSelf);
        if(skip)
        {
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage1Ending")).First(t=>t!=null);
            type.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(type),null);
        }
        else
        {
            yield return Until(()=>GameObject.Find("EndingChef")!=null);
            var actor=GameObject.Find("EndingChef").GetComponent<SpriteRenderer>();
            Assert.AreEqual(actor.transform.localScale.x,actor.transform.localScale.y);
            Assert.IsFalse(GameObject.Find("Player").GetComponent<SpriteRenderer>().enabled);
            Assert.AreEqual(0,Time.timeScale);Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);
            var art=Resources.Load<ScriptableObject>("Stage1EndingSettings");
            var frames=Field<Sprite[]>(art,"characterFrames");
            yield return Until(()=>GameObject.Find("EndingSpeech")!=null);
            var speech=GameObject.Find("EndingSpeech");
            var line=speech.GetComponentInChildren<Text>();
            Assert.AreEqual("아싸, 다행히 이번 달은 버틸 수 있겠다!! 점점 어떻게 해야 할지 감이 잡히는걸!?",line.text);
            Assert.AreSame(frames[3],actor.sprite);
            float dialogueStart=Time.realtimeSinceStartup;
            Capture("Joy");
            // 캡처의 동기 렌더 비용과 관계없이 표시 중 자세 유지/최소 표시 시간을 확인한다.
            while(speech.activeSelf)
            {
                Assert.AreSame(frames[3],actor.sprite);
                Assert.Less(Time.realtimeSinceStartup-dialogueStart,10f);
                yield return null;
            }
            Assert.GreaterOrEqual(Time.realtimeSinceStartup-dialogueStart,2.9f);
            Assert.AreEqual(3f,Field<float>(art,"dialogueSeconds"));
            yield return Until(()=>speech.activeSelf);
            Assert.AreEqual("오늘 너무 무리했나... 잠이 오네...",line.text);
            Assert.AreSame(frames[6],actor.sprite);
            float sleepyStart=Time.realtimeSinceStartup;
            Capture("SleepyDialogue");
            while(speech.activeSelf)
            {
                Assert.AreSame(frames[6],actor.sprite);
                Assert.Less(Time.realtimeSinceStartup-sleepyStart,10f);
                yield return null;
            }
            Assert.GreaterOrEqual(Time.realtimeSinceStartup-sleepyStart,1.9f);
            Assert.AreEqual(2f,Field<float>(art,"sleepyDialogueSeconds"));
            yield return Until(()=>actor.sprite==frames[10]);Capture("Sleep");
            var fade=GameObject.Find("EndingFade").GetComponent<Image>();
            yield return Until(()=>fade.color.a>.1f);
            Assert.Less(fade.color.a,1f);Assert.IsNull(GameObject.Find("ReviewPhone"));
            yield return Until(()=>GameObject.Find("ReviewPhone")!=null);
            Assert.Greater(fade.color.a,.9f);
            yield return Until(()=>fade.color.a==0);
            var phone=GameObject.Find("ReviewPhone").GetComponent<Image>();
            Assert.IsTrue(phone.preserveAspect);
            var settings=Resources.Load<ScriptableObject>("Stage1EndingSettings");
            Assert.AreSame(Field<Sprite>(settings,"phoneBefore"),phone.sprite);Capture("PhoneBefore");
            yield return Until(()=>phone.sprite==Field<Sprite>(settings,"phoneAfter"));
            Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);
            Capture("Review");Capture("Review4x3",1024,768);Capture("ReviewPortrait",720,1280);
        }
        yield return Until(()=>flow.Session.State==SessionState.Result);
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.IsTrue(flow.Session.LastResult.Passed);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(3,flow.Session.CompletedOrders);
        Assert.AreEqual(1,run.Batch.BatchNumber);Assert.IsFalse(flow.CompleteStage1Ending(token));
        yield return null;Assert.IsTrue(run.hud.resultPanel.activeSelf);
    }
    static void Capture(string name,int width=1280,int height=720)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage1EndingValidation/"+name+".png",width,height});
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+45;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"엔딩 전환 대기 시간 초과");
    }
}
