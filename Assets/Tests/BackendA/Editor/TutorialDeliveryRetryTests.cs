using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public sealed class TutorialDeliveryRetryTests
{
    [SetUp] public void SaveClearProgress()=>StageClearTestState.Save(nameof(TutorialDeliveryRetryTests));
    [TearDown] public void RestoreClearProgress()=>StageClearTestState.Restore(nameof(TutorialDeliveryRetryTests));
    static Meal Meal(int count=1) => new Meal {foods={new Amount("cola","실제 포장 음료",count)}};
    static DeliveryOrder Order() => new DeliveryOrder {orderId="order",customerId="customer",destinationId="door",expected=Meal(),required=DeliveryAction.Door,forbidden=DeliveryAction.Bell};
    [Test] public void CheckpointRestoresActualIdAndLabelsOnceAndRejectsReentry()
    {
        var order=Order();var bag=new Bag {id="cooked-42",contents=Meal()};var session=new DeliverySession();
        Assert.IsTrue(session.AddOrder(order));Assert.IsTrue(session.AddBag(bag));
        var checkpoint=new TutorialDeliveryCheckpoint(session.ReadOrder(order.orderId),session.ReadBag(bag.id));
        // 외부 원본 변경이 체크포인트의 실제 봉투 내용에 전파되지 않아야 한다.
        bag.contents.foods[0].label="원본 변경";order.expected.foods[0].label="주문 표시 변경";
        Assert.IsTrue(session.TryDeliver(order.orderId,bag.id,DeliveryAction.Bell|DeliveryAction.Hand,session.Revision,true,out var result,out _));
        Assert.IsTrue(result.FoodMatches);Assert.IsFalse(result.Success);Assert.AreEqual(0,session.BagCount);
        Assert.IsFalse(checkpoint.TryRestore(session,()=>false));Assert.AreSame(result,session.GetResult(order.orderId));
        int accepted=0;
        Assert.IsTrue(checkpoint.TryRestore(session,()=>{accepted++;Assert.IsFalse(checkpoint.TryRestore(session,()=>true));return true;}));
        Assert.AreEqual(1,accepted);Assert.AreEqual(1,session.BagCount);
        Assert.AreEqual("실제 포장 음료",session.ReadBag("cooked-42").contents.foods[0].label);
        Assert.IsNull(session.GetResult(order.orderId));Assert.IsFalse(checkpoint.TryRestore(session,()=>true));
        Assert.IsTrue(session.TryDeliver(order.orderId,bag.id,DeliveryAction.Door,session.Revision,true,out result,out _));
        Assert.IsTrue(result.Success);Assert.IsFalse(checkpoint.TryRestore(session,()=>true));
    }
    [Test] public void WrongQuantityCannotRestoreAndOrdinaryReopenDoesNotSupplyFood()
    {
        var order=Order();var session=new DeliverySession();session.AddOrder(order);session.AddBag(new Bag{id="actual",contents=Meal(2)});
        var checkpoint=new TutorialDeliveryCheckpoint(session.ReadOrder(order.orderId),session.ReadBag("actual"));
        Assert.IsTrue(session.TryDeliver(order.orderId,"actual",DeliveryAction.Door,session.Revision,true,out var result,out _));
        Assert.IsFalse(result.FoodMatches);Assert.IsFalse(checkpoint.CanRestore(session));Assert.IsFalse(checkpoint.TryRestore(session,()=>true));
        Assert.IsTrue(session.ReopenFailedTutorialOrder(order.orderId));Assert.AreEqual(0,session.BagCount);
    }
    [Test] public void GuideUsesActualRequestAndSkipsAlreadyPerformedCall()
    {
        var order=Order();Assert.AreEqual(DeliveryAction.Door,TutorialDeliveryGuidePlan.NextAction(order,DeliveryAction.None,false));
        order.required=DeliveryAction.Knock|DeliveryAction.Hand;
        Assert.AreEqual(DeliveryAction.Knock,TutorialDeliveryGuidePlan.NextAction(order,DeliveryAction.None,false));
        Assert.AreEqual(DeliveryAction.Hand,TutorialDeliveryGuidePlan.NextAction(order,DeliveryAction.Knock,true));
        order.required=DeliveryAction.Bell|DeliveryAction.Hand;order.forbidden=DeliveryAction.Knock;
        Assert.AreEqual(DeliveryAction.Bell,TutorialDeliveryGuidePlan.NextAction(order,DeliveryAction.None,false));
    }
    [TestCase(DeliveryAction.Bell|DeliveryAction.Hand,DeliveryAction.Knock,DeliveryAction.Knock|DeliveryAction.Hand)]
    [TestCase(DeliveryAction.Hand,DeliveryAction.None,DeliveryAction.Door)]
    [TestCase(DeliveryAction.Door,DeliveryAction.Bell,DeliveryAction.Bell|DeliveryAction.Door)]
    public void DeliveryRequestMistakesWithExactFoodAreEligible(DeliveryAction required,DeliveryAction forbidden,DeliveryAction actual)
    {
        var order=Order();order.required=required;order.forbidden=forbidden;
        var session=new DeliverySession();session.AddOrder(order);session.AddBag(new Bag{id="actual",contents=Meal()});
        var checkpoint=new TutorialDeliveryCheckpoint(session.ReadOrder(order.orderId),session.ReadBag("actual"));
        Assert.IsTrue(session.TryDeliver(order.orderId,"actual",actual,session.Revision,true,out var result,out _));
        Assert.IsFalse(result.Success);Assert.IsTrue(result.FoodMatches);Assert.IsTrue(checkpoint.TryRestore(session,()=>true));
        Assert.IsFalse(checkpoint.TryRestore(session,()=>true));Assert.AreEqual(1,session.BagCount);
    }
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+45;
        while(!ready() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(ready(),"씬/연출 준비 시간 초과");
    }
    static IEnumerator Ready(string name) => Until(()=>SceneManager.GetActiveScene().name==name && GameFlowController.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
    static Component Guide() => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c=>c.GetType().Name=="GuidedKitchenTutorial");
    static object Field(object o,string name) => o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);
    [UnityTest] public IEnumerator ExactFoodWrongDeliveryRetriesAtMapThenCompletesWithoutCooking()
    {
        yield return new EnterPlayMode();
        yield return ExactFoodJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator ExactFoodJourney()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();
        Assert.IsNotNull(flow);
        Assert.IsTrue(flow.StartTutorialGame());yield return TutorialTestActions.AcceptBriefing();
        yield return Ready("Kitchen");
        yield return null;
        var run=Stage1Run.Instance;Assert.IsNotNull(run,"튜토리얼 Run 준비");run.EnsureStarted();run.hud?.CloseOrders();
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        // 배달 경계 테스트용 실제 수신 봉투: 음식 ID/구성은 같지만 라벨은 expected와 구분한다.
        var actual=order.expected;actual.foods[0].label="실제 포장 유지";
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="packed-checkpoint",contents=actual},run.AttemptToken));
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));yield return Ready(run.DeliveryScene);yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
        yield return TutorialTestActions.AcceptChefLine("어디로 가야 했더라?");
        run.hud.OpenOrders();yield return null;yield return null;
        run.hud.CloseOrders();
        yield return TutorialTestActions.AcceptChefLine("튜토리얼 주택이구나?");
        Assert.IsTrue(c.CanShowGuide);Assert.IsTrue(((GameObject)Field(Guide(),"panel")).activeSelf);
        StringAssert.Contains("화살표를 따라 이동하세요",((UnityEngine.UI.Text)Field(Guide(),"instruction")).text);
        var arrow=((UnityEngine.UI.Image)Field(Guide(),"targetArrow")).rectTransform;
        var guideCanvas=(RectTransform)Guide().transform;
        Assert.IsTrue(guideCanvas.rect.Contains(arrow.anchoredPosition),"화면 밖 목적지 화살표도 화면 안에 표시");
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;yield return null;
        yield return null;StringAssert.Contains("F",((UnityEngine.UI.Text)Field(Guide(),"instruction")).text);
        c.SendMessage("OpenOrder");
        yield return new WaitForSeconds(1.6f);
        Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy,"현관 진입 후 튜토리얼 주문 카드를 유지한다.");
        Assert.IsTrue(c.RequestsRead,"표시된 요청사항을 읽으면 재시도에도 확인 기록을 보존한다.");
        run.hud.CloseOrders();yield return null;
        StringAssert.Contains("문 앞에 두기",((UnityEngine.UI.Text)Field(Guide(),"instruction")).text);
        Assert.IsTrue(c.ExecuteCall(DeliveryAction.Bell));
        yield return null;Assert.IsFalse(c.CanShowGuide,"NPC 등장 중 안내 숨김");
        yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        c.ChooseDelivery(DeliveryAction.Hand);c.SelectBag("packed-checkpoint");c.OpenConfirmation();c.Confirm();c.Confirm();
        Assert.IsFalse(c.LastResult.Success);Assert.IsTrue(c.LastResult.FoodMatches);Assert.IsTrue(run.CanRetryDeliveryOnly);
        yield return Until(()=>c.ReactionFinished);c.AcknowledgeResult();
        Assert.AreEqual("배달 다시 하기",c.view.primaryLabel.text);StringAssert.Contains("음식은 잘 준비했어요",c.view.message.text);
        int generation=run.TutorialDeliveryGeneration;long wallet=flow.Session.Wallet;int token=run.AttemptToken;
        var oldResult=c.LastResult;
        c.ReturnToShop();c.ReturnToShop();Assert.IsFalse(run.RetryTutorialDelivery());
        yield return Ready(run.DeliveryScene);yield return null;
        Assert.AreEqual(generation+1,run.TutorialDeliveryGeneration);Assert.AreEqual(token,run.AttemptToken);
        Assert.IsFalse(run.AcceptTutorialDelivery(oldResult,generation),"이전 배달의 늦은 수락 콜백 거부");
        Assert.AreEqual(TutorialGuideStep.Deliver,flow.TutorialGuide.Step);
        Assert.AreEqual(1,run.Batch.Delivery.BagCount);Assert.AreEqual("실제 포장 유지",run.Batch.Delivery.ReadBag("packed-checkpoint").contents.foods[0].label);
        Assert.AreEqual(DeliveryAction.None,run.TutorialCalls);Assert.IsFalse(run.TutorialResultAcknowledged);Assert.IsTrue(run.TutorialRequestsRead);
        c=Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.IsNull(c.LastResult);Assert.AreEqual(DeliveryCustomerState.Inside,c.CustomerState);
        Assert.Greater(Vector2.Distance(c.player.position,c.doorstep.position),c.doorRadius);
        Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsTrue(c.firstPerson.DoorIsClosed);
        Assert.IsFalse(c.firstPerson.worldGroundBag.enabled);Assert.IsTrue(c.playerMovement.enabled);
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;yield return null;c.SendMessage("OpenOrder");
        c.ChooseDelivery(DeliveryAction.Door);c.SelectBag("packed-checkpoint");c.OpenConfirmation();c.Confirm();
        Assert.IsTrue(c.LastResult.Success);yield return Until(()=>c.ReactionFinished);c.AcknowledgeResult();
        yield return null;
        StringAssert.Contains("음식 — 성공",c.view.body.text);StringAssert.Contains("배달 조건 — 성공",c.view.body.text);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(0,flow.Session.CompletedOrders);Assert.AreEqual(0,flow.Session.ChapterRevenue);
        c.ReturnToShop();yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);Assert.IsTrue(flow.TutorialCleared);
    }
    [UnityTest] public IEnumerator WrongFoodReturnsToKitchenAndSceneReentryPreservesFailure()
    {
        yield return new EnterPlayMode();
        yield return WrongFoodJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator WrongFoodJourney()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());yield return TutorialTestActions.AcceptBriefing();yield return Ready("Kitchen");yield return null;
        var run=Stage1Run.Instance;Assert.IsNotNull(run,"튜토리얼 Run 준비");run.EnsureStarted();run.hud?.CloseOrders();
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="wrong-food",contents=Meal(2)},run.AttemptToken));
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));yield return Ready(run.DeliveryScene);yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.IsNotNull(c,"배달 Controller 준비");
        Assert.IsNotNull(c.playerBody,"기존 플레이어 Rigidbody 연결");
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;
        yield return null;
        Assert.IsTrue(c.CanStartInteraction,"현관 입력 가능: stage="+c.InteractionStage+" timeScale="+Time.timeScale+" loading="+flow.Session.LoadingDepth);
        c.SendMessage("OpenOrder");Assert.AreEqual(1,c.InteractionStage);
        c.ChooseDelivery(DeliveryAction.Door);Assert.AreEqual(2,c.InteractionStage);
        c.SelectBag("wrong-food");Assert.AreEqual("wrong-food",c.SelectedBagId);
        c.OpenConfirmation();Assert.AreEqual(4,c.InteractionStage);c.Confirm();Assert.IsNotNull(c.LastResult,c.view.message.text);
        Assert.IsFalse(c.LastResult.FoodMatches);Assert.IsFalse(run.CanRetryDeliveryOnly);
        yield return Until(()=>c.ReactionFinished);c.AcknowledgeResult();var result=c.LastResult;
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));yield return Ready(run.DeliveryScene);yield return null;
        c=Object.FindFirstObjectByType<TutorialDeliveryController>();Assert.AreSame(result,c.LastResult);Assert.AreEqual(0,c.RemainingBags);
        Assert.AreEqual("주방에서 다시 준비하기",c.view.primaryLabel.text);c.ReturnToShop();yield return Ready("Kitchen");
        Assert.AreEqual(TutorialGuideStep.CookPatty,flow.TutorialGuide.Step);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
    }
    [UnityTest] public IEnumerator MainStageKeepsConsumptionSettlementAndHidesTutorialGuide()
    {
        yield return new EnterPlayMode();yield return MainStageJourney();yield return new ExitPlayMode();
    }
    static IEnumerator MainStageJourney()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        yield return Load("Stage1_Delivery");yield return null;yield return null;
        var run=Stage1Run.Instance;run.EnsureStarted();var flow=GameFlowController.Instance;
        Assert.IsFalse(run.IsTutorial);Assert.IsFalse(((GameObject)Field(Guide(),"panel")).activeSelf);
        string id=run.Batch.OrderIds[0];var order=run.Batch.Delivery.ReadOrder(id);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="main-actual",contents=order.expected},run.AttemptToken));
        var wrongMethod=(order.required&DeliveryAction.Door)!=0?DeliveryAction.Hand:DeliveryAction.Door;
        var delivery=run.Batch.Delivery;
        Assert.IsTrue(delivery.TryDeliverAccepted(id,"main-actual",wrongMethod,delivery.Revision,true,
            r=>run.Settle(r,run.Batch.Rooms[0],run.AttemptToken),null,out var result,out _));
        Assert.IsFalse(result.Success);Assert.IsTrue(result.FoodMatches);Assert.AreEqual(0,delivery.BagCount);
        Assert.AreEqual(1,flow.Session.CompletedOrders);long revenue=flow.Session.ChapterRevenue;
        Assert.IsFalse(run.CanRetryDeliveryOnly);Assert.IsFalse(run.RetryTutorialDelivery());
        yield return Load("Stage1_Delivery");yield return null;
        Assert.AreSame(result,delivery.GetResult(id));Assert.AreEqual(0,delivery.BagCount);
        Assert.AreEqual(revenue,flow.Session.ChapterRevenue);Assert.AreEqual(1,flow.Session.CompletedOrders);
        Assert.IsFalse(((GameObject)Field(Guide(),"panel")).activeSelf);
    }
    [UnityTearDown] public IEnumerator Cleanup(){GameplayLoadingBridge.SceneLoader=null;if(Application.isPlaying)yield return new ExitPlayMode();}
}
