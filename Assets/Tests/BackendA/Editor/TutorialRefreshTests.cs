using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class TutorialRefreshTests
{
    static Type Runtime(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static Component Find(string name)=>(Component)Object.FindFirstObjectByType(Runtime(name));
    static object Call(object target,string method,params object[] args)=>target.GetType().GetMethod(method).Invoke(target,args);
    static object Property(object target,string property)=>target.GetType().GetProperty(property).GetValue(target);
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> condition){float end=Time.realtimeSinceStartup+60;while(!condition() && Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(condition(),"튜토리얼 화면 준비 시간 초과");}
    static void Capture(string name,int width,int height) {
        Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/TutorialRefreshValidation/"+name+".png",width,height});
    }
    [Test] public void BasicBurgerAndRequestsUseRealDeltasWithoutChangingTheMainRecipe()
    {
        var basic=new Burger {ingredients=TutorialBurgerConvention.BasicIngredients()};
        Assert.AreEqual("기본 구성",TutorialBurgerConvention.Changes(basic));
        Assert.AreEqual(10,basic.ingredients.Count);Assert.AreEqual(2,basic.ingredients.Single(a=>a.id=="bun").count);
        var source=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialZeroCola.asset");
        StringAssert.Contains("양파 빼기",TutorialBurgerConvention.Changes(source.order.expected.burgers[0]));
        StringAssert.Contains("치즈 1개 추가",TutorialBurgerConvention.Changes(source.order.expected.burgers[0]));
        foreach(var id in new[]{"olives","ketchup","mustard","mayonnaise"})Assert.AreEqual(1,source.order.expected.burgers[0].ingredients.Single(a=>a.id==id).count);
        var main=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset");
        Assert.AreEqual(1,main.order.expected.burgers[0].ingredients.Single(a=>a.id=="cheese").count);
        Assert.IsFalse(main.order.expected.burgers[0].ingredients.Any(a=>a.id=="mayonnaise"));
    }
    [UnityTest] public IEnumerator OpeningGatesClockAndDeliveryShowsAutomaticRequestsAndBagChanges()
    {
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(() => GameObject.Find("TutorialHint") != null);
        Assert.IsFalse(flow.TutorialBriefingConfirmed);
        Assert.IsTrue(flow.IsClockSuspended);
        Assert.IsFalse(flow.CanAcceptActions);
        double elapsed = flow.Session.ElapsedSeconds;
        Assert.AreEqual(0, elapsed);
        yield return new WaitForSecondsRealtime(.4f);
        Assert.AreEqual(elapsed, flow.Session.ElapsedSeconds);
        yield return Until(()=>flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
        Assert.IsTrue(flow.TutorialBriefingConfirmed);
        var opening=Find("CookAndRun.Opening.KitchenOpening");((Button)Property(opening,"OrderReceiptButton")).onClick.Invoke();
        var run=Stage1Run.Instance;var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        yield return new WaitForSecondsRealtime(.2f);Assert.Greater(flow.Session.ElapsedSeconds,elapsed);
        Capture("KitchenRequests",1280,720);run.hud.CloseOrders();
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {orderChecked=true}));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {walkedDistance=1}));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {ranDistance=1}));
        Assert.AreEqual(TutorialGuideStep.CookPatty,flow.TutorialGuide.Step);
        Assert.AreEqual(0,flow.Session.CurrentRules.RevenueTarget);Assert.IsFalse(flow.Session.CurrentRules.HasTimeLimit);
        yield return null;

        // 실제 주문의 모든 재료/소스와 추가 치즈를 기존 조립 경로로 완성한다.
        var inventory=Find("CookAndRun.Cooking.KitchenPattyInventory");
        Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));
        var tray=Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
        Call(inventory,"MoveAllCookedPattiesTo",tray);
        var overlayType=Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay");Assert.IsTrue((bool)overlayType.GetMethod("TryOpen").Invoke(null,null));
        yield return null;yield return null;
        var assembly=Find("CookAndRun.Cooking.BurgerAssemblyController");run.hud.OpenOrders();yield return null;
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");
        var guidePanel=(GameObject)guide.GetType().GetField("panel").GetValue(guide);
        var hudRoot=(RectTransform)run.hud.transform;
        Assert.IsFalse(DeliveryUiLayout.Bounds(guidePanel.transform as RectTransform,hudRoot).Overlaps(DeliveryUiLayout.Bounds(run.hud.ordersPanel.transform as RectTransform,hudRoot)),"조립 안내와 주문서는 겹치지 않는다.");
        var orderBounds=DeliveryUiLayout.Bounds(run.hud.ordersPanel.transform as RectTransform,hudRoot);
        Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy, "조립 화면에서 주문서를 열 수 있다.");
        var mapPoint=assembly.GetType().GetMethod("MapPoint",BindingFlags.Instance|BindingFlags.NonPublic);
        var overlay=assembly.GetComponentInParent(Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay"));
        var assemblyCamera=overlay.GetComponentInChildren<Camera>();
        var hudCanvas=run.hud.GetComponent<Canvas>();
        var uiCamera=hudCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:hudCanvas.worldCamera;
        Vector2 pattyTop,pattyBottom;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot,assemblyCamera.WorldToScreenPoint((Vector3)mapPoint.Invoke(assembly,new object[]{new Vector2(25,425)})),uiCamera,out pattyTop);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot,assemblyCamera.WorldToScreenPoint((Vector3)mapPoint.Invoke(assembly,new object[]{new Vector2(276,548)})),uiCamera,out pattyBottom);
        var pattyBounds=Rect.MinMaxRect(Mathf.Min(pattyTop.x,pattyBottom.x),Mathf.Min(pattyTop.y,pattyBottom.y),Mathf.Max(pattyTop.x,pattyBottom.x),Mathf.Max(pattyTop.y,pattyBottom.y));
        Assert.IsFalse(orderBounds.Overlaps(pattyBounds),"주문서가 맨 왼쪽 패티 영역을 가리지 않는다");
        Capture("AssemblyRequests",1280,720);Capture("AssemblySmall",960,540);
        for (int i = 0; i < 20 && !(bool)Property(assembly, "TutorialRecipeReady"); i++)
        {
            if (Stage1HUD.ReadingChefDialogue)
            {
                GameObject.Find("DialogueNext").GetComponent<Button>().onClick.Invoke();
                yield return null;
            }
            int next = (int)Property(assembly, "NextTutorialIngredientIndex");
            if (next < 0)
            {
                Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
            }
            else
            {
                int selected = (int)Property(assembly, "SelectedIngredientIndex");
                Call(assembly, "SelectIngredient", next - selected);
                Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"));
            }
            yield return null;
        }
        Assert.IsTrue((bool)Property(assembly,"TutorialRecipeReady"));
        ((Button)Property(assembly,"TutorialFinishButton")).onClick.Invoke();yield return null;
        Assert.IsTrue((bool)Property(assembly,"TutorialExitReady"));
        ((Button)Property(assembly,"TutorialBackButton")).onClick.Invoke();
        Assert.IsNotNull(Call(inventory,"GetBurger",0));
        run.hud.CloseOrders();yield return null;
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="tutorial-correct",contents=order.expected},run.AttemptToken));
        var basicMeal=new Meal {foods={new Amount("burger","햄버거",1)},burgers={new Burger {ingredients=TutorialBurgerConvention.BasicIngredients()}}};
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="tutorial-basic",contents=basicMeal},run.AttemptToken));
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
        yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);
        yield return null;yield return null;
        var delivery=Object.FindFirstObjectByType<TutorialDeliveryController>();
        delivery.playerBody.simulated=false;delivery.player.position=delivery.doorstep.position;yield return null;
        delivery.SendMessage("OpenOrder");yield return null;yield return null;
        Assert.AreEqual(1,delivery.InteractionStage);Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy);
        Assert.IsTrue(delivery.RequestsRead);Assert.IsFalse(delivery.ReceiptOpen);Assert.IsFalse(delivery.view.receiptButton.gameObject.activeSelf,"영수증 기능은 숨긴다.");
        var requests=run.hud.ordersPanel.GetComponentsInChildren<Text>();
        Assert.IsFalse(requests.Any(t=>t.text=="이번 주문"));
        Assert.IsTrue(requests.Any(t=>t.text=="배달지: 튜토리얼 주택"));
        Assert.IsTrue(requests.Any(t=>t.text=="구성 요소"));
        Assert.IsTrue(requests.Any(t=>t.name=="BurgerTitle_0" && t.text.Contains("구성 재료")));
        Assert.IsTrue(requests.Any(t=>t.name=="DeliveryHeading"));
        var recipeRows=run.hud.ordersPanel.transform.Find("OrderViewport/Details");
        Assert.IsNull(recipeRows.Find("Item_onion"),"주문에서 제외된 양파를 전체 구성에 표시하지 않는다.");
        Assert.AreEqual("치즈 ×2",recipeRows.Find("Item_cheese/NameQuantity").GetComponent<Text>().text,"추가분과 기본분을 합친 실제 수량을 같은 줄에 표시한다.");
        Capture("DestinationRequests",1280,720);Capture("DestinationRequestsSmall",960,540);
        delivery.ChooseDelivery(DeliveryAction.Door);yield return null;
        var slot=delivery.view.slots.Single(s=>s.BagId=="tutorial-correct");
        slot.OnPointerEnter(new PointerEventData(EventSystem.current));yield return null;
        var ingredients = delivery.view.contents.rows.Where(row => row.root.activeSelf).ToArray();
        Assert.IsFalse(ingredients.Any(row => row.label.text == "양파"));
        Assert.AreEqual("×2", ingredients.Single(row => row.label.text == "치즈").quantity.text);
        Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy);Assert.AreEqual(2,run.Batch.Delivery.BagCount);
        var deliveryRoot=(RectTransform)delivery.view.transform;
        Assert.IsFalse(DeliveryUiLayout.Bounds(run.hud.ordersPanel.transform as RectTransform,deliveryRoot).Overlaps(DeliveryUiLayout.Bounds(delivery.view.window.transform as RectTransform,deliveryRoot)),"주문서와 봉투 선택 창은 겹치지 않는다.");
        Assert.LessOrEqual(delivery.view.contents.foodContent.rect.height,((RectTransform)delivery.view.contents.foodContent.parent).rect.height+.5f,"튜토리얼의 음식 세 개를 한눈에 표시한다.");
        Capture("BagChanges",1280,720);Capture("BagChangesSmall",960,540);
        delivery.view.slots.Single(s=>s.BagId=="tutorial-basic").OnPointerEnter(new PointerEventData(EventSystem.current));yield return null;
        var basicIngredients = delivery.view.contents.rows.Where(row => row.root.activeSelf).ToArray();
        Assert.AreEqual("×1", basicIngredients.Single(row => row.label.text == "양파").quantity.text);
        Assert.AreEqual("×1", basicIngredients.Single(row => row.label.text == "치즈").quantity.text);
        delivery.Close();yield return null;Assert.IsFalse(run.hud.ordersPanel.activeSelf);
    }
}
