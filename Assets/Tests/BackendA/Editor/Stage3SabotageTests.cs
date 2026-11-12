using System;
using System.Collections;
using System.Linq;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class Stage3SabotageTests
{
    static DeliveryStageData Data()=>AssetDatabase.LoadAssetAtPath<DeliveryStageData>("Assets/Sprites/Stage3/Delivery/Stage3BasicOrders.asset");
    static BurgerIngredient Ingredient(string id)=>id=="top-bun"?BurgerIngredient.TopBun:id=="bottom-bun"?BurgerIngredient.BottomBun:(BurgerIngredient)Enum.Parse(typeof(BurgerIngredient),id,true);
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3SabotageTests),63);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage3SabotageTests));
    [UnityTearDown] public IEnumerator Exit(){if(Application.isPlaying)yield return new ExitPlayMode();}

    [Test] public void StrangeRecipesAreRealPackedMealsAndKeepOriginalSourcesUntouched()
    {
        var data=Data();var before=JsonUtility.ToJson(data);var profiles=data.NeighborhoodProfiles();
        Assert.AreEqual(6,profiles[0].expected.burgers[0].ingredients.Single().count);
        CollectionAssert.AreEqual(Enumerable.Repeat("lettuce",6),profiles[0].expected.burgers[0].layers);
        Assert.IsFalse(profiles[1].expected.burgers[0].layers.First().Contains("bun"));
        Assert.IsFalse(profiles[1].expected.burgers[0].layers.Last().Contains("bun"));
        Assert.AreEqual(2,profiles[1].expected.burgers[0].layers.Count(x=>x=="top-bun"));
        Assert.IsFalse(profiles[2].expected.burgers[0].ingredients.Any(x=>x.id=="bun"));
        foreach(var order in profiles) {
            var recipe=new BurgerRecipe(order.expected.burgers[0].layers.Select(Ingredient));
            var inventory=new KitchenInventoryState(8);Assert.IsTrue(inventory.TryAddBurger(recipe,n=>n<=2));
            Assert.IsTrue(inventory.TryAdd(FoodItem.ColaCan));Assert.IsTrue(inventory.TryAdd(FoodItem.FrenchFries));
            var packing=new PackingState();Assert.AreEqual(3,packing.Deposit(inventory));Assert.IsTrue(packing.TryPack(new[]{0,1,2},out var bag));
            var actual=PackedBagAdapter.Convert(bag);CollectionAssert.AreEqual(order.expected.burgers[0].layers,actual.contents.burgers[0].layers);
            var session=new DeliverySession();Assert.IsTrue(session.AddOrder(order));Assert.IsTrue(session.AddBag(actual));
            var copy=session.ReadOrder(order.orderId);copy.expected.burgers[0].layers.Clear();
            Assert.Greater(session.ReadOrder(order.orderId).expected.burgers[0].layers.Count,0,"층 정보는 외부 변경에서 보호한다");
            Assert.IsTrue(session.TryDeliver(order.orderId,bag.Id,order.required,session.Revision,true,out var result,out var error),error);
            Assert.IsTrue(result.Success,string.Join("\n",result.Reasons));
        }
        Assert.AreEqual(before,JsonUtility.ToJson(data),"원본 세 주문 에셋은 변경하지 않는다");
    }
    [Test] public void SameAmountsWithWrongBreadPositionFailOnlyOrderedRecipes()
    {
        var order=Data().NeighborhoodProfiles()[1];var bag=new Bag{id="reordered",contents=JsonUtility.FromJson<Meal>(JsonUtility.ToJson(order.expected))};
        var layers=bag.contents.burgers[0].layers;var first=layers[0];layers.RemoveAt(0);layers.Add(first);
        Assert.IsTrue(DeliveryJudge.CompareFood(order.expected,bag.contents).Any(s=>s.Contains("쌓는 순서")));
        Assert.AreEqual(100,Stage1Batch.Penalty(order,bag,order.required,order.destinationId));
        order.expected.burgers[0].layers.Clear();Assert.IsEmpty(DeliveryJudge.CompareFood(order.expected,bag.contents),"기존 스테이지는 수량 판정을 유지한다");
    }
    [Test] public void SpyIdentityIsAcceptedOnceAfterVictoryAndResetsOnlyOnRetry()
    {
        var s=new GameSession(0,true,new[]{new ChapterRules(1,300,1),new ChapterRules(2,300,1),new ChapterRules(3,300,1)});
        s.PrepareSelectedChapter(3);s.StartChapter();Assert.IsFalse(s.TryRevealStage3Spy());s.TryBeginStage3Tug(false);
        for(int i=0;i<10;i++){s.AdvanceStage3Tug(0,false);s.AdvanceStage3Tug(0,true);}
        s.SetPaused(true);Assert.IsFalse(s.TryRevealStage3Spy());s.SetPaused(false);
        Assert.IsTrue(s.TryRevealStage3Spy());Assert.IsFalse(s.TryRevealStage3Spy());Assert.IsTrue(s.Stage3Tug.IdentityRevealed);
        s.TryForceFailure();s.RetryChapter(true);s.StartChapter();Assert.IsFalse(s.Stage3Tug.IdentityRevealed);
    }
    static Type RuntimeType(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Cooking."+name)).First(t=>t!=null);
    static object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name).Invoke(obj,args);
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready){float end=Time.realtimeSinceStartup+45;while(!ready() && Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(ready());}
    [UnityTest] public IEnumerator KitchenCanBuildLettuceOnlyMiddleBreadAndBunlessOrders()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();
        yield return KitchenJourney();yield return new ExitPlayMode();
    }
    static IEnumerator KitchenJourney()
    {
        Application.runInBackground=true;Time.captureFramerate=60;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsNotNull(flow);
        yield return Load("Stage3_Start");
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && Stage1Run.Instance?.Batch!=null &&
            Stage1Run.Instance.hud!=null && Camera.main!=null && flow.CanAcceptActions);yield return null;yield return null;
        var run=Stage1Run.Instance;run.hud.OpenOrders();yield return null;Stage3TugPlayTests.Capture("KitchenSabotageOrders");run.hud.CloseOrders();
        var inventory=Object.FindFirstObjectByType(RuntimeType("KitchenPattyInventory"));
        var trayType=RuntimeType("PattyTrayStock");var tray=trayType.GetProperty("Instance").GetValue(null);
        for(int i=0;i<2;i++)Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));Call(inventory,"MoveAllCookedPattiesTo",tray);
        var overlayType=RuntimeType("BurgerAssemblyOverlay");var assemblyType=RuntimeType("BurgerAssemblyController");
        Assert.IsTrue((bool)overlayType.GetMethod("TryOpen").Invoke(null,null));yield return null;
        var assembly=Object.FindFirstObjectByType(assemblyType);
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        run.hud.OpenOrders();yield return null;yield return null;Stage3TugPlayTests.Capture("AssemblySabotageOrders");Stage3TugPlayTests.Capture("AssemblySabotageOrdersSmall",960,540);
        yield return null;yield return null;
        var orderRect=(RectTransform)run.hud.ordersPanel.transform;
        Assert.AreEqual(Stage1OrderBoard.KitchenPanelHeight,orderRect.rect.height);
        var scroll=run.hud.ordersPanel.GetComponentInChildren<ScrollRect>();
        Assert.LessOrEqual(scroll.content.rect.height,scroll.viewport.rect.height+1,"특수 주문 재료가 첫 화면 안에 들어간다");
        var finish=(Button)assemblyType.GetProperty("TutorialFinishButton").GetValue(assembly);
        var finishBounds=DeliveryUiLayout.Bounds((RectTransform)finish.transform,(RectTransform)run.hud.transform);
        Assert.IsTrue(((RectTransform)run.hud.transform).rect.Contains(finishBounds.min) && ((RectTransform)run.hud.transform).rect.Contains(finishBounds.max),"완성 버튼 화면 내 영역: "+finishBounds);
        Assert.IsFalse(finishBounds.Overlaps(
            DeliveryUiLayout.Bounds(orderRect,(RectTransform)run.hud.transform)),"주문서를 보면서도 완성 버튼이 가려지지 않는다: finish="+finishBounds+", order="+DeliveryUiLayout.Bounds(orderRect,(RectTransform)run.hud.transform)+", canvas="+((RectTransform)finish.GetComponentInParent<Canvas>().transform).rect+", scale="+finish.GetComponentInParent<Canvas>().transform.lossyScale+", controls="+Object.FindFirstObjectByType<BurgerAssemblyHud>()?.isActiveAndEnabled);
        var ingredientPoint=(Vector3)assemblyType.GetMethod("MapPoint",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(assembly,new object[]{new Vector2(350,480)});
        Assert.IsFalse((bool)assemblyType.GetMethod("IsPointerOverUI",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(assembly,new object[]{(Vector2)Camera.main.WorldToScreenPoint(ingredientPoint)}),"양상추 통을 주문서가 가리지 않는다");
        run.hud.CloseOrders();
        foreach(var order in Data().NeighborhoodProfiles().Take(3)) {
            Assert.IsTrue((bool)Call(assembly,"SelectDraft",0));
            foreach(var id in order.expected.burgers[0].layers) {
                int target=(int)Ingredient(id);if(target==10)target=9;
                int selected=(int)assemblyType.GetProperty("SelectedIngredientIndex").GetValue(assembly);
                Call(assembly,"SelectIngredient",target-selected);
                int before=(int)assemblyType.GetProperty("LayerCount").GetValue(assembly);
                int stored=(int)inventory.GetType().GetProperty("Count").GetValue(inventory);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));InputSystem.Update();((Component)assembly).SendMessage("Update");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
                Assert.AreEqual(before+1,(int)assemblyType.GetProperty("LayerCount").GetValue(assembly),"윗번 뒤에도 F는 재료를 올린다: "+id);
                Assert.AreEqual(stored,(int)inventory.GetType().GetProperty("Count").GetValue(inventory),"F는 완성품을 저장하지 않는다");
            }
            Assert.IsTrue((bool)assemblyType.GetProperty("CanCompleteBurger").GetValue(assembly),order.requestText);
            ((Button)assemblyType.GetProperty("TutorialFinishButton").GetValue(assembly)).onClick.Invoke();
            Assert.AreEqual(0,(int)assemblyType.GetProperty("LayerCount").GetValue(assembly),"실제 완성 버튼 뒤 다음 도마를 준비한다");
        }
        Call(Object.FindFirstObjectByType(overlayType),"Close");yield return null;
        Assert.AreEqual(3,(int)inventory.GetType().GetProperty("Count").GetValue(inventory));
        InputSystem.RemoveDevice(keyboard);
        Time.captureFramerate=0;
    }
}
