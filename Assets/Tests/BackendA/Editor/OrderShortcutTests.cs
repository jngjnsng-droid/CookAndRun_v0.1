using System;
using System.Collections;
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

public sealed class OrderShortcutTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(OrderShortcutTests),15);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(OrderShortcutTests));
    [UnityTearDown] public IEnumerator StopPlay(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator EKeyTogglesWithoutBlockingDeliveryAndStaysFoldedAtDoor()
    {
        yield return new EnterPlayMode();
        yield return CheckShortcut();
        yield return new ExitPlayMode();
    }
    static IEnumerator CheckShortcut()
    {
        yield return SceneManager.LoadSceneAsync("Stage1_Delivery");
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && GameFlowController.Instance.CanAcceptActions);
        var run=Stage1Run.Instance;var hud=run.hud;var flow=GameFlowController.Instance;
        var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();
        var original=InputSystem.settings;var settings=Object.Instantiate(original);
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings=settings;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        try
        {
            hud.CloseOrders();Press(hud,keyboard,Key.E);Assert.IsTrue(hud.ordersPanel.activeSelf);
            var lesson = hud.ordersPanel.transform.Find("OrderNumberLesson");
            Assert.IsNotNull(lesson);
            Assert.IsTrue(lesson.gameObject.activeInHierarchy);
            for (int number = 1; number <= 3; number++)
            {
                var key = lesson.Find("Key" + number).GetComponent<Image>();
                Assert.AreEqual("Key" + number, key.sprite.name);
                Assert.IsFalse(key.raycastTarget);
            }
            double remaining=flow.Session.RemainingSeconds;long wallet=flow.Session.Wallet;
            AssertOrderNumbers(hud, keyboard, run);
            hud.CloseOrders();
            Press(hud, keyboard, Key.E);
            Assert.IsFalse(lesson.gameObject.activeSelf, "주문창을 다시 열 때 숫자키 안내를 반복하지 않는다.");
            controller.player.position=controller.doors[run.Batch.Rooms[0]-101].position;
            yield return null;yield return null;
            Assert.IsTrue(controller.playerMovement.enabled,"주문 조회는 이동을 잠그지 않는다");
            Assert.IsTrue(hud.navigation.activeSelf,"요청사항을 열어도 가게 복귀 가능");
            Assert.IsTrue(controller.CanStartInteraction,"F 상호작용 허용");
            Press(controller,keyboard,Key.F);yield return null;yield return null;
            Assert.IsTrue(controller.IsModalOpen);Assert.IsTrue(hud.ordersPanel.activeSelf);
            Press(hud,keyboard,Key.E);Assert.IsFalse(hud.ordersPanel.activeSelf);
            yield return null;yield return null;
            Assert.IsFalse(hud.ordersPanel.activeSelf,"자동 현관 갱신이 E로 접은 창을 다시 열지 않는다");
            Press(hud,keyboard,Key.E);yield return null;Assert.IsTrue(hud.ordersPanel.activeSelf);
            controller.Close();yield return null;yield return null;
            Assert.IsTrue(hud.ordersPanel.activeSelf,"현관을 나와도 열어 둔 요청사항 유지");
            Assert.IsTrue(controller.playerMovement.enabled);Assert.AreEqual(wallet,flow.Session.Wallet);
            Assert.AreEqual(0,flow.Session.CompletedOrders);Assert.LessOrEqual(flow.Session.RemainingSeconds,remaining);
            flow.SetPaused(true);Assert.IsFalse(hud.ToggleOrders());Assert.IsTrue(hud.ordersPanel.activeSelf);
            Press(hud, keyboard, Key.Digit3);
            Assert.AreEqual(0, run.ViewedOrderIndex);
            flow.SetPaused(false);
            Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
            yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
            hud.CloseOrders();Press(hud,keyboard,Key.E);Assert.IsTrue(hud.ordersPanel.activeSelf);
            AssertOrderNumbers(hud, keyboard, run);
            Press(hud,keyboard,Key.E);Assert.IsFalse(hud.ordersPanel.activeSelf);
            Press(hud,keyboard,Key.Digit2);
            Assert.AreEqual(0, run.ViewedOrderIndex);
        }
        finally{InputSystem.RemoveDevice(keyboard);InputSystem.settings=original;Object.DestroyImmediate(settings);}
    }
    static void AssertOrderNumbers(Stage1HUD hud, Keyboard keyboard, Stage1Run run)
    {
        int deliveryOrder = run.SelectedOrder;
        Press(hud, keyboard, Key.Digit2);
        Assert.AreEqual(1, run.ViewedOrderIndex);
        Press(hud, keyboard, Key.Numpad3);
        Assert.AreEqual(2, run.ViewedOrderIndex);
        Press(hud, keyboard, Key.Digit1);
        Assert.AreEqual(0, run.ViewedOrderIndex);
        Assert.AreEqual(deliveryOrder, run.SelectedOrder);
    }

    static void Press(Component receiver,Keyboard keyboard,Key key)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));InputSystem.Update();receiver.SendMessage("Update");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
    }
    static IEnumerator Until(Func<bool> ready)
    {
        float deadline=Time.realtimeSinceStartup+35;
        while(!ready() && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsTrue(ready(),SceneManager.GetActiveScene().name);
    }
}
