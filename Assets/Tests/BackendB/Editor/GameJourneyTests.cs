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
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class GameJourneyTests
{
    static readonly BurgerIngredient[] Recipe={BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Cheese,BurgerIngredient.Lettuce,BurgerIngredient.Tomato,BurgerIngredient.TopBun};
    [Test] public void PackedFoodKeepsActualIngredientsAndTransfersOnlyAcceptedBags()
    {
        var source=new KitchenInventoryState(8);
        Assert.IsTrue(source.TryAddBurger(new BurgerRecipe(Recipe),n=>true));
        Assert.IsTrue(source.TryAdd(FoodItem.ColaCan));Assert.IsTrue(source.TryAdd(FoodItem.FrenchFries));
        var packing=new PackingState();Assert.AreEqual(3,packing.Deposit(source));
        Assert.IsTrue(packing.TryPack(new[]{0,1,2},out var original));
        var bag=PackedBagAdapter.Convert(original);
        Assert.AreEqual(original.Id,bag.id);Assert.AreEqual(3,bag.contents.foods.Count);
        Assert.AreEqual(2,bag.contents.burgers[0].ingredients.Single(a=>a.id=="bun").count);
        Assert.AreEqual(0,packing.TransferAccepted(b=>false));Assert.AreEqual(1,packing.Bags.Count);
        var session=new DeliverySession();
        Assert.AreEqual(1,packing.TransferAccepted(b=>{
            Assert.AreEqual(0,packing.TransferAccepted(_=>true));
            return session.AddBag(PackedBagAdapter.Convert(b));
        }));
        Assert.AreEqual(0,packing.Bags.Count);Assert.AreEqual(1,session.BagCount);
        Assert.AreEqual(0,packing.TransferAccepted(_=>true));
    }
    [Test] public void WrongIngredientAndDifferentColaAreNotSilentlyCorrected()
    {
        var source=new KitchenInventoryState(8);
        source.TryAddBurger(new BurgerRecipe(Recipe.Concat(new[]{BurgerIngredient.Onion})),n=>true);
        source.TryAdd(FoodItem.ZeroColaBottle);
        var packing=new PackingState();packing.Deposit(source);packing.TryPack(new[]{0,1},out var p);
        var actual=PackedBagAdapter.Convert(p);
        Assert.IsTrue(actual.contents.burgers[0].ingredients.Any(a=>a.id=="onion"));
        Assert.IsTrue(actual.contents.foods.Any(a=>a.id=="zero-cola-bottle"));
        Assert.IsFalse(actual.contents.foods.Any(a=>a.id=="cola"));
    }
    static Type RuntimeType(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name).Invoke(target,args);
    static void Capture(string name,int width=1920,int height=1080)
    {
        RuntimeType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene")
            .Invoke(null,new object[]{"Documentation/GameFlowCheck/"+name+".png",width,height});
    }
    static IEnumerator Until(Func<bool> condition,string message,float seconds=40)
    {
        float end=Time.realtimeSinceStartup+seconds;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),message);
    }
    static void DeliverTutorial(TutorialDeliveryController c,string bag)
    {
        c.player.position=c.doorstep.position;c.reactionSeconds=.05f;
        c.SendMessage("OpenOrder");Assert.IsTrue(c.ActivateInteractionSlot(3));
        c.SelectBag(bag);c.OpenConfirmation();c.Confirm();Assert.IsNotNull(c.LastResult);
    }
    [UnityTest] public IEnumerator MenuTutorialRetryCookingPackingAndStage1RoundTrip()
    {
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator OriginalMenuStillStartsKitchenDirectly()
    {
        yield return new EnterPlayMode();
        var loading=SceneManager.LoadSceneAsync("MainMenuScene");while(!loading.isDone)yield return null;yield return null;
        var type=RuntimeType("MainMenuManager");var menu=Object.FindFirstObjectByType(type);
        Assert.IsNotNull(menu);Assert.IsNull(Object.FindFirstObjectByType(RuntimeType("MainPlayMenuManager")));
        type.GetField("fadeDuration").SetValue(menu,0f);Call(menu,"GameStart");
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen","original menu must still start Kitchen directly");
        Assert.IsNull(Stage1Run.Instance);Assert.AreEqual("MainMenuScene",Flow.Instance.MenuSceneName);
        yield return new ExitPlayMode();
    }
    static Rect ScreenBounds(RectTransform rect)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);
        var canvas=rect.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var min=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);var max=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    static void CheckKitchenLayout(Stage1HUD hud)
    {
        Canvas.ForceUpdateCanvases();hud.RefreshResponsiveLayout();Canvas.ForceUpdateCanvases();
        var inventory=GameObject.Find("CookInven").GetComponent<RectTransform>();
        Assert.Greater(ScreenBounds((RectTransform)hud.navigation.transform).yMin,ScreenBounds(inventory).yMax,"navigation must stay above completed-food inventory");
    }
    static IEnumerator Journey()
    {
        var loading=SceneManager.LoadSceneAsync("MainPlay");while(!loading.isDone)yield return null;yield return null;
        var menuType=RuntimeType("MainPlayMenuManager");var menu=Object.FindFirstObjectByType(menuType);
        Assert.IsNotNull(menu,"type="+menuType.AssemblyQualifiedName+" objects="+string.Join(",",Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(m=>m.name+":"+m.GetType().AssemblyQualifiedName)));menuType.GetField("fadeDuration").SetValue(menu,0f);Call(menu,"GameStart");
        yield return Until(()=>SceneManager.GetActiveScene().name=="Tutorial_delivery","menu must open tutorial");yield return null;
        yield return Until(()=>!CookAndRun.Progression.GameplayLoadingBridge.IsTransitionActive && !Flow.Instance.IsSwitchingScene,"tutorial transition finishes before synthetic input");
        Assert.IsNull(Stage1Run.Instance);Assert.IsFalse(Flow.Instance.HasRun);Assert.AreEqual("MainPlay",Flow.Instance.MenuSceneName);
        var tutorial=Object.FindFirstObjectByType<TutorialDeliveryController>();
        DeliverTutorial(tutorial,tutorial.data.practiceBags[0].id);Assert.IsFalse(tutorial.LastResult.Success);
        yield return Until(()=>tutorial.ReactionFinished,"failed delivery reaction");
        tutorial.AcknowledgeResult();tutorial.ReturnToShop();
        yield return Until(()=>tutorial==null,"failed tutorial must reload");yield return null;
        yield return Until(()=>!CookAndRun.Progression.GameplayLoadingBridge.IsTransitionActive,"retry transition finishes before synthetic input");
        tutorial=Object.FindFirstObjectByType<TutorialDeliveryController>();Assert.IsNotNull(tutorial);
        Assert.IsNull(Stage1Run.Instance);Assert.IsNull(tutorial.LastResult);
        DeliverTutorial(tutorial,tutorial.data.practiceBags.First(b=>DeliveryJudge.Compare(tutorial.data.order,b.contents,DeliveryAction.Door).Count==0).id);Assert.IsTrue(tutorial.LastResult.Success);
        yield return Until(()=>tutorial.ReactionFinished,"successful delivery reaction");
        tutorial.AcknowledgeResult();tutorial.ReturnToShop();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen","successful tutorial must enter kitchen");yield return null;
        var run=Stage1Run.Instance;Assert.IsNotNull(run);Assert.IsFalse(run.practiceMode);
        Assert.AreEqual(3,run.Batch.OrderIds.Length);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        var opening=Object.FindFirstObjectByType(RuntimeType("CookAndRun.Opening.KitchenOpening")) as MonoBehaviour;
        Assert.IsNotNull(opening);
        yield return Until(()=>Flow.Instance.Session.LoadingDepth==0,"opening and fades release loading");
        Assert.Greater(Flow.Instance.Session.RemainingSeconds,175);
        opening.SendMessage("CheckOrder");yield return null;
        Assert.IsTrue(run.hud.ordersPanel.activeSelf);
        Capture("KitchenOrders");
        double before=Flow.Instance.Session.RemainingSeconds;yield return new WaitForSecondsRealtime(.2f);
        Assert.Less(Flow.Instance.Session.RemainingSeconds,before);run.hud.CloseOrders();
        var inventory=Object.FindFirstObjectByType(RuntimeType("CookAndRun.Cooking.KitchenPattyInventory"));
        var trayType=RuntimeType("CookAndRun.Cooking.PattyTrayStock");var tray=trayType.GetProperty("Instance").GetValue(null);
        var pack=Object.FindFirstObjectByType(RuntimeType("CookAndRun.Cooking.PackingController"));
        Assert.IsNotNull(pack);
        // Feed completed food through the actual inventory/tray/packing APIs. Grill/assembly rules have their own regression tests.
        for(int i=0;i<3;i++){
            Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));Call(inventory,"MoveAllCookedPattiesTo",tray);
            Func<int,bool> consume=n=>(bool)Call(tray,"TryConsume",n);
            Assert.IsTrue((bool)inventory.GetType().GetMethod("TryStoreBurger").Invoke(null,new object[]{new BurgerRecipe(Recipe),consume}));
            Assert.IsTrue((bool)Call(inventory,"TryAddItem",FoodItem.ColaCan));Assert.IsTrue((bool)Call(inventory,"TryAddItem",FoodItem.FrenchFries));
            if(i==0) {
                yield return null;CheckKitchenLayout(run.hud);
                Capture("KitchenInventoryWide");Capture("KitchenInventoryTall",1280,900);yield return null;
            }
            var player=Object.FindFirstObjectByType(RuntimeType("PlayerMovement")) as Component;
            var table=(Vector3)pack.GetType().GetField("table",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(pack);
            player.transform.position=new Vector3(table.x,player.transform.position.y,player.transform.position.z);yield return null;
            Assert.AreEqual(3,Call(pack,"TryDeposit"));Assert.IsTrue((bool)Call(pack,"SetOpen",true));
            int extraLoading=Flow.Instance.BeginLoading();
            Assert.IsFalse((bool)Call(pack,"ToggleSelection",0));Flow.Instance.EndLoading(extraLoading);
            Assert.IsFalse(CookAndRun.Progression.GameplayLoadingBridge.CanUseOwnedOverlay(run.AttemptToken-1));
            if(i==0) {yield return null;Capture("PackingFoods");}
            for(int slot=0;slot<3;slot++)Assert.IsTrue((bool)Call(pack,"ToggleSelection",slot));
            Assert.IsTrue((bool)Call(pack,"TryPackSelected"));Assert.IsTrue((bool)Call(pack,"SetOpen",false));
        }
        var state=(PackingState)pack.GetType().GetProperty("State").GetValue(pack);
        Assert.AreEqual(3,state.Bags.Count);var ids=state.Bags.Select(b=>b.Id).ToArray();
        Assert.IsTrue(run.Travel("Stage1_Delivery"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage1_Delivery" && !Flow.Instance.IsSwitchingScene,"packed food departure");yield return null;
        CollectionAssert.AreEquivalent(ids,run.Batch.Delivery.BagIds);Assert.AreEqual(0,state.Bags.Count);
        string orderId=run.Batch.OrderIds[0];var order=run.Batch.Delivery.ReadOrder(orderId);
        Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(orderId,ids[0],order.required,run.Batch.Delivery.Revision,true,
            r=>run.Settle(r,run.Batch.Rooms[0],run.AttemptToken),null,out var result,out _));Assert.IsTrue(result.Success);
        Flow.Instance.PublishStage1Settlement();Assert.AreEqual(8000,Flow.Instance.Session.ChapterRevenue);
        Assert.IsTrue(run.Travel("Kitchen"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !Flow.Instance.IsSwitchingScene,"return kitchen");yield return null;
        Assert.AreEqual(2,run.Batch.Delivery.BagCount);Assert.IsTrue(run.Batch.Delivery.IsCompleted(orderId));
        Assert.AreEqual(0,state.Bags.Count);Assert.AreEqual(8000,Flow.Instance.Session.ChapterRevenue);
        yield return Until(()=>Flow.Instance.CanAcceptActions,"return fade releases its own loading token");
        yield return null;
        pack=Object.FindFirstObjectByType(RuntimeType("CookAndRun.Cooking.PackingController"));
        Assert.AreEqual(2,pack.GetType().GetProperty("TotalBagCount").GetValue(pack));
        Assert.IsFalse(run.hud.ordersPanel.activeSelf,"delivery return must not reopen all orders");
        // Loose food from a failed attempt must not survive the retry, but normal trips above preserved bags.
        state=(PackingState)pack.GetType().GetProperty("State").GetValue(pack);
        var leftovers=new KitchenInventoryState(8);leftovers.TryAdd(FoodItem.ColaCan);state.Deposit(leftovers);
        int oldAttempt=run.AttemptToken;
        Flow.Instance.Session.AdvanceTime(Flow.Instance.Session.RemainingSeconds-.02);
        yield return Until(()=>run.Ended,"time limit ends the attempt",3);
        run.Retry();
        yield return Until(()=>run.AttemptToken!=oldAttempt && Flow.Instance.CanAcceptActions && SceneManager.GetActiveScene().name=="Kitchen","retry returns to cooking");yield return null;
        pack=Object.FindFirstObjectByType(RuntimeType("CookAndRun.Cooking.PackingController"));
        state=(PackingState)pack.GetType().GetProperty("State").GetValue(pack);
        Assert.AreEqual(0,state.Count);Assert.AreEqual(0,state.Bags.Count);Assert.AreEqual(0,run.Batch.Delivery.BagCount);
        Assert.AreEqual(0,Flow.Instance.Session.ChapterRevenue);Assert.Greater(Flow.Instance.Session.RemainingSeconds,175);
        Assert.IsFalse(run.Travel("Stage1_Delivery"),"real departure requires a packed bag");
        Assert.IsTrue(run.hud.ordersPanel.activeSelf,"a new attempt still presents its initial orders");run.hud.CloseOrders();
        inventory=Object.FindFirstObjectByType(RuntimeType("CookAndRun.Cooking.KitchenPattyInventory"));
        tray=trayType.GetProperty("Instance").GetValue(null);
        Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));Call(inventory,"MoveAllCookedPattiesTo",tray);
        Flow.Instance.LoadGameplayScene("Making_Burger");
        yield return Until(()=>SceneManager.GetActiveScene().name=="Making_Burger" && Flow.Instance.CanAcceptActions,"assembly scene ready");yield return null;
        Canvas.ForceUpdateCanvases();run.hud.RefreshResponsiveLayout();Canvas.ForceUpdateCanvases();
        var finish=GameObject.Find("Finish_Making_Burger_UI").GetComponent<RectTransform>();
        Assert.IsFalse(ScreenBounds((RectTransform)run.hud.status.transform.parent).Overlaps(ScreenBounds(finish)),"stage timer must not cover hamburger completion button");
        Capture("BurgerFinishWide");Capture("BurgerFinishTall",1280,900);
        // Use the actual assembly API and completion button; a scene-load-only check misses this regression.
        var assembly=Object.FindFirstObjectByType(RuntimeType("CookAndRun.Cooking.BurgerAssemblyController"));
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient")); // bottom bun
        Call(assembly,"SelectIngredient",-9);Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        Call(assembly,"SelectIngredient",9);Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        yield return null;
        var complete=finish.GetComponent<UnityEngine.UI.Button>();Assert.IsTrue(complete.interactable);complete.onClick.Invoke();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && Flow.Instance.CanAcceptActions,"completed burger returns to kitchen");yield return null;yield return null;
        Assert.IsFalse(run.hud.ordersPanel.activeSelf,"finishing a burger must not reopen all orders");
        run.hud.orders.onClick.Invoke();Assert.IsTrue(run.hud.ordersPanel.activeSelf,"manual order inspection must still work");run.hud.CloseOrders();
        Flow.Instance.ReturnToMenu();
        yield return Until(()=>SceneManager.GetActiveScene().name=="MainPlay" && !Flow.Instance.IsSwitchingScene,"full game must return to MainPlay");yield return null;
        Assert.IsNull(Stage1Run.Instance);Assert.IsFalse(Flow.Instance.HasRun);
    }
}
