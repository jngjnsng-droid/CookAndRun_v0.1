using System.Collections;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class DeliveryFirstPersonTests
{
    [UnityTearDown] public IEnumerator Cleanup()
    {
        Time.timeScale=1;
        if(Application.isPlaying)yield return new ExitPlayMode();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }
    static void Open(TutorialDeliveryController c) => typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,null);
    static IEnumerator Load()
    {
        var operation=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        while(!operation.isDone)yield return null;
        yield return null;yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.NotNull(c,"loaded controller");Assert.NotNull(c.playerBody,"saved Rigidbody2D");Assert.NotNull(c.player,"saved player");Assert.NotNull(c.playerMovement,"saved movement");Assert.NotNull(c.doorstep,"saved doorstep");
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;
    }
    static void Click(Button button)
    {
        Canvas.ForceUpdateCanvases();
        var canvas=button.GetComponentInParent<Canvas>();
        var pointer=new PointerEventData(EventSystem.current) {position=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,button.transform.position),button=PointerEventData.InputButton.Left};
        var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Assert.IsNotEmpty(hits);
        Assert.NotNull(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler),hits[0].gameObject.name);
    }
    [Test] public void SavedReferencesAndStage1Isolation()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;
        Assert.NotNull(p);Assert.AreSame(p,c.view.firstPerson);
        Assert.NotNull(p.animationPack);Assert.AreEqual(8,p.doorFrames.Length);Assert.AreEqual(16,p.npcFrames.Length);Assert.AreEqual(8,p.handFrames.Length);
        Assert.NotNull(p.composition.GetComponent<RectMask2D>(),"확대된 배경도 팔과 동일한 현관 뷰포트에서 잘라야 함");
        Assert.IsFalse(c.entrance.gameObject.activeSelf);Assert.NotNull(p.rightHand);
        Assert.IsEmpty(p.leftArmFrames);Assert.IsEmpty(p.rightArmFrames);Assert.IsFalse(p.rightHand.gameObject.activeSelf,"v3 통합 양팔을 중복 표시하지 않음");
        Assert.IsFalse(p.IsOpen);Assert.IsFalse(p.returnButton.gameObject.activeSelf);
        Assert.NotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab"));
        Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab").GetComponent<TutorialDeliveryView>().firstPerson);
        EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Delivery.unity");
        Assert.IsNull(Object.FindFirstObjectByType<DeliveryFirstPersonPresentation>());
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }
    [UnityTest] public IEnumerator MenuCallCancelAndHandoffConsumeExactlyOnce()
    {
        yield return new EnterPlayMode();
        foreach(var action in new[]{DeliveryAction.Knock,DeliveryAction.Bell}) {
            yield return Load();var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;var v=c.view;
            Open(c);Assert.IsTrue(p.IsOpen);Assert.IsFalse(c.playerMovement.enabled);
            Assert.IsFalse(c.ActivateInteractionSlot(1),"F 진입 프레임의 중복 입력");
            c.Close();Assert.IsFalse(p.IsOpen);Assert.IsTrue(c.playerMovement.enabled);
            Open(c);yield return null;DeliveryPlayTests.Capture(v,"FirstPersonClosed",1280,720);
            Click(v.actionButtons[action==DeliveryAction.Knock?1:0]);
            Assert.AreEqual(action,c.PerformedActions(c.data.order.orderId));Assert.IsFalse(c.ExecuteCall(action));
            yield return new WaitForSeconds(.4f);DeliveryPlayTests.Capture(v,action==DeliveryAction.Knock?"FirstPersonKnock":"FirstPersonBell",1280,720);
            Time.timeScale=0;yield return null; // 캡처가 복원한 Canvas 배율을 정지 상태에서 먼저 반영한다.
            var position=p.hands.rectTransform.anchoredPosition;
            yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(position,p.hands.rectTransform.anchoredPosition);Time.timeScale=1;
            if(action==DeliveryAction.Knock) {c.gameObject.SetActive(false);Assert.IsTrue(c.playerMovement.enabled);c.gameObject.SetActive(true);}
            float deadline=Time.realtimeSinceStartup+6;
            while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);Assert.IsTrue(p.IsOpen);
            Assert.IsTrue(v.actionButtons[3].gameObject.activeInHierarchy);Assert.IsFalse(v.actionButtons[2].gameObject.activeInHierarchy);
            DeliveryPlayTests.Capture(v,"FirstPersonCustomer",1280,720);
            c.Close();Open(c);Assert.AreEqual(action,c.PerformedActions(c.data.order.orderId));yield return null;
            Assert.IsTrue(c.ActivateInteractionSlot(1));Assert.IsFalse(c.ActivateInteractionSlot(1));
            Assert.IsFalse(c.ExecuteCall(DeliveryAction.Bell));
            var id=c.data.practiceBags[2].id;c.SelectBag(id);c.OpenConfirmation();c.OpenBag();c.SelectBag(id);c.OpenConfirmation();
            int before=c.RemainingBags,events=0;c.DeliveryCompleted+=r=>events++;
            c.Confirm();c.Confirm();Assert.NotNull(c.LastResult);Assert.AreEqual(before-1,c.RemainingBags);Assert.AreEqual(1,events);
            yield return new WaitForSeconds(.4f);DeliveryPlayTests.Capture(v,"FirstPersonHandOff",1280,720);
            c.gameObject.SetActive(false);c.gameObject.SetActive(true);c.Confirm();
            deadline=Time.realtimeSinceStartup+14;while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsTrue(c.ReactionFinished);Assert.IsFalse(p.IsOpen);Assert.IsTrue(c.playerMovement.enabled);Assert.AreEqual(before-1,c.RemainingBags);Assert.AreEqual(1,events);
            Assert.AreEqual("Tutorial_delivery",UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,"자동 복귀로 Kitchen에 가지 않음");
        }
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator UncalledDoorDeliveryShowsNoNpcAndReportsOriginalReasons()
    {
        yield return new EnterPlayMode();
        for(int i=0;i<2;i++) {
            yield return Load();var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var v=c.view;var p=c.firstPerson;
            Open(c);yield return null;c.ActivateInteractionSlot(3);
            c.SelectBag(c.data.practiceBags[i==0?2:0].id);c.OpenConfirmation();c.Confirm();
            Assert.NotNull(c.LastResult);Assert.AreEqual(i==0,c.LastResult.Success);
            float ready=Time.realtimeSinceStartup+8;while(string.IsNullOrEmpty(p.notice.text) && Time.realtimeSinceStartup<ready)yield return null;
            Assert.IsNotEmpty(p.notice.text);Assert.IsFalse(p.npc.gameObject.activeSelf);Assert.IsTrue(p.envelope.gameObject.activeSelf);Assert.IsFalse(p.hands.gameObject.activeSelf);
            foreach(var reason in c.LastResult.Reasons)StringAssert.Contains(reason,p.notice.text);
            DeliveryPlayTests.Capture(v,i==0?"FirstPersonDoorSuccess":"FirstPersonDoorFailure",1280,720);
            float deadline=Time.realtimeSinceStartup+5;while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsFalse(p.IsOpen);Assert.IsTrue(c.playerMovement.enabled);Assert.AreEqual(4,c.RemainingBags);
        }
        yield return new ExitPlayMode();
    }
}
