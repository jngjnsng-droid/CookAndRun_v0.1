using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class Stage4EndingTests
{
    static Type Ending=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage4Ending")).First(t=>t!=null);
    static ScriptableObject Settings=>Resources.Load<ScriptableObject>("Stage4EndingSettings");
    static object Instance=>Object.FindFirstObjectByType(Ending);
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    static string Phase=>(string)Ending.GetProperty("Phase").GetValue(Instance);
    static void Skip()=>Ending.GetMethod("Skip").Invoke(Instance,null);
    [UnityTearDown] public IEnumerator Leave(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage4EndingTests),0);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage4EndingTests));

    [Test] public void SheetsUseOriginalSecretaryAndSeatedBossWithFixedScale()
    {
        Assert.IsNotNull(Settings);
        foreach(var entry in new[]{("chef",8),("secretary",8),("boss",6)}) {
            var frames=Field<Sprite[]>(Settings,entry.Item1);Assert.AreEqual(entry.Item2,frames.Length);
            Assert.IsFalse(frames.Any(f=>f==null));Assert.AreEqual(1,frames.Select(f=>f.pixelsPerUnit).Distinct().Count());
            string path=AssetDatabase.GetAssetPath(frames[0]);StringAssert.Contains("/Stage4/ending/",path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
        }
        Assert.IsNotNull(Field<Sprite>(Settings,"office"));
    }

    [UnityTest] public IEnumerator SuccessfulSettlementAndSkipCompleteOnlyOnce()
    {UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);yield return new EnterPlayMode();foreach(var frame in StudioTestSteps.Frames(Settlement()))yield return frame;yield return new ExitPlayMode();}
    static IEnumerator Settlement()
    {
        yield return Prepare();
        var flow=Flow.Instance;
        Assert.IsFalse(flow.IsStage4EndingPending);
        int completed=0;Action<ChapterResult> handler=r=>completed++;flow.ChapterEnded+=handler;
        try {
            if(Field<Sprite>(Settings,"park")==null)
                LogAssert.Expect(LogType.Error,"Stage4Ending: 필수 엔딩 에셋 누락. 기존 결과로 복구합니다.");
            Assert.IsTrue(BeginParkEnding(flow));Assert.IsTrue(flow.IsStage4EndingPending);int token=flow.Session.RunId;
            long wallet=flow.Session.Wallet;
            Assert.IsFalse(flow.CanAcceptActions);Assert.IsTrue(flow.IsClockSuspended);
            Assert.IsFalse(flow.CompleteStage4Ending(token-1));
            if(Field<Sprite>(Settings,"park")!=null) {
                yield return Until(()=>Phase=="Park");Skip();Skip();
            }
            yield return Until(()=>!flow.IsEndingPending && !GameplayLoadingBridge.IsTransitionActive);
            Assert.AreEqual(1,completed);Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsTrue(flow.IsStageClearPending);
            Assert.AreEqual(3,flow.Session.LastResult.CompletedOrders);
            Assert.AreEqual(wallet,flow.Session.Wallet);Assert.IsFalse(flow.CompleteStage4Ending(token));
            Assert.IsNull(GameObject.Find("Stage4EndingWorld"));Assert.IsNull(GameObject.Find("Stage4EndingCanvas"));
        } finally {flow.ChapterEnded-=handler;}
    }

    [UnityTest] public IEnumerator FullStoryKeepsSeatedBossAndRestoresState()
    {UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);yield return new EnterPlayMode();foreach(var frame in StudioTestSteps.Frames(Full()))yield return frame;yield return new ExitPlayMode();}
    static IEnumerator Full()
    {
        if(Field<Sprite>(Settings,"park")==null)Assert.Ignore("공원 원본 누락: 전체 실제 재생 검증은 배경 연결 후 실행해야 한다.");
        yield return Prepare();var flow=Flow.Instance;
        Assert.IsTrue(BeginParkEnding(flow));long wallet=flow.Session.Wallet;double clock=flow.Session.RemainingSeconds;
        bool park=false,office=false,challenge=false,final=false;float elapsed=0;
        while(flow.IsEndingPending && elapsed<160) {
            elapsed+=Time.unscaledDeltaTime;
            Assert.IsFalse(flow.CanAcceptActions);Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(clock,flow.Session.RemainingSeconds);
            if(Phase=="Park" && !park && GameObject.Find("Stage4EndingDialogue")!=null)
            {
                StagePortraitAssertions.Shows("Stage4EndingDialogue","비서","01_shout");
                Capture("Park");park=true;
            }
            if(Phase=="Office" || Phase=="Challenge" || Phase=="FinalHold") {
                var boss=GameObject.Find("Stage4EndingBoss").GetComponent<SpriteRenderer>();
                CollectionAssert.Contains(Field<Sprite[]>(Settings,"boss"),boss.sprite);
                Assert.IsFalse(boss.flipX);
                var chef=GameObject.Find("Stage4EndingChef").GetComponent<SpriteRenderer>();
                Assert.IsFalse(chef.flipX);Assert.Less(chef.transform.position.x,boss.transform.position.x);
                if(Phase=="Office" && !office && GameObject.Find("Stage4EndingDialogue")!=null)
                {
                    StagePortraitAssertions.Shows("Stage4EndingDialogue","라이벌 대표","01_reprimand");
                    Capture("Office");office=true;
                }
                challenge|=Phase=="Challenge";final|=Phase=="FinalHold";
            }
            yield return null;
        }
        Assert.IsFalse(flow.IsEndingPending);Assert.IsTrue(park && office && challenge && final);
        Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsTrue(flow.IsStageClearPending);Assert.IsNull(GameObject.Find("Stage4EndingWorld"));
        yield return Until(()=>!GameplayLoadingBridge.IsTransitionActive);
    }
    static void Capture(string name)
    {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage4EndingValidation/"+name+".png",1280,720});
    }
    static bool BeginParkEnding(Flow flow)
    {
        var session=flow.Session;
        foreach(var order in CookAndRun.Delivery.Stage1Run.Instance.Batch.OrderIds)
            Assert.IsTrue(session.TrySettleOrder(new OrderOutcome(session.RunId,4,order,0)));
        Assert.IsTrue(session.TryBeginStage4CourierChase(0,1,-10,10));
        Assert.IsTrue(session.TryBindStage4Courier());
        return flow.TryClearStage4();
    }
    static IEnumerator Prepare()
    {
        var load=SceneManager.LoadSceneAsync("Stage4_Start");while(!load.isDone)yield return null;
        yield return Until(()=>{
            var opening=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c=>c.GetType().Name=="Stage3Opening");
            opening?.GetType().GetMethod("Skip").Invoke(opening,null);
            return SceneManager.GetActiveScene().name=="Kitchen" && Flow.Instance!=null && Flow.Instance.CanAcceptActions &&
                !GameplayLoadingBridge.IsTransitionActive && CookAndRun.Delivery.Stage1Run.Instance?.Batch?.OrderIds.Length==3;
        });
        Assert.IsTrue(Flow.Instance.LoadGameplayScene("Stage4_Delivery"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage4_Delivery" && Flow.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
    }
    static IEnumerator Until(Func<bool> predicate)
    {
        float end=Time.realtimeSinceStartup+30;while(!predicate() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(predicate(),"4번 엔딩 대기 시간 초과");
    }
}
