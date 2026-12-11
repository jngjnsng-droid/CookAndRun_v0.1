using System.Collections;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class DeliveryAssetPackTests
{
    [Test] public void SavedPackHasCompleteFramesAndNoDuplicatePrintedLabels()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        try {
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var v=c.view;var p=v.assetPack;
            Assert.NotNull(p);Assert.NotNull(c.entrance);
            Assert.AreEqual(4,c.entrance.doorFrames.Length);Assert.AreEqual(4,c.entrance.walkFrames.Length);
            foreach(var frame in c.entrance.walkFrames)Assert.AreEqual(0,frame.pivot.y,.001,"발바닥 피벗 유지");
            foreach(var button in v.actionButtons) {
                Assert.IsFalse(button.transform.Find("ActionIcon").gameObject.activeSelf);
                Assert.IsFalse(button.transform.Find("NumberKeycap").gameObject.activeSelf);
            }
            Assert.IsNull(v.actionArea.transform.Find("TalkToCustomer"));
            foreach(var slot in v.slots) {Assert.NotNull(slot.selectedCheck);Assert.AreEqual(p.envelope,slot.icon.sprite);Assert.AreEqual(p.selection,slot.selection.sprite);}
            Assert.NotNull(v.receipt.destination);Assert.NotNull(v.receipt.options);Assert.IsFalse(v.receipt.blur.output.gameObject.activeSelf);
            Assert.NotNull(v.confirmationDestination);Assert.NotNull(v.contents.foodContent);Assert.AreEqual(v.contents.rows.Length,v.contents.foodRows.Length);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab");
            Assert.AreEqual(p,prefab.GetComponent<TutorialDeliveryView>().assetPack);
        } finally {EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
    }
    [UnityTest] public IEnumerator EntrancePauseResumeUsesOneCustomerAndOneCall()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var v=c.view;var npc=c.customer;
        c.playerMovement.enabled=false;c.playerBody.simulated=false;c.player.position=c.doorstep.position+Vector3.left*(c.doorRadius*.5f);
        typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,null);
        Assert.IsTrue(c.ExecuteCall(DeliveryAction.Knock));Assert.IsFalse(c.ExecuteCall(DeliveryAction.Bell));
        yield return new WaitForSecondsRealtime(.2f);
        DeliveryPlayTests.Capture(v,"AssetPackEntranceOpening");
        var position=npc.position;var frame=c.entrance.door.sprite;
        Time.timeScale=0;
        try {
            yield return new WaitForSecondsRealtime(.15f);
            Assert.AreEqual(position,npc.position);Assert.AreEqual(frame,c.entrance.door.sprite);
        } finally {Time.timeScale=1;}
        c.gameObject.SetActive(false);c.gameObject.SetActive(true);
        float until=Time.realtimeSinceStartup+6;
        while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<until)yield return null;
        Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);Assert.AreSame(npc,c.customer);
        Assert.AreEqual(c.customerArrival.position,npc.position);Assert.IsTrue(c.npcAnimator.enabled);
        Assert.AreEqual(DeliveryAction.Knock,c.PerformedActions(c.data.order.orderId));
        typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,null);
        Assert.AreEqual(v.assetPack.hand.normal,v.actionButtons[3].image.sprite);
        Assert.IsFalse(v.actionButtons[2].gameObject.activeSelf,"고객 등장 후 문 앞 두기 숨김");
        Assert.IsFalse(c.ActivateInteractionSlot(2));Assert.IsFalse(c.ActivateInteractionSlot(3));
        c.ChooseDelivery(DeliveryAction.Door);
        v.actionButtons[2].onClick.Invoke(); // 숨겨진 버튼의 오래된 콜백도 거부한다.
        c.SelectBag("봉투-03");c.OpenConfirmation();c.Confirm();
        Assert.IsNull(c.LastResult);Assert.AreEqual(5,c.RemainingBags);Assert.IsFalse(v.bagArea.activeInHierarchy);
        Assert.AreEqual(DeliveryAction.Knock,c.PerformedActions(c.data.order.orderId));
        v.SetMenuKeyboardState(1);Assert.AreEqual(v.assetPack.hand.pressed,v.actionButtons[3].image.overrideSprite);v.SetMenuKeyboardState(0);
        var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        v.actionButtons[3].OnPointerEnter(pointer);v.SetMenuKeyboardState(0);
        Assert.AreEqual(v.assetPack.hand.highlighted,v.actionButtons[3].image.overrideSprite,"키 입력이 없어도 마우스 호버 강조 유지");v.actionButtons[3].OnPointerExit(pointer);
        DeliveryPlayTests.Capture(v,"AssetPackEntranceOutside");
        c.ChooseDelivery(DeliveryAction.Hand);
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(v.slots[0].gameObject);
        Assert.IsTrue(v.tooltip.activeSelf,"키보드 UI 포커스에서도 봉투 내용 표시");Assert.AreEqual(5,c.RemainingBags);
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        yield return new WaitForSecondsRealtime(.2f);Assert.IsTrue(v.tooltip.activeSelf,"첫 봉투가 선택된 상태로 내용 창을 유지한다.");
        yield return new ExitPlayMode();
    }
}
