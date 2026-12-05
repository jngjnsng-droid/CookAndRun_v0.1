using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public sealed class DeliveryBagContentsTests
{
    static object Field(object target,string name)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(target);
    static string Snapshot(DeliveryItemList list)=>string.Join("|",list.rows.Where(r=>r.root.activeSelf).Select(r=>r.label.text+":"+r.quantity.text));
    static IEnumerator Load(string scene){var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;yield return null;}
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+35;while(!ready() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(ready(),"씬 준비 시간 초과");
    }
    static Meal ThreeBurgers()
    {
        var meal=new Meal();meal.foods.Add(new Amount("burger","햄버거",3));
        foreach(var id in new[]{"cola","cola-bottle","zero-cola","zero-cola-bottle"})meal.foods.Add(new Amount(id,id));
        for(int i=0;i<3;i++)meal.burgers.Add(new Burger {ingredients={new Amount("bun","빵",2),new Amount("patty","패티"),new Amount("cheese","치즈",i+2),new Amount("lettuce","양상추"),new Amount("tomato","토마토"),new Amount("onion","양파")}});
        return meal;
    }
    [UnityTest] public IEnumerator SharedKitchenDrinksAndPinnedActualIngredientsSurviveHoverAndBagChanges()
    {
        yield return new EnterPlayMode();yield return Journey();yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        GameplayLoadingBridge.SceneLoader=Load;var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);yield return null;yield return null;
        var inventory=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c=>c.GetType().Name=="KitchenInventoryView");
        var sprites=(Sprite[])Field(inventory,"itemSprites");var drinks=Enumerable.Range(0,4).Select(i=>sprites[(int)FoodItem.ColaCan+i]).ToArray();
        var art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");var ids=new[]{"cola","cola-bottle","zero-cola","zero-cola-bottle"};
        for(int i=0;i<4;i++){Assert.IsNotNull(drinks[i]);Assert.AreSame(drinks[i],art.Food(ids[i]),"주방/배달 Sprite 동일 참조: "+ids[i]);}
        Assert.AreEqual(4,drinks.Distinct().Count());
        var run=Stage1Run.Instance;run.hud?.CloseOrders();
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="bag-many",contents=ThreeBurgers()},run.AttemptToken));
        var changed=new Meal();changed.foods.Add(new Amount("burger","햄버거"));changed.burgers.Add(new Burger {ingredients={new Amount("bun","빵",2),new Amount("onion","양파",3)}});
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="bag-changed",contents=changed},run.AttemptToken));
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id="bag-no-burger",contents=new Meal {foods={new Amount("zero-cola-bottle","제로 콜라 페트")}}},run.AttemptToken));
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();c.playerBody.simulated=false;c.player.position=c.doorstep.position;yield return null;
        c.SendMessage("OpenOrder");c.ChooseDelivery(DeliveryAction.Door);c.SelectBag("bag-many");
        var list=c.view.contents;string initial=Snapshot(list);
        for(int i=1;i<=3;i++)StringAssert.Contains("햄버거 "+i,initial);
        Assert.Greater(list.rows.Count(r=>r.root.activeSelf),16,"모든 햄버거를 같은 스크롤에 표시");
        StringAssert.Contains("치즈:×2",initial);StringAssert.Contains("치즈:×4",initial);
        yield return null;yield return null;
        for(int i=0;i<4;i++) {
            Assert.IsNotNull(drinks[i],"주방 씬 해제 후 공용 Sprite 유지");
            var row=list.foodRows.Single(r=>r.root.activeSelf && r.root.GetComponent<DeliveryFoodHover>()!=null && r.icon.sprite==drinks[i]);
            Assert.AreSame(drinks[i],row.icon.sprite);Assert.IsTrue(row.icon.preserveAspect);
        }
        Assert.Greater(list.content.rect.height,list.scroll.viewport.rect.height);
        list.scroll.verticalNormalizedPosition=.35f;float scrollPosition=list.scroll.verticalNormalizedPosition;
        foreach(var row in list.foodRows.Where(r=>r.root.activeSelf)) {
            var hover=row.root.GetComponent<DeliveryFoodHover>();var pointer=new PointerEventData(EventSystem.current);
            hover.OnPointerEnter(pointer);hover.OnPointerClick(pointer);hover.OnPointerExit(pointer);
            Assert.AreEqual(initial,Snapshot(list));Assert.That(list.scroll.verticalNormalizedPosition,Is.EqualTo(scrollPosition).Within(.01f));
        }
        yield return null;Assert.AreEqual(initial,Snapshot(list));
        c.SelectBag("bag-changed");string next=Snapshot(list);
        StringAssert.Contains("양파:×3",next);StringAssert.Contains("빵:×2",next);
        StringAssert.DoesNotContain("치즈",next);Assert.AreEqual("햄버거 1",list.burgerLabel.text);
        Assert.IsNull(list.HoveredFoodId);Assert.That(list.content.anchoredPosition.y,Is.EqualTo(0).Within(.01f));
        c.SelectBag("bag-no-burger");Assert.AreEqual("햄버거 없음",list.burgerLabel.text);Assert.AreEqual("",Snapshot(list));
        Assert.IsFalse(list.rows.Any(r=>r.root.activeSelf));Assert.AreEqual(3,run.Batch.Delivery.BagCount,"표시/호버는 봉투를 소비하지 않음");
        c.Close();
    }
    [UnityTearDown] public IEnumerator Cleanup(){GameplayLoadingBridge.SceneLoader=null;if(Application.isPlaying)yield return new ExitPlayMode();}
}
