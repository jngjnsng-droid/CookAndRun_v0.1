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
    static bool GuideContains(string text)
    {
        var guide = DeliveryUiLayout.GuideCard;
        return DeliveryUiLayout.Visible(guide) && guide.GetComponentsInChildren<Text>().Any(t => t.text.Contains(text));
    }
    static void Capture(string name, int width=1280, int height=720)
    {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/TutorialDeliveryGuideValidation/"+name+".png",width,height});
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
        var guideCard = DeliveryUiLayout.GuideCard;
        var guideFrame = guideCard.Find("InstructionPanel/CasualFrame").GetComponent<Graphic>();
        var dialogueFrame = guideCard.parent.Find("KitchenDialogueCard/CasualFrame").GetComponent<Graphic>();
        Color cookingGuideColor = guideFrame.color, cookingDialogueColor = dialogueFrame.color;
        var dialogueBounds = ((RectTransform)dialogueFrame.transform.parent).anchorMax -
            ((RectTransform)dialogueFrame.transform.parent).anchorMin;
        var run=Stage1Run.Instance;Assert.IsTrue(run.IsTutorial);
        run.hud.CloseOrders();
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id="guide-test-bag", contents=order.expected },run.AttemptToken));
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id="guide-other-bag", contents=new Meal {
            foods={new Amount("zero-cola","제로 콜라")}
        } },run.AttemptToken));
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
        yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);
        yield return null;yield return null;
        var controller=Object.FindFirstObjectByType<TutorialDeliveryController>();
        var panel=run.hud.ordersPanel;Assert.IsFalse(panel.activeSelf);
        controller.playerBody.simulated=false;
        var previous=InputSystem.settings;var settings=Object.Instantiate(previous);
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings=settings;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        try {
            yield return TutorialTestActions.AcceptChefLine("어디로 가야 했더라?");
            yield return Until(()=>GuideContains("주문 요청사항을 클릭하거나"));
            Assert.IsTrue(guideFrame.gameObject.activeSelf);
            Assert.IsTrue(dialogueFrame.gameObject.activeSelf);
            Assert.AreEqual(cookingGuideColor,guideFrame.color);
            Assert.AreEqual(cookingDialogueColor,dialogueFrame.color);
            yield return Press(keyboard,Key.R);
            Assert.IsTrue(panel.activeSelf);
            Assert.IsTrue(GuideContains("배달지: 튜토리얼 주택"));
            Assert.IsTrue(GuideContains("주문창을 닫으세요"));
            var guideCanvas = (RectTransform)guideCard.parent;
            Assert.IsFalse(DeliveryUiLayout.Bounds(guideCard,guideCanvas).Overlaps(DeliveryUiLayout.Bounds((RectTransform)panel.transform,guideCanvas)));
            Capture("Destination");
            yield return Press(keyboard,Key.R);
            Assert.IsFalse(panel.activeSelf);
            yield return TutorialTestActions.AcceptChefLine("튜토리얼 주택이구나?");
            yield return Until(()=>GuideContains("화살표를 따라 이동하세요"));
            controller.player.position=controller.doorstep.position;
            yield return Until(()=>GuideContains("F 키를 눌러"));
            Assert.IsTrue(controller.CanStartInteraction);
            yield return Press(keyboard,Key.F);
            Assert.IsTrue(controller.GuidedDoorDialoguePending);
            Assert.IsFalse(controller.firstPerson.IsOpen,"첫 F 입력은 도착 대사를 먼저 띄운다.");
            yield return TutorialTestActions.AcceptChefLine("벨 금지… 문 앞에 놓기… 오케이!");
            yield return Until(()=>panel.activeInHierarchy);AssertOrder(run,controller,panel);
            yield return Press(keyboard,Key.R);Assert.IsFalse(panel.activeSelf);Assert.IsTrue(controller.firstPerson.IsOpen);
            yield return Press(keyboard,Key.R);AssertOrder(run,controller,panel);
            // 주문서를 접은 뒤 취소해도 다음 F 진입은 다시 현재 주문을 펼친다.
            yield return Press(keyboard,Key.R);Assert.IsFalse(panel.activeSelf);
            controller.view.menuClose.onClick.Invoke();yield return null;yield return null;
            Assert.IsFalse(controller.firstPerson.IsOpen);Assert.IsTrue(controller.playerMovement.enabled);
            yield return Press(keyboard,Key.F);AssertOrder(run,controller,panel);
            int bags=controller.RemainingBags;
            Assert.IsTrue(controller.ActivateInteractionSlot(3),"주문서를 보면서 기존 문 앞 배달 선택 유지");
            Assert.IsTrue(controller.view.bagArea.activeInHierarchy);Assert.AreEqual(bags,controller.RemainingBags);
            Assert.IsNull(controller.LastResult);
            Assert.AreEqual("guide-test-bag", controller.SelectedBagId);
            Assert.IsTrue(controller.view.slots[0].selectedCheck.enabled);
            Assert.AreEqual("봉투 1", controller.view.contentsTitle.text);
            yield return Press(keyboard, Key.RightArrow);
            Assert.AreEqual("guide-other-bag", controller.SelectedBagId);
            Assert.AreEqual("봉투 2", controller.view.contentsTitle.text);
            Assert.IsTrue(controller.view.slots[1].selection.enabled);
            Assert.IsTrue(controller.view.slots[1].selectedCheck.enabled);
            Assert.IsNull(controller.view.slots[1].transform.Find("DeliveryKeyboardFocus"));
            yield return Press(keyboard, Key.LeftArrow);
            Assert.AreEqual("guide-test-bag", controller.SelectedBagId);
            Assert.IsFalse(controller.view.slots[1].selection.enabled);
            Assert.IsFalse(controller.view.slots[1].selectedCheck.enabled);
            Assert.IsTrue(controller.view.slots[0].selectedCheck.enabled);
            Assert.AreEqual("봉투 1",controller.view.contentsTitle.text);
            Assert.AreEqual(bags,controller.RemainingBags);
            var deliveryCanvas = (RectTransform)controller.view.transform;
            var bagBounds = DeliveryUiLayout.Bounds((RectTransform)controller.view.window.transform,deliveryCanvas);
            var contentsBounds = DeliveryUiLayout.Bounds((RectTransform)controller.view.tooltip.transform,deliveryCanvas);
            var requestsBounds = DeliveryUiLayout.Bounds((RectTransform)panel.transform,deliveryCanvas);
            float referenceFit = Mathf.Min(deliveryCanvas.rect.width/1280f,deliveryCanvas.rect.height/720f);
            Assert.Greater(bagBounds.height,216*referenceFit);
            Assert.Less(bagBounds.yMax,requestsBounds.yMin);
            Assert.That(bagBounds.xMin-deliveryCanvas.rect.xMin,Is.EqualTo(bagBounds.yMin-deliveryCanvas.rect.yMin).Within(.5f));
            Assert.Greater(contentsBounds.xMin,bagBounds.xMax);
            Assert.Greater(contentsBounds.width,200);
            var door = controller.firstPerson.door;
            var doorRect = door.rectTransform;
            Rect pixels = controller.firstPerson.motionPack.cutscenePack.doorOpaque[controller.firstPerson.CutsceneDoorPose];
            float doorScale = doorRect.rect.width / door.sprite.rect.width;
            var doorBounds = DeliveryUiLayout.Bounds(doorRect,new Rect(doorRect.rect.min+pixels.min*doorScale,pixels.size*doorScale),deliveryCanvas);
            Assert.IsFalse(contentsBounds.Overlaps(doorBounds));
            Assert.IsFalse(requestsBounds.Overlaps(doorBounds));
            Assert.IsFalse(bagBounds.Overlaps(doorBounds));
            Assert.IsFalse(controller.view.contents.RequiresIngredientScroll, "튜토리얼 봉투 재료는 한 화면에 보인다.");
            yield return Until(()=>GuideContains("전달 확인 버튼을 클릭하거나"));
            var arrow=Object.FindObjectsByType<Image>(FindObjectsSortMode.None).First(i=>i.transform.parent==DeliveryUiLayout.GuideCard.parent && i.name.Contains("Arrow"));
            Assert.IsFalse(arrow.GetComponents<Outline>().Any(outline => outline.enabled));
            Assert.That(arrow.rectTransform.rect.width,Is.EqualTo(61).Within(1));
            Assert.IsFalse(DeliveryUiLayout.GuideCard.parent.Find("TutorialFinishOutline").gameObject.activeSelf);
            Capture("ConfirmButton");
            yield return Press(keyboard, Key.DownArrow);
            var keyboardFocus = controller.view.primary.transform.Find("DeliveryKeyboardFocus");
            Assert.IsNotNull(keyboardFocus);
            Assert.AreEqual((Color)new Color32(255, 192, 64, 255), keyboardFocus.GetComponentInChildren<Image>().color);
            yield return Press(keyboard, Key.F);
            Assert.AreEqual(4,controller.InteractionStage);
            Assert.IsFalse(DeliveryUiLayout.GuideCard.parent.Find("TutorialFinishOutline").gameObject.activeSelf);
            var confirmButtonSprite=controller.view.primary.image.sprite;
            // 1인칭 주문창이 펼쳐 있는 상태에서 확정해 자동 접기를 확인한다.
            Assert.IsTrue(panel.activeSelf);
            yield return Press(keyboard, Key.F);
            Assert.IsTrue(controller.LastResult.Success);
            yield return Until(()=>controller.IsShowingDoorstepCompletion && GameObject.Find("KitchenDialogueCard")!=null);
            var farewell=GameObject.Find("KitchenDialogueCard");
            Assert.AreEqual("맛있게 드세요!!",farewell.transform.Find("Dialogue").GetComponent<Text>().text);
            var farewellRect = (RectTransform)farewell.transform;
            Assert.AreEqual(dialogueBounds, farewellRect.anchorMax - farewellRect.anchorMin);
            Assert.IsNull(farewell.GetComponentInChildren<Button>());
            Assert.IsFalse(panel.activeSelf);
            Capture("DoorstepFarewell");
            yield return Until(()=>controller.InteractionStage==6 && controller.view.window.activeSelf);
            yield return null;
            Assert.IsFalse(panel.activeSelf);
            Assert.IsNull(GameObject.Find("KitchenDialogueCard"));
            Assert.IsTrue(run.TutorialResultAcknowledged);
            var root=(RectTransform)controller.view.transform;
            var resultBounds=DeliveryUiLayout.Bounds((RectTransform)controller.view.window.transform,root);
            Assert.That(resultBounds.xMin-root.rect.xMin,Is.EqualTo(16).Within(1));
            Assert.That(resultBounds.yMin-root.rect.yMin,Is.EqualTo(16).Within(1));
            // 결과 창은 가방·전달 확인 창과 같은 회색 두꺼운 테두리이고, 확인 버튼도 전달 확인 창과 같은 금색 버튼이다.
            Assert.AreSame(confirmButtonSprite,controller.view.primary.image.sprite);
            Assert.AreSame(controller.view.primary.image.defaultMaterial,controller.view.primary.image.material,"금색 버튼은 회색 머티리얼을 쓰지 않는다.");
            StringAssert.Contains("배달 조건 — 성공",controller.view.body.text);
            Capture("Result");
            Capture("ResultPortrait",523,807);
        } finally {InputSystem.RemoveDevice(keyboard);InputSystem.settings=previous;Object.Destroy(settings);}
    }
}
