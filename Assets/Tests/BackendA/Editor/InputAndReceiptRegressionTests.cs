using System;
using System.Collections;
using System.Linq;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class InputAndReceiptRegressionTests
{
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static Component Find(string name) => (Component)Object.FindFirstObjectByType(Runtime(name));
    static object Call(object target,string name,params object[] args) => target.GetType().GetMethod(name).Invoke(target,args);
    static object Read(object target,string name) => target.GetType().GetProperty(name).GetValue(target);
    static IEnumerator Until(Func<bool> condition, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while(!condition() && timer.Elapsed.TotalSeconds < 40)yield return null;
        Assert.IsTrue(condition(),"씬/입력 준비 시간 초과, 줄=" + line);
    }
    static IEnumerator Load(string name) {var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator StartTutorial(bool useShortcut=false)
    {
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(() => GameObject.Find("TutorialHint") != null);
        Find("CookAndRun.Opening.KitchenOpening").SendMessage("Skip");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        var opening=Find("CookAndRun.Opening.KitchenOpening");
        if(useShortcut) {
            yield return Until(()=>Stage1HUD.OpeningOrderReady && Stage1Run.Instance.hud.GetComponent<Canvas>().enabled);
            yield return Until(() => GameObject.Find("DialogueNext") != null);
            GameObject.Find("DialogueNext").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(Stage1Run.Instance.hud.ToggleOrders());
            Assert.IsTrue((bool)Read(opening,"IsOrderChecked"));
        } else ((Button)Read(opening,"OrderReceiptButton")).onClick.Invoke();
        Stage1Run.Instance.hud.CloseOrders();
        yield return Until(()=>flow.TutorialGuide.Step==TutorialGuideStep.Move);
    }
    static void KeyPress(Component target,Keyboard keyboard,Key key)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));InputSystem.Update();target.SendMessage("Update");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
    }
    [UnityTest] public IEnumerator AssemblyGuidesOrderReviewBeforeHighlightingIngredients()
    {
        yield return new EnterPlayMode();yield return OrderReviewJourney();yield return new ExitPlayMode();
    }
    static IEnumerator OrderReviewJourney()
    {
        yield return StartTutorial(true);
        Assert.IsTrue((bool)Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));
        yield return null;yield return null;
        var assembly=Find("CookAndRun.Cooking.BurgerAssemblyController");
        var hud=Stage1Run.Instance.hud;hud.CloseOrders();yield return null;yield return null;
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");
        var highlight=assembly.transform.Find("SelectionHighlight");Assert.IsNotNull(highlight);
        Assert.IsTrue((bool)Read(assembly,"TutorialNeedsOrderReview"));Assert.IsFalse(highlight.gameObject.activeSelf);
        var text=string.Join("\n",guide.GetComponentsInChildren<Text>().Select(t=>t.text));
        StringAssert.Contains("모든 재료가 하나씩",text);StringAssert.Contains("R 키",text);
        Assert.IsTrue(hud.ToggleOrders());yield return null;yield return null;
        Assert.IsFalse((bool)Read(assembly,"TutorialNeedsOrderReview"));Assert.IsTrue(highlight.gameObject.activeSelf);
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));yield return null;
        Assert.AreEqual(1,Read(assembly,"LayerCount"));Assert.IsTrue(hud.ordersPanel.activeSelf);
        Assert.IsTrue(highlight.gameObject.activeSelf);
        text=string.Join("\n",guide.GetComponentsInChildren<Text>().Select(t=>t.text));
        StringAssert.Contains("노란 테두리",text);
        Assert.IsTrue(hud.ToggleOrders());yield return null;yield return null;
        Assert.IsTrue((bool)Read(assembly,"TutorialNeedsOrderReview"));Assert.IsFalse(highlight.gameObject.activeSelf);
        Assert.AreEqual(1,Read(assembly,"LayerCount"),"접기는 조립한 재료를 변경하지 않는다");
    }
    [UnityTest] public IEnumerator TutorialBurgerUsesKeyboardLayersAndTheDisplayedFinishButton()
    {
        yield return new EnterPlayMode();yield return KeyboardJourney();yield return new ExitPlayMode();
    }
    static IEnumerator KeyboardJourney()
    {
        yield return StartTutorial();
        var inventory=Find("CookAndRun.Cooking.KitchenPattyInventory");
        var tray=Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
        Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));Call(inventory,"MoveAllCookedPattiesTo",tray);
        Assert.IsTrue((bool)Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));
        yield return null;yield return null;
        var assembly=Find("CookAndRun.Cooking.BurgerAssemblyController");
        var original=InputSystem.settings;var settings=Object.Instantiate(original);
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=settings;
        var keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.EnableDevice(keyboard);keyboard.MakeCurrent();
        try {
            var hud = Stage1Run.Instance.hud;
            KeyPress(hud, keyboard, Key.R);
            Assert.IsTrue(hud.ordersPanel.activeSelf);
            KeyPress(assembly,keyboard,Key.F);Assert.AreEqual(1,Read(assembly,"LayerCount"));yield return null;
            KeyPress(assembly,keyboard,Key.Backspace);Assert.AreEqual(0,Read(assembly,"LayerCount"));yield return null;
            KeyPress(assembly, keyboard, Key.A);
            KeyPress(assembly, keyboard, Key.F);
            Assert.AreEqual(0, Read(assembly, "LayerCount"), "안내와 다른 재료는 F로 올릴 수 없다.");
            for (int step = 0; step < 20 && !(bool)Read(assembly, "TutorialRecipeReady"); step++)
            {
                int count = (int)Read(assembly, "LayerCount");
                int next = (int)Read(assembly, "NextTutorialIngredientIndex");
                if (Stage1HUD.ReadingChefDialogue)
                {
                    var dialogue = Stage1HUD.ChefDialogue;
                    StringAssert.Contains(next < 0 ? "앗! 실수로 양파를 넣어버렸네" : "치즈를 하나 더 올리고",
                        dialogue.transform.Find("Dialogue").GetComponent<Text>().text);
                    KeyPress(assembly, keyboard, Key.F);
                    Assert.AreEqual(count, Read(assembly, "LayerCount"));
                    Capture(next < 0 ? "SkipOnion" : "ExtraCheese", 1280, 720);
                    dialogue.GetComponentInChildren<Button>().onClick.Invoke();
                    yield return null;
                }
                if (next < 0)
                {
                    KeyPress(assembly, keyboard, Key.Backspace);
                    Assert.AreEqual(count - 1, Read(assembly, "LayerCount"));
                }
                else
                {
                    for (int turn = 0; turn < 10 && (int)Read(assembly, "SelectedIngredientIndex") != next; turn++)
                        KeyPress(assembly, keyboard, Key.D);
                    Assert.AreEqual(next, Read(assembly, "SelectedIngredientIndex"));
                    KeyPress(assembly, keyboard, Key.F);
                    Assert.AreEqual(count + 1, Read(assembly, "LayerCount"));
                }
                yield return null;
            }
            Assert.IsTrue((bool)Read(assembly,"TutorialRecipeReady"));
            KeyPress(assembly,keyboard,Key.F);yield return null;
            Assert.IsFalse((bool)Read(assembly,"TutorialExitReady"), "F는 재료를 올리는 키다.");
            var finish = (Button)Read(assembly,"TutorialFinishButton");
            Assert.IsTrue(finish.interactable);
            finish.onClick.Invoke();yield return null;
            Assert.AreEqual(11,Read(assembly,"LayerCount"));
            Assert.IsTrue((bool)Read(assembly,"TutorialExitReady"));
            Assert.IsFalse(((Button)Read(assembly,"TutorialFinishButton")).interactable);
            Assert.IsTrue(((Button)Read(assembly,"TutorialBackButton")).interactable);
            var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");
            var guideText=guide.GetComponentsInChildren<Text>().Select(t=>t.text).ToArray();
            Assert.IsTrue(guideText.Any(t=>t.Contains("뒤로 가기")));Assert.IsFalse(guideText.Any(t=>t.Contains("밑번")));
            KeyPress(assembly,keyboard,Key.F);yield return null;
            Assert.IsFalse((bool)Call(assembly,"TryUndoLastIngredient"));Assert.IsFalse((bool)Call(assembly,"TryPlaceSelectedIngredient"));
            Assert.IsNull(Call(inventory,"GetBurger",1),"재입력으로 두 번째 버거를 만들지 않는다");
            var root=(RectTransform)guide.transform;
            var picture=(Image)guide.GetType().GetField("card").GetValue(guide);
            var caption=(Text)guide.GetType().GetField("instruction").GetValue(guide);
            Assert.IsFalse(DeliveryUiLayout.ImageBounds(picture,root).Overlaps(DeliveryUiLayout.Bounds(caption.rectTransform,root)),"완성 버거 그림과 나가기 문구가 겹치지 않는다");
            Capture("AssemblyExitGuide",960,540);
            var burger=(BurgerRecipe)Call(inventory,"GetBurger",0);
            Assert.AreEqual(11,burger.Layers.Count);Assert.AreEqual(0,burger.CountOf(BurgerIngredient.Onion));
            Assert.AreEqual(0,tray.GetType().GetProperty("Count").GetValue(tray));
            var overlay=assembly.GetComponentInParent(Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay"));
            KeyPress(overlay, keyboard, Key.Escape);
            yield return null;
            Assert.IsNull(Find("CookAndRun.Cooking.BurgerAssemblyController"), "ESC로 조립 종료");
            Assert.IsTrue(hud.ordersPanel.activeSelf, "조립만 닫히고 주문서는 계속 보인다.");
            hud.ordersClose.onClick.Invoke();
            Assert.IsFalse(hud.ordersPanel.activeSelf);
            Assert.IsNotNull(Call(inventory,"GetBurger",0),"나가도 완성한 버거 유지");
        } finally {InputSystem.RemoveDevice(keyboard);InputSystem.settings=original;Object.DestroyImmediate(settings);}
    }
    [UnityTest] public IEnumerator DeliveryNeverShowsKitchenGuideEvenWhenDrinkStepIsUnfinished()
    {
        yield return new EnterPlayMode();yield return ReceiptJourney();yield return new ExitPlayMode();
    }
    static IEnumerator ReceiptJourney()
    {
        yield return StartTutorial();
        var flow=GameFlowController.Instance;
        var observed=new TutorialGuideObservation {walkedDistance=1,ranDistance=1,cookedPatties=1,trayPatties=1,friesStarted=true};
        for(int i=0;i<5;i++)flow.ObserveTutorialGuide(observed);
        Assert.AreEqual(TutorialGuideStep.TakeDrink,flow.TutorialGuide.Step);
        yield return Load("Tutorial_delivery");yield return null;yield return null;
        yield return TutorialTestActions.AcceptChefLine("어디로 가야 했더라?");
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var hud=Stage1Run.Instance.hud;
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");
        var panel=(GameObject)guide.GetType().GetField("panel").GetValue(guide);
        Assert.IsTrue(hud.orders.gameObject.activeSelf);Assert.IsFalse(hud.ordersPanel.activeSelf);
        Assert.IsFalse(c.view.receiptButton.gameObject.activeSelf);Assert.IsTrue(panel.activeSelf);
        Assert.AreEqual("배달 안내",((Text)guide.GetType().GetField("progress").GetValue(guide)).text);
        StringAssert.DoesNotContain("냉장고",((Text)guide.GetType().GetField("instruction").GetValue(guide)).text);
        Assert.AreEqual(TutorialGuideStep.TakeDrink,flow.TutorialGuide.Step,"표시 숨김이 진행 상태를 강제로 바꾸지 않음");
        hud.orders.onClick.Invoke();yield return null;yield return null;
        Assert.IsTrue(hud.ordersPanel.activeInHierarchy);Assert.IsTrue(hud.ordersClose.gameObject.activeSelf);
        hud.CloseOrders();yield return null;
        Assert.IsFalse(hud.ordersPanel.activeSelf);
        yield return TutorialTestActions.AcceptChefLine("튜토리얼 주택이구나?");
        Capture("DeliveryClosed",1280,720);
        c.view.receiptButton.onClick.Invoke();c.view.receiptEntry.onClick.Invoke();yield return null;yield return null;
        Assert.IsFalse(c.ReceiptOpen);Assert.IsTrue(panel.activeSelf);Assert.IsFalse(hud.ordersPanel.activeSelf);
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;yield return null;
        c.SendMessage("OpenOrder");yield return null;yield return null;
        Assert.IsTrue(hud.ordersPanel.activeSelf);Assert.IsTrue(c.RequestsRead);
        Capture("AutomaticRequestsPortrait",523,807);Capture("AutomaticRequestsLandscape",1280,720);
        c.Close();yield return null;yield return null;Assert.IsFalse(hud.ordersPanel.activeSelf);
        var prepared = new TutorialGuideObservation { drinks=1, atFryer=true, friesBurnt=true, fries=1, burgers=1, packingFoods=3, packedBags=1 };
        for(int i=0;i<6;i++)flow.ObserveTutorialGuide(prepared);
        Assert.AreEqual(TutorialGuideStep.Deliver,flow.TutorialGuide.Step);
        yield return null;Assert.IsTrue(panel.activeSelf,"배달 안내는 유지하고 주방 안내로 돌아가지 않음");
        Assert.IsTrue(hud.orders.gameObject.activeSelf);
    }
    static void AssertOnlyDeliveryGuide(Component guide)
    {
        var panel=(GameObject)guide.GetType().GetField("panel").GetValue(guide);
        if(!panel.activeSelf)return;
        Assert.AreEqual("배달 안내",((Text)guide.GetType().GetField("progress").GetValue(guide)).text);
        Assert.IsFalse(((Image)guide.GetType().GetField("card").GetValue(guide)).gameObject.activeSelf,"냉장고/주방 카드는 숨긴다.");
        string instruction=((Text)guide.GetType().GetField("instruction").GetValue(guide)).text;
        StringAssert.DoesNotContain("냉장고",instruction);StringAssert.DoesNotContain("음료를 챙겨",instruction);
    }
    static void Capture(string name,int width,int height)
    {
        Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene").Invoke(null,
            new object[]{"UserSettings/FeedbackValidation/"+name+".png",width,height});
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        GameplayLoadingBridge.SceneLoader=null;Time.timeScale=1;
        if(Application.isPlaying)yield return new ExitPlayMode();
    }
}
