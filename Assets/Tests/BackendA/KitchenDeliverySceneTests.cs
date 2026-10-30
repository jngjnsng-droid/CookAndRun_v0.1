using System;
using System.Collections;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class KitchenDeliverySceneTests
{
    [TearDown] public void ClearTransferAfterPlay() { KitchenDeliveryTransfer.Packing = null; }
    static Type CookingType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method).Invoke(target, args);
    [UnityTest] public IEnumerator KitchenPackingDepartureDeliveryAndReturnKeepRealStock()
    {
        yield return new EnterPlayMode();
        // 오프닝 연출만 생략한다. 실제 주방 인벤토리/포장 요청과 저장된 배달 씬은 그대로 실행한다.
        CookingType("CookAndRun.Opening.KitchenOpening").GetField("played",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,true);
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Kitchen.unity",new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        float deadline = Time.realtimeSinceStartup + 10;
        var flow = GameFlowController.EnsureExists();
        while(!flow.CanAcceptActions && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(flow.CanAcceptActions, Is.True, "주방 페이드 종료 후 입력 허용");
        var packingType = CookingType("CookAndRun.Cooking.PackingController");
        var packing = Object.FindFirstObjectByType(packingType) as Component;
        var inventoryType = CookingType("CookAndRun.Cooking.KitchenPattyInventory");
        var inventory = Object.FindFirstObjectByType(inventoryType);
        var recipe = new BurgerRecipe(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Cheese,BurgerIngredient.Lettuce,BurgerIngredient.Tomato,BurgerIngredient.TopBun});
        Assert.That(inventoryType.GetMethod("TryStoreBurger").Invoke(null,new object[]{recipe,new Func<int,bool>(_=>true)}),Is.True);
        Assert.That(Call(inventory,"TryAddItem",FoodItem.ColaCan),Is.True);
        Assert.That(Call(inventory,"TryAddItem",FoodItem.FrenchFries),Is.True);
        var player = Object.FindFirstObjectByType(CookingType("PlayerMovement")) as Component;
        var point = (Vector3)packingType.GetField("table",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(packing);
        player.transform.position = point;
        // 다른 조리대의 F 우선권을 갱신한다.
        yield return null;
        Assert.That(Call(packing,"TryStartTutorialDelivery"),Is.False,"포장 전 빈 가방 출발 거절");
        Assert.That(Call(packing,"TryDeposit"),Is.EqualTo(3));
        Assert.That(Call(packing,"SetOpen",true),Is.True);
        for(int i=0;i<3;i++) Assert.That(Call(packing,"ToggleSelection",i),Is.True,"자신의 포장 창 잠금 중에도 음식 선택 허용");
        Assert.That(Call(packing,"TryPackSelected"),Is.True);
        Assert.That(Call(packing,"TryStartTutorialDelivery"),Is.False,"열린 포장 창에서 출발 거절");
        var stock = KitchenDeliveryTransfer.Packing;
        string bagId = stock.Bags[0].Id;
        Assert.That(Call(packing,"SetOpen",false),Is.True);
        Assert.That(Call(packing,"TryStartTutorialDelivery"),Is.True);
        deadline = Time.realtimeSinceStartup+10;
        while((SceneManager.GetActiveScene().name!="Tutorial_delivery" || flow.IsLoading) && Time.realtimeSinceStartup<deadline) yield return null;
        yield return null;
        var delivery = Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.That(delivery,Is.Not.Null);
        Assert.That(delivery.RemainingBags,Is.EqualTo(1),"연습 봉투 대신 실제 봉투만 등록");
        Assert.That(KitchenDeliveryTransfer.Packing,Is.SameAs(stock));
        delivery.playerMovement.enabled=false; delivery.playerBody.simulated=false;
        delivery.player.position=delivery.doorstep.position;
        delivery.SendMessage("OpenOrder"); delivery.ChooseDelivery(DeliveryAction.Door);
        delivery.SelectBag(bagId); delivery.OpenConfirmation();
        delivery.Close(); Assert.That(stock.Bags.Count,Is.EqualTo(1),"확정 취소는 소비하지 않음");
        delivery.SendMessage("OpenOrder"); delivery.ChooseDelivery(DeliveryAction.Door);
        delivery.SelectBag(bagId); delivery.OpenConfirmation(); delivery.Confirm(); delivery.Confirm();
        Assert.That(delivery.LastResult,Is.Not.Null);
        Assert.That(delivery.LastResult.Success,Is.True);
        Assert.That(stock.Bags.Count,Is.EqualTo(0));
        Assert.That(delivery.RemainingBags,Is.EqualTo(0));
        Assert.That(flow.LoadGameplayScene("Kitchen"),Is.True);
        deadline=Time.realtimeSinceStartup+10;
        while((SceneManager.GetActiveScene().name!="Kitchen" || flow.IsLoading) && Time.realtimeSinceStartup<deadline) yield return null;
        yield return null;
        Assert.That(KitchenDeliveryTransfer.Packing,Is.SameAs(stock));
        Assert.That(stock.Bags.Count,Is.EqualTo(0),"주방 복귀 시 전달 봉투가 부활하지 않음");
        yield return new ExitPlayMode();
    }
}
