using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class TutorialDeliveryOrderWindowTests
{
    const string Scope=nameof(TutorialDeliveryOrderWindowTests);
    [SetUp] public void PreserveProfile() => TutorialTestActions.BeginSavedProfile(Scope);
    [UnityTearDown] public IEnumerator Cleanup()
    {
        GameplayLoadingBridge.SceneLoader=null;
        if(Application.isPlaying)yield return new ExitPlayMode();
        TutorialTestActions.EndSavedProfile(Scope);
    }
    static IEnumerator Load(string scene)
    {
        var operation=SceneManager.LoadSceneAsync(scene);
        while(!operation.isDone)yield return null;
    }
    static IEnumerator Until(Func<bool> ready)
    {
        float deadline=Time.realtimeSinceStartup+45;
        while(!ready() && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsTrue(ready(),"튜토리얼 배달 준비 시간 초과");
    }
    static IEnumerator Press(Keyboard keyboard,Key key)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
        yield return null;yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return null;yield return null;
    }
    static void AssertOrder(Stage1Run run,TutorialDeliveryController controller,GameObject panel)
    {
        Assert.IsTrue(controller.firstPerson.IsOpen,"상호작용으로 1인칭 진입");
        Assert.IsFalse(controller.playerMovement.enabled);
        Assert.AreSame(panel,run.hud.ordersPanel,"기존 주문서 재사용");
        Assert.IsTrue(panel.activeInHierarchy,"1인칭 진입 시 현재 주문서 자동 표시");
        Assert.IsTrue(DeliveryUiLayout.Visible((RectTransform)panel.transform));
        Assert.AreEqual(1,Object.FindObjectsByType<Stage1OrderBoard>(FindObjectsSortMode.None).Length,"주문서 중복 생성 금지");
        Assert.Greater(run.hud.GetComponent<Canvas>().sortingOrder,controller.view.GetComponent<Canvas>().sortingOrder,"주문서가 1인칭 배경보다 앞에 표시");
        var current=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.AreEqual(current.orderId,controller.data.order.orderId);
        string text=string.Join("\n",panel.GetComponentsInChildren<Text>().Select(label=>label.text));
        foreach(var food in current.expected.foods)StringAssert.Contains(food.label+" ×"+food.count,text);
        // 주문서 구현마다 다른 오브젝트 이름 대신 플레이어에게 표시되는 행동과 금지 문구를 확인한다.
        foreach (var (rule, required, forbidden) in new[] {
            (DeliveryAction.Bell, "벨 누르기", "벨 금지"),
            (DeliveryAction.Knock, "노크하기", "노크 금지"),
            (DeliveryAction.Door, "문 앞", "문 앞 금지"),
            (DeliveryAction.Hand, "직접 전달", "전달 금지") })
        {
            var captions = panel.GetComponentsInChildren<Text>().Select(label => label.text);
            if ((current.required & rule) != 0) CollectionAssert.Contains(captions, required);
            if ((current.forbidden & rule) != 0) CollectionAssert.Contains(captions, forbidden);
        }
    }
    [UnityTest] public IEnumerator InteractionOpensCurrentOrderAndReentryKeepsExistingControls()
    {
        yield return new EnterPlayMode();
        yield return Journey();
    }
    static IEnumerator Journey()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(() => GameObject.Find("TutorialHint") != null);
        GameObject.Find("KitchenOpening").SendMessage("Skip");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        yield return null;
        var run=Stage1Run.Instance;Assert.IsTrue(run.IsTutorial);
        run.hud.CloseOrders();
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
        yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);
        yield return null;yield return null;
        var controller=Object.FindFirstObjectByType<TutorialDeliveryController>();
        var panel=run.hud.ordersPanel;Assert.IsFalse(panel.activeSelf);
        controller.playerBody.simulated=false;controller.player.position=controller.doorstep.position;
        var previous=InputSystem.settings;var settings=Object.Instantiate(previous);
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings=settings;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        try {
            yield return null;Assert.IsTrue(controller.CanStartInteraction);
            yield return Press(keyboard,Key.F);AssertOrder(run,controller,panel);
            yield return Press(keyboard,Key.E);Assert.IsFalse(panel.activeSelf);Assert.IsTrue(controller.firstPerson.IsOpen);
            yield return Press(keyboard,Key.E);AssertOrder(run,controller,panel);
            // 주문서를 접은 뒤 취소해도 다음 F 진입은 다시 현재 주문을 펼친다.
            yield return Press(keyboard,Key.E);Assert.IsFalse(panel.activeSelf);
            controller.view.menuClose.onClick.Invoke();yield return null;yield return null;
            Assert.IsFalse(controller.firstPerson.IsOpen);Assert.IsTrue(controller.playerMovement.enabled);
            yield return Press(keyboard,Key.F);AssertOrder(run,controller,panel);
            int bags=controller.RemainingBags;
            Assert.IsTrue(controller.ActivateInteractionSlot(3),"주문서를 보면서 기존 문 앞 배달 선택 유지");
            Assert.IsTrue(controller.view.bagArea.activeInHierarchy);Assert.AreEqual(bags,controller.RemainingBags);
            Assert.IsNull(controller.LastResult);
        } finally {InputSystem.RemoveDevice(keyboard);InputSystem.settings=previous;Object.Destroy(settings);}
    }
}
