using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
public sealed class Stage3DeliveryTests
{
    [SetUp] public void SaveProfile()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3DeliveryTests),63);
    [TearDown] public void RestoreProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage3DeliveryTests));
    [UnityTearDown] public IEnumerator Exit(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [Test] public void Stage3DataUsesFiveResidentsExactRectsAndThreeIndependentOrders()
    {
        var art=AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>("Assets/Sprites/Stage3/Delivery/Stage3DeliveryArt.asset");
        var data=AssetDatabase.LoadAssetAtPath<DeliveryStageData>("Assets/Sprites/Stage3/Delivery/Stage3BasicOrders.asset");
        Assert.AreEqual(5,art.houses.Length);Assert.AreEqual(3,data.orders.Length);
        CollectionAssert.AreEqual(new[]{"10","12","12-2","14","16"},art.houses.Select(h=>h.address));
        foreach(var h in art.houses) {
            Assert.AreEqual(20,h.npc.Length);Assert.AreEqual(8,h.doors.Length);
            Assert.AreEqual(1122,h.npc[0].texture.width);Assert.AreEqual(1402,h.npc[0].texture.height);
            Assert.AreEqual(280,h.npc[0].rect.width);Assert.AreEqual(281,h.npc[1].rect.width);
            Assert.Greater(h.npc[19].rect.xMax,h.npc[0].rect.xMax);
            Assert.IsTrue(h.closeWithNpcLeft);Assert.Greater(h.opening.height,0);
        }
        StringAssert.Contains("gate",AssetDatabase.GetAssetPath(art.houses[4].background));
        StringAssert.Contains("gate_16",AssetDatabase.GetAssetPath(art.houses[4].doors[0]));
        var batch=new Stage1Batch(4,"test");Assert.IsTrue(batch.InitializeStage(data.orders,data.addresses));
        Assert.AreEqual(0,batch.Delivery.BagCount);
        var smaller=new Stage1Batch(5,"smaller");Assert.IsTrue(smaller.InitializeStage(data.orders.Take(2).ToArray(),data.addresses));
        Assert.AreEqual(2,smaller.OrderIds.Length,"기본 주문 수는 데이터에서 정한다.");Assert.IsFalse(smaller.AllCompleted);
        for(int i=0;i<3;i++) {
            var o=batch.Delivery.ReadOrder(batch.OrderIds[i]);Assert.IsTrue(new DeliverySession().AddOrder(o));
            Assert.IsTrue(batch.Call(i,batch.Rooms[i],DeliveryAction.Knock));Assert.AreEqual(DeliveryAction.Knock,batch.Calls(i));
            o.expected.foods.Clear();Assert.IsNotEmpty(data.orders[i].expected.foods,"원본 주문은 복사본 조회로 바뀌지 않는다.");
        }
        var session=new GameSession();Assert.IsTrue(session.PrepareSelectedChapter(3));Assert.IsTrue(session.StartChapter());
        Assert.IsFalse(session.PrepareSelectedChapter(1));Assert.AreEqual(3,session.ChapterNumber);
    }
    [UnityTest] public IEnumerator StageSelectionKitchenRealBagCallsHandoffCloseAndReturn()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return Journey();yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator KitchenUsesDeliveryTimerWithoutRepeatingOpeningTitle()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return KitchenHudJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator KitchenHudJourney()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();
        yield return Load("Stage_Select");
        flow=GameFlowController.EnsureExists();
        yield return TutorialTestActions.AcceptStageIntroduction();
        Assert.IsTrue(flow.TrySelectStage(3));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && Stage1Run.Instance!=null && flow.CanAcceptActions);
        yield return null;
        var run=Stage1Run.Instance;
        var hud=run.hud;
        Assert.AreEqual(180,flow.Session.CurrentRules.DurationSeconds,"본편 3번 제한시간은 3분이다.");
        var fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var banner=(Image)typeof(Stage1HUD).GetField("stagePanel",fields).GetValue(hud);
        var money=(Image)typeof(Stage1HUD).GetField("moneyPanel",fields).GetValue(hud);
        var counterTimer=(Image)typeof(Stage1HUD).GetField("timerPanel",fields).GetValue(hud);
        Assert.IsFalse(banner.gameObject.activeInHierarchy);
        Assert.IsFalse(money.gameObject.activeInHierarchy);
        Assert.IsFalse(counterTimer.gameObject.activeInHierarchy);
        Assert.IsTrue(hud.GetComponent<Canvas>().enabled);
        Assert.IsNull(GameObject.Find("Stage3TitleCanvas"));
        Assert.IsFalse(hud.ordersPanel.activeInHierarchy);
        hud.orders.onClick.Invoke();yield return null;
        Assert.IsTrue(hud.ordersPanel.activeInHierarchy);hud.CloseOrders();
        Assert.AreEqual(-12,hud.TimerRect.anchoredPosition.y);
        CaptureKitchen("TimerAndRequests");
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
        yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);
        Assert.IsFalse(banner.gameObject.activeInHierarchy);
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        yield return null;
        Assert.IsFalse(banner.gameObject.activeInHierarchy,"같은 회차 주방 복귀에는 시작 배너를 반복하지 않는다.");
        Assert.IsTrue(hud.TimerRect.gameObject.activeInHierarchy);
        Assert.IsFalse(money.gameObject.activeInHierarchy);
        int attempt=run.AttemptToken;
        Assert.IsTrue(flow.TryFailStage3(attempt));
        run.Retry();
        yield return Until(()=>run.AttemptToken!=attempt && SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        yield return null;
        Assert.IsNull(GameObject.Find("Stage3Banner"),"오프닝을 재생하지 않는 재도전은 바로 규칙을 안내한다.");
        Assert.IsNull(GameObject.Find("Stage3TitleCanvas"));
        Assert.IsFalse(banner.gameObject.activeInHierarchy);
    }
    static void CaptureKitchen(string name)
    {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage3KitchenHud/"+name+".png",1280,720});
    }
    [UnityTest] public IEnumerator DeliveryRequestsStayReadableAndGroundBagKeepsFloorContact()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();yield return DeliveryPresentationJourney();yield return new ExitPlayMode();
    }
    static IEnumerator DeliveryPresentationJourney()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        yield return Load("Stage3_Delivery_Practice");
        var flow=GameFlowController.EnsureExists();
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && flow.CanAcceptActions);
        yield return null;yield return null;
        var run=Stage1Run.Instance;var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();
        // 추첨된 주문 중 문 앞 요청이 없어도 내려놓기 표시 자체를 실제 메뉴 경로로 검증한다.
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        int slot=Array.IndexOf(run.stageData.addresses,order.destinationId);
        controller.player.position=controller.doors[slot].position;controller.playerBody.linearVelocity=Vector2.zero;
        yield return null;controller.OpenInteraction();yield return null;yield return null;
        var details=run.hud.ordersPanel.transform.Find("OrderViewport/Details");
        Assert.IsNull(details.Find("SpecialRequest"),"현관 주문 요약에는 긴 요청 원문을 반복하지 않는다.");
        Assert.IsNull(details.Find("CookingHeading"));Assert.IsNull(details.Find("LayerOrder_0"));
        Assert.IsTrue(details.GetComponentsInChildren<Text>().Any(t=>t.transform.parent.name.StartsWith("Food_")));
        Assert.IsTrue(details.GetComponentsInChildren<Text>().Any(t=>t.transform.parent.name.StartsWith("Item_")),"재료와 실제 수량은 계속 조회할 수 있다.");
        Assert.IsNotNull(details.Find("DeliveryHeading"));
        Assert.IsFalse(details.Find("DeliveryConditions").gameObject.activeSelf);
        Assert.IsNotNull(details.Find("DeliveryConditionsBlur").GetComponent<RawImage>().texture);
        Assert.IsFalse(details.GetComponentsInChildren<Text>().Any(t=>t.name.StartsWith("DeliveryRule_")),"3번 현관 배달 조건은 블러만 보인다.");
        var root=(RectTransform)controller.view.transform;
        Assert.IsFalse(DeliveryUiLayout.Bounds((RectTransform)run.hud.ordersPanel.transform,root).Overlaps(controller.firstPerson.Stage3FaceBounds(root)));
        Stage3TugPlayTests.Capture("ReadableDeliveryRequests");
        var packedRecipe=new Burger {
            ingredients={new Amount("bun","빵",2),new Amount("cheese","치즈",2),new Amount("patty","패티")},
            layers={"bottom-bun","cheese","patty","cheese","top-bun"}
        };
        controller.view.ShowTooltip(new Bag {id="layer-preview",contents=new Meal {
            foods={new Amount("burger","햄버거")},burgers={packedRecipe}
        }});
        Assert.IsTrue(controller.view.contents.rows.Any(row=>row.root.activeSelf &&
            row.label.text.Contains("아래→위: 밑번 → 치즈 → 패티 → 치즈 → 윗번")));
        controller.view.HideTooltip();
        Assert.IsTrue(controller.ActivateInteractionSlot(3));
        string bag=run.Batch.Delivery.BagIds.First(id=>DeliveryJudge.Compare(order,run.Batch.Delivery.ReadBag(id).contents,order.required).Count==0);
        yield return DeliveryInteractionLayoutTests.HoverAndClickBag(controller.view, bag);
        controller.OpenConfirmation();controller.Confirm();
        var presentation=controller.firstPerson;
        yield return Until(()=>presentation.BagGrounded);
        var rect=presentation.envelope.rectTransform;
        Assert.AreSame(Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork").Food("bag"),presentation.envelope.sprite);
        var visible=rect.rect.size;
        Assert.AreEqual(rect.rect.width/presentation.envelope.sprite.rect.width,rect.rect.height/presentation.envelope.sprite.rect.height,.001f);
        Assert.AreEqual(97.5f,visible.y,.01f);
        Assert.AreEqual(presentation.stage3Art.houses[slot].groundBag.y-102.75f,rect.anchoredPosition.y-visible.y*.5f,.01f);
        Assert.IsTrue(presentation.groundShadow.gameObject.activeInHierarchy);
        Assert.Less(presentation.groundShadow.transform.GetSiblingIndex(),rect.GetSiblingIndex());
        Assert.AreEqual(rect.anchoredPosition.y-visible.y*.5f-2,presentation.groundShadow.rectTransform.anchoredPosition.y,.01f);
        typeof(DeliveryFirstPersonPresentation).GetMethod("ShowPlacedBagShadow",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
            .Invoke(presentation,new object[]{rect.anchoredPosition+Vector2.down*(visible.y*.5f),visible.x});
        Assert.Less(presentation.groundShadow.transform.GetSiblingIndex(),rect.GetSiblingIndex(),"반복 배치에도 그림자가 봉투 뒤에 그려진다.");
        Stage3TugPlayTests.Capture("SmallerGroundBag");
        yield return Until(()=>presentation.Phase==DeliveryPresentationPhase.Reacting);
        Stage3TugPlayTests.Capture("GroundBagOnPavement");
        yield return Until(()=>controller.ReactionFinished);
        Assert.IsNotNull(controller.LastResult);
        Assert.IsTrue(controller.view.resultDetails.gameObject.activeSelf);
        StringAssert.DoesNotContain("순서여야",controller.view.body.text);
        yield return null;yield return null;
        var settlement=controller.view.window.transform.Find("Settlement").GetComponent<Text>();
        StringAssert.Contains("기본 보상",settlement.text);
        StringAssert.Contains("감액",settlement.text);
        StringAssert.Contains("정산 금액",settlement.text);
        Assert.IsFalse(DeliveryUiLayout.Bounds(settlement.rectTransform,root)
            .Overlaps(DeliveryUiLayout.Bounds(controller.view.resultScroll.viewport,root)));
        Stage3TugPlayTests.Capture("CleanDeliveryResult");
        var detailsButton=controller.view.resultDetails;
        var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        detailsButton.OnPointerEnter(pointer);detailsButton.OnPointerDown(pointer);
        yield return null;
        Assert.AreEqual(Selectable.Transition.ColorTint,detailsButton.transition);
        Assert.AreSame(controller.view.art.button,detailsButton.image.overrideSprite,"hover/pressed에서도 글자가 인쇄된 이전 상세결과 스킨으로 돌아가지 않는다.");
        Assert.AreEqual("상세 보기",detailsButton.GetComponentInChildren<Text>().text);
        Stage3TugPlayTests.Capture("ResultDetailPressed");
        detailsButton.OnPointerUp(pointer);
        controller.view.resultDetails.onClick.Invoke();
        Assert.AreEqual("요약 보기",detailsButton.GetComponentInChildren<Text>().text);
        Assert.IsTrue(settlement.gameObject.activeInHierarchy,"상세 내용으로 바꿔도 정산 금액은 계속 표시한다.");
        foreach(var reason in controller.LastResult.DeliveryReasons)StringAssert.Contains(reason,controller.view.body.text);
        Stage3TugPlayTests.Capture("ResultDetailsVisible");
        controller.view.resultDetails.onClick.Invoke();
        Assert.AreEqual("상세 보기",detailsButton.GetComponentInChildren<Text>().text);
        detailsButton.OnPointerExit(pointer);
        controller.AcknowledgeResult();yield return null;
        Assert.IsFalse(presentation.groundShadow.gameObject.activeInHierarchy);
    }
    [UnityTest] public IEnumerator EveryDoorstepShowsTheWholeBagAboveTheFloorAndInFrontOfDoors()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return Load("Stage3_Delivery_Practice");
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && GameFlowController.EnsureExists().CanAcceptActions);
        var p=Object.FindFirstObjectByType<Stage1DeliveryController>().firstPerson;
        var session=new DeliverySession();var meal=new Meal {foods={new Amount("cola","콜라")}};
        Assert.IsTrue(session.AddOrder(new DeliveryOrder {orderId="doorstep-visual",customerId="resident",destinationId="10",expected=meal,required=DeliveryAction.Door}));
        Assert.IsTrue(session.AddBag(new Bag {id="doorstep-visual",contents=meal}));
        Assert.IsTrue(session.TryDeliver("doorstep-visual","doorstep-visual",DeliveryAction.Door,session.Revision,true,out var result,out var reason),reason);
        for(int slot=0;slot<p.stage3Art.houses.Length;slot++) {
            p.SelectStage3House(slot);p.Open(false);
            yield return p.Deliver(result,"");yield return null;
            var house=p.stage3Art.houses[slot];var bag=p.envelope.rectTransform;
            Assert.AreSame(Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork").Food("bag"),p.envelope.sprite,"사용자가 지정한 온전한 공용 봉투 원화를 사용한다.");
            var pixels=new Rect(Vector2.zero,p.envelope.sprite.rect.size);
            Assert.AreEqual(bag.rect.width/p.envelope.sprite.rect.width,bag.rect.height/p.envelope.sprite.rect.height,.001f);
            var local=new Rect(Vector2.Scale(pixels.min/p.envelope.sprite.rect.size-bag.pivot,bag.rect.size),
                Vector2.Scale(pixels.size/p.envelope.sprite.rect.size,bag.rect.size));
            var root=(RectTransform)p.overlay.transform;
            var bounds=DeliveryUiLayout.Bounds(bag,local,root);
            Assert.GreaterOrEqual(bounds.yMin,root.rect.yMin+15,"봉투 밑면/접지 그림자가 확대 화면 아래에 잘리지 않는다: "+house.address);
            Assert.LessOrEqual(bounds.yMax,root.rect.yMax);
            Assert.GreaterOrEqual(bounds.xMin,root.rect.xMin);Assert.LessOrEqual(bounds.xMax,root.rect.xMax);
            Assert.Greater(bag.GetSiblingIndex(),p.door.transform.GetSiblingIndex(),"문짝보다 봉투를 먼저 보여 준다.");
            Assert.Greater(bag.GetSiblingIndex(),p.stage3LeftDoor.transform.GetSiblingIndex());
            Assert.Greater(bag.GetSiblingIndex(),p.stage3GateLeft.transform.parent.GetSiblingIndex());
            Assert.Greater(bag.GetSiblingIndex(),p.stage3GateRight.transform.parent.GetSiblingIndex());
            Assert.Less(p.groundShadow.transform.GetSiblingIndex(),bag.GetSiblingIndex());
            Assert.AreEqual(house.groundBag.y-102.75f,bag.anchoredPosition.y-48.75f,.01f,"구도를 바꿔도 보도와 봉투의 접점은 고정한다.");
            Assert.IsTrue(p.BagGrounded);Assert.Greater(p.GroundReleaseTick,p.GroundContactTick);
            Stage3TugPlayTests.Capture("DoorstepWholeBag_"+house.address);
            p.Close();p.Open(false);yield return null;
            float fit=Mathf.Min(root.rect.width/1280,root.rect.height/720);
            Assert.AreEqual(house.framingOffset.y*fit,p.composition.anchoredPosition.y,.01f,"다음 상호작용은 기존 구도로 복원한다.");
            p.Close();
        }
        yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();
        yield return Load("Stage_Select");yield return null;flow=GameFlowController.EnsureExists();
        Assert.IsNotNull(flow,"선택 화면의 실제 A 관리자");yield return TutorialTestActions.AcceptStageIntroduction();
        Assert.IsTrue(flow.TrySelectStage(3));yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        var run=Stage1Run.Instance;Assert.IsNotNull(run,"3번 시작 씬의 공유 Run");Assert.AreEqual(3,run.StageNumber);Assert.AreEqual(3,flow.Session.ChapterNumber);
        Assert.AreEqual("Stage3_Delivery",run.DeliveryScene);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        // 조리팀과 같은 실제 포장 인계 API를 검증한다. 런타임에서는 테스트 봉투를 지급하지 않는다.
        var first=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="stage3-test-packed",contents=JsonUtility.FromJson<Meal>(JsonUtility.ToJson(first.expected))},run.AttemptToken));
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);yield return null;
        var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
        c.player.position=c.doors[0].position;c.playerBody.linearVelocity=Vector2.zero;yield return null;
        c.OpenInteraction();Assert.IsTrue(c.firstPerson.IsOpen);Assert.IsNull(Object.FindFirstObjectByType<DeliveryMinimap>());
        Assert.IsTrue(c.ActivateInteractionSlot(1));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        Assert.AreEqual(DeliveryAction.Knock,run.Batch.Calls(0));c.Close();yield return Until(()=>c.CanStartInteraction);c.OpenInteraction();yield return null;
        Assert.AreEqual(DeliveryAction.Knock,run.Batch.Calls(0));Assert.IsTrue(c.ActivateInteractionSlot(1));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));c.SelectBag("stage3-test-packed");c.OpenConfirmation();c.Confirm();
        Assert.AreEqual(0,run.Batch.Delivery.BagCount);Assert.AreEqual(1,flow.Session.CompletedOrders);
        yield return Until(()=>c.ReactionFinished);Assert.IsTrue(c.LastResult.Success);
        Assert.IsTrue(c.firstPerson.DoorIsClosed);Assert.IsFalse(c.firstPerson.IsOpen);
        Assert.IsTrue(c.firstPerson.DoorHandleContacted);Assert.IsTrue(c.firstPerson.ExitFullyOccluded);
        Assert.IsNull(Object.FindFirstObjectByType<DeliveryMinimap>());c.AcknowledgeResult();
        Assert.AreEqual(8000,flow.Session.ChapterRevenue);
        // 오른쪽 대문/할아버지 실패 반응도 실제 공통 전달 판정과 닫기 시퀀스를 지난다.
        var wrong=JsonUtility.FromJson<Meal>(JsonUtility.ToJson(first.expected));wrong.burgers[0].ingredients[0].count++;
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="stage3-test-wrong",contents=wrong},run.AttemptToken));
        c.player.position=c.doors[4].position;c.playerBody.linearVelocity=Vector2.zero;yield return null;
        c.OpenInteraction();yield return null;Assert.IsTrue(c.ActivateInteractionSlot(2));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));c.SelectBag("stage3-test-wrong");c.OpenConfirmation();c.Confirm();
        yield return Until(()=>c.ReactionFinished);Assert.IsFalse(c.LastResult.Success);Assert.IsTrue(c.firstPerson.DoorIsClosed);
        Assert.AreEqual(15,c.firstPerson.DoubleGatePose,"실패 후 마지막까지 같은 왼손·화난 양문 닫기 포즈 유지");
        Assert.AreEqual(2,flow.Session.CompletedOrders);Assert.AreEqual(0,run.Batch.Delivery.BagCount);c.AcknowledgeResult();
        var groundOrder=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[1]);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="stage3-test-ground",contents=JsonUtility.FromJson<Meal>(JsonUtility.ToJson(groundOrder.expected))},run.AttemptToken));
        c.player.position=c.doors[1].position;c.playerBody.linearVelocity=Vector2.zero;yield return null;
        c.OpenInteraction();yield return null;Assert.IsTrue(c.ActivateInteractionSlot(3));c.SelectBag("stage3-test-ground");c.OpenConfirmation();c.Confirm();
        yield return Until(()=>c.ReactionFinished);Assert.IsTrue(c.LastResult.Success);Assert.IsTrue(c.firstPerson.BagGrounded);
        Assert.AreEqual(3,flow.Session.CompletedOrders);Assert.IsTrue(run.Batch.AllCompleted);c.AcknowledgeResult();
        c.ReturnToShop();yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        Assert.AreSame(run,Stage1Run.Instance);Assert.AreEqual(3,flow.Session.CompletedOrders);
        Assert.IsTrue(flow.ReturnToStageSelection());yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
    }
    static IEnumerator Load(string scene){var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+40;
        while(!ready() && Time.realtimeSinceStartup<end) {
            var guide=Object.FindFirstObjectByType<Stage3RuleBriefing>();
            if(guide!=null && guide.IsVisible)guide.BeginButton.onClick.Invoke();
            yield return null;
        }
        Assert.IsTrue(ready(),"3스테이지 연결 대기 시간 초과");
    }
}
