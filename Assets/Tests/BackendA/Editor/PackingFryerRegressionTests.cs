using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Flow = CookAndRun.Progression.GameFlowController;

public sealed class PackingFryerRegressionTests
{
    static Component Find(string name) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c => c.GetType().Name == name);
    static object Get(object target, string field) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(target);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(target,args);
    static Type RuntimeType(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Cooking."+name)).First(t=>t!=null);
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+40;
        while(!ready() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(ready(),"주방/씬 준비 시간 초과");
    }
    static IEnumerator Load(string scene)
    {
        var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;yield return null;
    }
    static void Capture(string name)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/PackingFryerValidation/"+name+".png",1920,1080});
    }
    static object Slot(Component fryer,int i) => ((Array)Get(fryer,"slots")).GetValue(i);
    static void Hover(Button slot, bool enter)
    {
        var handler=slot.GetComponents<MonoBehaviour>().Single(c=>c.GetType().Name=="PackingFoodHover");
        Call(handler,enter?"OnPointerEnter":"OnPointerExit",new PointerEventData(EventSystem.current));
    }
    [UnityTest] public IEnumerator PackingShowsActualContentsAndFryingSurvivesBurgerScene()
    {
        yield return new EnterPlayMode();
        yield return Exercise();
        yield return new ExitPlayMode();
    }
    static IEnumerator Exercise()
    {
        yield return Load("MainPlay");yield return Load("Stage1_Start");
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && Flow.Instance.CanAcceptActions);
        yield return null;Stage1Run.Instance.hud.CloseOrders();
        var packing=Find("PackingController");var inventory=Find("KitchenPattyInventory");
        var state=(PackingState)packing.GetType().GetProperty("State").GetValue(packing);
        // 같은 아이콘의 서로 다른 실제 버거/음료를 구분하는지 검사한다.
        var source=new KitchenInventoryState(8);
        var burgerA=new BurgerRecipe(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Cheese,BurgerIngredient.Cheese,BurgerIngredient.TopBun});
        var burgerB=new BurgerRecipe(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Onion,BurgerIngredient.Onion,BurgerIngredient.TopBun});
        source.TryAddBurger(burgerA,n=>true);source.TryAddBurger(burgerB,n=>true);
        source.TryAdd(FoodItem.ColaCan);source.TryAdd(FoodItem.ColaBottle);source.TryAdd(FoodItem.ZeroColaCan);source.TryAdd(FoodItem.ZeroColaBottle);
        state.Deposit(source);
        var fryer=Find("FryerSystem");var frySlot=Slot(fryer,0);var model=(FryerSlotState)Get(frySlot,"state");
        var player=Find("PlayerMovement");player.transform.position=((Transform)Get(frySlot,"point")).position;
        yield return null;Assert.IsTrue((bool)Call(fryer,"TryInteract"));
        var table=(Vector3)Get(packing,"table");player.transform.position=new Vector3(table.x,player.transform.position.y,0);
        yield return null;Assert.IsTrue((bool)Call(packing,"SetOpen",true));yield return null;
        Assert.IsFalse(Stage1Run.Instance.hud.travel.gameObject.activeSelf);
        var cookingInventory=GameObject.Find("CookInven").GetComponent<RectTransform>();
        Assert.IsFalse(DeliveryUiLayout.Visible(cookingInventory),"포장 중 뒤쪽 조리 인벤토리를 숨긴다.");
        Assert.IsNotNull(GameObject.Find("PackingOrder/OrderViewport/Details/Item_bun"), "Stage1 포장대에서 같은 주문을 읽을 수 있다.");
        var orderPanel = GameObject.Find("PackingOrder").transform;
        var foodTab = orderPanel.Find("FoodSection").GetComponent<Button>();
        var deliveryTab = orderPanel.Find("DeliverySection").GetComponent<Button>();
        Assert.IsNotNull(foodTab.image.sprite);
        Assert.AreSame(DeliveryReadableStyle.GameFont, foodTab.GetComponentInChildren<Text>().font);
        int selectedOrder = Stage1Run.Instance.SelectedOrder;
        deliveryTab.onClick.Invoke();
        yield return null;
        Assert.IsNotNull(orderPanel.Find("OrderViewport/Details/DeliveryHeading"));
        Assert.IsNull(orderPanel.Find("OrderViewport/Details/Item_bun"));
        Capture("PackingOrderDeliveryTab");
        foodTab.onClick.Invoke();
        yield return null;
        Assert.IsNull(orderPanel.Find("OrderViewport/Details/DeliveryHeading"));
        Assert.IsNotNull(orderPanel.Find("OrderViewport/Details/Item_bun"));
        Capture("PackingOrderFoodTab");
        Assert.AreEqual(selectedOrder, Stage1Run.Instance.SelectedOrder);
        var openOrder = orderPanel.parent.Find("OpenPackingOrder").GetComponent<Button>();
        orderPanel.Find("Close").GetComponent<Button>().onClick.Invoke();
        Assert.IsTrue(openOrder.gameObject.activeSelf);
        openOrder.onClick.Invoke();
        Assert.IsTrue(orderPanel.gameObject.activeSelf);
        Assert.IsTrue((bool)Call(packing, "SelectBagNote", 101));
        var view=Find("PackingView");var buttons=(Button[])Get(view,"foodSlots");var description=(Text)Get(view,"foodDetailsText");
        Hover(buttons[0],true);yield return null;
        var dock=GameObject.Find("PackingFoodDetails").GetComponent<RectTransform>();
        var packingCanvas=(RectTransform)dock.parent;
        var bagBounds=DeliveryUiLayout.Bounds(GameObject.Find("DeliveryBag").GetComponent<RectTransform>(),packingCanvas);
        Assert.IsFalse(DeliveryUiLayout.Bounds((RectTransform)orderPanel,packingCanvas).Overlaps(bagBounds));
        Assert.IsFalse(DeliveryUiLayout.Bounds(dock,packingCanvas).Overlaps(bagBounds));
        var dockPosition=dock.anchoredPosition;
        var ingredientNames=(Text[])Get(view,"detailNames");var ingredientCounts=(Text[])Get(view,"detailCounts");
        Assert.IsTrue(ingredientNames.Where(t=>t.gameObject.activeSelf).Any(t=>t.text=="치즈"));
        Assert.IsTrue(ingredientCounts.Where(t=>t.gameObject.activeSelf).Any(t=>t.text=="× 2"));
        Assert.IsFalse(ingredientNames.Where(t=>t.gameObject.activeSelf).Any(t=>t.text=="양파"));
        Capture("BurgerIngredients");
        Hover(buttons[1],true);Hover(buttons[0],false);
        Assert.AreEqual(dockPosition,dock.anchoredPosition);
        Assert.IsTrue(description.gameObject.activeInHierarchy);Assert.IsTrue(ingredientNames.Where(t=>t.gameObject.activeSelf).Any(t=>t.text=="양파"));
        Assert.IsFalse(ingredientNames.Where(t=>t.gameObject.activeSelf).Any(t=>t.text=="치즈"));
        string[] drinkNames={"일반 콜라 캔","일반 콜라 페트","제로 콜라 캔","제로 콜라 페트"};
        for(int i=0;i<4;i++){Hover(buttons[20+i],true);StringAssert.Contains(drinkNames[i],description.text);}
        yield return null;Capture("DrinkType");
        Hover(buttons[23],false);Assert.IsFalse(description.gameObject.activeInHierarchy);
        Assert.AreEqual(6,state.Count,"hover must not consume food");
        for(int i=0;i<6;i++)Assert.IsFalse((bool)Call(packing,"IsSelected",i),"hover must not select food");
        var gauge=(SpriteRenderer)Get(Get(frySlot,"visual"),"fill");
        double elapsed=model.ElapsedSeconds;float gaugeWidth=gauge.transform.localScale.x;
        double business=Flow.Instance.Session.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.35f);
        Assert.Greater(model.ElapsedSeconds,elapsed,"포장 중 튀김 진행");
        Assert.Greater(gauge.transform.localScale.x,gaugeWidth,"포장 중 게이지 증가");
        Assert.AreEqual(business,Flow.Instance.Session.ElapsedSeconds,"기존 영업 타이머 규칙 유지");
        int loading=Flow.Instance.BeginLoading();elapsed=model.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(elapsed,model.ElapsedSeconds,"실제 중첩 로딩은 정지");Flow.Instance.EndLoading(loading);
        Flow.Instance.SetPaused(true);elapsed=model.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(elapsed,model.ElapsedSeconds,"실제 일시정지는 정지");Flow.Instance.SetPaused(false);
        // 포장 이후 남은 슬롯 인덱스에 맞춰 상세 내용도 다시 계산한다.
        Hover(buttons[0],true);Assert.IsTrue((bool)Call(packing,"ToggleSelection",0));Assert.IsTrue(description.gameObject.activeInHierarchy,"선택만 바뀌면 상세 창을 유지한다.");
        Call(view,"MoveFoodFocus",0,1);
        Assert.IsNotNull(buttons[20].transform.Find("PackingKeyboardFocus"));
        Assert.IsTrue((bool)Call(packing,"TryPackSelected"));
        Assert.IsNotNull(buttons[0].transform.Find("PackingKeyboardFocus"),"포장 직후 남은 첫 햄버거에 초점을 둔다.");
        Assert.IsTrue(ingredientNames.Where(t=>t.gameObject.activeSelf).Any(t=>t.text=="양파"),"포장 후 같은 칸의 새 버거를 호버 재진입 없이 표시한다.");
        Assert.IsFalse(ingredientNames.Where(t=>t.gameObject.activeSelf).Any(t=>t.text=="치즈"));
        Assert.IsTrue(ingredientCounts.Where(t=>t.gameObject.activeSelf).Any(t=>t.text=="× 2"));Assert.AreEqual(5,state.Count);
        Assert.AreEqual("101호", Stage1Run.Instance.ReadBagNote(state.Bags.Single().Id));
        yield return new WaitForSecondsRealtime(1.4f);
        var bag = GameObject.Find("PackedBag0");
        Assert.AreEqual("101호", bag.transform.Find("BagTag").GetComponentInChildren<Text>().text);
        bag.GetComponent<Button>().onClick.Invoke();
        yield return null;
        var unpack = GameObject.Find("UnpackBag").GetComponent<Button>();
        var details = GameObject.Find("PackedBagDetails").GetComponent<RectTransform>();
        var contents = details.Find("ContentsViewport").GetComponent<RectTransform>();
        Assert.IsFalse(DeliveryUiLayout.Bounds(contents, details).Overlaps(
            DeliveryUiLayout.Bounds((RectTransform)unpack.transform, details)));
        Assert.IsFalse(Stage1Run.Instance.hud.travel.gameObject.activeSelf);
        Capture("PackedBagDetails");
        unpack.onClick.Invoke();
        yield return null;
        Assert.IsFalse(details.gameObject.activeSelf);
        Capture("AfterUnpack");
        Assert.AreEqual(6, state.Count);
        Assert.IsEmpty(state.Bags);
        Assert.AreSame(burgerA, state.GetBurger(state.Count - 1));
        Assert.IsTrue((bool)Call(packing,"SetOpen",false));Assert.IsFalse(description.gameObject.activeInHierarchy);
        Assert.IsTrue(DeliveryUiLayout.Visible(cookingInventory),"포장 완료 뒤 조리 인벤토리를 복원한다.");
        model.Reset();player.transform.position=((Transform)Get(frySlot,"point")).position;
        yield return null;Assert.IsTrue((bool)Call(fryer,"TryInteract"));
        // 햄버거 조립을 실제 완료하여 Kitchen으로 돌아간다.
        Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));
        var tray=RuntimeType("PattyTrayStock").GetProperty("Instance").GetValue(null);
        Assert.AreEqual(1,Call(inventory,"MoveAllCookedPattiesTo",tray));
        elapsed=model.ElapsedSeconds;
        Assert.IsTrue(Flow.Instance.LoadGameplayScene("Making_Burger"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Making_Burger" && Flow.Instance.CanAcceptActions);
        double assemblyStart=model.ElapsedSeconds;yield return new WaitForSecondsRealtime(.25f);
        Assert.Greater(model.ElapsedSeconds,assemblyStart,"조립 화면에서도 튀김 진행");
        var assembly=Find("BurgerAssemblyController");
        foreach(int ingredient in new[]{9,0,3,1,2,9})
        {
            Call(assembly,"SelectIngredient",ingredient-(int)Get(assembly,"selectedIngredientIndex"));
            Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        }
        ((Button)Get(assembly,"finishButton")).onClick.Invoke();
        // 본편은 완성 후 연속 조리를 유지하므로 기존 뒤로 가기 버튼으로 주방에 복귀한다.
        Assert.AreEqual("Making_Burger",SceneManager.GetActiveScene().name,"본편 완성은 연속 조리를 유지한다.");
        ((Button)Get(assembly,"backButton")).onClick.Invoke();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && Flow.Instance.CanAcceptActions);yield return null;
        fryer=Find("FryerSystem");var restored=(FryerSlotState)Get(Slot(fryer,0),"state");
        Assert.AreSame(model,restored,"씬 왕복에서 동일 튀김 기록 유지");Assert.AreNotEqual(PattyState.Empty,restored.State);
        Assert.Greater(restored.ElapsedSeconds,elapsed);Capture("FryerAfterBurgerAssembly");
        // 회수 및 새 시도 초기화는 기존 규칙을 보존한다.
        if(restored.State==PattyState.Cooking)restored.Tick(restored.CookSeconds-restored.ElapsedSeconds);
        Assert.AreEqual(PattyState.Cooked,restored.State,"짧은 조립 동안 조리물 유지");
        player=Find("PlayerMovement");player.transform.position=((Transform)Get(Slot(fryer,0),"point")).position;
        yield return null;inventory=Find("KitchenPattyInventory");int count=(int)Call(inventory,"CountOf",FoodItem.FrenchFries);
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));Assert.AreEqual(count+1,Call(inventory,"CountOf",FoodItem.FrenchFries));
        Assert.AreEqual(PattyState.Empty,restored.State);
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));
        RuntimeType("KitchenStage1Link").GetMethod("ResetFoods").Invoke(null,null);
        Assert.AreEqual(PattyState.Empty,restored.State);Assert.AreEqual(0,restored.ElapsedSeconds);
    }
}
