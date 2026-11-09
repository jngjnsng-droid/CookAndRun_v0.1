using System.Collections;
using System.Reflection;
using System.Linq;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class DeliveryArtworkTests
{
    static int resumedEvents;
    static void CountResumedDelivery(DeliveryResult result) { resumedEvents++; }
    [UnityTest] public IEnumerator GraphicsStyleKeepsPhysicsAndAllAnimatedFeetGrounded()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Kitchen.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return null;
        Assert.IsEmpty(Object.FindObjectsByType<DeliveryCharacterPresentation>(FindObjectsSortMode.None),"주방에 배달 표시 보정을 추가하지 않음");
        // Cooking의 오프닝은 카메라를 의도적으로 확대하므로 종료 후 기존 구도 복원을 검증한다.
        float openingDeadline=Time.realtimeSinceStartup+25;
        while(CookAndRun.Progression.GameplayLoadingBridge.IsLoading && Time.realtimeSinceStartup<openingDeadline)yield return null;
        Assert.IsFalse(CookAndRun.Progression.GameplayLoadingBridge.IsLoading);
        var kitchenPlayer=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(b=>b.GetType().Name=="PlayerMovement");
        // Cooking 병합 후 주방 오프닝은 카메라를 일시 확대한다. 기존 연출이 로딩 잠금을 해제한 뒤 원래 시야를 검증한다.
        float kitchenReadyDeadline=Time.realtimeSinceStartup+30;
        while(CookAndRun.Progression.GameplayLoadingBridge.IsLoading && Time.realtimeSinceStartup<kitchenReadyDeadline) yield return null;
        Assert.IsFalse(CookAndRun.Progression.GameplayLoadingBridge.IsLoading,"주방 오프닝/페이드 종료");
        Assert.AreEqual(Vector3.one,kitchenPlayer.transform.localScale);Assert.AreEqual(5.1f,Camera.main.orthographicSize,.001);
        yield return new WaitForSecondsRealtime(1.2f);
        CaptureGraphicsScene("KitchenPlayReference");
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var presentation=c.player.GetComponent<DeliveryCharacterPresentation>();
        Assert.NotNull(presentation);Assert.AreEqual(new Vector3(.5585f,.6187f,1),c.player.localScale,"기존 물리 루트 배율 보존");
        Assert.That(presentation.display.transform.lossyScale.x,Is.EqualTo(presentation.display.transform.lossyScale.y).Within(.00001));
        Assert.IsTrue(c.player.GetComponent<SpriteRenderer>().forceRenderingOff);Assert.IsFalse(c.npcRenderer.enabled);
        c.playerMovement.enabled=false;c.playerBody.simulated=false;c.player.position=c.doorstep.position+Vector3.left*(c.doorRadius*.5f);
        OpenDialogue(c);Assert.IsTrue(c.ExecuteCall(DeliveryAction.Knock));
        float deadline=Time.realtimeSinceStartup+6;
        while(c.CustomerState!=DeliveryCustomerState.Available&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);
        c.player.position=c.doorstep.position+Vector3.right*(c.doorRadius*.8f);
        foreach(var item in new[]{presentation,c.customer.GetComponent<DeliveryCharacterPresentation>()}) {
            Assert.NotNull(item);var animator=item.GetComponent<Animator>();animator.enabled=false;
            var frames=animator.runtimeAnimatorController.animationClips.SelectMany(clip=>AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .SelectMany(binding=>AnimationUtility.GetObjectReferenceCurve(clip,binding)).Select(key=>key.value).OfType<Sprite>());
            if(item.source==c.npcRenderer)frames=frames.Concat(c.happyFrames).Concat(c.angryFrames);
            float initialFoot=float.NaN;var original=item.source.sprite;
            foreach(var sprite in frames.Distinct()) {
                Assert.NotNull(sprite);item.source.sprite=sprite;item.RefreshPresentation();
                Assert.AreEqual(sprite,item.display.sprite);Assert.AreEqual(item.source.sortingOrder,item.display.sortingOrder);
                float foot=VisibleFoot(item.display);if(float.IsNaN(initialFoot))initialFoot=foot;
                Assert.That(Mathf.Abs(foot-initialFoot),Is.LessThan(.035f),"발 접지 흔들림: "+sprite.name);
                item.source.flipX=true;item.RefreshPresentation();Assert.IsTrue(item.display.flipX);item.source.flipX=false;
            }
            item.source.sprite=original;item.RefreshPresentation();animator.enabled=true;
        }
        yield return new WaitForSecondsRealtime(.6f);OpenDialogue(c);CaptureGraphicsScene("DeliveryPlayAligned");
        c.player.position+=Vector3.left*30;yield return null;Assert.IsFalse(c.view.actionArea.activeSelf,"표시만 바꾸어도 기존 범위 이탈 동작 유지");
        yield return new ExitPlayMode();
    }
    static void CaptureGraphicsScene(string name)
    {
        var audit=System.Type.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit, CookAndRun.Delivery.Editor",true);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/GraphicsStyle/"+name+".png",1280,900});
    }
    [UnityTest] public IEnumerator RemovedReceiptsPreserveContentsAndInterruptedPresentation()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>(); var v=c.view;
        c.playerMovement.enabled=false; c.playerBody.simulated=false;
        c.player.position=c.doorstep.position+Vector3.left*(c.doorRadius*.5f);
        OpenDialogue(c);
        foreach(var size in new[]{new Vector2Int(1280,900),new Vector2Int(1920,1080),new Vector2Int(720,1280)}) CaptureMenuEdges(v,size);
        c.OpenTravelReceipt();
        Assert.IsTrue(v.actionArea.activeSelf);Assert.IsFalse(v.IsReceiptOpen);
        Assert.IsFalse(v.receiptButton.gameObject.activeSelf);
        c.ChooseDelivery(DeliveryAction.Door); c.SelectBag("봉투-03");
        c.OpenTravelReceipt(); Assert.IsTrue(v.window.activeSelf);Assert.IsFalse(v.IsReceiptOpen);
        Assert.IsNull(c.LastResult); Assert.AreEqual(5,c.RemainingBags);
        c.OpenConfirmation(); StringAssert.DoesNotContain("봉투-03",v.body.text);StringAssert.Contains("제로 콜라 캔 ×1",v.confirmationBag.text);
        c.OpenBag();
        c.SelectBag("봉투-03");
        string pinned=v.tooltipText.text;
        v.ScheduleTooltipHide();yield return new WaitForSecondsRealtime(.2f);Assert.IsTrue(v.tooltip.activeSelf,"선택한 봉투 내용물 유지");
        v.ShowTooltip(c.data.practiceBags[0]);Assert.AreEqual(pinned,v.tooltipText.text,"다른 봉투 hover로 선택이 바뀌지 않음");
        c.SelectBag("봉투-01");StringAssert.StartsWith("봉투 ",v.tooltipText.text);StringAssert.DoesNotContain("봉투-01",v.tooltipText.text);
        c.SelectBag("봉투-03");
        v.contents.InspectFood("zero-cola");Assert.AreEqual("zero-cola",v.contents.HoveredFoodId);Assert.AreEqual("햄버거 1",v.contents.burgerLabel.text);
        v.contents.InspectFood("burger");StringAssert.StartsWith("햄버거",v.contents.burgerLabel.text);
        // 실제 중복 수량, 빈 표시명, 아이콘 없는 재료, 개별 버거와 페이지/스크롤을 검증한다.
        var meal=new Meal(); meal.foods.Add(new Amount("burger","햄버거",2));
        meal.burgers.Add(new Burger()); meal.burgers.Add(new Burger());
        meal.burgers[0].ingredients.Add(new Amount("unknown","",2));
        meal.burgers[0].ingredients.Add(new Amount("unknown","",3));
        meal.burgers[1].ingredients.Add(new Amount("unknown","",1));
        v.ShowTooltip(new Bag {id="봉투-03",contents=meal});
        var list=v.contents;list.Show(meal,true);
        Assert.IsTrue(list.rows.Any(r=>r.root.activeSelf && r.label.text=="unknown" && r.quantity.text=="×5" && !r.icon.enabled));
        Assert.IsFalse(list.burgerNext.gameObject.activeSelf,"전체 버거 재료를 한 번에 표시한다");
        Assert.IsTrue(list.rows.Any(r=>r.root.activeSelf && r.label.text=="unknown" && r.quantity.text=="×1"));
        Assert.IsFalse(list.burgerPrevious.gameObject.activeSelf);
        for(int i=0;i<25;i++) meal.burgers[0].ingredients.Add(new Amount("extra-"+i,"재료 "+i));
        v.ShowTooltip(new Bag {id="봉투-03",contents=meal});
        list.Show(meal,true);Canvas.ForceUpdateCanvases();
        Assert.IsFalse(list.next.gameObject.activeSelf);Assert.IsFalse(list.previous.gameObject.activeSelf);
        Assert.IsTrue(list.rows.Any(r=>r.root.activeSelf && r.label.text=="재료 24"));
        Assert.Greater(list.content.rect.height,list.scroll.viewport.rect.height,"많은 재료는 스크롤로 확인한다");
        v.ScheduleTooltipHide(); v.KeepTooltip(); yield return new WaitForSecondsRealtime(.2f); Assert.IsTrue(v.tooltip.activeSelf);
        list.Scroll(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) {scrollDelta=Vector2.down});
        c.TryRemoveBag("봉투-03"); yield return null;
        Assert.IsFalse(v.tooltip.activeSelf); Assert.IsFalse(v.selectedBagIcon.gameObject.activeSelf);
        c.Close();
        // 등장 중 루트 비활성화 후 호출 기록과 등장 진행을 복구한다.
        OpenDialogue(c); Assert.IsTrue(c.ExecuteCall(DeliveryAction.Knock));
        c.gameObject.SetActive(false); c.gameObject.SetActive(true);
        float deadline=Time.realtimeSinceStartup+6;
        while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<deadline) yield return null;
        Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);
        Assert.AreEqual(DeliveryAction.Knock,c.PerformedActions(c.data.order.orderId));
        c.player.position=c.doorstep.position+Vector3.right*(c.doorRadius*.8f);
        OpenDialogue(c); c.ChooseDelivery(DeliveryAction.Hand); c.SelectBag("봉투-01"); c.OpenConfirmation();
        resumedEvents=0; c.DeliveryCompleted+=CountResumedDelivery;
        c.Confirm();
        // 전달 이동 중 및 월드 반응 중 각각 중단해도 Animator/결과 버튼이 복구된다.
        c.gameObject.SetActive(false); Assert.IsTrue(c.npcAnimator.enabled); c.gameObject.SetActive(true);
        deadline=Time.realtimeSinceStartup+6;
        while(v.handoffIcon.gameObject.activeSelf && Time.realtimeSinceStartup<deadline) yield return null;
        Assert.IsTrue(c.npcAnimator.enabled);Assert.IsTrue(c.firstPerson.IsOpen,"월드 Animator를 바꾸지 않고 현관에서 반응");
        c.gameObject.SetActive(false); Assert.IsTrue(c.npcAnimator.enabled); c.gameObject.SetActive(true);
        deadline=Time.realtimeSinceStartup+8;
        while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline) yield return null;
        Assert.IsTrue(c.ReactionFinished); Assert.IsTrue(c.npcAnimator.enabled); Assert.IsTrue(v.primary.interactable);
        Assert.AreEqual(1,resumedEvents); Assert.AreEqual(3,c.RemainingBags);
        c.Confirm(); Assert.AreEqual(1,resumedEvents); c.AcknowledgeResult();
        Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsFalse(c.firstPerson.returnButton.gameObject.activeSelf);Assert.IsTrue(v.primary.gameObject.activeInHierarchy);
        Assert.AreEqual("튜토리얼 다시 하기",v.primaryLabel.text);
        yield return new ExitPlayMode();
    }
    static void CaptureMenuEdges(TutorialDeliveryView v, Vector2Int size)
    {
        var camera=Camera.main; var position=camera.transform.position;
        try {
            foreach(int side in new[]{-1,1}) {
                var player=Object.FindFirstObjectByType<TutorialDeliveryController>().player;
                camera.transform.position=new Vector3(player.position.x-side*.35f*2*camera.orthographicSize*size.x/size.y,position.y,position.z);
                DeliveryPlayTests.Capture(v,"DoorMenu"+size.x+"Edge"+side,size.x,size.y,()=> {
                    var corners=new Vector3[4]; ((RectTransform)v.actionArea.transform).GetWorldCorners(corners);
                    for(int i=0;i<corners.Length;i++) corners[i]=RectTransformUtility.WorldToScreenPoint(camera,corners[i]);
                    foreach(var corner in corners) { Assert.That(corner.x,Is.InRange(0,size.x)); Assert.That(corner.y,Is.InRange(0,size.y)); }
                    var map=Object.FindFirstObjectByType<DeliveryMinimap>(); var mc=new Vector3[4];map.panel.GetWorldCorners(mc);
                    for(int i=0;i<mc.Length;i++) mc[i]=RectTransformUtility.WorldToScreenPoint(camera,mc[i]);
                    Assert.IsFalse(Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y).Overlaps(Rect.MinMaxRect(mc[0].x,mc[0].y,mc[2].x,mc[2].y)),"메뉴/미니맵 겹침");
                });
            }
        } finally { camera.transform.position=position; }
    }
    [Test] public void ImportedArtworkAndSceneReferencesAreComplete()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        try
        {
            var c = Object.FindFirstObjectByType<TutorialDeliveryController>(); var v = c.view;
            Assert.AreEqual(12, v.art.foods.Length); Assert.AreEqual(4, v.art.actions.Length);
            Assert.NotNull(v.receipt); Assert.NotNull(v.receipt.blur.blurMaterial); Assert.IsFalse(v.receipt.blur.requestCamera.enabled);
            Assert.AreEqual(4, c.happyFrames.Length); Assert.AreEqual(4, c.angryFrames.Length);
            Assert.IsTrue(c.happyFrames.Concat(c.angryFrames).All(s => s != null));
            foreach (var slot in v.slots) { Assert.AreEqual(v.art.Food("bag"), slot.icon.sprite); Assert.AreEqual(v.art.selection, slot.selection.sprite); }
            Assert.IsTrue(v.tooltip.GetComponent<Image>().raycastTarget, "고정 패널은 탭/스크롤 입력을 받는다");
            Assert.NotNull(c.interactionAnchor); Assert.NotNull(v.contents.burgerNext);
            Assert.That(AssetDatabase.GetAssetPath(v.art.bag), Does.StartWith("Assets/Sprites/Common/Delivery/"));
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/Cafe24Ssurround-v2.0.ttf"),v.title.font,"저장된 제공 글꼴을 사용해야 함");
            Assert.AreEqual(v.assetPack.receiptPanel, v.receiptImage.sprite); Assert.AreEqual(v.assetPack.bag, v.bagImage.sprite);
            Assert.AreEqual(9,AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Common/Delivery/Interaction/interaction_action_buttons.png").OfType<Sprite>().Count());
            Assert.AreEqual(2172,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Common/Delivery/Interaction/interaction_action_buttons.png").width,"버튼 원본 해상도 유지");
            Assert.AreEqual(6,AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Common/Delivery/Interaction/interaction_keycaps_check.png").OfType<Sprite>().Count());
            foreach(var button in v.actionButtons) {
                Assert.AreEqual(Selectable.Transition.SpriteSwap,button.transition);Assert.NotNull(button.spriteState.highlightedSprite);Assert.NotNull(button.spriteState.pressedSprite);
                Assert.AreEqual(new Vector2(51,51),((RectTransform)button.transform.Find("ActionIcon")).sizeDelta);
                Assert.IsFalse(button.transform.Find("ActionIcon").GetComponent<Image>().raycastTarget);
                Assert.NotNull(button.transform.Find("NumberKeycap").GetComponent<Image>().sprite);
            }
            Assert.IsTrue(v.actionSelections.All(image=>!image.gameObject.activeSelf));Assert.NotNull(v.receiptOrderBadge);Assert.NotNull(v.minimapHud);
            foreach (var sprite in v.art.foods)
                foreach (var other in v.art.foods.Where(s => s != sprite && s.texture == sprite.texture)) Assert.IsFalse(sprite.rect.Overlaps(other.rect), sprite.name + "/" + other.name);
        }
        finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    }
    [UnityTest] public IEnumerator RequestsVisibleFromStartAndActualReactions()
    {
        yield return new EnterPlayMode();
        for(int attempt=0;attempt<2;attempt++)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null;
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>(); var v=c.view;
            // 직접 전달 성공 표시는 런타임 복제 데이터로 검증한다. 저장된 기획 에셋은 바꾸지 않는다.
            if(attempt==0) {
                c.data=Object.Instantiate(c.data);
                c.data.order.required=DeliveryAction.Hand;
                c.data.order.requestText="양파 없이 만들어주세요. 벨은 누르지 말고 노크 후 직접 전달해주세요.";
                // 성공 연출 검사는 현재 주문의 실제 레시피로 만든 봉투를 사용한다.
                c.data.practiceBags[2].contents=c.data.order.expected;
                var fixtureSession=new DeliverySession();fixtureSession.AddOrder(c.data.order);
                foreach(var bag in c.data.practiceBags)fixtureSession.AddBag(bag);
                typeof(TutorialDeliveryController).GetField("session",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(c,fixtureSession);
            }
            string originalRequest=c.data.order.requestText;
            Assert.AreEqual(DeliveryCustomerState.Inside,c.CustomerState); Assert.IsFalse(c.npcRenderer.enabled);
            v.receiptButton.onClick.Invoke();v.receiptEntry.onClick.Invoke();yield return null;
            Assert.IsFalse(v.IsReceiptOpen);Assert.IsFalse(v.receiptButton.gameObject.activeSelf);
            Assert.IsTrue(c.CanReadRequests);Assert.IsTrue(c.playerMovement.enabled);
            Time.timeScale=0;yield return null;Assert.IsFalse(v.IsReceiptOpen);Time.timeScale=1;
            c.playerBody.simulated=false;
            c.player.position=c.doorstep.position+Vector3.left*(c.doorRadius*.5f); Physics2D.SyncTransforms(); yield return null;
            OpenDialogue(c); Assert.IsTrue(v.actionArea.activeSelf); Assert.IsFalse(v.window.activeSelf);
            yield return new WaitForSecondsRealtime(.6f);
            DeliveryPlayTests.Capture(v,"DoorInsideMenu");
            if(attempt==0) CaptureInteractionStates(v);
            var call=attempt==0?DeliveryAction.Knock:DeliveryAction.Bell;
            Assert.IsTrue(c.ExecuteCall(call)); Assert.IsFalse(c.ExecuteCall(call));
            Assert.AreEqual(call,c.PerformedActions(c.data.order.orderId));
            c.Close(); Assert.AreEqual(call,c.PerformedActions(c.data.order.orderId));
            Assert.AreEqual(DeliveryAction.None,c.PerformedActions("other-order"));
            float deadline=Time.realtimeSinceStartup+5;
            while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState); Assert.IsFalse(c.npcRenderer.enabled,"고객은 근접 1인칭 안에서만 표시");Assert.IsTrue(c.firstPerson.npc.gameObject.activeSelf);
            Assert.IsTrue(c.CanReadRequests,"등장 여부와 무관하게 공개");
            Assert.IsFalse(c.ExecuteCall(call),"재호출 거부");
            c.player.position=c.doorstep.position+Vector3.right*(c.doorRadius*.8f); Physics2D.SyncTransforms(); yield return null;
            OpenDialogue(c); Assert.IsTrue(c.CanReadRequests); Assert.IsNull(v.actionArea.transform.Find("TalkToCustomer"));
            Assert.IsFalse(v.actionButtons[3].transform.Find("NumberKeycap").gameObject.activeSelf);
            Assert.IsFalse(v.actionButtons[2].transform.Find("NumberKeycap").gameObject.activeSelf);
            v.receiptButton.onClick.Invoke(); v.receiptEntry.onClick.Invoke(); yield return null;
            Assert.IsFalse(v.IsReceiptOpen);Assert.AreEqual(originalRequest,c.data.order.requestText);
            DeliveryPlayTests.Capture(v,"RequestsVisibleAfterCustomerAppears");
            c.player.position+=Vector3.left*20; Physics2D.SyncTransforms(); yield return null;
            Assert.IsTrue(c.CanReadRequests); Assert.IsFalse(v.IsReceiptOpen);
            Assert.IsFalse(v.receipt.blur.output.gameObject.activeSelf);
            c.player.position=c.doorstep.position+Vector3.right*(c.doorRadius*.8f); Physics2D.SyncTransforms(); yield return null;
            OpenDialogue(c); c.OpenTravelReceipt(); v.receiptEntry.onClick.Invoke(); yield return null;
            c.Close(); Assert.IsTrue(c.CanReadRequests);
            OpenDialogue(c);
            // 테스트의 순간 이동 뒤 기존 추적 카메라가 안정된 화면을 기록한다.
            yield return new WaitForSecondsRealtime(.3f);
            DeliveryPlayTests.Capture(v,"CustomerOutsideMenu");
            Assert.AreEqual(c.AllowsDoorAfterCall,v.actionButtons[2].gameObject.activeSelf);
            v.actionButtons[3].onClick.Invoke();
            Assert.IsTrue(v.bagArea.activeInHierarchy,"고객 등장 뒤 직접 전달 버튼으로만 가방 열기");
            c.SelectBag(attempt==0?"봉투-03":"봉투-01");
            v.ShowTooltip(c.data.practiceBags[attempt==0?2:0]); DeliveryPlayTests.Capture(v,"ArtBagTooltip");
            var inspected=c.data.practiceBags[attempt==0?2:0];
            foreach(var ingredient in inspected.contents.burgers[0].ingredients.GroupBy(i=>i.id)) {
                string label=string.IsNullOrEmpty(ingredient.First().label)?ingredient.Key:ingredient.First().label;
                string quantity="×"+ingredient.Sum(i=>i.count);
                Assert.IsTrue(v.contents.rows.Any(r=>r.root.activeSelf && r.label.text==label && r.quantity.text==quantity),"독립 연습 봉투의 실제 재료: "+label);
            }
            c.OpenConfirmation(); Assert.AreEqual(5,c.RemainingBags);
            // 확인 취소와 봉투 변경이 실제 호출 기록을 지우지 않는다.
            c.OpenBag(); Assert.AreEqual(call,c.PerformedActions(c.data.order.orderId)); c.OpenConfirmation();
            DeliveryPlayTests.Capture(v,"ArtConfirmation");
            var position=c.customer.position; var scale=c.customer.localScale; float foot=VisibleFoot(c.npcRenderer);
            int events=0; c.DeliveryCompleted+=_=>events++;
            c.Confirm(); c.Confirm(); Assert.AreEqual(4,c.RemainingBags); Assert.AreEqual(1,events);
            Assert.AreEqual(attempt==0,c.LastResult.Success); Assert.AreEqual(call|DeliveryAction.Hand,c.LastResult.Actions);
            Assert.IsTrue(c.firstPerson.envelope.gameObject.activeSelf);Assert.IsFalse(v.handoffIcon.gameObject.activeSelf);
            yield return null; DeliveryPlayTests.Capture(v,attempt==0?"DoorBagHandoff":"HandBagHandoff");
            deadline=Time.realtimeSinceStartup+5;
            while(c.firstPerson.Phase!=DeliveryPresentationPhase.Reacting && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsTrue(c.firstPerson.EnvelopeOwnedByNpc);Assert.AreSame(c.firstPerson.npcGrip,c.firstPerson.envelope.transform.parent);
            Assert.IsFalse(c.firstPerson.envelope.gameObject.activeSelf,"v3 수령 프레임의 봉투와 별도 봉투를 중복 표시하지 않음");Assert.IsTrue(c.firstPerson.NpcBagVisible);
            Assert.IsTrue(c.npcAnimator.enabled); Assert.AreEqual(c.firstPerson.npcFrames[attempt==0?5:6],c.firstPerson.npc.sprite);
            Assert.That(Mathf.Abs(VisibleFoot(c.npcRenderer)-foot),Is.LessThan(.035f));
            DeliveryPlayTests.Capture(v,attempt==0?"ArtSuccessReaction":"ArtAngryReaction");
            Assert.AreEqual(position,c.customer.position); Assert.AreEqual(scale,c.customer.localScale);
            deadline=Time.realtimeSinceStartup+6;
            while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.IsTrue(c.ReactionFinished); Assert.IsTrue(c.npcAnimator.enabled); Assert.IsTrue(v.primary.interactable);
            Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsFalse(c.firstPerson.returnButton.gameObject.activeSelf);Assert.IsTrue(v.primary.gameObject.activeInHierarchy);
            foreach(var reason in c.LastResult.Reasons)StringAssert.Contains(reason,c.firstPerson.notice.text);
            DeliveryPlayTests.Capture(v,attempt==0?"DeliverySuccessDetails":"DeliveryFailureDetails");
            Assert.AreEqual(originalRequest,c.data.order.requestText); Assert.AreEqual(1,events);
        }
        yield return new ExitPlayMode();
    }
    static void OpenDialogue(TutorialDeliveryController c)
    {
        // 배치 환경에서 물리 키 이벤트를 검증했다고 주장하지 않는다. F가 호출하는 동일 진입 함수를 검증한다.
        var open=typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.NonPublic|BindingFlags.Instance);
        open.Invoke(c,null); open.Invoke(c,null);
    }
    static void CaptureInteractionStates(TutorialDeliveryView v)
    {
        var button=v.actionButtons[1];var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};
        UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
        Assert.AreEqual(button.spriteState.highlightedSprite,button.image.overrideSprite);DeliveryPlayTests.Capture(v,"InteractionMenuHover");
        UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
        Assert.AreEqual(button.spriteState.pressedSprite,button.image.overrideSprite);DeliveryPlayTests.Capture(v,"InteractionMenuPressed");
        UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
        UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler);
        DeliveryPlayTests.Capture(v,"InteractionMenuNormal");
    }
    static float VisibleFoot(SpriteRenderer renderer)
    {
        var sprite=renderer.sprite; var texture=new Texture2D(2,2);
        ImageConversion.LoadImage(texture,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
        int bottom=int.MaxValue;
        for(int y=(int)sprite.rect.yMin;y<(int)sprite.rect.yMax;y++)
        {
            for(int x=(int)sprite.rect.xMin;x<(int)sprite.rect.xMax;x++) if(texture.GetPixel(x,y).a>=.25f) { bottom=y; break; }
            if(bottom!=int.MaxValue) break;
        }
        Object.Destroy(texture);
        return renderer.transform.TransformPoint(new Vector3(0,(bottom-sprite.rect.yMin-sprite.pivot.y)/sprite.pixelsPerUnit,0)).y;
    }
}
