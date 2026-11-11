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
                Assert.AreEqual(1,o.expected.foods.Single(a=>a.id=="fries").count);
                StringAssert.Contains("감자튀김 한 개",o.requestText);
                Assert.AreEqual(10000,o.displayPrice);StringAssert.StartsWith("s2-",id);
                Assert.AreEqual(DeliveryAction.None,(o.required|o.forbidden)&(DeliveryAction.Bell|DeliveryAction.Hand));
                Assert.IsFalse(o.requestText.Contains("벨"));Assert.IsFalse(batch.Call(Array.IndexOf(batch.OrderIds,id),int.Parse(o.destinationId),DeliveryAction.Bell));
                var bag=new Bag{id="valid",contents=batch.Delivery.ReadOrder(id).expected};
                Assert.AreEqual(0,Stage1Batch.Penalty(o,bag,o.required,int.Parse(o.destinationId)));
                bag.contents.foods.Single(a=>a.id=="fries").count++;
                Assert.AreEqual(100,Stage1Batch.Penalty(o,bag,o.required,int.Parse(o.destinationId)));
            }
            var orders=batch.OrderIds.Select(batch.Delivery.ReadOrder).ToArray();
            Assert.AreEqual(1,orders.Count(o=>o.requestText.Contains("원해요")));
            Assert.AreEqual(3,orders.Select(o=>string.Join(";",o.expected.burgers[0].ingredients.OrderBy(a=>a.id).Select(a=>a.id+"="+a.count))).Distinct().Count());
            Assert.IsTrue(orders.Any(o=>(o.required&DeliveryAction.Knock)!=0));Assert.IsTrue(orders.Any(o=>(o.forbidden&DeliveryAction.Knock)!=0));
            Assert.IsTrue(orders.All(o=>o.expected.foods.Single(a=>a.id=="fries").count==1));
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
    [Test]public void RandomPatrolTurnsInsideCorridorAndVariesAcrossAttempts()
    {
        var traces=new System.Collections.Generic.HashSet<string>();int interiorTurns=0;
        for(int seed=0;seed<20;seed++) {
            var p=new SchoolPatrol(-21,21,8,-1,1.4f,2.5f,4,7,seed);
            p.Tick(3.9f,0,0,true,false);Assert.AreEqual(-1,p.Direction,"최소 간격 전에는 임의 반전하지 않는다.");
            var trace=new System.Text.StringBuilder();
            for(int i=0;i<900;i++) {
                int direction=p.Direction;p.Tick(.1f,0,0,true,false);
                Assert.That(p.X,Is.InRange(-21f,21f));
                if(direction!=p.Direction && p.X>-20.8f && p.X<20.8f)interiorTurns++;
                if(i%100==0)trace.Append(p.X.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)).Append('/');
            }
            traces.Add(trace.ToString());
        }
        Assert.Greater(interiorTurns,20,"벽에 닿기 전에도 방향을 바꾼다.");Assert.Greater(traces.Count,1,"회차마다 같은 경로를 반복하지 않는다.");
    }
    [Test]public void PatrolPausePreservesDecisionsAndFramePartitionDoesNotChangeRoute()
    {
        var a=new SchoolPatrol(-21,21,8,-1,1.4f,2.5f,4,7,123);
        var b=new SchoolPatrol(-21,21,8,-1,1.4f,2.5f,4,7,123);
        b.Tick(40,0,0,true,true);Assert.AreEqual(8,b.X);
        a.Tick(60,0,0,true,false);for(int i=0;i<600;i++)b.Tick(.1f,0,0,true,false);
        Assert.AreEqual(a.Direction,b.Direction);Assert.AreEqual(a.X,b.X,.003f);
        bool detectedAfterTurn=false;
        for(int seed=0;seed<20;seed++) {
            var p=new SchoolPatrol(-100,100,0,1,1,2,1,1,seed);
            Assert.IsFalse(p.Tick(.99f,-.5f,-.5f,false,false));
            if(p.Tick(.02f,-.5f,-.5f,false,false)) {Assert.AreEqual(-1,p.Direction);detectedAfterTurn=true;}
        }
        Assert.IsTrue(detectedAfterTurn,"무작위 반전 직후의 경계도 발각 판정에 포함한다.");
    }
    [Test]public void SchoolLayoutHasWideEndSpacesAndAlignedDoorArtwork()
    {
        var previous=EditorSceneManager.GetSceneManagerSetup();
        try {
            EditorSceneManager.OpenScene("Assets/Scenes/Stage2_Delivery.unity");
            var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var school=Object.FindFirstObjectByType<SchoolDeliveryController>();
            var map=Object.FindFirstObjectByType<Stage1CameraFollow>().map;
            Assert.AreEqual(44,map.bounds.size.x,.01);Assert.Greater(c.doors[0].position.x-map.bounds.min.x,6.5f);
            Assert.Greater(map.bounds.max.x-c.doors[4].position.x,6.5f);
            for(int i=0;i<5;i++) {
                Assert.AreEqual((i-2)*7.5f,c.doors[i].position.x,.001);
                Assert.AreEqual(c.doors[i].position.x,GameObject.Find("ClassroomSign"+(101+i)).transform.position.x,.001);
                Assert.Greater(c.doorBags[i].transform.position.x,c.doors[i].position.x);
            }
            var art=map.transform.Find("Expanded Corridor Artwork").GetComponent<MeshRenderer>();
            Assert.IsTrue(art.enabled);Assert.IsNotNull(art.sharedMaterial.mainTexture);Assert.AreEqual(map.bounds.size.x,art.bounds.size.x,.01);
            Assert.IsFalse(map.enabled);Assert.AreEqual(44,GameObject.Find("Floor").GetComponent<BoxCollider2D>().size.x);
            Assert.Less(school.patrolLeft,c.doors[0].position.x-school.detectionRange);
            Assert.Greater(school.patrolRight,c.doors[4].position.x+school.detectionRange);
            Assert.AreEqual(4,school.directionMinSeconds);Assert.AreEqual(7,school.directionMaxSeconds);
        } finally {
            if(previous.Any(s=>s.isLoaded && s.isActive))EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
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
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();
        yield return Until(()=>school.BriefingOpen || Stage1Run.Instance.SchoolBriefingSeen);
        if(school.BriefingOpen){Capture("00_SchoolBriefing");school.ConfirmBriefing();}
        yield return new WaitForSeconds(.4f);
    }
    [UnityTest]public IEnumerator CorridorEndsHaveWalkableFloorAndStopAtOuterWalls()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return WalkCorridorEnds();yield return new ExitPlayMode();
    }
    static IEnumerator WalkCorridorEnds()
    {
        yield return LoadSchool();var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        school.enabled=false;c.playerMovement.enabled=false;
        for(int side=-1;side<=1;side+=2) {
            c.player.position=new Vector3(side*15,c.player.position.y,0);c.playerBody.linearVelocity=Vector2.zero;
            float end=Time.realtimeSinceStartup+2;
            while(Time.realtimeSinceStartup<end) {
                c.playerBody.linearVelocity=new Vector2(side*5,c.playerBody.linearVelocity.y);yield return new WaitForFixedUpdate();
            }
            c.playerBody.linearVelocity=Vector2.zero;yield return null;
            Assert.That(Mathf.Abs(c.player.position.x),Is.InRange(20f,21.7f),"첫/마지막 문 밖으로 이동한 뒤 외벽에 멈춘다.");
            Assert.That(c.player.position.y,Is.InRange(-2.2f,0f),"늘어난 복도 바닥에서 추락하면 안 된다.");
            Capture(side<0?"12_LeftEnd":"13_RightEnd");
        }
        var camera=Camera.main;var follow=camera.GetComponent<Stage1CameraFollow>();follow.enabled=false;
        camera.transform.position=new Vector3(0,0,-10);camera.orthographicSize=5;camera.aspect=4.5f;
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage2Review/Captures/14_WideCorridor.png",2160,480});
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
        Assert.IsFalse((bool)c.playerMovement.GetType().GetField("allowRunning").GetValue(c.playerMovement));
        school.OpenChoice();Assert.IsTrue(school.Choosing);float x=school.Patrol.X;double choiceTime=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreNotEqual(x,school.Patrol.X);Assert.Less(flow.Session.RemainingSeconds,choiceTime);
        Capture("02_Choose");school.HideInClassroom();yield return Until(()=>school.IsHidden);
        double time=flow.Session.RemainingSeconds;x=school.Patrol.X;
        yield return new WaitForSecondsRealtime(.3f);Assert.Less(flow.Session.RemainingSeconds,time);Assert.AreNotEqual(x,school.Patrol.X);
        Assert.IsFalse(school.playerSprite.enabled);Assert.IsTrue(school.hiddenMarker.gameObject.activeSelf);
        Assert.IsNull(GameObject.Find("Classroom Window Camera"));Capture("03_Hidden");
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
        c.acceptDoorKey=false;
        var o=run.Batch.OrderIds.Select(run.Batch.Delivery.ReadOrder).Single(order=>order.expected.foods.Count==4);int room=int.Parse(o.destinationId);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="school-test-bag",contents=o.expected},run.AttemptToken));
        // 순간이동 자체는 순찰 테스트가 아니므로 이동 프레임만 컴포넌트를 꺼 둔다.
        school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);yield return null;yield return null;c.OpenInteraction();school.enabled=true;yield return null;
        Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsFalse(c.view.actionButtons[0].gameObject.activeSelf);
        var flow=GameFlowController.Instance;float teacherX=school.Patrol.X;double time=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(teacherX,school.Patrol.X);
        Assert.Less(flow.Session.RemainingSeconds,time,"학교 배달 방법 선택 중에도 시계 진행");
        Capture("06_Door");Assert.IsFalse(c.ActivateInteractionSlot(3));
        Assert.IsTrue(c.ActivateInteractionSlot((o.required&DeliveryAction.Knock)!=0?1:2));
        yield return null;yield return null;
        time=flow.Session.RemainingSeconds;yield return new WaitForSecondsRealtime(.2f);
        Assert.Less(flow.Session.RemainingSeconds,time,"봉투 선택 중에도 시계 진행");Assert.AreEqual(teacherX,school.Patrol.X);
        Assert.AreEqual(330,run.hud.ordersPanel.GetComponent<Stage1OrderBoard>().PanelSize.x);
        Capture("07_BagSelection");
        var viewport=(RectTransform)run.hud.ordersPanel.transform.Find("OrderViewport");
        foreach(var food in o.expected.foods) {
            var text=viewport.Find("Details/Item_"+food.id+"/Quantity").GetComponent<UnityEngine.UI.Text>();
            Assert.LessOrEqual(text.preferredHeight,text.rectTransform.rect.height+1,"학교 배달 수량 숫자 잘림");
            var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);
            Assert.GreaterOrEqual(viewport.InverseTransformPoint(corners[0]).y,viewport.rect.yMin-1,"네 번째 음식 수량도 첫 화면에서 보여야 한다.");
        }
        var orderScroll=viewport.GetComponent<UnityEngine.UI.ScrollRect>();
        orderScroll.verticalNormalizedPosition=0;Capture("16_IngredientQuantities");
        orderScroll.verticalNormalizedPosition=1;yield return null;yield return null;
        var slot=c.view.slots.Single(s=>s.BagId=="school-test-bag");
        ClickVisible(slot.button);Assert.IsTrue(slot.selection.enabled,"화면의 실제 봉투 버튼을 클릭해 선택한다.");
        c.OpenConfirmation();yield return null;time=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.2f);
        Assert.Less(flow.Session.RemainingSeconds,time,"전달 확인 중에도 시계 진행");Assert.AreEqual(teacherX,school.Patrol.X);
        flow.SetPaused(true);time=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(time,flow.Session.RemainingSeconds,"명시적 일시정지는 유지");
        flow.SetPaused(false);Capture("07_Confirmation");c.Confirm();c.Confirm();
        yield return Until(()=>c.ReactionFinished);Assert.AreEqual(1,GameFlowController.Instance.Session.CompletedOrders);
        Assert.AreEqual(10000,GameFlowController.Instance.Session.ChapterRevenue);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        Capture("08_Settlement");
    }
    [UnityTest]public IEnumerator DeliveryDeadlineClosesConfirmationWithoutLateSettlement()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return DeliveryDeadline();yield return new ExitPlayMode();
    }
    static IEnumerator DeliveryDeadline()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="deadline-bag",contents=order.expected},run.AttemptToken));
        school.enabled=false;c.player.position=new Vector3(c.doors[run.Batch.Rooms[0]-101].position.x,c.player.position.y,0);
        yield return null;c.OpenInteraction();school.enabled=true;yield return null;
        Assert.IsTrue(c.ActivateInteractionSlot((order.required&DeliveryAction.Knock)!=0?1:2));
        c.SelectBag("deadline-bag");c.OpenConfirmation();yield return null;
        Assert.IsTrue(c.view.confirmationDestination.gameObject.activeInHierarchy);
        long wallet=flow.Session.Wallet;float teacherX=school.Patrol.X;
        typeof(GameSession).GetField("<RemainingSeconds>k__BackingField",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(flow.Session,.12d);
        yield return Until(()=>run.Ended);
        c.Confirm();yield return null;
        Assert.IsFalse(flow.Session.LastResult.Passed);Assert.AreEqual(0,flow.Session.CompletedOrders);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.IsNull(c.LastResult);Assert.IsFalse(c.view.window.activeSelf);
        Assert.AreEqual(teacherX,school.Patrol.X);Assert.IsFalse(flow.IsEndingPending);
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
        Assert.IsTrue(flow.StartStage1Session(0));TutorialTestActions.FinishStage1Ending();
        Assert.IsTrue(flow.IsStageCleared(1));Assert.IsFalse(flow.IsStageCleared(0));
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        StringAssert.EndsWith("_15",GameObject.Find("Stage2Label").GetComponent<UnityEngine.UI.Image>().sprite.name);
        StringAssert.EndsWith("_14",GameObject.Find("Stage3Label").GetComponent<UnityEngine.UI.Image>().sprite.name);
        Assert.AreEqual("4232df3f09acd487497352de2af0876f",AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(GameObject.Find("StageMap").GetComponent<UnityEngine.UI.Image>().sprite)));
        Assert.IsTrue(flow.TrySelectStage(2));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions && Stage1Run.Instance?.Batch?.OrderIds.Length==3,60);
        var run=Stage1Run.Instance;Assert.IsTrue(run.IsSchool);Assert.AreEqual(2,flow.Session.ChapterNumber);
        Assert.IsFalse(flow.IsStage1OpeningPending);Assert.That(flow.Session.RemainingSeconds,Is.GreaterThan(175));
        string[] ids=run.Batch.OrderIds.ToArray();long wallet=flow.Session.Wallet;
        foreach(string id in ids)Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="packed-"+id,contents=run.Batch.Delivery.ReadOrder(id).expected},run.AttemptToken));
        yield return null;Assert.IsTrue(run.Travel(run.DeliveryScene));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage2_Delivery" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && Object.FindFirstObjectByType<SchoolDeliveryController>()?.BriefingOpen==true,60);
        CollectionAssert.AreEqual(ids,run.Batch.OrderIds);Assert.AreEqual(3,run.Batch.Delivery.BagCount);
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();
        school.ConfirmBriefing();
        school.delivery.player.position=new Vector3(school.Patrol.X-4,school.delivery.player.position.y,0);
        yield return new WaitForSeconds(.2f);Capture("09_TeacherPatrol");school.enabled=false;
        foreach(string id in ids) {
            var order=run.Batch.Delivery.ReadOrder(id);int room=int.Parse(order.destinationId);
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(id,"packed-"+id,order.required,run.Batch.Delivery.Revision,true,
                result=>run.Settle(result,room,run.AttemptToken),null,out _,out _));
            flow.PublishStage1Settlement();
        }
        Assert.AreEqual(30000,flow.Session.ChapterRevenue);Assert.AreEqual(wallet+30000,flow.Session.Wallet);
        Assert.IsTrue(flow.IsStage2EndingPending);Assert.IsFalse(flow.IsStageCleared(2));
        yield return Until(()=>GameObject.Find("Stage2EndingCanvas")!=null);
        var endingType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage2Ending")).First(t=>t!=null);
        endingType.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(endingType),null);
        yield return Until(()=>!flow.IsStage2EndingPending && !flow.IsSwitchingScene);
        Assert.IsTrue(flow.Session.LastResult.Passed);Assert.AreEqual(2,flow.Session.LastResult.ChapterNumber);
        Assert.IsTrue(flow.IsStageCleared(1));Assert.IsTrue(flow.IsStageCleared(2));Assert.IsFalse(flow.IsStageCleared(0));Assert.IsTrue(flow.IsStageUnlocked(3));
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return null;Capture("10_Stage2Clear");
        var saved=new PlayerProgressStore().Load(-1,0);Assert.AreEqual(6,saved.ClearedStages);Assert.AreEqual(wallet+30000,saved.Wallet);
    }
    static void ClickVisible(UnityEngine.UI.Button button)
    {
        UnityEngine.Canvas.ForceUpdateCanvases();
        var rect=(RectTransform)button.transform;
        var events=UnityEngine.EventSystems.EventSystem.current;
        var canvas=button.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var pointer=new UnityEngine.EventSystems.PointerEventData(events){position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center))};
        var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();events.RaycastAll(pointer,hits);
        Assert.IsNotEmpty(hits);Assert.AreEqual(button,hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>(),"다른 주문창/패널이 클릭을 막으면 실패");
        UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
    }
    [UnityTest]public IEnumerator ChoiceCanBeCaughtAndSchoolAssemblyLeavesControlsClickable()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return ChoiceAndAssembly();yield return new ExitPlayMode();
    }
    static IEnumerator ChoiceAndAssembly()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        c.player.position=new Vector3(c.doors[0].position.x,c.player.position.y,0);yield return null;
        school.OpenChoice();Assert.IsTrue(school.Choosing);
        c.player.position=new Vector3(school.Patrol.X+school.Patrol.Direction*.5f,c.player.position.y,0);
        yield return Until(()=>run.Ended);Assert.IsFalse(GameFlowController.Instance.Session.LastResult.Passed,"선택창이 발각을 막으면 안 된다.");
        run.Retry();yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !GameplayLoadingBridge.IsTransitionActive && GameFlowController.Instance.CanAcceptActions,60);
        run.hud.OpenOrders();yield return null;yield return null;Capture("15_KitchenQuantities");run.hud.CloseOrders();
        var overlayType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Cooking.BurgerAssemblyOverlay")).First(t=>t!=null);
        Assert.IsTrue((bool)overlayType.GetMethod("TryOpen").Invoke(null,null));
        run.hud.OpenOrders();yield return null;yield return null;yield return null;
        int mixed=Array.FindIndex(run.Batch.OrderIds,id=>run.Batch.Delivery.ReadOrder(id).expected.foods.Count==4);
        var tab=run.hud.ordersPanel.transform.Find("Orders/Order"+mixed).GetComponent<UnityEngine.UI.Button>();
        ClickVisible(tab);yield return null;yield return null;
        var hud=CookAndRun.Cooking.BurgerAssemblyHud.Active;Assert.IsNotNull(hud);
        var order=(RectTransform)run.hud.ordersPanel.transform;
        var corners=new Vector3[4];order.GetWorldCorners(corners);float orderTop=RectTransformUtility.WorldToScreenPoint(null,corners[1]).y;
        hud.ToolbarBottom.GetWorldCorners(corners);var toolbarCanvas=hud.GetComponent<Canvas>();
        float toolbarBottom=RectTransformUtility.WorldToScreenPoint(toolbarCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:toolbarCanvas.worldCamera,corners[0]).y;
        Assert.Less(orderTop,toolbarBottom,"주문창은 조립 도구막대 아래에 있어야 한다.");
        var quantities=run.hud.ordersPanel.GetComponentsInChildren<UnityEngine.UI.Text>().Where(t=>t.name=="Quantity" && t.transform.parent.name.StartsWith("Food_")).ToArray();
        Assert.AreEqual(4,quantities.Length);foreach(var text in quantities)Assert.LessOrEqual(text.preferredHeight,text.rectTransform.rect.height+1,"수량 숫자 잘림");
        Capture("11_AssemblyOrders");
        yield return null;yield return null;
        ClickVisible(hud.ToolbarBottom.GetComponent<UnityEngine.UI.Button>());
        yield return null;
    }
    [UnityTearDown]public IEnumerator Cleanup()
    {
        if(Application.isPlaying)yield return new ExitPlayMode();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    }
}
