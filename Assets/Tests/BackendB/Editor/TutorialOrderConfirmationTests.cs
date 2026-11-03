using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public sealed class TutorialOrderConfirmationTests
{
    const string TutorialPath="Assets/Codes/BackendB/TutorialZeroCola.asset";
    TutorialDeliveryController OpenTutorial()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        var controller=Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.IsNotNull(controller);Assert.AreEqual(TutorialPath,AssetDatabase.GetAssetPath(controller.data));
        controller.player.position=controller.doorstep.position;
        typeof(TutorialDeliveryController).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(controller,null);
        typeof(TutorialDeliveryController).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(controller,null);
        return controller;
    }
    [TearDown] public void Cleanup() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);

    [Test] public void TutorialUsesZeroCanWhileStage1KeepsItsOriginalNormalCan()
    {
        var tutorial=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>(TutorialPath);
        Assert.AreEqual("zero-cola",tutorial.order.expected.foods.Single(f=>f.id.Contains("cola")).id);
        Assert.AreEqual("제로 콜라 캔",tutorial.order.expected.foods.Single(f=>f.id=="zero-cola").label);
        Assert.IsFalse(tutorial.practiceBags.SelectMany(b=>b.contents.foods).Any(f=>f.id=="cola"));
        var correct=tutorial.practiceBags.Single(b=>b.id=="봉투-03");
        Assert.IsEmpty(DeliveryJudge.Compare(tutorial.order,correct.contents,DeliveryAction.Door));
        Assert.IsNotEmpty(DeliveryJudge.Compare(tutorial.order,tutorial.practiceBags.Single(b=>b.id=="봉투-02").contents,DeliveryAction.Door));
        EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Start.unity");
        var run=Object.FindFirstObjectByType<Stage1Run>();
        Assert.AreSame(tutorial,run.tutorialSource);
        Assert.AreEqual("Assets/Codes/BackendB/TutorialPractice.asset",AssetDatabase.GetAssetPath(run.recipeSource));
        Assert.IsTrue(run.recipeSource.order.expected.foods.Any(f=>f.id=="cola"));
        Assert.IsFalse(run.recipeSource.order.expected.foods.Any(f=>f.id=="zero-cola"));
    }

    [TestCase(FoodItem.ColaCan,"cola",false)]
    [TestCase(FoodItem.ColaBottle,"cola-bottle",false)]
    [TestCase(FoodItem.ZeroColaCan,"zero-cola",true)]
    [TestCase(FoodItem.ZeroColaBottle,"zero-cola-bottle",false)]
    public void ActualPackedDrinkIdentityIsKeptAndOnlyZeroCanMatches(FoodItem item,string id,bool matches)
    {
        var source=new KitchenInventoryState(8);Assert.IsTrue(source.TryAdd(item));
        var packing=new PackingState();Assert.AreEqual(1,packing.Deposit(source));
        Assert.IsTrue(packing.TryPack(new[]{0},out var packed));
        var actual=PackedBagAdapter.Convert(packed).contents;
        Assert.AreEqual(id,actual.foods.Single().id);
        var order=new DeliveryOrder {orderId="drink",customerId="customer",destinationId="door",required=DeliveryAction.Door,
            expected=new Meal {foods={new Amount("zero-cola","제로 콜라 캔")}}};
        Assert.AreEqual(matches,DeliveryJudge.Compare(order,actual,DeliveryAction.Door).Count==0);
    }

    [Test] public void ConfirmationReadsRealSelectionAndReselectionWithoutShowingInternalId()
    {
        var controller=OpenTutorial();var view=controller.view;var originalFont=view.confirmationBag.font;
        typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(controller,null);
        controller.ChooseDelivery(DeliveryAction.Door);controller.SelectBag("봉투-03");controller.OpenConfirmation();
        StringAssert.Contains("햄버거 ×1",view.confirmationBag.text);
        StringAssert.Contains("제로 콜라 캔 ×1",view.confirmationBag.text);
        StringAssert.DoesNotContain("봉투-03",view.confirmationBag.text);
        Canvas.ForceUpdateCanvases();Assert.LessOrEqual(view.confirmationBag.preferredHeight,view.resultScroll.viewport.rect.height,"기본 세 품목은 내용 칸에 모두 표시");
        foreach(var size in new[]{new Vector2Int(1280,900),new Vector2Int(1920,1080),new Vector2Int(720,1280)})
            DeliveryPlayTests.Capture(view,"SelectedContents-"+size.x+"x"+size.y,size.x,size.y);
        controller.OpenBag();Assert.AreSame(view.body.rectTransform,view.resultScroll.content);
        controller.SelectBag("봉투-02");controller.OpenConfirmation();
        StringAssert.DoesNotContain("제로 콜라",view.confirmationBag.text);
        StringAssert.Contains("감자튀김 ×1",view.confirmationBag.text);
        Assert.AreEqual(5,controller.RemainingBags);Assert.IsNull(controller.LastResult);
        Assert.AreSame(originalFont,view.confirmationBag.font);
        view.Hide();Assert.AreSame(view.body.rectTransform,view.resultScroll.content);
        Assert.AreSame(view.window.transform,view.confirmationBag.transform.parent);
    }

    [Test] public void ConfirmationGroupsActualIdsAndScrollsLongContentsInsideExistingMask()
    {
        var controller=OpenTutorial();var view=controller.view;
        var bag=new Bag {id="internal-guid-2e3e87d3-0000-4455-9666-09abc1234567",contents=new Meal {foods={
            new Amount("burger","햄버거"),new Amount("cola","혼동되는 이름"),new Amount("cola-bottle","콜라"),
            new Amount("zero-cola","제로"),new Amount("zero-cola","제로",2),new Amount("zero-cola-bottle","제로"),
            new Amount("fries","감자튀김"),new Amount("long-food",new string('가',90))}}};
        view.ShowConfirmation(bag,DeliveryAction.Door);Canvas.ForceUpdateCanvases();
        string summary=view.confirmationBag.text;
        foreach(var line in new[]{"햄버거 ×1","일반 콜라 캔 ×1","일반 콜라 페트 ×1","제로 콜라 캔 ×3","제로 콜라 페트 ×1"})StringAssert.Contains(line,summary);
        StringAssert.DoesNotContain(bag.id,summary);StringAssert.DoesNotContain(bag.id,view.body.text);
        Assert.AreSame(view.confirmationBag.rectTransform,view.resultScroll.content);
        Assert.IsNotNull(view.resultScroll.viewport.GetComponent<RectMask2D>());
        Assert.Greater(view.resultScroll.content.rect.height,view.resultScroll.viewport.rect.height);
        Assert.AreEqual(246,view.resultScroll.viewport.rect.width,.01);
        Assert.AreEqual(44,view.resultScroll.viewport.rect.height,.01);
        Assert.IsTrue(view.resultScroll.vertical);
        view.resultScroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();
        Assert.AreEqual(0,view.resultScroll.verticalNormalizedPosition,.01);
        DeliveryPlayTests.Capture(view,"SelectedContentsLong",1280,900);
        view.ShowConfirmation(new Bag {id="other-internal-id",contents=new Meal {foods={new Amount("fries","감자튀김",2)}}},DeliveryAction.Hand);
        Assert.AreEqual("감자튀김 ×2",view.confirmationBag.text);
        Assert.AreEqual(0,view.resultScroll.content.anchoredPosition.y,.01); // 스크롤 불필요한 짧은 내용도 위에서 시작
        view.Hide();Assert.AreSame(view.body.rectTransform,view.resultScroll.content);
    }
}
