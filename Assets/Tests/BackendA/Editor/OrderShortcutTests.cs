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
    [UnityTest] public IEnumerator RAndCloseButtonToggleWhileQEOnlyChangesTheViewedOrder()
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
            hud.CloseOrders();Press(hud,keyboard,Key.R);Assert.IsTrue(hud.ordersPanel.activeSelf);
            Press(hud,keyboard,Key.Escape);
            Assert.IsTrue(hud.ordersPanel.activeSelf);
            Assert.IsTrue(hud.ordersClose.IsInteractable());
            var tabs = hud.ordersPanel.transform.Find("Orders");
            var left = (RectTransform)tabs.Find("OrderKeyQ");
            var right = (RectTransform)tabs.Find("OrderKeyE");
            Assert.Less(left.anchoredPosition.x, ((RectTransform)tabs.Find("Order0")).anchoredPosition.x);
            Assert.Greater(right.anchoredPosition.x, ((RectTransform)tabs.Find("Order2")).anchoredPosition.x);
            Assert.IsNull(GameObject.Find("OrderNumberLesson"));
            var food = hud.ordersPanel.transform.Find("FoodSection");
            var conditions = hud.ordersPanel.transform.Find("DeliverySection");
            Assert.AreEqual("Key1", food.Find("SectionKey").GetComponent<Image>().sprite.name);
            Assert.AreEqual("Key2", conditions.Find("SectionKey").GetComponent<Image>().sprite.name);
            foreach (var tab in new[] { (RectTransform)food, (RectTransform)conditions })
            {
                var label = tab.GetComponentInChildren<Text>();
                var key = (RectTransform)tab.Find("SectionKey");
                var iconBounds = DeliveryUiLayout.Bounds(key, tab);
                var labelBounds = DeliveryUiLayout.Bounds(label.rectTransform, tab);
                Assert.AreEqual(TextAnchor.MiddleCenter, label.alignment);
                Assert.Greater(labelBounds.center.x, tab.rect.center.x);
                Assert.Greater(iconBounds.xMin, tab.rect.xMin);
                var dot = (RectTransform)tab.Find("SectionActiveDot");
                float dotCenter = DeliveryUiLayout.Bounds(dot, tab).center.x;
                Assert.Less(iconBounds.xMax, dotCenter);
                Assert.Less(dotCenter, labelBounds.center.x - label.preferredWidth / 2);
                Assert.Greater(iconBounds.yMin, tab.rect.yMin);
                Assert.Less(iconBounds.yMax, tab.rect.yMax);
            }
            Assert.AreEqual("R", hud.orders.transform.Find("RequestKeyBacking/OrderKeyR/Legend").GetComponent<Text>().text);
            Assert.IsTrue(food.Find("SectionActiveDot").gameObject.activeSelf);
            Assert.IsFalse(conditions.Find("SectionActiveDot").gameObject.activeSelf);
            Press(hud, keyboard, Key.Digit2);
            Assert.IsFalse(food.Find("SectionActiveDot").gameObject.activeSelf);
            Assert.IsTrue(conditions.Find("SectionActiveDot").gameObject.activeSelf);
            Assert.IsNotNull(hud.ordersPanel.transform.Find("OrderViewport/Details/DeliveryHeading"));
            Press(hud, keyboard, Key.Numpad1);
            Assert.IsNotNull(hud.ordersPanel.transform.Find("OrderViewport/Details/Item_bun"));
            double remaining=flow.Session.RemainingSeconds;long wallet=flow.Session.Wallet;
            AssertOrderTabs(hud, keyboard, run);
            hud.ordersClose.onClick.Invoke();
            Assert.IsFalse(hud.ordersPanel.activeSelf);
            Press(hud, keyboard, Key.R);
            controller.player.position=controller.doors[run.Batch.Rooms[0]-101].position;
            yield return null;yield return null;
            Assert.IsTrue(controller.playerMovement.enabled,"주문 조회는 이동을 잠그지 않는다");
            Assert.IsTrue(hud.navigation.activeSelf,"요청사항을 열어도 가게 복귀 가능");
            Assert.IsTrue(controller.CanStartInteraction,"F 상호작용 허용");
            Press(controller,keyboard,Key.F);yield return null;yield return null;
            Assert.IsTrue(controller.IsModalOpen);Assert.IsTrue(hud.ordersPanel.activeSelf);
            Press(hud,keyboard,Key.R);Assert.IsFalse(hud.ordersPanel.activeSelf);
            yield return null;yield return null;
            Assert.IsFalse(hud.ordersPanel.activeSelf,"자동 현관 갱신이 R로 접은 창을 다시 열지 않는다");
            Press(hud,keyboard,Key.R);yield return null;Assert.IsTrue(hud.ordersPanel.activeSelf);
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
            hud.CloseOrders();Press(hud,keyboard,Key.R);Assert.IsTrue(hud.ordersPanel.activeSelf);
            AssertOrderTabs(hud, keyboard, run);
            Press(hud,keyboard,Key.R);Assert.IsFalse(hud.ordersPanel.activeSelf);
            Press(hud,keyboard,Key.Digit2);
            Assert.AreEqual(0, run.ViewedOrderIndex);
        }
        finally{InputSystem.RemoveDevice(keyboard);InputSystem.settings=original;Object.DestroyImmediate(settings);}
    }
    static void AssertOrderTabs(Stage1HUD hud, Keyboard keyboard, Stage1Run run)
    {
        int deliveryOrder = run.SelectedOrder;
        Press(hud, keyboard, Key.Digit2);
        Assert.AreEqual(0, run.ViewedOrderIndex);
        Press(hud, keyboard, Key.E);
        Assert.AreEqual(1, run.ViewedOrderIndex);
        Press(hud, keyboard, Key.E);
        Assert.AreEqual(2, run.ViewedOrderIndex);
        Press(hud, keyboard, Key.Q);
        Assert.AreEqual(1, run.ViewedOrderIndex);
        Press(hud, keyboard, Key.Q);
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
