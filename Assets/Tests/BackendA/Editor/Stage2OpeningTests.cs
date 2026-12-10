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

public sealed class Stage2OpeningTests
{
    [SetUp] public void SaveProfile()=>TutorialTestActions.BeginSavedProfile(nameof(Stage2OpeningTests),3);
    [TearDown] public void RestoreProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage2OpeningTests));
    static Type OpeningType=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage2Opening")).First(t=>t!=null);
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    [Test] public void ImportedSheetAndBannerUseOriginalPixelsAndUniformScale()
    {
        var settings=Resources.Load<ScriptableObject>("Stage2OpeningSettings");Assert.IsNotNull(settings);
        var frames=Field<Sprite[]>(settings,"characterFrames");Assert.AreEqual(12,frames.Length);
        foreach(var f in frames)
        {
            Assert.AreEqual(new Vector2(362,362),f.rect.size);Assert.AreEqual(100,f.pixelsPerUnit);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(f));
            Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
        }
        Assert.IsNotNull(Field<Sprite>(settings,"stageBanner"));Assert.IsNotNull(Field<Texture2D>(settings,"tutorialBubble"));
    }
    [Test] public void SelectingChapterDoesNotInventClearRewards()
    {
        var session=new GameSession(123);
        Assert.IsTrue(session.StartSelectedChapter(2));Assert.AreEqual(2,session.ChapterNumber);
        Assert.AreEqual(123,session.Wallet);Assert.AreEqual(0,session.CompletedOrders);
        Assert.IsFalse(session.StartSelectedChapter(2));
    }
    [UnityTest] public IEnumerator SelectionPlaysAllPosesAndStartsOneOrderBatch()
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
        Assert.IsTrue(Flow.Instance.TrySelectStage(2),$"scene={SceneManager.GetActiveScene().name}, unlocked={Flow.Instance.IsStageUnlocked(2)}, introduction={Flow.Instance.StageIntroductionPending}, pending={Flow.Instance.IsStage2OpeningPending}, switching={Flow.Instance.IsSwitchingScene}");Assert.IsFalse(Flow.Instance.TrySelectStage(2));
        yield return CheckOpening(false);
    }
    [UnityTest] public IEnumerator DirectEntrySkipAndReentryRestoreState()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Stage2_Start");
        yield return CheckOpening(true);
        int oldToken=Flow.Instance.Session.RunId;
        Assert.IsTrue(Flow.Instance.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.TrySelectStage(2));
        Assert.IsFalse(Flow.Instance.CompleteStage2Opening(oldToken));
        yield return CheckOpening(true);
        yield return new ExitPlayMode();
    }
    static IEnumerator CheckOpening(bool skip)
    {
        yield return Until(()=>GameObject.Find("WakeChef")!=null && Stage1Run.Instance!=null && Stage1Run.Instance.Batch!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        var flow=Flow.Instance;var run=Stage1Run.Instance;int token=flow.Session.RunId;
        var actor=GameObject.Find("WakeChef").GetComponent<SpriteRenderer>();
        var player=GameObject.Find("Player").GetComponent<SpriteRenderer>();
        double remaining=flow.Session.RemainingSeconds;long wallet=flow.Session.Wallet;
        Assert.AreEqual(2,flow.Session.ChapterNumber);Assert.AreEqual(0,run.Batch.BatchNumber);
        Assert.IsTrue(run.IsSchool);Assert.AreEqual("Stage2_Delivery",run.DeliveryScene);
        Assert.AreEqual(10000,run.orderReward);Assert.AreEqual(30000,flow.Session.CurrentRules.RevenueTarget);
        Assert.AreEqual(180,remaining,.01,"오프닝은 학교의 3분을 소비하지 않는다.");
        Assert.AreEqual(0,run.Batch.OrderIds.Length);Assert.IsFalse(flow.CanAcceptActions);
        Assert.IsTrue(GameplayLoadingBridge.IsLoading);Assert.AreEqual(0,Time.timeScale);
        Assert.IsFalse(GameplayLoadingBridge.CanAdvanceBackgroundCooking(false));
        Assert.IsFalse(player.enabled);Assert.IsFalse(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsFalse(flow.CompleteStage2Opening(token-1));
        Assert.AreEqual(actor.transform.localScale.x,actor.transform.localScale.y);
        var opening=Object.FindFirstObjectByType(OpeningType);
        if(skip)
        {
            OpeningType.GetMethod("Skip").Invoke(opening,null);
            yield return Until(() => GameObject.Find("Stage2Banner") != null);
            Assert.IsFalse(flow.CanAcceptActions);
            Assert.AreEqual(0, run.Batch.BatchNumber);
        }
        else
        {
            var settings=Resources.Load<ScriptableObject>("Stage2OpeningSettings");
            var frames=Field<Sprite[]>(settings,"characterFrames");
            foreach(var item in new[]{(5,"아이쿠…","Wake","01_groggy"),(7,"가게에서 깜빡 잠들어버렸네…","Embarrassed","02_embarrassed"),(11,"오늘은 뭔가 특별한 주문이 들어올 것만 같은 느낌이 드는 걸?","Expectation","03_hopeful")})
            {
                yield return Until(()=>GameObject.Find("Dialogue")!=null && GameObject.Find("Dialogue").GetComponent<Text>().text==item.Item2);
                StagePortraitAssertions.Shows("Dialogue","버거 셰프",item.Item4);
                Assert.AreSame(frames[item.Item1],actor.sprite);Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);
                Assert.AreEqual(0,run.Batch.BatchNumber);Capture(item.Item3);
            }
            yield return Until(()=>GameObject.Find("Stage2Banner")!=null);Capture("Banner");
            Assert.IsFalse(flow.CanAcceptActions);Assert.AreEqual(0,run.Batch.BatchNumber);
        }
        yield return Until(()=>!flow.IsStage2OpeningPending);
        yield return Until(()=>Object.FindFirstObjectByType<SchoolCookingBriefing>()?.IsVisible==true);
        double beforeBriefing=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(beforeBriefing,flow.Session.RemainingSeconds);
        Assert.AreEqual(1,run.Batch.BatchNumber);Assert.IsFalse(flow.CanAcceptActions);
        Object.FindFirstObjectByType<SchoolCookingBriefing>().Confirm();yield return null;
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.IsTrue(flow.CanAcceptActions);
        Assert.AreEqual(1,Time.timeScale);Assert.IsTrue(player.enabled);Assert.IsTrue(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsTrue(Camera.main.GetComponents<Behaviour>().Single(b=>b.GetType().Name=="CinemachineBrain").enabled);
        Assert.AreEqual(1,run.Batch.BatchNumber);Assert.AreEqual(3,run.Batch.OrderIds.Length);
        foreach(var id in run.Batch.OrderIds) {
            var order=run.Batch.Delivery.ReadOrder(id);
            Assert.AreEqual(10000,order.displayPrice);
            Assert.AreEqual(DeliveryAction.None,order.required & DeliveryAction.Bell);
        }
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.IsFalse(flow.CompleteStage2Opening(token));
        Assert.AreEqual(1,run.Batch.BatchNumber);Assert.IsNull(Object.FindFirstObjectByType(OpeningType));
        if(!skip)Capture("OrdersReady");
    }
    static void Capture(string name)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage2OpeningValidation/"+name+".png",1280,720});
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+60;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"2번 오프닝 대기 시간 초과");
    }
}
