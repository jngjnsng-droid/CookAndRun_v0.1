using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Cooking;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public sealed partial class Stage2SchoolTests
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
                Assert.AreEqual(DeliveryAction.None,(o.required|o.forbidden)&DeliveryAction.Bell);
                Assert.IsFalse(o.requestText.Contains("벨"));Assert.IsFalse(batch.Call(Array.IndexOf(batch.OrderIds,id),int.Parse(o.destinationId),DeliveryAction.Bell));
                var bag=new Bag{id="valid",contents=batch.Delivery.ReadOrder(id).expected};
                Assert.AreEqual(0,Stage1Batch.Penalty(o,bag,o.required,int.Parse(o.destinationId)));
                bag.contents.foods.Single(a=>a.id=="fries").count++;
                Assert.AreEqual(100,Stage1Batch.Penalty(o,bag,o.required,int.Parse(o.destinationId)));
            }
            var orders=batch.OrderIds.Select(batch.Delivery.ReadOrder).ToArray();
            Assert.AreEqual(1,orders.Count(o=>o.requestText.Contains("원해요")));
            Assert.IsTrue(orders.Where(o=>o.awkwardKorean).All(o=>(o.required&DeliveryAction.Hand)!=0));
            Assert.IsTrue(orders.Where(o=>(o.required&DeliveryAction.Door)!=0).All(o=>o.payment==DeliveryPayment.Prepaid));
            Assert.AreEqual(1,orders.Count(o=>o.awkwardKorean));
            Assert.AreEqual(3,orders.Select(o=>string.Join(";",o.expected.burgers[0].ingredients.OrderBy(a=>a.id).Select(a=>a.id+"="+a.count))).Distinct().Count());
            Assert.IsTrue(orders.All(o=>((o.required|o.forbidden)&DeliveryAction.Knock)!=0 && (o.required&o.forbidden)==0));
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
    [Test]public void FailureSummaryUsesSettledShortfallAndPreservesForcedReason()
    {
        var session=new GameSession(0,true,new[]{new ChapterRules(1,180,20000),new ChapterRules(2,180,30000)});
        session.PrepareSelectedChapter(2);session.StartChapter();
        session.TrySettleOrder(new OrderOutcome(session.RunId,2,"review",27000));session.AdvanceTime(181);
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Presentation.StageFailureScreen")).First(t=>t!=null);
        var method=type.GetMethod("FailureSummary",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        string text=(string)method.Invoke(null,new object[]{session.LastResult,true});
        StringAssert.Contains("시간이 끝났어요",text);StringAssert.Contains("27,000 / 목표 30,000원",text);StringAssert.Contains("3,000원 부족",text);
        Assert.AreEqual(27000,session.Wallet);Assert.IsTrue(session.RetryChapter(true));session.StartChapter();Assert.IsTrue(session.TryFailChapter("선생님에게 들켰어요!"));
        text=(string)method.Invoke(null,new object[]{session.LastResult,false});StringAssert.StartsWith("선생님에게 들켰어요!",text);
    }
    [Test]public void RandomPatrolTurnsInsideCorridorAndVariesAcrossAttempts()
    {
        var traces=new System.Collections.Generic.HashSet<string>();int interiorTurns=0;
        for(int seed=0;seed<20;seed++) {
            var p=new SchoolPatrol(-21,21,8,-1,1.4f,2.5f,seed:seed);
            p.Tick(4.9f,0,0,true,false);Assert.AreEqual(-1,p.Direction,"최소 간격 전에는 임의 반전하지 않는다.");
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
        var a=new SchoolPatrol(-21,21,8,-1,1.4f,2.5f,seed:123);
        var b=new SchoolPatrol(-21,21,8,-1,1.4f,2.5f,seed:123);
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
            Assert.AreEqual("CookAndRun/School Corridor Light", art.sharedMaterial.shader.name);
            Assert.IsTrue(art.sharedMaterial.shader.isSupported);
            Assert.IsFalse(map.enabled);Assert.AreEqual(44,GameObject.Find("Floor").GetComponent<BoxCollider2D>().size.x);
            Assert.Less(school.patrolLeft,c.doors[0].position.x-school.detectionRange);
            Assert.Greater(school.patrolRight,c.doors[4].position.x+school.detectionRange);
            Assert.AreEqual(5.4f,Camera.main.orthographicSize);Assert.AreEqual(1.4f,school.speed);
            Assert.GreaterOrEqual(art.bounds.size.y,10.8f);
            Assert.AreEqual(5,school.directionMinSeconds);Assert.AreEqual(8,school.directionMaxSeconds);
        } finally {
            if(previous.Any(s=>s.isLoaded && s.isActive))EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
    }
    static IEnumerator Until(Func<bool> condition,int seconds=30)
    {
        // 주방 진입의 첫 프레임에는 설명이 생성되기 전일 수 있다. 사용자의 설명 확인까지 기다린다.
        Func<bool> ready=()=>condition() && !(Stage1Run.Instance?.IsSchool==true && SceneManager.GetActiveScene().name=="Kitchen" &&
            !GameFlowController.Instance.IsStage2OpeningPending && !GameFlowController.Instance.IsEndingPending && !Stage1Run.Instance.Ended && !Stage1Run.Instance.SchoolCookingBriefingSeen);
        float end=Time.realtimeSinceStartup+seconds;while(!ready()&&Time.realtimeSinceStartup<end){TutorialTestActions.ClickBriefingIfVisible();yield return null;}
        Assert.IsTrue(ready(),"Stage2 상태 전환 제한 시간 · "+SceneManager.GetActiveScene().name);
    }
    static void Capture(string name,int width=1280,int height=720)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        var camera=Camera.main;float oldAspect=camera.aspect;var oldPosition=camera.transform.position;
        try {
            camera.aspect=(float)width/height;camera.GetComponent<Stage1CameraFollow>()?.SendMessage("LateUpdate");
            type.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage2Review/Captures/"+name+".png",width,height});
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
    static void SetSafeSchoolPatrol(SchoolDeliveryController school,float deliveryX)
    {
        // 봉투/정산 검증은 반대쪽 끝에서 순찰을 시작한다. 접근/발각은 별도 실제 경계 통과 테스트에서 검증한다.
        float start=deliveryX>=0?-20:20;
        var patrol=new SchoolPatrol(-21,21,start,start<0?-1:1,school.speed,school.detectionRange,school.directionMinSeconds,school.directionMaxSeconds,9);
        typeof(SchoolDeliveryController).GetProperty(nameof(SchoolDeliveryController.Patrol)).SetValue(school,patrol);
        Stage1Run.Instance.SchoolPatrol=patrol;
    }
    static SchoolPatrol PutTeacherNear(SchoolDeliveryController school,float distance)
    {
        var patrol=new SchoolPatrol(-21,21,school.delivery.player.position.x+distance,-1,school.speed,school.detectionRange,100,100,1);
        typeof(SchoolDeliveryController).GetProperty(nameof(SchoolDeliveryController.Patrol)).SetValue(school,patrol);
        Stage1Run.Instance.SchoolPatrol=patrol;return patrol;
    }
    [UnityTest]public IEnumerator DoorstepStudentConversationCanBeCaught()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CorridorDetection(false);yield return new ExitPlayMode();
    }
    [UnityTest]public IEnumerator AutomaticStudentHandoffCanBeCaughtWithoutSecondSettlement()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CorridorDetection(true);yield return new ExitPlayMode();
    }
    static IEnumerator CorridorDetection(bool handoff)
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        SetSchoolBatch(run,PaymentBatch(false));var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        int room=int.Parse(order.destinationId);SetSafeSchoolPatrol(school,c.doors[room-101].position.x);
        school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="door-student",contents=order.expected},run.AttemptToken));
        yield return null;c.OpenInteraction();PlanSchool(c,"door-student",order);ReviewAndConfirmSchoolPlan(c);school.enabled=true;
        yield return WaitSchoolStudent(c);Assert.IsTrue(c.IsSchoolStudentOpen);Assert.IsFalse(c.ProtectsFromSchoolDetection);
        long wallet=flow.Session.Wallet;float x=school.Patrol.X;double seconds=flow.Session.RemainingSeconds;
        yield return new WaitForSeconds(.15f);Assert.AreNotEqual(x,school.Patrol.X);Assert.Less(flow.Session.RemainingSeconds,seconds);
        if(handoff){c.Confirm();Assert.AreEqual(1,flow.Session.CompletedOrders);Assert.AreEqual(DeliveryPresentationPhase.Offering,c.firstPerson.Phase);}
        var patrol=PutTeacherNear(school,.8f);Assert.IsTrue(patrol.Sees(c.player.position.x));
        yield return Until(()=>run.Ended);yield return null;c.Confirm();
        Assert.IsFalse(flow.Session.LastResult.Passed);StringAssert.Contains("선생님",flow.Session.LastResult.FailureReason);
        Assert.AreEqual(handoff?1:0,flow.Session.CompletedOrders);Assert.AreEqual(wallet+(handoff?10000:0),flow.Session.Wallet);
        Assert.AreEqual(0,run.Batch.Delivery.BagCount,"스테이지 종료 시 기존 OnEnded가 봉투를 정리한다.");Assert.AreEqual(handoff,run.Batch.Delivery.IsCompleted(order.orderId),"정산 전 발각된 주문은 완료하지 않는다.");Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsFalse(school.ApproachLight.Visible);
        float stopped=patrol.X;yield return new WaitForSecondsRealtime(.1f);Assert.AreEqual(stopped,patrol.X);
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
        var artwork = follow.map.transform.Find("Expanded Corridor Artwork").GetComponent<MeshRenderer>();
        var corrected = artwork.sharedMaterial;
        var original = new Material(Shader.Find("Sprites/Default")) { mainTexture = corrected.mainTexture };
        try {
            artwork.sharedMaterial = original;
            audit.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage2Review/Captures/14_WideCorridorBeforeLight.png",2160,480});
        } finally {
            artwork.sharedMaterial = corrected;
            Object.DestroyImmediate(original);
        }
    }
    [UnityTest]public IEnumerator HiddenWindowRunsPatrolAndClockThenCaughtFailureAndRetry()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return HiddenJourney();
        yield return new ExitPlayMode();
    }
    [UnityTest]public IEnumerator HidingEntranceKeepsTeacherMovingAndHonorsPause()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return HidingEntrance();yield return new ExitPlayMode();
    }
    static void SchoolKey(SchoolDeliveryController school,UnityEngine.InputSystem.Key key)
    {
        // 숨겨진 배치 창에서는 실제 PC 키보드가 비활성일 수 있다. 독립 가상 장치로 게임 입력 경로를 검증한다.
        var settings=UnityEngine.InputSystem.InputSystem.settings;
        var oldBackground=settings.backgroundBehavior;var oldEditor=settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        try {
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(key));UnityEngine.InputSystem.InputSystem.Update();
        Assert.IsTrue(keyboard[key].wasPressedThisFrame,"학교 테스트 키 입력 "+key);
        if(!school.IsHidden)Assert.IsTrue(school.delivery.CanStartInteraction,$"학교 진입 가능: 종료={Stage1Run.Instance.Ended}, 입력={GameFlowController.Instance.CanAcceptActions}, 차단={school.delivery.SchoolInputBlocked}, 주문={Stage1Run.Instance.hud.ordersPanel.activeSelf}, 모달={school.delivery.IsModalOpen}, 위치={school.delivery.player.position}, 문={school.delivery.InteractionTarget.position}");
        school.SendMessage("Update");
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());UnityEngine.InputSystem.InputSystem.Update();
        } finally {
            UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            settings.backgroundBehavior=oldBackground;settings.editorInputBehaviorInPlayMode=oldEditor;
        }
    }
    static IEnumerator HidingEntrance()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        c.player.position=new Vector3(c.doors[0].position.x,c.player.position.y,0);yield return null;
        var patrol=PutTeacherNear(school,school.detectionRange+.5f);
        Assert.IsFalse(patrol.Sees(c.player.position.x));SchoolKey(school,UnityEngine.InputSystem.Key.C);
        Assert.IsTrue(school.IsHidden,$"C 즉시 은신: 종료={run.Ended}, 사유={flow.Session.LastResult?.FailureReason}, 선생님={patrol.X}, 플레이어={c.player.position.x}, delta={Time.deltaTime}");Assert.IsFalse(school.playerSprite.enabled);Assert.IsTrue(c.SchoolInputBlocked);
        Assert.IsFalse(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(b=>b.GetType().Name=="SchoolHidingPresentation"));Assert.IsFalse(c.IsSchoolClassroomOpen);
        float before=patrol.X;double remaining=flow.Session.RemainingSeconds;
        flow.SetPaused(true);yield return new WaitForSecondsRealtime(.15f);
        Assert.AreEqual(before,patrol.X);Assert.AreEqual(remaining,flow.Session.RemainingSeconds);Assert.IsTrue(school.IsHidden);
        flow.SetPaused(false);yield return new WaitForSeconds(.3f);
        Assert.AreNotEqual(before,patrol.X);Assert.IsTrue(school.IsHidden);Assert.IsFalse(run.Ended);Assert.Less(flow.Session.RemainingSeconds,remaining);
        // 배치 렌더링/일시정지 해제 프레임의 길이에 기대지 않고 실제로 문 앞을 지날 때까지 관찰한다.
        yield return Until(()=>patrol.X<c.player.position.x+.6f,5);
        Assert.IsTrue(school.IsHidden);Assert.IsFalse(run.Ended);Assert.AreEqual(patrol.X,school.teacher.transform.position.x,.001f);
        Assert.AreEqual(school.playerSprite.sortingLayerID,school.teacher.sortingLayerID);Assert.Greater(school.teacher.sortingOrder,school.playerSprite.sortingOrder);
        Capture("C_InstantHideTeacherInFront");PutTeacherNear(school,.8f);SchoolKey(school,UnityEngine.InputSystem.Key.C);Assert.IsTrue(run.Ended,"경계 안에서 나오면 발각");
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
        float x=school.Patrol.X;double choiceTime=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreNotEqual(x,school.Patrol.X);Assert.Less(flow.Session.RemainingSeconds,choiceTime);
        school.HideInClassroom();Assert.IsTrue(school.IsHidden);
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
        yield return LoadSchool();var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        SetSchoolBatch(run,PaymentBatch(false));var o=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);int room=int.Parse(o.destinationId);
        SetSafeSchoolPatrol(school,c.doors[room-101].position.x);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="school-test-bag",contents=o.expected},run.AttemptToken));
        school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);yield return null;school.enabled=true;
        SchoolKey(school,UnityEngine.InputSystem.Key.F);Assert.IsTrue(c.firstPerson.IsOpen);Assert.IsFalse(c.firstPerson.npc.gameObject.activeSelf);Assert.IsFalse(c.view.window.activeSelf);Assert.IsFalse(school.Choosing);
        Assert.AreEqual(DeliveryAction.None,run.Batch.Calls(run.SelectedOrder));
        var flow=GameFlowController.Instance;float teacherX=school.Patrol.X;double time=flow.Session.RemainingSeconds;
        yield return new WaitForSeconds(.2f);Assert.AreNotEqual(teacherX,school.Patrol.X);Assert.Less(flow.Session.RemainingSeconds,time);
        Assert.AreEqual(o.awkwardKorean?330:560,run.hud.ordersPanel.GetComponent<Stage1OrderBoard>().PanelSize.x);
        AssertWrittenOrder(run.hud.ordersPanel.transform,o);Capture("07_ClassroomBagSelection");
        yield return null;ClickVisible(c.view.transform.Find("SchoolDeliveryMethods/SchoolQuiet").GetComponent<UnityEngine.UI.Button>());
        yield return null;ClickVisible(c.view.transform.Find("SchoolDeliveryMethods/SchoolKnock").GetComponent<UnityEngine.UI.Button>());
        yield return DeliveryInteractionLayoutTests.HoverAndClickBag(c.view, "school-test-bag");
        Assert.IsTrue(c.view.primary.interactable);Assert.AreEqual(DeliveryAction.None,run.Batch.Calls(run.SelectedOrder));
        flow.SetPaused(true);time=flow.Session.RemainingSeconds;teacherX=school.Patrol.X;
        yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(time,flow.Session.RemainingSeconds);Assert.AreEqual(teacherX,school.Patrol.X);
        flow.SetPaused(false);yield return null;yield return null;ClickVisible(c.view.primary);Assert.IsTrue(c.IsSchoolReviewOpen);yield return null;ClickVisible(c.view.primary);yield return WaitSchoolStudent(c);Assert.IsTrue(c.IsSchoolStudentOpen);c.Confirm();
        yield return Until(()=>c.ReactionFinished);Assert.AreEqual(1,flow.Session.CompletedOrders);
        Assert.AreEqual(10000,flow.Session.ChapterRevenue);Assert.AreEqual(0,run.Batch.Delivery.BagCount);Assert.IsFalse(c.IsSchoolStudentOpen);Assert.IsTrue(c.firstPerson.DoorIsClosed);Assert.IsTrue(c.firstPerson.ExitFullyOccluded);
        Capture("08_ClassroomSettlement");c.AcknowledgeResult();Assert.IsFalse(c.IsSchoolClassroomOpen);
        teacherX=school.Patrol.X;yield return new WaitForSeconds(.15f);Assert.AreNotEqual(teacherX,school.Patrol.X,"복도 복귀 후 순찰 재개");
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
        SetSafeSchoolPatrol(school,c.doors[run.Batch.Rooms[0]-101].position.x);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="deadline-bag",contents=order.expected},run.AttemptToken));
        school.enabled=false;c.player.position=new Vector3(c.doors[run.Batch.Rooms[0]-101].position.x,c.player.position.y,0);
        yield return null;c.OpenInteraction();school.enabled=true;yield return null;
        PlanSchool(c,"deadline-bag",order);yield return null;
        Assert.IsTrue(c.view.primary.interactable);
        long wallet=flow.Session.Wallet;float teacherX=school.Patrol.X;
        typeof(GameSession).GetField("<RemainingSeconds>k__BackingField",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(flow.Session,.12d);
        yield return Until(()=>run.Ended);
        c.Confirm();yield return null;
        Assert.IsFalse(flow.Session.LastResult.Passed);Assert.AreEqual(0,flow.Session.CompletedOrders);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.IsNull(c.LastResult);Assert.IsFalse(c.view.window.activeSelf);
        Assert.AreNotEqual(teacherX,school.Patrol.X,"가방 선택 중에도 순찰과 시간이 진행");Assert.IsFalse(flow.IsEndingPending);
        teacherX=school.Patrol.X;yield return new WaitForSecondsRealtime(.1f);Assert.AreEqual(teacherX,school.Patrol.X,"실패 확정 뒤에는 순찰 정지");
    }
    [UnityTest]public IEnumerator SelectionKitchenSchoolClearAndSavedUnlockKeepExistingProgress()
    {
        // Flow가 생성되기 전에 기존 Stage1 클리어 저장값을 준비한다.
        new PlayerProgressStore().Save(0,2,new System.Collections.Generic.Dictionary<string,int>());
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return ClearJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator ClearJourney()
    {
        var flow=GameFlowController.EnsureExists();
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
                result=>run.Settle(result,room,run.AttemptToken),null,out _,out _,order.payment==DeliveryPayment.Cash?(int?)(order.cashReceived-order.displayPrice):null));
            flow.PublishStage1Settlement();
        }
        Assert.AreEqual(30000,flow.Session.ChapterRevenue);Assert.AreEqual(wallet+34000,flow.Session.Wallet);
        Assert.IsTrue(flow.IsStageClearPending);Assert.IsFalse(flow.IsStage2EndingPending);Assert.IsFalse(flow.IsStageCleared(2));
        Assert.IsTrue(flow.ConfirmStageClear(run.AttemptToken));
        yield return Until(()=>GameObject.Find("Stage2EndingCanvas")!=null);
        var endingType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage2Ending")).First(t=>t!=null);
        endingType.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(endingType),null);
        yield return Until(()=>!flow.IsStage2EndingPending && !flow.IsSwitchingScene);
        Assert.IsTrue(flow.Session.LastResult.Passed);Assert.AreEqual(2,flow.Session.LastResult.ChapterNumber);
        Assert.IsTrue(flow.IsStageCleared(1));Assert.IsTrue(flow.IsStageCleared(2));Assert.IsFalse(flow.IsStageCleared(0));Assert.IsTrue(flow.IsStageUnlocked(3));
        // Test 엔딩은 선택 화면으로 자동 복귀한다. 중복 전환을 요청하지 않는다.
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return null;Capture("10_Stage2Clear");
        var saved=new PlayerProgressStore().Load(-1,0);Assert.AreEqual(6,saved.ClearedStages);Assert.AreEqual(wallet+34000,saved.Wallet);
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
    [UnityTest]public IEnumerator CorridorCanBeCaughtAndSchoolAssemblyLeavesControlsClickable()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return ChoiceAndAssembly();yield return new ExitPlayMode();
    }
    static IEnumerator ChoiceAndAssembly()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        c.player.position=new Vector3(c.doors[0].position.x,c.player.position.y,0);yield return null;
                c.player.position=new Vector3(school.Patrol.X+school.Patrol.Direction*.5f,c.player.position.y,0);
        yield return Until(()=>run.Ended);Assert.IsFalse(GameFlowController.Instance.Session.LastResult.Passed,"복도에서는 발각되어야 한다.");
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
        AssertWrittenOrder(run.hud.ordersPanel.transform,run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[mixed]));
        Capture("11_AssemblyOrders");
        yield return null;yield return null;
        ClickVisible(hud.ToolbarBottom.GetComponent<UnityEngine.UI.Button>());
        yield return null;
    }
    static void AssertWrittenOrder(Transform panel,DeliveryOrder order,bool cooking = false)
    {
        var details=panel.Find("OrderViewport/Details");
        if(order.awkwardKorean) {
            Assert.AreEqual(cooking ? SchoolOrderWording.Describe(order,true,false) : order.requestText,
                details.Find("SchoolOriginalRequest").GetComponent<UnityEngine.UI.Text>().text);
            Assert.IsFalse(details.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.name=="NameQuantity"));
            Assert.IsEmpty(details.GetComponentsInChildren<UnityEngine.UI.Image>(),"교환학생 주문은 원문만 표시한다.");
            var label=details.Find("SchoolOriginalRequest").GetComponent<UnityEngine.UI.Text>();
            Assert.LessOrEqual(label.preferredHeight,label.rectTransform.rect.height+1,"긴 주문 문장은 스크롤 안에서 잘리지 않는다.");
        } else OrderBoardAssertions.Picture(panel,order,cooking);
    }
    [UnityTest] public IEnumerator SchoolPackingClockRunsAndDeadlineRejectsLatePacking()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return PackingClockJourney();yield return new ExitPlayMode();
    }
    static IEnumerator PackingClockJourney()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        Assert.IsTrue(run.Travel("Kitchen"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions,60);
        var packing=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c=>c.GetType().Name=="PackingController");
        var type=packing.GetType();var state=(PackingState)type.GetProperty("State").GetValue(packing);
        Func<string,object[],bool> call=(name,args)=>(bool)type.GetMethod(name).Invoke(packing,args);
        var source=new KitchenInventoryState(3);source.TryAdd(FoodItem.ZeroColaBottle);source.TryAdd(FoodItem.FrenchFries);state.Deposit(source);
        var player=GameObject.Find("Player").transform;var table=(Vector3)type.GetProperty("TutorialTargetPosition").GetValue(packing);
        player.position=new Vector3(table.x,player.position.y,player.position.z);yield return null;
        Assert.IsTrue(call("SetOpen",new object[]{true}));yield return null;yield return null;
        Assert.IsTrue(flow.IsSchoolPackingOpen);Assert.AreEqual(0,flow.Session.LoadingDepth,"포장은 실제 로딩으로 등록하지 않는다.");
        Assert.IsFalse(flow.CanAcceptActions,"포장 중 일반 월드 입력은 잠근다.");Assert.IsTrue(GameplayLoadingBridge.IsLoading);
        Assert.IsFalse(GameplayLoadingBridge.IsSceneLoading);Assert.AreEqual(1,Time.timeScale);
        Assert.IsFalse(flow.EndSchoolPacking(run,run.AttemptToken),"다른 소유자가 포장 잠금을 해제하지 못한다.");
        Assert.IsTrue(call("ToggleSelection",new object[]{0}));
        double before=flow.Session.RemainingSeconds;float began=Time.realtimeSinceStartup;
        yield return new WaitForSecondsRealtime(.6f);
        Assert.AreEqual(Time.realtimeSinceStartup-began,before-flow.Session.RemainingSeconds,.16,"포장 중 시계는 실시간 속도로 한 번만 흐른다.");
        flow.SetPaused(true);before=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(before,flow.Session.RemainingSeconds);
        Assert.IsFalse(call("ToggleSelection",new object[]{1}));Assert.IsFalse(call("SelectBagNote",new object[]{101}));
        Assert.IsFalse(call("TryPackSelected",null));Assert.AreEqual(2,state.Count);Assert.AreEqual(0,state.Bags.Count);
        flow.SetPaused(false);
        int loading=flow.BeginLoading();before=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(before,flow.Session.RemainingSeconds);
        Assert.IsFalse(call("TryPackSelected",null));
        Assert.IsTrue(call("SetOpen",new object[]{false}));Assert.AreEqual(1,flow.Session.LoadingDepth,"포장 닫기는 실제 로딩 토큰을 건드리지 않는다.");
        Assert.IsFalse(flow.IsSchoolPackingOpen);flow.EndLoading(loading);yield return null;
        Assert.IsTrue(flow.CanAcceptActions);Assert.IsTrue(call("SetOpen",new object[]{true}));
        Assert.IsTrue(call("SelectBagNote",new object[]{105}));Assert.IsTrue(call("TryPackSelected",null));
        Assert.AreEqual(1,state.Bags.Count);Assert.AreEqual(1,state.Count);Assert.AreEqual("1학년 5반",run.ReadBagNote(state.Bags[0].Id));
        packing.enabled=false;Assert.IsFalse(flow.IsSchoolPackingOpen);Assert.IsTrue(flow.CanAcceptActions);
        packing.enabled=true;yield return null;
        Assert.IsTrue(call("SetOpen",new object[]{true}));Assert.IsTrue(call("ToggleSelection",new object[]{0}));
        flow.Session.AdvanceTime(flow.Session.RemainingSeconds-.1);
        yield return Until(()=>run.Ended);yield return null;
        Assert.IsFalse(flow.Session.LastResult.Passed);Assert.AreEqual(0,flow.Session.RemainingSeconds);
        Assert.IsFalse((bool)type.GetProperty("IsOpen").GetValue(packing));Assert.IsFalse(flow.IsSchoolPackingOpen);
        Assert.IsFalse(call("ToggleSelection",new object[]{0}));Assert.IsFalse(call("SelectBagNote",new object[]{102}));
        Assert.IsFalse(call("TryPackSelected",null));Assert.IsFalse(call("SetOpen",new object[]{true}));
        Assert.AreEqual(1,state.Count);Assert.AreEqual(1,state.Bags.Count);Assert.AreEqual(0,flow.Session.ChapterRevenue);
    }
    [UnityTest] public IEnumerator SchoolCookingBriefingAndPackingNotesPreserveActualFood()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CookingAndPacking();yield return new ExitPlayMode();
    }
    static IEnumerator CookingAndPacking()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        run.Travel("Kitchen");float deadline=Time.realtimeSinceStartup+60;
        while(Object.FindFirstObjectByType<SchoolCookingBriefing>()?.IsVisible!=true && Time.realtimeSinceStartup<deadline)yield return null;
        var briefing=Object.FindFirstObjectByType<SchoolCookingBriefing>();Assert.IsTrue(briefing!=null && briefing.IsVisible);
        double time=flow.Session.RemainingSeconds;yield return new WaitForSecondsRealtime(.2f);
        Assert.AreEqual(time,flow.Session.RemainingSeconds);Assert.IsFalse(flow.CanAcceptActions);
        Capture("17_CookingBriefing");briefing.Confirm();yield return null;yield return null;
        Assert.IsTrue(flow.CanAcceptActions);Assert.IsTrue(run.SchoolCookingBriefingSeen);Assert.IsTrue(run.hud.ordersPanel.activeSelf);
        var panel=run.hud.ordersPanel.transform;int index=2;
        ClickVisible(panel.Find("Orders/Order"+index).GetComponent<UnityEngine.UI.Button>());yield return null;
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[index]);AssertWrittenOrder(panel,order,true);
        var board=panel.GetComponent<Stage1OrderBoard>();board.ToggleRecipeHelp();yield return null;
        StringAssert.Contains("각각 1개",panel.Find("OrderViewport/Details/BasicRecipe").GetComponent<UnityEngine.UI.Text>().text);
        board.ToggleRecipeHelp();
        var packing=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c=>c.GetType().Name=="PackingController");
        var type=packing.GetType();var state=(PackingState)type.GetProperty("State").GetValue(packing);
        var source=new KitchenInventoryState(3);source.TryAdd(FoodItem.ZeroColaBottle);source.TryAdd(FoodItem.FrenchFries);state.Deposit(source);
        var player=GameObject.Find("Player").transform;var table=(Vector3)type.GetProperty("TutorialTargetPosition").GetValue(packing);
        player.position=new Vector3(table.x,player.position.y,player.position.z);yield return null;
        Assert.IsTrue((bool)type.GetMethod("SetOpen").Invoke(packing,new object[]{true}));yield return null;yield return null;
        Assert.IsFalse(run.hud.ordersPanel.activeSelf,"포장 화면 뒤에 주방 주문창이 겹치지 않는다.");
        var note=GameObject.Find("SchoolPackingOrder").transform;AssertWrittenOrder(note,order);
        Assert.AreEqual(index,run.ViewedOrderIndex,"포장창을 처음 열어도 방금 읽던 주문 유지");
        Assert.IsFalse((bool)type.GetMethod("SelectBagNote").Invoke(packing,new object[]{999}));
        ClickVisible(GameObject.Find("BagNote5").GetComponent<UnityEngine.UI.Button>());
        Assert.AreEqual(105,type.GetProperty("BagNoteRoom").GetValue(packing));
        type.GetMethod("ToggleSelection").Invoke(packing,new object[]{0});type.GetMethod("ToggleSelection").Invoke(packing,new object[]{1});
        Capture("18_PackingOriginalOrder");Assert.IsTrue((bool)type.GetMethod("TryPackSelected").Invoke(packing,null));
        var bag=state.Bags.Single();string id=bag.Id;
        Assert.AreEqual("1학년 5반",run.ReadBagNote(id));Assert.AreEqual(2,bag.Contents.Count);
        Assert.AreEqual(FoodItem.ZeroColaBottle,bag.Contents[0].Item);Assert.AreEqual(0,flow.Session.CompletedOrders);
        yield return new WaitForSecondsRealtime(1.4f);Capture("19_PackingManualTag");
        type.GetMethod("SetOpen").Invoke(packing,new object[]{false});
        Assert.IsTrue(run.hud.ordersPanel.activeSelf,"포장창을 닫으면 열려 있던 주방 주문창을 복원한다.");
        Assert.AreEqual(index,run.ViewedOrderIndex);
        Assert.AreEqual(1,type.GetMethod("TransferToDelivery").Invoke(packing,new object[]{run}));
        Assert.IsNotNull(run.Batch.Delivery.ReadBag(id));Assert.AreEqual("1학년 5반",run.ReadBagNote(id));
        Assert.AreEqual(0,flow.Session.ChapterRevenue,"수동 메모는 정답 판정/정산을 하지 않는다.");
        Assert.IsTrue(run.Travel(run.DeliveryScene),"메모 봉투를 들고 학교 출발");yield return Until(()=>SceneManager.GetActiveScene().name=="Stage2_Delivery" && !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions,60);
        Assert.IsTrue(run.Travel("Kitchen"),"학교에서 주방 복귀");yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions,60);
        yield return null;yield return null;Assert.IsFalse(Object.FindFirstObjectByType<SchoolCookingBriefing>()?.IsVisible??false,"주방 왕복 시 설명 반복 금지");
        Assert.AreEqual("1학년 5반",run.ReadBagNote(id));
        Assert.IsTrue(flow.ReportSchoolDetection(run.AttemptToken));Assert.IsTrue(run.Ended);
        run.Retry();yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions,60);
        Assert.AreEqual("",run.ReadBagNote(id),"다시 시작하면 이전 봉투 메모 제거");
    }
    [UnityTest] public IEnumerator ClassroomEntryMapsExchangeStudentAndCancellationKeepsOrders()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return MethodSelection();yield return new ExitPlayMode();
    }
    static IEnumerator MethodSelection()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        var order=run.Batch.OrderIds.Select(run.Batch.Delivery.ReadOrder).Single(o=>o.awkwardKorean);
        string id="manual-method-test";Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=id,contents=order.expected},run.AttemptToken));
        school.enabled=false;int wrongRoom=Enumerable.Range(101,5).First(room=>!run.Batch.Rooms.Contains(room));
        c.player.position=new Vector3(c.doors[wrongRoom-101].position.x,c.player.position.y,0);yield return null;
        c.OpenInteraction();PlanSchool(c,id,run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]),true);ReviewAndConfirmSchoolPlan(c);yield return WaitSchoolStudent(c);Assert.IsTrue(c.IsSchoolStudentOpen);
        Assert.AreNotEqual(3,c.firstPerson.Stage1CustomerIndex,"다른 교실의 학생은 교환학생 주문과 무관");
        StringAssert.Contains("배달지가 달라요",Object.FindFirstObjectByType<SchoolPaymentView>().GetComponentsInChildren<UnityEngine.UI.Text>().Single(t=>t.name=="Message").text);
        Capture("22_WrongClassroomWarning");c.Close();
        foreach(string orderId in run.Batch.OrderIds) {
            var current=run.Batch.Delivery.ReadOrder(orderId);int room=int.Parse(current.destinationId);
            c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);yield return null;c.OpenInteraction();PlanSchool(c,id,current,true);ReviewAndConfirmSchoolPlan(c);yield return WaitSchoolStudent(c);
            Assert.AreEqual(current.awkwardKorean?3:Array.IndexOf(run.Batch.Rooms,room),c.firstPerson.Stage1CustomerIndex);
            AssertWrittenOrder(run.hud.ordersPanel.transform,current);Assert.IsFalse(c.view.transform.Find("SchoolDeliveryMethods").gameObject.activeSelf);
            Assert.IsFalse(c.SelectSchoolMethod(1));Assert.IsFalse(c.SelectSchoolMethod(2));
            if(current.awkwardKorean) {Assert.AreEqual(CookAndRun.Audio.NpcVoice.Male,c.CurrentCustomerVoice);Capture("ExchangeStudent_Classroom");}
            else Capture("NormalStudent_Classroom"+room);
            c.Close();Assert.IsFalse(c.IsSchoolClassroomOpen);Assert.AreEqual(1,run.Batch.Delivery.BagCount);
            Assert.AreEqual(0,GameFlowController.Instance.Session.CompletedOrders);Assert.AreEqual(DeliveryAction.Knock,run.Batch.Calls(run.SelectedOrder));
        }
    }
    [Test]public void SchoolMethodsAreRandomAndIncludeBothDoorstepKnockRequests()
    {
        var combinations=new System.Collections.Generic.HashSet<string>();bool quiet=false,knock=false;
        for(int seed=0;seed<200;seed++) {
            var b=new Stage1Batch(seed,"random-method");b.Next(SchoolRecipe(),10000,true);
            var orders=b.OrderIds.Select(b.Delivery.ReadOrder).ToArray();
            var counts=orders.Select(o=>(o.required&DeliveryAction.Door)!=0?0:o.payment==DeliveryPayment.Cash?2:1).GroupBy(x=>x).ToDictionary(g=>g.Key,g=>g.Count());
            Assert.Greater(counts.Count,1,"이전 요청대로 세 주문이 모두 같은 배달 유형인 묶음은 방지");
            combinations.Add(string.Join(",",Enumerable.Range(0,3).Select(i=>counts.ContainsKey(i)?counts[i]:0)));
            quiet|=orders.Any(o=>o.required==DeliveryAction.Door && o.forbidden==DeliveryAction.Knock);
            knock|=orders.Any(o=>o.required==(DeliveryAction.Door|DeliveryAction.Knock));
        }
        Assert.IsTrue(quiet && knock);Assert.Greater(combinations.Count,3,"한 묶음에 방식별 하나씩 강제하지 않는다.");
    }
    [UnityTest]public IEnumerator SchoolDoorstepPlanCanCancelAndKnockChoiceControlsPenalty()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return DoorstepChoices();yield return new ExitPlayMode();
    }
    static IEnumerator DoorstepChoices()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;var flow=GameFlowController.Instance;
        yield return Resources.UnloadUnusedAssets();
        Assert.IsNotNull(c.view.prompt.transform.Find("HideKey").GetComponent<UnityEngine.UI.Image>().sprite,"씬 정리 후에도 C 키캡 원화 유지");
        for(int turn=0;turn<3;turn++) {
            bool requestedKnock=turn!=0,chosenKnock=turn==1;Stage1Batch batch=null;DeliveryOrder order=null;
            for(int seed=0;seed<500;seed++) {
                var candidate=new Stage1Batch(seed,"doorstep-"+turn);candidate.Next(SchoolRecipe(),10000,true);
                var first=candidate.Delivery.ReadOrder(candidate.OrderIds[0]);
                if((first.required&DeliveryAction.Door)!=0 && ((first.required&DeliveryAction.Knock)!=0)==requestedKnock){batch=candidate;order=first;break;}
            }
            Assert.IsNotNull(batch);SetSchoolBatch(run,batch);run.SelectedOrder=0;
            int room=int.Parse(order.destinationId);SetSafeSchoolPatrol(school,c.doors[room-101].position.x);
            school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);
            string id="doorstep-"+turn;Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=id,contents=order.expected},run.AttemptToken));
            yield return null;c.OpenInteraction();school.enabled=true;yield return null;yield return null;
            Assert.IsTrue(c.IsSchoolFirstPersonOpen);Assert.IsTrue(c.firstPerson.DoorIsClosed);
            Assert.IsFalse(c.firstPerson.npc.gameObject.activeSelf);Assert.IsTrue(school.ApproachLight.Visible);
            Assert.IsFalse(c.IsSchoolClassroomOpen);Assert.IsFalse(c.ProtectsFromSchoolDetection);
            Assert.IsFalse(c.view.window.activeSelf);Assert.IsFalse(c.view.bagArea.activeInHierarchy);
            c.SelectBag(id);c.OpenConfirmation();Assert.IsFalse(c.IsSchoolReviewOpen,"행동 선택 전 봉투 콜백을 거부");
            var methods=(RectTransform)c.view.transform.Find("SchoolDeliveryMethods");
            var pack=c.view.assetPack;
            foreach(var artwork in new[]{pack.schoolDoorstep,pack.schoolPrepaid,pack.schoolCash,pack.schoolKnockYes,pack.schoolKnockNo}) {
                Assert.IsNotNull(artwork.normal);Assert.IsNotNull(artwork.highlighted);Assert.IsNotNull(artwork.pressed);
                Assert.AreNotSame(artwork.normal,artwork.highlighted);Assert.AreNotSame(artwork.highlighted,artwork.pressed);
            }
            var doorButton=methods.Find("SchoolKnock").GetComponent<UnityEngine.UI.Button>();
            Assert.AreSame(pack.schoolDoorstep.normal,doorButton.image.sprite);
            Assert.AreEqual(UnityEngine.UI.Selectable.Transition.SpriteSwap,doorButton.transition);
            foreach(Transform child in doorButton.transform)Assert.IsFalse(child.gameObject.activeSelf,"원화 위에 일반 텍스트/키캡/아이콘을 겹치지 않음");
            Assert.AreEqual(((RectTransform)c.view.actionArea.transform).sizeDelta,methods.sizeDelta);
            Assert.AreEqual(((RectTransform)c.view.actionButtons[1].transform).sizeDelta,((RectTransform)methods.Find("SchoolKnock")).sizeDelta,"튜토리얼과 같은 행동 버튼 크기");
            Capture("Methods_"+turn);if(turn==0)Capture("Methods_Small",960,540);Assert.AreEqual(DeliveryAction.None,batch.Calls(0));
            Assert.IsTrue(c.SelectSchoolMethod(1));Assert.IsFalse(c.view.window.activeSelf);
            Assert.IsTrue(c.ChooseSchoolKnock(true));Assert.IsTrue(c.view.bagArea.activeInHierarchy);Assert.IsFalse(methods.gameObject.activeSelf);c.Close();
            Assert.AreEqual(DeliveryAction.None,batch.Calls(0));Assert.AreEqual(1,batch.Delivery.BagCount);Assert.AreEqual(turn,flow.Session.CompletedOrders);
            yield return null;yield return null;c.OpenInteraction();yield return null;
            ClickVisible(c.view.transform.Find("SchoolDeliveryMethods/SchoolKnock").GetComponent<UnityEngine.UI.Button>());yield return null;
            Assert.IsFalse(c.view.window.activeSelf);Assert.AreSame(pack.schoolKnockYes.normal,doorButton.image.sprite);Capture("Knock_Only_"+turn);
            ClickVisible(c.view.transform.Find(chosenKnock?"SchoolDeliveryMethods/SchoolKnock":"SchoolDeliveryMethods/SchoolQuiet").GetComponent<UnityEngine.UI.Button>());yield return null;
            Assert.IsTrue(c.SchoolChoosingBag);Assert.IsFalse(methods.gameObject.activeSelf);
            Assert.IsFalse(c.SelectSchoolMethod(2));Assert.IsFalse(c.ChooseSchoolKnock(!chosenKnock),"가방 단계의 오래된 노크 콜백은 무시");
            ClickVisible(c.view.slots.Single(slot=>slot.BagId==id).button);yield return null;
            Capture("KnockChoice_"+turn);if(turn==0)Capture("KnockChoice_Small",960,540);Assert.AreEqual(DeliveryAction.None,batch.Calls(0));
            yield return null;
            // 캡처가 임시로 바꾼 Canvas/카메라를 복원한 뒤 실제 화면 좌표를 다시 계산한다.
            Canvas.ForceUpdateCanvases();run.hud.RefreshResponsiveLayout();c.view.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();
            var uiRoot=(RectTransform)c.view.transform;
            var bagDetails=DeliveryUiLayout.Bounds((RectTransform)c.view.tooltip.transform,uiRoot);
            Assert.IsFalse(bagDetails.Overlaps(DeliveryUiLayout.Bounds((RectTransform)run.hud.ordersPanel.transform,uiRoot)),"봉투 내용과 주문창 분리");
            Assert.IsFalse(bagDetails.Overlaps(DeliveryUiLayout.Bounds((RectTransform)c.view.window.transform,uiRoot)),"봉투 내용과 가방 분리: "+bagDetails+" / "+DeliveryUiLayout.Bounds((RectTransform)c.view.window.transform,uiRoot)+" 화면 "+uiRoot.rect);
            Assert.IsFalse(DeliveryUiLayout.Bounds((RectTransform)c.view.window.transform,uiRoot).Overlaps(DeliveryUiLayout.Bounds((RectTransform)run.hud.ordersPanel.transform,uiRoot)),"배달 가방과 주문창 분리");
            ClickVisible(c.view.primary);Assert.IsTrue(c.IsSchoolReviewOpen);
            Assert.AreEqual(turn,flow.Session.CompletedOrders);Assert.AreEqual(1,batch.Delivery.BagCount);
            Assert.AreEqual(DeliveryAction.None,batch.Calls(0));
            Capture("Doorstep_Review_"+turn);
            yield return null;
            Canvas.ForceUpdateCanvases();run.hud.RefreshResponsiveLayout();c.view.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();
            Assert.IsFalse(DeliveryUiLayout.Bounds((RectTransform)c.view.window.transform,uiRoot).Overlaps(DeliveryUiLayout.Bounds((RectTransform)run.hud.ordersPanel.transform,uiRoot)),"전달 확인과 주문창 분리");
            if(turn==0) {
                c.OpenBag();Assert.IsTrue(c.IsSchoolFirstPersonOpen);Assert.IsFalse(c.IsSchoolReviewOpen);
                Assert.AreEqual(1,batch.Delivery.BagCount);Assert.AreEqual(turn,flow.Session.CompletedOrders);
                Assert.IsTrue(c.SchoolChoosingBag);Assert.AreEqual(chosenKnock,c.SchoolKnockChoice);
                c.SelectBag(id);c.OpenConfirmation();
            }
            c.Confirm();Assert.AreEqual(turn+1,flow.Session.CompletedOrders);Assert.AreEqual(0,batch.Delivery.BagCount);
            Assert.IsTrue(batch.LeftBags[room-101]);Assert.AreEqual(chosenKnock,(c.LastResult.Actions&DeliveryAction.Knock)!=0);
            Assert.AreEqual(turn!=2,c.LastResult.Success);Assert.IsTrue(c.firstPerson.IsOpen);
            bool sawPlace=false,sawRelease=false,sawLookUp=false;double beforeTime=flow.Session.RemainingSeconds;float beforeTeacher=school.Patrol.X;
            float deadline=Time.realtimeSinceStartup+20;
            while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline) {
                var p=c.firstPerson;
                if(p.Phase==DeliveryPresentationPhase.Placing && !sawPlace) {sawPlace=true;Assert.IsTrue(p.stage1Art.playerHands.place.Contains(p.hands.sprite));Capture("Doorstep_Placing_"+turn);}
                if(p.GroundReleaseTick>=0 && !sawRelease) {sawRelease=true;Assert.Greater(p.GroundReleaseTick,p.GroundContactTick);Capture("Doorstep_Release_"+turn);}
                if(p.Phase==DeliveryPresentationPhase.LookingUp && !sawLookUp) {sawLookUp=true;Capture("Doorstep_LookUp_"+turn);}
                if(p.BagGrounded)Assert.Less(p.GroundProjectionError,.01f);
                Assert.IsFalse(p.npc.gameObject.activeSelf);Assert.IsTrue(p.DoorIsClosed);
                yield return null;
            }
            Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(sawPlace && sawRelease && sawLookUp);
            Assert.AreEqual(chosenKnock?2:0,c.firstPerson.KnockContacts);Assert.AreEqual(0,c.firstPerson.BellSoundCount);
            if(turn<2){Assert.Less(flow.Session.RemainingSeconds,beforeTime);Assert.AreNotEqual(beforeTeacher,school.Patrol.X);}
            else {Assert.IsFalse(flow.IsStageClearPending);Assert.AreEqual(beforeTime,flow.Session.RemainingSeconds);Assert.AreEqual(beforeTeacher,school.Patrol.X);}
            Assert.IsFalse(c.firstPerson.IsOpen);c.AcknowledgeResult();yield return null;
        }
        Assert.AreEqual(27000,flow.Session.ChapterRevenue,"노크 누락 한 건만 30% 감액, 중복 정산 없음");
        Assert.IsFalse(flow.IsStageClearPending,"세 건 중 노크 요청을 틀린 한 건이 있으면 클리어할 수 없다.");
        Assert.IsFalse(flow.Session.LastResult.Passed);Assert.IsFalse(flow.IsStage2EndingPending);
    }
    [UnityTest] public IEnumerator DoorstepPresentationKeepsCompleteBagAndFloorShadowInFrontOfDoor()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();yield return LoadSchool();
        var p=Object.FindFirstObjectByType<Stage1DeliveryController>().firstPerson;
        var session=new DeliverySession();var meal=new Meal {foods={new Amount("cola","콜라")}};
        Assert.IsTrue(session.AddOrder(new DeliveryOrder {orderId="visual",customerId="student",destinationId="101",expected=meal,required=DeliveryAction.Door}));
        Assert.IsTrue(session.AddBag(new Bag {id="visual",contents=meal}));
        Assert.IsTrue(session.TryDeliver("visual","visual",DeliveryAction.Door,session.Revision,true,out var result,out var reason),reason);
        p.SelectStage1Customer(0);p.Open(false);yield return p.Deliver(result,"");yield return null;
        Assert.AreSame(Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork").Food("bag"),p.envelope.sprite);
        Assert.IsTrue(p.BagGrounded);Assert.Greater(p.GroundReleaseTick,p.GroundContactTick);
        Assert.Less(p.GroundProjectionError,.01f);
        Assert.Greater(p.envelope.transform.GetSiblingIndex(),p.door.transform.GetSiblingIndex());
        Assert.IsTrue(p.groundShadow.gameObject.activeInHierarchy);
        Assert.Less(p.groundShadow.transform.GetSiblingIndex(),p.envelope.transform.GetSiblingIndex());
        var bag=p.envelope.rectTransform;var pixels=new Rect(Vector2.zero,p.envelope.sprite.rect.size);
        Assert.AreEqual(bag.rect.width/p.envelope.sprite.rect.width,bag.rect.height/p.envelope.sprite.rect.height,.001f);
        var local=new Rect(Vector2.Scale(pixels.min/p.envelope.sprite.rect.size-bag.pivot,bag.rect.size),
            Vector2.Scale(pixels.size/p.envelope.sprite.rect.size,bag.rect.size));
        var root=(RectTransform)p.overlay.transform;var bounds=DeliveryUiLayout.Bounds(bag,local,root);
        Assert.GreaterOrEqual(bounds.xMin,root.rect.xMin);Assert.LessOrEqual(bounds.xMax,root.rect.xMax);
        Assert.GreaterOrEqual(bounds.yMin,root.rect.yMin+15);Assert.LessOrEqual(bounds.yMax,root.rect.yMax);
        Assert.Less(bag.anchoredPosition.y+local.yMin+local.height*.2f,p.stage1Art.doorway.yMin,
            "기울어진 봉투 밑면 전체가 문턱/걸레받이 아래 타일 위에 놓인다.");
        var shadow=DeliveryUiLayout.Bounds(p.groundShadow.rectTransform,root);
        var lowerBag=new Rect(bounds.xMin,bounds.yMin,bounds.width,bounds.height*.25f);
        Assert.IsTrue(shadow.Overlaps(lowerBag),"그림자가 봉투 밑면에 붙어 있어야 한다.");
        Assert.Less(shadow.yMax,DeliveryUiLayout.Bounds(p.composition,
            new Rect(0,p.stage1Art.doorway.yMin,1,1),root).yMin,"접지 그림자도 벽 위로 올라가지 않는다.");
        Capture("CompleteDoorstepBag");Capture("CompleteDoorstepBag_960",960,540);
        p.Close();yield return new ExitPlayMode();
    }
    static IEnumerator WaitSchoolStudent(Stage1DeliveryController c)
    {
        yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available && c.firstPerson.Phase==DeliveryPresentationPhase.Choosing && Object.FindFirstObjectByType<SchoolPaymentView>()?.IsOpen==true);
        yield return null;
    }
    static void SetSchoolBatch(Stage1Run run,Stage1Batch batch) => typeof(Stage1Run).GetField("<Batch>k__BackingField",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(run,batch);
    static void PlanSchool(Stage1DeliveryController c,string bag,DeliveryOrder order,bool forceHand=false,bool? overrideKnock=null)
    {
        Assert.IsTrue(c.SelectSchoolMethod(!forceHand && (order.required&DeliveryAction.Door)!=0?1:order.payment==DeliveryPayment.Cash?3:2));
        Assert.IsTrue(c.ChooseSchoolKnock(overrideKnock ?? (forceHand || (order.required&DeliveryAction.Knock)!=0)));
        c.SelectBag(bag);
        Assert.IsTrue(c.CanConfirmSchoolPlan);
    }
    static void ReviewAndConfirmSchoolPlan(Stage1DeliveryController c)
    {
        int bags=c.RemainingBags,completed=GameFlowController.Instance.Session.CompletedOrders;
        c.OpenConfirmation();Assert.IsTrue(c.IsSchoolReviewOpen);Assert.IsTrue(c.IsSchoolFirstPersonOpen);
        Assert.AreEqual(bags,c.RemainingBags);Assert.AreEqual(completed,GameFlowController.Instance.Session.CompletedOrders);
        c.Confirm();
    }
    [UnityTearDown]public IEnumerator Cleanup()
    {
        if(Application.isPlaying)yield return new ExitPlayMode();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    }
}
