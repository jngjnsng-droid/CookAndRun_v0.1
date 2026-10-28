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
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        controller = Object.FindFirstObjectByType<TutorialDeliveryController>(); Assert.NotNull(controller);
        view = controller.view;
        controller.player.position = controller.customer.position;
        Invoke("Awake"); Invoke("Start"); Invoke("OpenOrder");
    }
    [TearDown] public void Cleanup()
    {
        // 조작 검증은 저장하지 않는다. 다음 씬을 열어 변형된 테스트 상태를 버린다.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
    [Test] public void SceneReferencesAndCancelRestoreMovementWithoutConsumption()
    {
        Assert.IsTrue(view.window.activeSelf); Assert.IsFalse(controller.playerMovement.enabled);
        view.primary.onClick.Invoke(); Assert.IsTrue(view.bagArea.activeSelf);
        view.slots[0].button.onClick.Invoke(); Assert.IsTrue(view.slots[0].selection.enabled);
        view.ShowTooltip(controller.data.practiceBags[0]); Assert.IsTrue(view.tooltip.activeSelf); StringAssert.Contains("양파", view.tooltipText.text);
        view.close.onClick.Invoke(); Assert.IsFalse(view.window.activeSelf); Assert.IsFalse(view.tooltip.activeSelf);
        Assert.IsTrue(controller.playerMovement.enabled); Assert.AreEqual(5, controller.RemainingBags); Assert.IsNull(controller.LastResult);
    }
    [Test] public void DistantConfirmRejectsAndPreservesSelectedBag()
    {
        controller.OpenBag(); controller.SelectBag("봉투-03"); controller.OpenActions();
        controller.ToggleAction(DeliveryAction.Door); controller.OpenConfirmation();
        controller.player.position += Vector3.right * 30;
        controller.Confirm(); Assert.IsNull(controller.LastResult); Assert.AreEqual(5, controller.RemainingBags); Assert.IsNotEmpty(view.message.text);
    }
    [Test] public void SceneContainsNoMissingScriptsAndUsesExistingPlayerAndNpc()
    {
        Assert.AreEqual("Player", controller.player.name); Assert.AreEqual("tutorial_NPC", controller.customer.name);
        Assert.AreEqual("Kitchen", controller.shopScene); Assert.AreEqual(5, view.slots.Length);
        foreach (var root in controller.gameObject.scene.GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), transform.name);
    }
}
