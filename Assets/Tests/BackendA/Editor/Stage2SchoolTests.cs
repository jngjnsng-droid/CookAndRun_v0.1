using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public sealed class Stage2SchoolTests
{
    [SetUp]public void Preserve()=>TutorialTestActions.BeginSavedProfile(nameof(Stage2SchoolTests));
    [TearDown]public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage2SchoolTests));
    [Test] public void SchoolOrdersRespectQuantitiesAndExactContentsWithoutChangingStage1()
    {
        var source=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset").order.expected;
        string before=DeliveryJudge.Describe(source);
        for(int seed=0;seed<60;seed++) {
            var batch=new Stage1Batch(seed,"test");Assert.IsTrue(batch.Next(source,10000,true));
            foreach(string id in batch.OrderIds) {
                var o=batch.Delivery.ReadOrder(id);
                var drinks=o.expected.foods.Where(a=>new[]{"cola","cola-bottle","zero-cola","zero-cola-bottle"}.Contains(a.id)).ToArray();
                Assert.That(drinks.Sum(a=>a.count),Is.InRange(1,2));Assert.That(drinks.Length,Is.InRange(1,2));
                Assert.That(o.expected.foods.Single(a=>a.id=="fries").count,Is.InRange(1,2));
                Assert.AreEqual(10000,o.displayPrice);StringAssert.StartsWith("s2-",id);StringAssert.Contains("원해요",o.requestText);
                var bag=new Bag{id="valid",contents=batch.Delivery.ReadOrder(id).expected};
                Assert.AreEqual(0,Stage1Batch.Penalty(o,bag,o.required,int.Parse(o.destinationId)));
                bag.contents.foods.Single(a=>a.id=="fries").count++;
                Assert.AreEqual(100,Stage1Batch.Penalty(o,bag,o.required,int.Parse(o.destinationId)));
            }
            var standard=new Stage1Batch(seed,"old");standard.Next(source,8000);
            Assert.IsTrue(standard.OrderIds.All(id=>standard.Delivery.ReadOrder(id).expected.foods.Single(a=>a.id=="fries").count==1));
        }
        Assert.AreEqual(before,DeliveryJudge.Describe(source));
    }
    [Test]public void PatrolDetectsFrontAndFastCrossingButHiddenAndInteractionAreSafe()
    {
        var p=new SchoolPatrol(-10,10,0,1,1,2);
        Assert.IsFalse(p.Sees(-.1f));Assert.IsTrue(p.Sees(1.9f));Assert.IsFalse(p.Sees(2.1f));
        Assert.IsFalse(p.Tick(1,1,1,false,true));Assert.AreEqual(0,p.X);
        Assert.IsFalse(p.Tick(1,1,1,true,false));Assert.AreEqual(1,p.X);
        Assert.IsTrue(p.Tick(.1f,4,-1,false,false),"달리며 범위를 통과해도 발각");
        var q=new SchoolPatrol(-2,2,1.5f,1,1,1);q.Tick(1,100,100,true,false);
        Assert.AreEqual(-1,q.Direction);Assert.AreEqual(1.5f,q.X,.001f);
    }
    [Test]public void ForcedFailureOverridesTargetAndRetryPreservesWalletAtStage2()
    {
        var s=new GameSession(123, true,new[]{new ChapterRules(1,180,20000),new ChapterRules(2,180,30000)});
        Assert.IsTrue(s.PrepareSelectedChapter(2));s.StartChapter();int old=s.RunId;
        Assert.IsTrue(s.TrySettleOrder(new OrderOutcome(old,2,"order",30000)));
        Assert.IsTrue(s.TryFailChapter("선생님에게 들켰어요!"));Assert.IsFalse(s.LastResult.Passed);
        Assert.AreEqual(30123,s.Wallet);Assert.IsFalse(s.TryFailChapter("중복"));
        Assert.IsTrue(s.RetryChapter(true));Assert.AreEqual(2,s.ChapterNumber);Assert.AreEqual(180,s.RemainingSeconds);
        Assert.AreEqual(30123,s.Wallet);Assert.AreEqual(0,s.CompletedOrders);Assert.AreNotEqual(old,s.RunId);
    }
    static IEnumerator Until(Func<bool> condition,int seconds=30)
    {
        float end=Time.realtimeSinceStartup+seconds;while(!condition()&&Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"Stage2 상태 전환 제한 시간");
    }
    static void Capture(string name)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        var camera=Camera.main;float oldAspect=camera.aspect;var oldPosition=camera.transform.position;
        try {
            camera.aspect=1280f/720;camera.GetComponent<Stage1CameraFollow>()?.SendMessage("LateUpdate");
            type.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage2Review/Captures/"+name+".png",1280,720});
        } finally {camera.aspect=oldAspect;camera.transform.position=oldPosition;}
    }
    static IEnumerator LoadSchool()
    {
        var op=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Stage2_Delivery.unity",new LoadSceneParameters(LoadSceneMode.Single));
        while(!op.isDone)yield return null;
        yield return Until(()=>Stage1Run.Instance?.Batch?.OrderIds.Length==3 && Object.FindFirstObjectByType<SchoolDeliveryController>()?.Patrol!=null);
        yield return new WaitForSeconds(.4f);
    }
    [UnityTest]public IEnumerator HiddenWindowRunsPatrolAndClockThenCaughtFailureAndRetry()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return HiddenJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator HiddenJourney()
    {
        yield return LoadSchool();
        var run=Stage1Run.Instance;
        var flow=GameFlowController.Instance;
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>(FindObjectsInactive.Include);
        Assert.IsNotNull(school,"학교 컴포넌트. roots="+string.Join(",",SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.name)));
        Assert.IsNotNull(run,"실제 Run");Assert.IsNotNull(flow,"실제 A");
        var c=school.delivery;
        Assert.That(c.player.GetComponent<DeliveryCharacterPresentation>().uniformWorldScale,Is.GreaterThan(.9f),"학교 캐릭터 확대가 씬 사본에 저장돼야 한다.");
        Assert.AreEqual(2,flow.Session.ChapterNumber);Assert.AreEqual(180,flow.Session.CurrentRules.DurationSeconds);
        Assert.AreEqual(30000,flow.Session.CurrentRules.RevenueTarget);Assert.AreEqual("Stage2_Delivery",run.DeliveryScene);
        c.player.position=new Vector3(c.doors[0].position.x,c.player.position.y,0);yield return null;
        Capture("01_Corridor");
        school.OpenChoice();Assert.IsTrue(school.Choosing);float x=school.Patrol.X;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(x,school.Patrol.X);
        Capture("02_Choose");school.HideInClassroom();yield return Until(()=>school.IsHidden);
        double time=flow.Session.RemainingSeconds;x=school.Patrol.X;
        yield return new WaitForSecondsRealtime(.3f);Assert.Less(flow.Session.RemainingSeconds,time);Assert.AreNotEqual(x,school.Patrol.X);
        Assert.IsTrue(school.peekCamera.enabled);Assert.IsNotNull(school.windowView.texture);Capture("03_Hidden");
        var map=Camera.main.GetComponent<Stage1CameraFollow>().map.bounds;
        float half=school.peekCamera.orthographicSize*school.windowView.texture.width/school.windowView.texture.height;
        Assert.GreaterOrEqual(school.peekCamera.transform.position.x-half,map.min.x-.01f);
        Assert.LessOrEqual(school.peekCamera.transform.position.x+half,map.max.x+.01f);
        flow.SetPaused(true);x=school.Patrol.X;time=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(x,school.Patrol.X);Assert.AreEqual(time,flow.Session.RemainingSeconds);
        flow.SetPaused(false);school.ExitClassroom();Assert.IsFalse(school.IsHidden);Assert.IsTrue(school.playerSprite.enabled);
        run.hud.OpenOrders();yield return null;Capture("04_KoreanOrder");run.hud.CloseOrders();
        // 현재 시야 안으로 진입: A 결과가 실패이고 2번만 종료되는지 확인한다.
        c.player.position=new Vector3(school.Patrol.X+school.Patrol.Direction*.5f,c.player.position.y,0);
        yield return Until(()=>run.Ended);Assert.IsFalse(flow.Session.LastResult.Passed);Assert.AreEqual(2,flow.Session.LastResult.ChapterNumber);
        Assert.IsFalse(flow.IsStageCleared(2));StringAssert.Contains("선생님",flow.Session.LastResult.FailureReason);
        yield return null;Capture("05_Caught");int token=run.AttemptToken;
        run.Retry();yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions,60);
        Assert.AreEqual(2,flow.Session.ChapterNumber);Assert.AreNotEqual(token,run.AttemptToken);Assert.That(flow.Session.RemainingSeconds,Is.GreaterThan(175));
        Assert.IsNull(run.SchoolPatrol);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
    }
    [UnityTest]public IEnumerator SchoolDeliveryUsesStudentPosesAndSingleSettlement()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return DeliveryJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator DeliveryJourney()
    {
        yield return LoadSchool();
        var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>(FindObjectsInactive.Include);
        Assert.IsNotNull(school,"학교 컴포넌트. roots="+string.Join(",",SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.name)));
        Assert.IsNotNull(run,"실제 Run");var c=school.delivery;
        school.enabled=false;c.acceptDoorKey=false;
        var o=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);int room=int.Parse(o.destinationId);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="school-test-bag",contents=o.expected},run.AttemptToken));
        c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);yield return null;yield return null;c.OpenInteraction();yield return null;
        Assert.IsTrue(c.firstPerson.stage1Art.customers[0].id.StartsWith("student"));Capture("06_Door");
        if((o.required&DeliveryAction.Hand)!=0) {
            c.ActivateInteractionSlot((o.required&DeliveryAction.Bell)!=0?2:1);
            yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
            Assert.AreEqual(390,run.hud.ordersPanel.GetComponent<Stage1OrderBoard>().PanelSize.x,"손님 얼굴 옆에 세로 주문창");
            Capture("07_Student");c.ChooseDelivery(DeliveryAction.Hand);
        } else c.ChooseDelivery(DeliveryAction.Door);
        c.SelectBag("school-test-bag");c.OpenConfirmation();c.Confirm();c.Confirm();
        yield return Until(()=>c.ReactionFinished);Assert.AreEqual(1,GameFlowController.Instance.Session.CompletedOrders);
        Assert.AreEqual(10000,GameFlowController.Instance.Session.ChapterRevenue);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        Capture("08_Settlement");
    }
    [UnityTest]public IEnumerator SelectionKitchenSchoolClearAndSavedUnlockKeepExistingProgress()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return ClearJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator ClearJourney()
    {
        var flow=GameFlowController.EnsureExists();
        Assert.IsTrue(flow.StartStage1Session(0));Assert.IsTrue(flow.TryClearStage1());
        Assert.IsTrue(flow.IsStageCleared(1));Assert.IsFalse(flow.IsStageCleared(0));
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        StringAssert.EndsWith("_15",GameObject.Find("Stage2Label").GetComponent<UnityEngine.UI.Image>().sprite.name);
        StringAssert.EndsWith("_14",GameObject.Find("Stage3Label").GetComponent<UnityEngine.UI.Image>().sprite.name);
        Assert.IsTrue(flow.TrySelectStage(2));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions && Stage1Run.Instance?.Batch?.OrderIds.Length==3,60);
        var run=Stage1Run.Instance;Assert.IsTrue(run.IsSchool);Assert.AreEqual(2,flow.Session.ChapterNumber);
        Assert.IsFalse(flow.IsStage1OpeningPending);Assert.That(flow.Session.RemainingSeconds,Is.GreaterThan(175));
        string[] ids=run.Batch.OrderIds.ToArray();long wallet=flow.Session.Wallet;
        foreach(string id in ids)Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="packed-"+id,contents=run.Batch.Delivery.ReadOrder(id).expected},run.AttemptToken));
        yield return null;Assert.IsTrue(run.Travel(run.DeliveryScene));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage2_Delivery" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions && Object.FindFirstObjectByType<SchoolDeliveryController>()?.Patrol!=null,60);
        CollectionAssert.AreEqual(ids,run.Batch.OrderIds);Assert.AreEqual(3,run.Batch.Delivery.BagCount);
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();
        school.delivery.player.position=new Vector3(school.Patrol.X-4,school.delivery.player.position.y,0);
        yield return new WaitForSeconds(.2f);Capture("09_TeacherPatrol");school.enabled=false;
        foreach(string id in ids) {
            var order=run.Batch.Delivery.ReadOrder(id);int room=int.Parse(order.destinationId);
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(id,"packed-"+id,order.required,run.Batch.Delivery.Revision,true,
                result=>run.Settle(result,room,run.AttemptToken),null,out _,out _));
            flow.PublishStage1Settlement();
        }
        Assert.AreEqual(30000,flow.Session.ChapterRevenue);Assert.AreEqual(wallet+30000,flow.Session.Wallet);
        Assert.IsTrue(run.Clear());Assert.IsTrue(flow.Session.LastResult.Passed);Assert.AreEqual(2,flow.Session.LastResult.ChapterNumber);
        Assert.IsTrue(flow.IsStageCleared(1));Assert.IsTrue(flow.IsStageCleared(2));Assert.IsFalse(flow.IsStageCleared(0));Assert.IsTrue(flow.IsStageUnlocked(3));
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return null;Capture("10_Stage2Clear");
        var saved=new PlayerProgressStore().Load(-1,0);Assert.AreEqual(6,saved.ClearedStages);Assert.AreEqual(wallet+30000,saved.Wallet);
    }
    [UnityTearDown]public IEnumerator Cleanup()
    {
        if(Application.isPlaying)yield return new ExitPlayMode();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    }
}
