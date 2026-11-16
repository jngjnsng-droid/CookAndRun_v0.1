using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed partial class Stage2SchoolTests
{
    static Meal SchoolRecipe()=>AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset").order.expected;
    static Stage1Batch PaymentBatch(bool cash,int index=0)
    {
        for(int seed=0;seed<500;seed++) {
            var b=new Stage1Batch(seed,"payment-test");b.Next(SchoolRecipe(),10000,true);
            var o=b.Delivery.ReadOrder(b.OrderIds[index]);
            if((o.required&DeliveryAction.Hand)!=0 && (o.payment==DeliveryPayment.Cash)==cash)return b;
        }
        throw new Exception("결제 테스트 주문 생성 실패");
    }
    [Test]public void CashTenderUsesAllThousandStepsAndCopiedOrdersKeepPayment()
    {
        var tenders=new System.Collections.Generic.HashSet<int>();bool prepaid=false;
        for(int seed=0;seed<1500;seed++) {
            var b=new Stage1Batch(seed,"range");b.Next(SchoolRecipe(),10000,true);
            var o=b.OrderIds.Select(b.Delivery.ReadOrder).FirstOrDefault(x=>x.payment==DeliveryPayment.Cash);
            if(o!=null) {
                Assert.That(o.cashReceived,Is.InRange(10000,50000));Assert.AreEqual(0,o.cashReceived%1000);tenders.Add(o.cashReceived);
                int received=o.cashReceived;o.cashReceived=0;Assert.AreEqual(received,b.Delivery.ReadOrder(o.orderId).cashReceived);
                StringAssert.Contains("현금",o.requestText);
            }
            prepaid|=b.OrderIds.Select(b.Delivery.ReadOrder).Any(x=>x.payment==DeliveryPayment.Prepaid && x.cashReceived==0);
            Assert.IsTrue(b.OrderIds.Select(b.Delivery.ReadOrder).Where(x=>(x.required&DeliveryAction.Door)!=0).All(x=>x.payment==DeliveryPayment.Prepaid));
        }
        Assert.AreEqual(41,tenders.Count);Assert.IsTrue(prepaid);
    }
    [TestCase(10000,0,0)] [TestCase(50000,40000,0)] [TestCase(23000,13000,0)]
    [TestCase(23000,12000,30)] [TestCase(23000,14000,30)] [TestCase(10000,1000,30)]
    public void CashChangeComparesExactAmountAndCommitsOnlyOnce(int received,int given,int penalty)
    {
        var batch=PaymentBatch(true);var o=batch.Delivery.ReadOrder(batch.OrderIds[0]);o.cashReceived=received;
        var delivery=new DeliverySession();Assert.IsTrue(delivery.AddOrder(o));Assert.IsTrue(delivery.AddBag(new Bag{id="cash",contents=o.expected}));
        int revision=delivery.Revision,calls=0;
        Assert.IsFalse(delivery.TryDeliver(o.orderId,"cash",o.required,revision,true,out _,out _),"현금 입력을 생략할 수 없다.");
        Assert.IsFalse(delivery.TryDeliverAccepted(o.orderId,"cash",o.required,revision,true,r=>false,null,out _,out _,given));
        Assert.AreEqual(1,delivery.BagCount);Assert.IsFalse(delivery.IsCompleted(o.orderId));
        var session=new GameSession(0,true,new[]{new ChapterRules(1,180,20000),new ChapterRules(2,180,30000)});session.PrepareSelectedChapter(2);session.StartChapter();
        Assert.IsTrue(delivery.TryDeliverAccepted(o.orderId,"cash",o.required,revision,true,r=>{
            calls++;return session.TrySettleOrder(new OrderOutcome(session.RunId,2,o.orderId,10000,r.PaymentPenaltyPercent==0?null:new[]{new OrderViolation("CASH_CHANGE",r.PaymentPenaltyPercent)}));
        },null,out var result,out _,given));
        Assert.AreEqual(penalty,result.PaymentPenaltyPercent);Assert.AreEqual(penalty==0,result.Success);
        Assert.AreEqual(penalty==0?10000:7000,session.ChapterRevenue);Assert.AreEqual(0,delivery.BagCount);
        Assert.IsFalse(delivery.TryDeliverAccepted(o.orderId,"cash",o.required,delivery.Revision,true,r=>{calls++;return true;},null,out _,out _,given));
        Assert.AreEqual(1,calls);Assert.AreEqual(1,session.CompletedOrders);
    }
    [UnityTest]public IEnumerator CashStudentReceivesCorrectChangeAndCancellationKeepsBag()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CashJourney(0);yield return new ExitPlayMode();
    }
    [Test]public void CashInvalidInputDoesNotConsumeAndFoodPenaltyUsesMaximum()
    {
        var batch=PaymentBatch(true);var order=batch.Delivery.ReadOrder(batch.OrderIds[0]);var delivery=batch.Delivery;
        var bag=new Bag{id="bad-food",contents=delivery.ReadOrder(order.orderId).expected};bag.contents.foods.Single(x=>x.id=="fries").count++;
        Assert.IsTrue(delivery.AddBag(bag));int revision=delivery.Revision;
        foreach(int amount in new[]{-1000,1001,51000})Assert.IsFalse(delivery.TryDeliverAccepted(order.orderId,bag.id,order.required,revision,true,null,null,out _,out _,amount));
        Assert.IsFalse(delivery.TryDeliverAccepted(order.orderId,bag.id,order.required,revision-1,true,null,null,out _,out _,0));
        Assert.IsFalse(delivery.TryDeliverAccepted(order.orderId,bag.id,order.required,revision,false,null,null,out _,out _,0));
        Assert.AreEqual(1,delivery.BagCount);
        var session=new GameSession(0,true,new[]{new ChapterRules(1,180,20000),new ChapterRules(2,180,30000)});session.StartSelectedChapter(2);
        Assert.IsTrue(delivery.TryDeliverAccepted(order.orderId,bag.id,order.required,revision,true,result=>session.TrySettleOrder(new OrderOutcome(session.RunId,2,order.orderId,10000,new[]{
            new OrderViolation("DELIVERY_REQUEST",Stage1Batch.Penalty(order,bag,result.Actions,int.Parse(order.destinationId))),
            new OrderViolation("CASH_CHANGE",result.PaymentPenaltyPercent)})),null,out var outcome,out _,order.cashReceived-order.displayPrice+1000));
        Assert.AreEqual(30,outcome.PaymentPenaltyPercent);Assert.IsFalse(outcome.FoodMatches);
        Assert.AreEqual(100,session.SettledOrders[0].AppliedPenaltyPercent);Assert.AreEqual(0,session.ChapterRevenue);Assert.AreEqual(0,session.SettledOrders[0].Outcome.ChangeLoss);
    }
    [UnityTest]public IEnumerator CashStudentWrongChangeDeductsThirtyAndShowsAngryReaction()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CashJourney(1);yield return new ExitPlayMode();
    }
    [UnityTest]public IEnumerator CashDeadlineRejectsLateInputAndSettlement()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CashJourney(2);yield return new ExitPlayMode();
    }
    [UnityTest]public IEnumerator PrepaidStudentReceivesBagWithoutCashPanel()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CashJourney(3);yield return new ExitPlayMode();
    }
    [UnityTest]public IEnumerator CashFinalDeliveryFinishesStudentReactionBeforeEnding()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CashJourney(4);yield return new ExitPlayMode();
    }
    [UnityTest]public IEnumerator WrongFinalCashFinishesAngryReactionThenFailsWithoutEnding()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return CashJourney(5);yield return new ExitPlayMode();
    }
    [UnityTest]public IEnumerator CashCalculationCanBeCaughtAndRejectsLatePayment()
    {
        if(!Application.isPlaying)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return StudentPatrolProtection();yield return new ExitPlayMode();
    }
    static IEnumerator StudentPatrolProtection()
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        SetSchoolBatch(run,PaymentBatch(true));var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);int room=int.Parse(order.destinationId);
        SetSafeSchoolPatrol(school,c.doors[room-101].position.x);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="student-safe",contents=order.expected},run.AttemptToken));
        school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);
        yield return null;c.OpenInteraction();PlanSchool(c,"student-safe",order);ReviewAndConfirmSchoolPlan(c);school.enabled=true;
        yield return WaitSchoolStudent(c);Assert.IsTrue(c.IsSchoolStudentOpen);Assert.IsFalse(c.ProtectsFromSchoolDetection);
        var payment=Object.FindFirstObjectByType<SchoolPaymentView>();Assert.IsTrue(c.CanEditSchoolCash);
        float x=school.Patrol.X;double seconds=flow.Session.RemainingSeconds;
        yield return new WaitForSeconds(.1f);Assert.AreNotEqual(x,school.Patrol.X);Assert.Less(flow.Session.RemainingSeconds,seconds);
        flow.SetPaused(true);x=school.Patrol.X;seconds=flow.Session.RemainingSeconds;yield return new WaitForSecondsRealtime(.1f);
        Assert.AreEqual(x,school.Patrol.X);Assert.AreEqual(seconds,flow.Session.RemainingSeconds);flow.SetPaused(false);
        PutTeacherNear(school,.8f);long wallet=flow.Session.Wallet;
        yield return Until(()=>run.Ended);yield return null;
        StringAssert.Contains("선생님",flow.Session.LastResult.FailureReason);Assert.AreEqual(0,flow.Session.CompletedOrders);Assert.AreEqual(wallet,flow.Session.Wallet);
        Assert.IsFalse(payment.IsOpen);Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsFalse(school.ApproachLight.Visible);
        Assert.IsFalse(c.AddSchoolChange(1000));c.Confirm();Assert.AreEqual(0,flow.Session.CompletedOrders);Assert.AreEqual(0,run.Batch.Delivery.BagCount,"종료 시 봉투 정리");Assert.IsFalse(run.Batch.Delivery.IsCompleted(order.orderId));
    }
    static IEnumerator CashJourney(int mode)
    {
        yield return LoadSchool();var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        var school=Object.FindFirstObjectByType<SchoolDeliveryController>();var c=school.delivery;
        int index=mode==3?2:mode%3;bool cash=mode!=3;
        bool wrongChange=mode==1 || mode==5,finalDelivery=mode==4 || mode==5;
        typeof(Stage1Run).GetField("<Batch>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(run,PaymentBatch(cash,index));
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[index]);int room=int.Parse(order.destinationId);
        SetSafeSchoolPatrol(school,c.doors[room-101].position.x);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="cash-bag",contents=order.expected},run.AttemptToken));
        int prior=finalDelivery?2:0;
        if(finalDelivery)foreach(var id in run.Batch.OrderIds.Where(id=>id!=order.orderId)) {
            var other=run.Batch.Delivery.ReadOrder(id);Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=id,contents=other.expected},run.AttemptToken));
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(id,id,other.required,run.Batch.Delivery.Revision,true,r=>run.Settle(r,int.Parse(other.destinationId),run.AttemptToken),null,out _,out _,other.payment==DeliveryPayment.Cash?(int?)(other.cashReceived-other.displayPrice):null));
            flow.PublishStage1Settlement();
        }
        run.SetBagNote("cash-bag",order.destinationId);
        school.enabled=false;c.player.position=new Vector3(c.doors[room-101].position.x,c.player.position.y,0);
        yield return null;c.OpenInteraction();school.enabled=true;yield return null;yield return null;
        Assert.IsTrue(c.firstPerson.IsOpen);Assert.IsFalse(c.firstPerson.npc.gameObject.activeSelf);Assert.IsFalse(c.view.window.activeSelf);
        Assert.IsFalse(c.ChooseSchoolPayment(!cash));Assert.AreEqual(prior,flow.Session.CompletedOrders);
        ClickVisible(c.view.transform.Find(cash?"SchoolDeliveryMethods/SchoolHand":"SchoolDeliveryMethods/SchoolQuiet").GetComponent<Button>());yield return null;
        ClickVisible(c.view.transform.Find("SchoolDeliveryMethods/SchoolKnock").GetComponent<Button>());yield return null;
        ClickVisible(c.view.slots.Single(s=>s.BagId=="cash-bag").button);yield return null;
        Capture("Cash_"+mode+"_BagPlan");ClickVisible(c.view.primary);Assert.IsTrue(c.IsSchoolReviewOpen);yield return null;
        StringAssert.Contains(cash?"현금 받고 전달":"선결제 전달",c.view.confirmationPlan.text);
        Assert.LessOrEqual(c.view.confirmationPlan.preferredHeight,c.view.confirmationPlan.rectTransform.rect.height+1,"확인창의 결제 방식이 잘리지 않음");
        ClickVisible(c.view.primary);yield return WaitSchoolStudent(c);
        Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);Assert.IsTrue(c.firstPerson.IsOpen);
        Assert.IsTrue(c.firstPerson.npc.gameObject.activeInHierarchy);Assert.IsTrue(c.firstPerson.stage1Art.customers[order.awkwardKorean?3:index].poses.Contains(c.firstPerson.npc.sprite));
        var payment=Object.FindFirstObjectByType<SchoolPaymentView>();Capture("Cash_"+mode+"_StudentChoice");
        if(!cash)ClickVisible(payment.transform.Find("PaymentChoices/Prepaid").GetComponent<Button>());
        if(cash) {
            Assert.IsTrue(payment.IsOpen);Assert.IsTrue(c.CanEditSchoolCash);Assert.IsTrue(c.firstPerson.IsOpen);
            foreach(var button in payment.GetComponentsInChildren<Button>()) {
                var label=button.GetComponentInChildren<Text>();
                Assert.LessOrEqual(label.preferredHeight,label.rectTransform.rect.height+1,button.name+" 금액·단위가 버튼 안에 표시됨");
            }
            float teacher=school.Patrol.X;double clock=flow.Session.RemainingSeconds;
            yield return new WaitForSeconds(.2f);Assert.AreNotEqual(teacher,school.Patrol.X,"현금 결제 중에도 선생님 순찰");Assert.Less(flow.Session.RemainingSeconds,clock);
            flow.SetPaused(true);clock=flow.Session.RemainingSeconds;Assert.IsFalse(c.AddSchoolChange(1000));c.Confirm();
            yield return new WaitForSecondsRealtime(.1f);Assert.AreEqual(clock,flow.Session.RemainingSeconds);Assert.AreEqual(prior,flow.Session.CompletedOrders);flow.SetPaused(false);
            yield return null;yield return null;
            if(mode==2) {
                long wallet=flow.Session.Wallet;typeof(GameSession).GetField("<RemainingSeconds>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(flow.Session,.12d);
                yield return Until(()=>run.Ended && !payment.IsOpen);Assert.IsFalse(c.firstPerson.IsOpen);
                Assert.IsFalse(c.AddSchoolChange(1000));c.Confirm();Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(0,flow.Session.CompletedOrders);yield break;
            }
            if(mode==0) {
                c.Close();Assert.AreEqual(1,run.Batch.Delivery.BagCount);Assert.AreEqual(0,flow.Session.CompletedOrders);
                Assert.AreEqual(DeliveryAction.Knock,run.Batch.Calls(index));Assert.AreEqual(order.cashReceived,run.Batch.Delivery.ReadOrder(order.orderId).cashReceived);
                yield return null;yield return null;
                Assert.IsTrue(c.CanStartInteraction,$"재진입: 종료={run.Ended} 잠금={c.SchoolInputBlocked} 주문창={run.hud.ordersPanel.activeSelf} 모달={c.IsModalOpen} 위치={c.player.position} 문={c.doors[room-101].position} 선생님={school.Patrol.X}");
                c.OpenInteraction();PlanSchool(c,"cash-bag",order);ReviewAndConfirmSchoolPlan(c);yield return null;yield return null;Assert.IsTrue(c.IsSchoolClassroomOpen);
                yield return Until(()=>payment.IsOpen);Assert.IsTrue(c.CanEditSchoolCash);
            }
            int target=order.cashReceived-order.displayPrice+(wrongChange?1000:0);
            // 실제 금액 버튼을 조합한다. 게임 화면은 정답을 자동 입력하지 않는다.
            while(c.SchoolChangeGiven+10000<=target)ClickVisible(payment.transform.Find("CashInput/Add10000").GetComponent<Button>());
            while(c.SchoolChangeGiven+5000<=target)ClickVisible(payment.transform.Find("CashInput/Add5000").GetComponent<Button>());
            while(c.SchoolChangeGiven<target)ClickVisible(payment.transform.Find("CashInput/Add1000").GetComponent<Button>());
            Capture("Cash_"+mode+"_Amount");yield return null;yield return null;
            if(mode==0) {
                var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
                audit.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage2Review/Captures/Cash_SmallScreen.png",960,540});yield return null;yield return null;
            }
            if(finalDelivery)typeof(GameSession).GetField("<RemainingSeconds>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(flow.Session,.12d);
            ClickVisible(payment.transform.Find("CashInput/Confirm").GetComponent<Button>());c.Confirm();
        }
        Assert.AreEqual(prior+1,flow.Session.CompletedOrders);Assert.AreEqual(prior*10000+(wrongChange?7000:10000),flow.Session.ChapterRevenue);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        Assert.AreEqual(!wrongChange,c.LastResult.Success);Assert.AreEqual(wrongChange?30:0,c.LastResult.PaymentPenaltyPercent);
        yield return Until(()=>c.firstPerson.Phase==DeliveryPresentationPhase.Reacting);Capture("Cash_"+mode+"_Reaction");
        if(finalDelivery) {
            Assert.AreEqual(!wrongChange,flow.IsStageClearPending);Assert.IsFalse(flow.IsStage2EndingPending);Assert.IsFalse(GameplayLoadingBridge.IsStageFailure,"마지막 학생 반응 동안 실패 화면도 기다린다.");Assert.IsTrue(flow.Stage2DeliveryPresentationHeld);Assert.IsFalse(GameplayLoadingBridge.CanPlayStage2Ending);
            Assert.IsNull(GameObject.Find("Stage2EndingCanvas"));Assert.AreEqual(0,flow.Session.RemainingSeconds,"Test 클리어 확정은 시계를 종료한다");Assert.IsTrue(run.Ended);Assert.IsFalse(flow.CanAcceptActions);
            Assert.IsFalse(flow.ConfirmStageClear(run.AttemptToken),"마지막 학생 연출 동안 클리어 확인 금지");
            Assert.IsFalse(run.hud.resultPanel.activeSelf,"마지막 전달 연출을 클리어 화면이 가리지 않음");
        }
        Assert.AreEqual(c.firstPerson.stage1Art.customers[order.awkwardKorean?3:index].poses[wrongChange?6:5],c.firstPerson.npc.sprite);
        yield return Until(()=>c.ReactionFinished);Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsTrue(c.firstPerson.DoorIsClosed);Assert.IsTrue(c.firstPerson.ExitFullyOccluded);Assert.IsFalse(payment.IsOpen);
        Assert.AreEqual(prior+1,flow.Session.CompletedOrders);Assert.IsFalse(flow.Stage2DeliveryPresentationHeld);Capture("Cash_"+mode+"_Settlement");
        if(!finalDelivery) {
            long wallet=flow.Session.Wallet;int bags=run.Batch.Delivery.BagCount;int settled=flow.Session.CompletedOrders;
            var summary=c.view.body.transform.Find("ResultSummary");Assert.IsTrue(summary.gameObject.activeSelf);
            Assert.IsTrue(c.view.resultDetails.gameObject.activeSelf);
            StringAssert.Contains("정산 금액",summary.Find("Settlement").GetComponent<Text>().text);
            Assert.AreEqual("배달 조건 — "+(wrongChange?"실패":"성공"),summary.Find("DeliveryStatus").GetComponent<Text>().text);
            ClickVisible(c.view.resultDetails);yield return null;
            Assert.IsFalse(summary.gameObject.activeSelf);StringAssert.Contains("음식 — 성공",c.view.body.text);
            if(wrongChange)StringAssert.Contains("현금 결제 — 실패",c.view.body.text);
            Capture("Result_Detail_"+mode);Capture("Result_Detail_Small_"+mode,960,540);
            ClickVisible(c.view.resultDetails);yield return null;Assert.IsTrue(summary.gameObject.activeSelf);
            Capture("Result_Summary_"+mode);Capture("Result_Summary_Small_"+mode,960,540);
            Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(bags,run.Batch.Delivery.BagCount);Assert.AreEqual(settled,flow.Session.CompletedOrders);
        }
        if(mode==5) {
            Assert.IsFalse(flow.IsStageClearPending);Assert.IsFalse(flow.ConfirmStageClear(run.AttemptToken));
            Assert.IsFalse(flow.Session.LastResult.Passed);Assert.AreEqual(2,flow.Session.AccurateOrders);
            Assert.IsTrue(GameplayLoadingBridge.IsStageFailure);Assert.IsFalse(flow.IsEndingPending);
            Assert.IsNull(GameObject.Find("Stage2EndingCanvas"));
        }
        if(finalDelivery && !wrongChange) {
            Assert.IsTrue(flow.IsStageClearPending);Assert.IsTrue(flow.ConfirmStageClear(run.AttemptToken));
            yield return Until(()=>GameObject.Find("Stage2EndingCanvas")!=null);
            var ending=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage2Ending")).First(t=>t!=null);
            ending.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(ending),null);
            yield return Until(()=>flow.Session.LastResult!=null);Assert.IsTrue(flow.Session.LastResult.Passed);Assert.AreEqual(30000,flow.Session.ChapterRevenue);
        }
    }
}
