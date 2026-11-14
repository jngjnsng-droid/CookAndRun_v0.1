using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class DeliveryInteractionLayoutTests
{
    static IEnumerator Load(string name)
    {
        var operation=SceneManager.LoadSceneAsync(name);while(!operation.isDone)yield return null;
        yield return null;yield return null;
    }
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+10;
        while(!ready() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(ready(),"배달/등장/반응 준비 제한 시간");
    }
    static Rect Bounds(RectTransform rect)
    {
        var points=new Vector3[4];rect.GetWorldCorners(points);var canvas=rect.GetComponentInParent<Canvas>();
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var a=RectTransformUtility.WorldToScreenPoint(camera,points[0]);var b=RectTransformUtility.WorldToScreenPoint(camera,points[2]);
        return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
    }
    static void Capture(TutorialDeliveryView view,string name,int width,int height,Action validate=null)
    {
        var camera=Camera.main;var target=new RenderTexture(width,height,24);var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
        var roots=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var cameras=roots.Select(c=>c.worldCamera).ToArray();var distances=roots.Select(c=>c.planeDistance).ToArray();
        var scalers=roots.Select(c=>c.GetComponent<CanvasScaler>()).ToArray();var scales=roots.Select(c=>c.scaleFactor).ToArray();var enabled=scalers.Select(c=>c!=null&&c.enabled).ToArray();
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try {
            camera.targetTexture=target;
            for(int i=0;i<roots.Length;i++) {
                roots[i].renderMode=RenderMode.ScreenSpaceCamera;roots[i].worldCamera=camera;roots[i].planeDistance=1;
                if(scalers[i]!=null) {scalers[i].enabled=false;if(scalers[i].uiScaleMode==CanvasScaler.ScaleMode.ScaleWithScreenSize)roots[i].scaleFactor=Mathf.Sqrt(width/scalers[i].referenceResolution.x*height/scalers[i].referenceResolution.y);}
            }
            Canvas.ForceUpdateCanvases();
            foreach(var minimap in Object.FindObjectsByType<DeliveryMinimap>(FindObjectsSortMode.None))minimap.Refresh();
            foreach(var hud in Object.FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None))hud.RefreshResponsiveLayout();
            Canvas.ForceUpdateCanvases();view.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();
            // 같은 프레임에 캡처 해상도를 바꿨으므로 동적 글꼴도 새 배율로 다시 생성한다.
            foreach(var text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))text.SetAllDirty();
            Canvas.ForceUpdateCanvases();validate?.Invoke();
            camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            Directory.CreateDirectory("Documentation/InteractionLayout");File.WriteAllBytes("Documentation/InteractionLayout/"+name+".png",image.EncodeToPNG());
        } finally {
            for(int i=0;i<roots.Length;i++) {roots[i].renderMode=RenderMode.ScreenSpaceOverlay;roots[i].worldCamera=cameras[i];roots[i].planeDistance=distances[i];roots[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=enabled[i];}
            camera.targetTexture=oldTarget;RenderTexture.active=oldActive;Object.DestroyImmediate(image);Object.DestroyImmediate(target);
        }
    }
    static void ValidateSpeech(TutorialDeliveryView view)
    {
        var speech=Bounds(view.speech);var root=Bounds((RectTransform)view.transform);
        Assert.GreaterOrEqual(speech.xMin,root.xMin);Assert.LessOrEqual(speech.xMax,root.xMax);
        Assert.GreaterOrEqual(speech.yMin,root.yMin);Assert.LessOrEqual(speech.yMax,root.yMax);
        var hud=Object.FindFirstObjectByType<Stage1HUD>();
        if(hud!=null)Assert.IsFalse(speech.Overlaps(Bounds((RectTransform)hud.status.transform.parent)),"대사/고정 시간 HUD 겹침 금지");
        if(view.receiptButton.gameObject.activeInHierarchy)Assert.IsFalse(speech.Overlaps(Bounds((RectTransform)view.receiptButton.transform)),"대사/영수증 겹침 금지");
        if(view.minimapHud!=null && view.minimapHud.gameObject.activeInHierarchy)Assert.IsFalse(speech.Overlaps(Bounds(view.minimapHud)),"대사/미니맵 겹침 금지");
        Assert.LessOrEqual(view.speechText.preferredHeight,view.speechText.rectTransform.rect.height+.5f,"긴 대사 전체 줄바꿈 공간 확보");
    }
    static IEnumerator PressF(Keyboard keyboard,MonoBehaviour controller)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));InputSystem.Update();controller.SendMessage("Update");yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
    }
    [UnityTest] public IEnumerator TutorialDoorPromptUsesNormalSpriteAndExactFConditions()
    {
        yield return new EnterPlayMode();yield return Tutorial();yield return new ExitPlayMode();
    }
    static IEnumerator Tutorial()
    {
        yield return Load("Tutorial_delivery");var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var v=c.view;
        c.playerMovement.enabled=false;c.playerBody.simulated=false;
        var previous=InputSystem.settings;var input=Object.Instantiate(previous);
        input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        input.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings=input;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        try {
            Assert.AreEqual(.75f,c.doorRadius,.001);TestContext.WriteLine("Tutorial player bounds="+c.player.GetComponent<DeliveryCharacterPresentation>().display.bounds.size);
            c.player.position=c.doorstep.position+Vector3.right*(c.doorRadius+.05f);yield return null;
            Assert.IsFalse(c.CanStartInteraction);Assert.IsFalse(v.prompt.activeSelf);yield return PressF(keyboard,c);Assert.IsFalse(v.actionArea.activeSelf);
            c.player.position=c.doorstep.position+Vector3.right*(c.doorRadius-.05f);yield return null;
            Assert.IsTrue(c.CanStartInteraction);Assert.IsTrue(v.prompt.activeSelf);Assert.IsFalse(c.npcRenderer.enabled);
            Assert.IsTrue(v.prompt.GetComponent<Image>().enabled,"F 안내 이미지가 실제 렌더링되어야 함");
            var sprite=v.prompt.GetComponent<Image>().sprite;Assert.AreEqual("normal",sprite.name);
            Assert.AreEqual(v.assetPack.prompt.normal,sprite);Assert.Less(sprite.rect.height,sprite.texture.height/2f);
            foreach(Transform child in v.prompt.transform)Assert.IsFalse(child.gameObject.activeSelf,"중복 일반 안내 숨김");
            Capture(v,"TutorialNearDoor",1280,900);
            yield return PressF(keyboard,c);Assert.IsTrue(v.actionArea.activeSelf);Assert.IsFalse(v.prompt.activeSelf);c.Close();yield return null;
            c.OpenTravelReceipt();yield return null;Assert.IsFalse(c.CanStartInteraction);Assert.IsFalse(v.prompt.activeSelf);
            yield return PressF(keyboard,c);Assert.IsFalse(v.actionArea.activeSelf);v.CloseReceipts();yield return null;
            yield return PressF(keyboard,c);Assert.IsTrue(c.ExecuteCall(DeliveryAction.Knock));yield return null;
            Assert.IsFalse(c.CanStartInteraction);Assert.IsFalse(v.prompt.activeSelf);yield return PressF(keyboard,c);Assert.IsFalse(v.actionArea.activeSelf);
            yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
            Assert.IsTrue(v.actionArea.activeSelf,"Deliver는 노크가 끝나면 직접 전달 메뉴를 유지한다.");
            c.Close();Assert.AreEqual(DeliveryAction.Knock,c.PerformedActions(c.data.order.orderId));
            c.player.position=c.customer.position+Vector3.left*(c.interactionRadius*.8f);yield return null;
            Assert.IsFalse(c.CanStartInteraction,"NPC에 가까워도 기존 문 반경 밖이면 재진입 불가");Assert.IsFalse(v.prompt.activeSelf);
            c.player.position=c.doorstep.position;yield return null;
            Assert.IsTrue(c.CanStartInteraction,"Deliver의 근접 배달은 고객 등장 뒤에도 현관에서 진입");Assert.IsTrue(v.prompt.activeSelf);
            Assert.AreSame(c.doorstep,c.InteractionTarget);
            yield return PressF(keyboard,c);Assert.IsTrue(v.actionArea.activeSelf);
            c.ChooseDelivery(DeliveryAction.Hand);c.SelectBag("봉투-03");yield return null;
            Capture(v,"BagContents",1920,1080);Capture(v,"BagContentsSmall",960,540);
            Assert.AreEqual("봉투 3 · 음식 3개",v.contentsTitle.text);
            Assert.AreEqual("봉투 3",v.slots[2].label.text);
            c.OpenConfirmation();yield return null;
            Assert.IsFalse(v.prompt.activeSelf);StringAssert.Contains("제로 콜라 캔 ×1",v.confirmationBag.text);
            Assert.AreEqual(-44,((RectTransform)v.resultScroll.transform).anchoredPosition.y,.01);
            Assert.AreEqual(TextAnchor.UpperLeft,v.confirmationBag.alignment);
            Capture(v,"ConfirmationRaised",1280,900,()=>Assert.LessOrEqual(v.confirmationBag.preferredHeight,v.resultScroll.content.rect.height));
            c.Confirm();yield return Until(()=>!string.IsNullOrEmpty(c.firstPerson.notice.text));Assert.IsFalse(c.LastResult.Success);
            Assert.IsTrue(c.firstPerson.IsOpen);foreach(var reason in c.LastResult.Reasons)StringAssert.Contains(reason,c.firstPerson.notice.text);
            Capture(v,"TutorialFailureSpeech",1280,900);
            yield return Until(()=>c.ReactionFinished);Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsFalse(c.playerMovement.enabled,"진입 전 비활성 이동 상태를 보존");
        } finally {InputSystem.RemoveDevice(keyboard);InputSystem.settings=previous;Object.Destroy(input);}
    }

    [UnityTest] public IEnumerator Stage1SuccessFailureSpeechAvoidsFixedHudAndClockKeepsRunning()
    {
        yield return new EnterPlayMode();yield return Apartment();yield return new ExitPlayMode();
    }
    static IEnumerator Apartment()
    {
        yield return Load("Stage1_Delivery");var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;var f=Flow.Instance;
        var v=c.view;c.playerMovement.enabled=false;c.playerBody.simulated=false;
        Assert.IsNotNull(c.firstPerson,"Stage1 저장 씬의 1인칭 현관 연결");
        Assert.AreSame(c.firstPerson,v.firstPerson);
        Assert.IsFalse(c.selectedReceiptLabel.gameObject.activeSelf,"호수 안내 배너는 숨긴다");
        var banner=v.transform.Find("선택 주문 배경");
        Assert.IsTrue(banner==null || !banner.gameObject.activeSelf);
        c.OpenTravelReceipt();c.SelectReceipt(1);
        StringAssert.Contains(run.Batch.Rooms[1]+"호",c.receiptLabels[1].text);
        Assert.IsFalse(c.selectedReceiptLabel.gameObject.activeSelf,"영수증 선택으로 배너를 복원하지 않는다");
        v.CloseReceipts();c.OpenTravelReceipt();c.SelectReceipt(0);v.CloseReceipts();
        Assert.AreEqual(.75f,c.doorInteractionRadius,.001);TestContext.WriteLine("Apartment player bounds="+c.player.GetComponent<DeliveryCharacterPresentation>().display.bounds.size);
        c.player.position=c.doors[run.Batch.Rooms[0]-101].position+Vector3.right*(c.doorInteractionRadius+.05f);yield return null;
        Assert.IsFalse(c.CanStartInteraction);Assert.IsFalse(v.prompt.activeSelf);c.OpenInteraction();Assert.IsFalse(v.actionArea.activeSelf);
        c.player.position=c.doors[run.Batch.Rooms[0]-101].position;yield return null;Assert.IsTrue(c.CanStartInteraction);Assert.IsTrue(v.prompt.activeSelf);
        run.hud.OpenOrders();yield return null;Assert.IsFalse(v.prompt.activeSelf);c.OpenInteraction();Assert.IsFalse(v.actionArea.activeSelf);run.hud.CloseOrders();
        f.SetPaused(true);yield return null;Assert.IsFalse(v.prompt.activeSelf);Assert.IsFalse(c.CanStartInteraction);f.SetPaused(false);
        int loading=f.BeginLoading();yield return null;Assert.IsFalse(v.prompt.activeSelf);f.EndLoading(loading);
        for(int index=0;index<2;index++) {
            c.OpenTravelReceipt();c.SelectReceipt(index);v.CloseReceipts();
            var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[index]);
            c.player.position=c.doors[run.Batch.Rooms[index]-101].position;yield return null;c.OpenInteraction();
            yield return null;
            Assert.IsTrue(c.firstPerson.IsOpen);
            var requests=run.hud.ordersPanel.transform.Find("OrderViewport/Details");
            Assert.IsTrue(run.hud.ordersPanel.activeSelf);
            Assert.IsNotNull(requests.Find("DeliveryHeading"));Assert.IsNull(requests.Find("CookingHeading"));
            Assert.IsTrue(requests.GetComponentsInChildren<Text>().Any(t=>t.name.StartsWith("DeliveryRule_")),"1번 배달 조건은 읽을 수 있다.");
            StringAssert.Contains(order.destinationId,requests.Find("Destination").GetComponent<Text>().text);
            Capture(v,"Stage1EntranceSummary"+index,1280,720,()=>Assert.IsFalse(Bounds((RectTransform)run.hud.ordersPanel.transform).Overlaps(Bounds(run.hud.TimerRect))));
            bool success=index==0;
            if(success && (order.required&DeliveryAction.Hand)!=0) {
                Assert.IsTrue(c.ActivateInteractionSlot((order.required&DeliveryAction.Bell)!=0?2:1));yield return null;
                Assert.IsFalse(v.prompt.activeSelf);Assert.IsFalse(c.CanStartInteraction);
                yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);c.OpenInteraction();c.ChooseDelivery(DeliveryAction.Hand);
            } else c.ChooseDelivery(DeliveryAction.Door);
            string id="layout-"+index;Assert.IsTrue(run.TryReceiveCookedBag(new Bag {id=id,contents=success?order.expected:new Meal()},run.AttemptToken));
            c.SelectBag(id);c.OpenConfirmation();c.Confirm();Assert.AreEqual(success,c.LastResult.Success);
            yield return Until(()=>c.ReactionFinished);yield return null;
            Assert.IsTrue(v.resultDetails.gameObject.activeSelf);
            Assert.AreEqual("상세 보기",v.resultDetails.GetComponentInChildren<Text>().text);
            Capture(v,success?"Stage1ResultSummarySuccess":"Stage1ResultSummaryFailure",1280,720);
            var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            v.resultDetails.OnPointerEnter(pointer);v.resultDetails.OnPointerDown(pointer);
            Assert.AreSame(v.art.button,v.resultDetails.image.overrideSprite);
            v.resultDetails.OnPointerUp(pointer);v.resultDetails.onClick.Invoke();
            Assert.AreEqual("요약 보기",v.resultDetails.GetComponentInChildren<Text>().text);
            foreach(var reason in c.LastResult.FoodReasons)StringAssert.Contains(reason.Replace("음식 · ","").Replace(": "," ").Replace("부족합니다.","부족").Replace("추가되어 있습니다.","추가"),v.body.text);
            Capture(v,success?"Stage1ResultDetailsSuccess":"Stage1ResultDetailsFailure",1280,720);
            v.resultDetails.onClick.Invoke();v.resultDetails.OnPointerExit(pointer);
            var fixedPosition=((RectTransform)run.hud.status.transform.parent).anchoredPosition;
            Capture(v,success?"Stage1SuccessSpeech":"Stage1FailureSpeech",1280,900,()=>ValidateSpeech(v));
            string response=v.speechText.text;
            v.ShowCustomerResponse(string.Join("\n",Enumerable.Repeat(response,5)));
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(720,1280)})
                Capture(v,(success?"SuccessLong":"FailureLong")+size.x+"x"+size.y,size.x,size.y,()=>ValidateSpeech(v));
            Canvas.ForceUpdateCanvases();run.hud.RefreshResponsiveLayout();Canvas.ForceUpdateCanvases();v.SendMessage("LateUpdate");
            Assert.AreEqual(fixedPosition,((RectTransform)run.hud.status.transform.parent).anchoredPosition,"대사 길이에 따라 타이머 위치를 옮기지 않음");
            double time=f.Session.RemainingSeconds;yield return new WaitForSecondsRealtime(.2f);
            Assert.Less(f.Session.RemainingSeconds,time,"NPC 대사 중 A 시간 진행 유지");
            c.AcknowledgeResult();yield return null;
            c.player.position=c.doors[run.Batch.Rooms[index]-101].position;yield return null;
            Assert.IsTrue(c.CanStartInteraction,"Deliver의 현관 진입 조건을 유지한다.");
            c.OpenInteraction();Assert.IsTrue(v.actionArea.activeSelf);c.Close();
            c.player.position=c.doors[run.Batch.Rooms[2]-101].position;yield return null;c.OpenInteraction();
            Assert.IsTrue(v.actionButtons[0].gameObject.activeSelf);Assert.IsTrue(v.actionButtons[1].gameObject.activeSelf);Assert.IsTrue(v.actionButtons[2].gameObject.activeSelf);
            c.Close();
        }
        f.Session.AdvanceTime(200);yield return null;
        Capture(v,"StageResult",1920,1080);Capture(v,"StageResultSmall",960,540);
    }
}
