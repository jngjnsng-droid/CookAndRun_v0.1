using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class DeliverySceneTests
{
    TutorialDeliveryController controller;
    TutorialDeliveryView view;
    void Invoke(string name) => typeof(TutorialDeliveryController).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controller, null);
    [SetUp] public void Open()
    {
        // 이 테스트는 배달 씬 단독 연습이다. 앞선 Kitchen Play 테스트의 실제 가방을 이어받지 않는다.
        KitchenDeliveryTransfer.Packing = null;
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        controller = Object.FindFirstObjectByType<TutorialDeliveryController>(); Assert.NotNull(controller);
        view = controller.view;
        controller.player.position = controller.doorstep.position + Vector3.left * (controller.doorRadius*.5f);
        Invoke("Awake"); Invoke("Start"); Invoke("OpenOrder");
    }
    [TearDown] public void Cleanup()
    {
        // 조작 검증은 저장하지 않는다. 다음 씬을 열어 변형된 테스트 상태를 버린다.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
    [Test] public void SceneReferencesAndCancelRestoreMovementWithoutConsumption()
    {
        Assert.IsTrue(view.actionArea.activeSelf); Assert.IsFalse(view.window.activeSelf);
        Assert.AreEqual(DeliveryCustomerState.Inside, controller.CustomerState); Assert.IsFalse(controller.npcRenderer.enabled);
        view.actionButtons[2].onClick.Invoke(); Assert.IsTrue(view.bagArea.activeSelf);
        view.slots[0].button.onClick.Invoke(); Assert.IsTrue(view.slots[0].selection.enabled);
        view.ShowTooltip(controller.data.practiceBags[0]); Assert.IsTrue(view.tooltip.activeSelf);
        Assert.IsTrue(System.Array.Exists(view.contents.rows, r => r.root.activeSelf && r.label.text == "양파"));
        view.close.onClick.Invoke(); Assert.IsFalse(view.window.activeSelf); Assert.IsFalse(view.tooltip.activeSelf);
        Assert.IsTrue(controller.playerMovement.enabled); Assert.AreEqual(5, controller.RemainingBags); Assert.IsNull(controller.LastResult);
    }
    [Test] public void DistantConfirmRejectsAndPreservesSelectedBag()
    {
        controller.ChooseDelivery(DeliveryAction.Door); controller.SelectBag("봉투-03"); controller.OpenConfirmation();
        controller.player.position += Vector3.right * 30;
        controller.Confirm(); Assert.IsNull(controller.LastResult); Assert.AreEqual(5, controller.RemainingBags); Assert.IsNotEmpty(view.message.text);
    }
    [Test] public void SceneContainsNoMissingScriptsAndUsesExistingPlayerAndNpc()
    {
        Assert.AreEqual("Player", controller.player.name); Assert.AreEqual("tutorial_NPC", controller.customer.name);
        Assert.AreEqual("Stage1_Start", controller.shopScene); Assert.AreEqual(5, view.slots.Length);
        foreach (var root in controller.gameObject.scene.GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), transform.name);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab");
        Assert.NotNull(prefab); var presentation=prefab.GetComponent<TutorialDeliveryView>(); Assert.NotNull(presentation);
        Assert.NotNull(presentation.receiptPanel); Assert.IsNull(presentation.actionArea.transform.Find("TalkToCustomer")); Assert.NotNull(presentation.customerPortrait);
        Assert.AreEqual(view.art,presentation.art); Assert.IsEmpty(prefab.GetComponentsInChildren<DeliveryMinimap>(true));
        foreach(var transform in prefab.GetComponentsInChildren<Transform>(true))
            Assert.AreEqual(0,GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject),"공통 UI: "+transform.name);
    }
}
