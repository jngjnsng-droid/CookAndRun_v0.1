using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;

public sealed class TutorialLessonRevisionTests
{
    static Type Runtime(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static Component Find(string name)=>(Component)Object.FindFirstObjectByType(Runtime(name));
    static object Field(object target,string name)=>target.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(target);
    static object Property(object target,string name)=>target.GetType().GetProperty(name).GetValue(target);
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name).Invoke(target,args);
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready,[System.Runtime.CompilerServices.CallerLineNumber]int line=0){var timer=System.Diagnostics.Stopwatch.StartNew();while(!ready() && timer.Elapsed.TotalSeconds<60)yield return null;var flow=GameFlowController.Instance;Assert.IsTrue(ready(),"튜토리얼 단계 준비 시간 초과, 줄="+line+", 씬="+SceneManager.GetActiveScene().name+", 단계="+flow?.TutorialGuide.Step+", 로딩="+flow?.Session.LoadingDepth+", 소개="+flow?.TutorialBriefingConfirmed); }
    static void Capture(string name,int width=1280,int height=720) {
        Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/TutorialPolishValidation/"+name+".png",width,height});
    }
    [Test] public void RunningLeadsDirectlyToCooking()
    {
        var state=new TutorialGuideState();state.Reset();
        Assert.IsTrue(state.Observe(new TutorialGuideObservation {orderChecked=true}));
        Assert.IsTrue(state.Observe(new TutorialGuideObservation {walkedDistance=1}));
        Assert.IsTrue(state.Observe(new TutorialGuideObservation {ranDistance=1}));
        Assert.AreEqual(TutorialGuideStep.CookPatty,state.Step);
        var normal=new GrillSlotState();normal.TryInteract(null);normal.Tick(7.99,8,5);Assert.AreEqual(PattyState.Cooking,normal.State);
        normal.Tick(.01,8,5);Assert.AreEqual(PattyState.Cooked,normal.State);normal.Tick(4.99,8,5);Assert.AreEqual(PattyState.Cooked,normal.State);
        normal.Tick(.02,8,5);Assert.AreEqual(PattyState.Burnt,normal.State);
    }
    [Test]
    public void BurntPattyAndFriesReplaceTheYellowGaugeEvenDuringTheReadyFlash()
    {
        var config = Resources.Load("KitchenCookingConfig", Runtime("CookAndRun.Cooking.KitchenCookingConfig"));
        foreach (float width in new[] { .8f, 1.1f })
        {
            var slot = new GameObject("CookingGauge");
            try
            {
                var visual = slot.AddComponent(Runtime("CookAndRun.Cooking.GrillSlotVisual"));
                Call(visual, "Initialize", config, 0, 0, width, -.28f, .35f);
                var frame = slot.transform.Find("GaugeFrame").GetComponent<SpriteRenderer>();
                var fill = slot.transform.Find("GaugeFill").GetComponent<SpriteRenderer>();
                Call(visual, "Refresh", PattyState.Cooking, 1d, 2f, 1f);
                Assert.AreSame(Field(config, "gaugeYellow"), fill.sprite);
                Call(visual, "Refresh", PattyState.Cooked, 2d, 2f, 1f);
                Call(visual, "Refresh", PattyState.Burnt, 3d, 2f, 1f);
                Assert.AreSame(Field(config, "gaugeRed"), fill.sprite);
                Assert.IsTrue(fill.enabled);
                Assert.Less(frame.color.g, frame.color.r * .55f);
            }
            finally { Object.DestroyImmediate(slot); }
        }
    }

    [UnityTest] public IEnumerator FirstFriesBurnThenKeyboardFinishesAndPacksTheTutorialOrder()
    {
        yield return new EnterPlayMode();
        yield return WithGameInput(FriesAndAssemblyJourney());
        yield return new ExitPlayMode();
    }

    static IEnumerator FriesAndAssemblyJourney()
    {
        Application.runInBackground = true;
        var flow = GameFlowController.EnsureExists();
        Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(() => SceneManager.GetActiveScene().name == "Kitchen" && !flow.IsSwitchingScene
            && !GameplayLoadingBridge.IsTransitionActive && GameObject.Find("KitchenOpening") != null);
        var opening = Find("CookAndRun.Opening.KitchenOpening");
        Assert.IsNotNull(opening);
        opening.SendMessage("Skip");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(() => flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
        ((Button)Property(opening, "OrderReceiptButton")).onClick.Invoke();
        Stage1Run.Instance.hud.CloseOrders();
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation { orderChecked = true }));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation { walkedDistance = 1 }));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation { ranDistance = 1 }));
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        Assert.IsTrue((bool)Call(inventory, "TryAddCookedPatty"));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation { cookedPatties = 1 }));
        var tray = Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
        Assert.AreEqual(1, Call(inventory, "MoveAllCookedPattiesTo", tray));
        var player = Find("PlayerMovement");
        player.GetComponent<Rigidbody2D>().simulated = false;
        yield return FryAndTakeDrink(player, 1);

        var station = Find("CookAndRun.Cooking.BurgerCookingStation");
        player.transform.position = (Vector2)Field(station, "interactionPoint");
        Assert.IsTrue((bool)Call(station, "TryEnterBurger"));
        yield return null;
        var assembly = Find("CookAndRun.Cooking.BurgerAssemblyController");
        Stage1Run.Instance.hud.OpenOrders();
        yield return null;
        Canvas.ForceUpdateCanvases();
        var guide = Find("CookAndRun.Presentation.GuidedKitchenTutorial");
        StringAssert.Contains("마우스로 클릭", ((Text)Field(guide, "instruction")).text);
        var mapPoint = assembly.GetType().GetMethod("MapPoint", BindingFlags.Instance | BindingFlags.NonPublic);
        var point = (Vector3)mapPoint.Invoke(assembly, new object[] { new Vector2(1510, 486) });
        var mouse = Mouse.current;
        Vector2 position = Camera.main.WorldToScreenPoint(point);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = 1 });
        InputSystem.Update();
        assembly.SendMessage("Update");
        Assert.AreEqual(1, Property(assembly, "LayerCount"), "번 통을 한 번 클릭하면 밑번이 올라간다.");
        Assert.AreEqual(0, Property(assembly, "NextTutorialIngredientIndex"));
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        InputSystem.Update();

        PlaceRemainingIngredients(assembly);
        yield return Until(() => GameObject.Find("TutorialButtonShortcut") != null);
        CheckShortcutHint(guide, "스페이스바로 완성하기", besideArrow:false);
        Capture("AssemblyButtonShortcut", 960, 540);
        yield return TapShortcut(assembly, Key.Space);
        Assert.IsTrue((bool)Property(assembly, "TutorialExitReady"));
        ((Button)Property(assembly, "TutorialBackButton")).onClick.Invoke();
        yield return Until(() => flow.TutorialGuide.Step == TutorialGuideStep.DepositFoods);
        var packing = Find("CookAndRun.Cooking.PackingController");
        player.transform.position = (Vector3)Field(packing, "table");
        yield return null;
        Assert.AreEqual(3, Call(packing, "TryDeposit"));
        yield return Until(() => flow.TutorialGuide.Step == TutorialGuideStep.PackBag);
        Assert.IsTrue((bool)Call(packing, "SetOpen", true));
        Assert.IsNotNull(GameObject.Find("BagNote1"), "실제 씬 전환 뒤 처음 포장창을 열 때 주택 메모지가 표시된다.");
        yield return null;
        StringAssert.Contains("주택", ((Text)Field(guide, "instruction")).text);
        StringAssert.Contains("어디로 배달할지 쉽게 확인", ((Text)Field(guide, "instruction")).text);
        StringAssert.Contains("방향키", ((Text)Field(guide, "instruction")).text);
        StringAssert.Contains("봉투에 메모지를 붙이세요", ((Text)Field(guide, "instruction")).text);
        Assert.AreEqual("BagNote1", ((RectTransform)Field(guide, "uiTarget")).name);
        var homeMemo = GameObject.Find("BagNote1").GetComponent<Button>();
        Assert.AreSame(homeMemo.image, homeMemo.targetGraphic);
        Assert.IsNotNull(homeMemo.transform.Find("MemoTape"));
        var memoArrow = (Image)Field(guide, "targetArrow");
        Assert.IsTrue(memoArrow.gameObject.activeSelf);
        var guideRoot = (RectTransform)guide.transform;
        var memoBounds = DeliveryUiLayout.Bounds((RectTransform)homeMemo.transform, guideRoot);
        Assert.Greater(Vector2.Dot(memoArrow.rectTransform.right,
            (memoBounds.center - DeliveryUiLayout.Bounds(memoArrow.rectTransform, guideRoot).center).normalized),.97f);
        yield return Click(Mouse.current,homeMemo);
        Assert.AreEqual(101, Property(packing, "BagNoteRoom"));
        GameObject.Find("BagNote0").GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual(0, Property(packing, "BagNoteRoom"));
        var burgerSlot = GameObject.Find("PackingFood0").GetComponent<Button>();
        var friesSlot = GameObject.Find("PackingFood10").GetComponent<Button>();
        var drinkSlot = GameObject.Find("PackingFood20").GetComponent<Button>();
        var packingOrders = GameObject.Find("PackingOrder");
        yield return TapShortcut(packing, Key.R);
        Assert.IsFalse(packingOrders.activeSelf);
        yield return TapShortcut(packing, Key.R);
        Assert.IsTrue(packingOrders.activeSelf);
        var focus = burgerSlot.transform.Find("PackingKeyboardFocus");
        Assert.IsNotNull(focus);
        Assert.AreEqual((Color)new Color32(249, 143, 31, 255), focus.GetChild(0).GetComponent<Image>().color);
        yield return TapShortcut(packing, Key.LeftArrow);
        Assert.AreEqual("BagNote1", focus.parent.name);
        StringAssert.Contains("주택", focus.parent.GetComponentInChildren<Text>().text);
        yield return TapShortcut(packing, Key.F);
        Assert.AreEqual(101, Property(packing, "BagNoteRoom"));
        yield return TapShortcut(packing, Key.RightArrow);
        Assert.AreSame(burgerSlot.transform, focus.parent);
        yield return TapShortcut(packing, Key.F);
        Assert.AreSame(friesSlot.transform, focus.parent);
        yield return TapShortcut(packing, Key.F);
        Assert.AreSame(drinkSlot.transform, focus.parent);
        yield return TapShortcut(packing, Key.F);
        Assert.AreEqual(friesSlot.targetGraphic.color, burgerSlot.targetGraphic.color);
        Assert.AreEqual(drinkSlot.targetGraphic.color, burgerSlot.targetGraphic.color);
        Assert.Greater(burgerSlot.targetGraphic.color.a, 0);
        var burgerIcon = burgerSlot.transform.Find("Food").GetComponent<Image>();
        var burgerArt = Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork").Food("burger");
        Assert.IsNotNull(burgerArt);
        Assert.AreSame(burgerArt, burgerIcon.sprite, "투명 배경의 햄버거 아이콘이 선택 배경을 가리지 않는다.");
        yield return TapShortcut(packing, Key.W);
        Assert.AreEqual((Color)new Color32(187, 100, 16, 255), focus.GetChild(0).GetComponent<Image>().color);
        yield return TapShortcut(packing, Key.UpArrow);
        yield return TapShortcut(packing, Key.F);
        Assert.AreEqual(Color.clear, burgerSlot.targetGraphic.color);
        yield return TapShortcut(packing, Key.F);
        yield return TapShortcut(packing, Key.DownArrow);
        yield return TapShortcut(packing, Key.DownArrow);
        yield return TapShortcut(packing, Key.DownArrow);
        Assert.AreEqual("PackSelected", focus.parent.name);
        CheckShortcutHint(guide, "스페이스바를 눌러 포장을 할 수 있어요!");
        Capture("PackingButtonShortcut", 960, 540);
        yield return TapShortcut(packing, Key.Space);
        Assert.AreEqual(1, Property(packing, "TotalBagCount"));
        string packedId = ((PackingState)Property(packing, "State")).Bags[0].Id;
        Assert.AreEqual("주택", Stage1Run.Instance.ReadBagNote(packedId));
        yield return Until(() => flow.TutorialGuide.Step == TutorialGuideStep.Deliver);
        yield return null;
        StringAssert.Contains("주택", ((Text)Field(guide, "progress")).text);
        Assert.AreEqual("PackedBag0", ((RectTransform)Field(guide, "uiTarget")).name);
        Assert.IsTrue((bool)Call(packing, "SetOpen", false));
        yield return Until(() => ((Text)Field(guide, "instruction")).text.Contains("환경설정"));

        var pauseMenu = Find("CookAndRun.Presentation.GlobalPauseMenu");
        yield return TapShortcut(pauseMenu, Key.Escape);
        yield return Until(() => GameObject.Find("PauseChoice3") != null);
        var quit = (RectTransform)GameObject.Find("PauseChoice5").transform;
        var pauseWindow = (RectTransform)quit.parent.Find("Window");
        Assert.That(DeliveryUiLayout.Bounds(quit, pauseWindow).yMin, Is.GreaterThan(pauseWindow.rect.yMin + 16));
        GameObject.Find("PauseChoice3").GetComponent<Button>().onClick.Invoke();
        Assert.IsNotNull(GameObject.Find("MusicVolume"));
        Assert.IsNull(GameObject.Find("PackingSelectBinding"));
        var controlsTab = GameObject.Find("ControlsTab").GetComponent<Button>();
        var controlsLabel = controlsTab.GetComponentInChildren<Text>();
        Assert.Greater(((RectTransform)controlsTab.transform).rect.height, 48);
        Assert.AreEqual(TextAnchor.MiddleCenter, controlsLabel.alignment);
        GameObject.Find("ControlsTab").GetComponent<Button>().onClick.Invoke();
        Assert.IsNull(GameObject.Find("MusicVolume"));
        var resetLabel = GameObject.Find("ResetControls").GetComponentInChildren<Text>();
        Assert.AreEqual("기본 조작키 복원", resetLabel.text);
        Assert.That(resetLabel.preferredHeight, Is.LessThanOrEqualTo(resetLabel.rectTransform.rect.height));
        var bind = GameObject.Find("PackingSelectBinding").GetComponent<Button>();
        string preference = "CookAndRun.TutorialControls.PackingSelect";
        bool existed = PlayerPrefs.HasKey(preference);
        int saved = PlayerPrefs.GetInt(preference);
        try
        {
            bind.onClick.Invoke();
            yield return TapShortcut(pauseMenu, Key.G);
            Assert.AreEqual("G", bind.GetComponentInChildren<Text>().text);
            Assert.AreEqual((int)Key.G, PlayerPrefs.GetInt(preference));
            yield return TapShortcut(pauseMenu, Key.Escape);
            Assert.IsNotNull(GameObject.Find("PauseChoice3"));
            GameObject.Find("PauseChoice3").GetComponent<Button>().onClick.Invoke();
            Assert.IsNotNull(GameObject.Find("MusicVolume"), "설정을 다시 열면 사운드가 먼저 표시된다.");
            yield return TapShortcut(pauseMenu, Key.Escape);
            yield return TapShortcut(pauseMenu, Key.Escape);
            yield return Until(() => !flow.IsSystemMenuOpen && ((Text)Field(guide, "instruction")).text.Contains("배달 시작"));
        }
        finally
        {
            if (existed) PlayerPrefs.SetInt(preference, saved);
            else PlayerPrefs.DeleteKey(preference);
            PlayerPrefs.Save();
        }
        StringAssert.Contains("스페이스바", ((Text)Field(guide, "instruction")).text);
        StringAssert.Contains("배달 시작 버튼을 누르거나", ((Text)Field(guide, "instruction")).text);
        Assert.That(Mathf.DeltaAngle(-90, ((Image)Field(guide, "targetArrow")).rectTransform.localEulerAngles.z),
            Is.EqualTo(0).Within(1));
        Stage1Run.Instance.hud.OpenOrders();
        yield return null;
        Assert.IsTrue(Stage1Run.Instance.hud.ordersPanel.activeInHierarchy);
        yield return TapShortcut(Stage1Run.Instance.hud, Key.Space);
        yield return Until(() => SceneManager.GetActiveScene().name == Stage1Run.Instance.DeliveryScene);
        Assert.IsNotNull(Stage1Run.Instance.Batch.Delivery.ReadBag(packedId));
        Assert.AreEqual("주택", Stage1Run.Instance.ReadBagNote(packedId));
    }

    static IEnumerator FryAndTakeDrink(Component player, int basketIndex, bool checkLayout = false)
    {
        var flow = GameFlowController.Instance;
        var fryer = Find("CookAndRun.Cooking.FryerSystem");
        var frySlot = ((Array)Field(fryer, "slots")).GetValue(basketIndex);
        var fryState = (FryerSlotState)Field(frySlot, "state");
        var fryPoint = ((Transform)Field(frySlot, "point")).position;
        var fridge = Find("CookAndRun.Cooking.RefrigeratorStation");
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        player.transform.position = fryPoint;
        yield return ReadKitchenDialogue("패티는 됐고… 이제 감자튀김을 만들어보자!");
        fryState.ConfigureTimes(.6, .2);
        Assert.IsTrue((bool)Call(fryer, "TryInteract"));
        Assert.IsFalse(flow.ConfirmTutorialCookingLesson(true), "첫 투입 직후 스킵을 수락하지 않는다.");
        yield return ReadKitchenDialogue("감자튀김을 기다리는 동안 음료수를 챙겨볼까?");
        Assert.AreEqual(TutorialGuideStep.TakeDrink, flow.TutorialGuide.Step);
        yield return PressKey(Key.S);
        Assert.IsFalse(flow.TutorialFriesLessonRead);
        Assert.IsNull(GameObject.Find("FriesCookingLesson"));
        yield return Until(() => fryState.State == PattyState.Cooked);
        yield return new WaitForSeconds(.3f);
        Assert.AreEqual(PattyState.Cooked, fryState.State, "주문한 음료를 챙기기 전까지 타지 않는다.");
        Assert.IsFalse((bool)Call(fryer, "TryInteract"));

        player.transform.position = fridge.transform.position;
        yield return null;
        Assert.IsTrue((bool)Call(fridge, "TryTakeDrink", 3));
        yield return Until(() => fryState.State == PattyState.Burnt);
        Assert.AreEqual(TutorialGuideStep.ReturnToFryer, flow.TutorialGuide.Step);
        Assert.IsNull(GameObject.Find("DialogueNext"), "튀김기까지 돌아가야 대사가 나온다.");
        player.transform.position = fryPoint;
        yield return ReadKitchenDialogue("앗… 너무 오래 튀겨버렸네… 다음에는 그냥 앞에서 기다리거나 좀 더 빠르게 음료수를 가져와야겠다!");
        yield return Until(() => flow.TutorialGuide.Step == TutorialGuideStep.RetryFries);
        Assert.IsTrue((bool)Call(fryer, "TryInteract"));
        Assert.AreEqual(0, Call(inventory, "CountOf", FoodItem.FrenchFries));
        yield return null;
        Assert.IsTrue((bool)Property(fryer, "IsTutorialInRange"));
        Assert.IsTrue((bool)Call(fryer, "TryInteract"));
        yield return Until(() => GameObject.Find("FriesCookingLesson") != null);
        if (checkLayout)
        {
            CheckMovementDuringCooking(player, flow);
            CheckLesson(fryer, true);
            Capture("FriesLesson");
            Capture("FriesLessonSmall", 960, 540);
        }
        yield return PressKey(Key.S, .15f);
        Assert.IsTrue(flow.TutorialFriesLessonRead, "재조리 안내에서 S 키를 받아야 한다.");
        yield return Until(() => fryState.State == PattyState.Cooked);
        Assert.AreEqual(0, Call(inventory, "CountOf", FoodItem.FrenchFries));
        Assert.IsTrue((bool)Call(fryer, "TryInteract"));
        Assert.AreEqual(1, Call(inventory, "CountOf", FoodItem.FrenchFries));
        yield return ReadKitchenDialogue("이제 햄버거를 만들어볼까?");
        Assert.AreEqual(TutorialGuideStep.AssembleBurger, flow.TutorialGuide.Step);
    }

    internal static void PlaceRemainingIngredients(Component assembly)
    {
        for (int i = 0; i < 20 && !(bool)Property(assembly, "TutorialRecipeReady"); i++)
        {
            int next = (int)Property(assembly, "NextTutorialIngredientIndex");
            if (next < 0)
            {
                Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
                continue;
            }
            int selected = (int)Property(assembly, "SelectedIngredientIndex");
            Call(assembly, "SelectIngredient", next - selected);
            Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"));
        }
        Assert.IsTrue((bool)Property(assembly, "TutorialRecipeReady"));
    }

    static IEnumerator ReadKitchenDialogue(string line)
    {
        var guide = Find("CookAndRun.Presentation.GuidedKitchenTutorial");
        var dialogue = ((Component)Field(guide, "dialoguePanel")).gameObject;
        var text = dialogue.transform.Find("Dialogue").GetComponent<Text>();
        yield return Until(() => dialogue.activeInHierarchy && text.text == line);
        Assert.AreEqual(line, text.text);
        Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height, "대사 전체가 대사창 안에 보여야 한다.");
        dialogue.GetComponentInChildren<Button>().onClick.Invoke();
        yield return null;
    }
    [UnityTest] public IEnumerator EarlyOpeningSkipStopsWalkingAndWaitsForKitchenHandoff()
    {
        yield return new EnterPlayMode();
        yield return EarlyOpeningSkipJourney();
        yield return new ExitPlayMode();
    }

    static IEnumerator EarlyOpeningSkipJourney()
    {
        bool finishLoading = false;
        IEnumerator LoadKitchen(string scene)
        {
            yield return Load(scene);
            while (scene == "Kitchen" && !finishLoading) yield return null;
        }

        Application.runInBackground = true;
        GameplayLoadingBridge.SceneLoader = LoadKitchen;
        var flow = GameFlowController.EnsureExists();
        Assert.IsTrue(flow.StartTutorialGame());
        try
        {
            yield return Until(() => GameObject.Find("TutorialHint") != null);
            var opening = Find("CookAndRun.Opening.KitchenOpening");
            var animator = GameObject.Find("Player").GetComponent<Animator>();
            Assert.IsTrue(flow.IsSwitchingScene);
            Assert.IsTrue(animator.GetBool("isWalking"));
            opening.SendMessage("Skip");
            Assert.IsFalse(animator.enabled, "스킵을 수락한 프레임에 오프닝 걷기를 멈춘다.");
            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsFalse(flow.TutorialBriefingConfirmed);
            Assert.IsFalse(flow.CanAcceptActions);

            finishLoading = true;
            yield return Until(() => flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
            Assert.IsTrue(flow.TutorialBriefingConfirmed);
            Assert.IsTrue(animator.enabled);
            Assert.IsFalse(animator.GetBool("isWalking"));
            Assert.IsFalse(flow.Session.CurrentRules.HasTimeLimit);
            Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation { orderChecked = true }));
            Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation { walkedDistance = 1 }));
            Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation { ranDistance = 1 }));
            yield return null;
            Assert.AreEqual(TutorialGuideStep.CookPatty, flow.TutorialGuide.Step);
            Assert.IsNull(GameObject.Find("TutorialRules"));
        }
        finally
        {
            finishLoading = true;
            GameplayLoadingBridge.SceneLoader = null;
        }
    }

    [UnityTest] public IEnumerator StoryRulesControlsAndInstantCookingLessonsKeepButtonsAndStationsVisible()
    {
        yield return new EnterPlayMode();
        yield return WithGameInput(Journey());
        yield return new ExitPlayMode();
    }
    static IEnumerator WithGameInput(IEnumerator journey)
    {
        var settings = InputSystem.settings;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var background = settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        var mouse=InputSystem.AddDevice<Mouse>();mouse.MakeCurrent();
        try {yield return journey;}
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode = editorInput;
            settings.backgroundBehavior = background;
        }
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(()=>GameObject.Find("TutorialHint")!=null);
        var skipLabel = GameObject.Find("TutorialHint").GetComponent<Text>();
        Assert.AreEqual("스페이스바-skip", skipLabel.text);
        Assert.AreEqual(Color.white, skipLabel.color);
        var ring = GameObject.Find("SkipProgress").transform.Find("Fill").GetComponent<Image>();
        var keyboard = Keyboard.current;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));InputSystem.Update();yield return null;
        yield return Until(() => ring.fillAmount > .3f);
        Assert.Less(ring.fillAmount, 1f);
        Capture("HoldToSkip");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;yield return null;
        Assert.AreEqual(0f, ring.fillAmount);
        yield return PressSpace(.8f);
        Assert.IsTrue(skipLabel.isActiveAndEnabled, "두 번 나눠 누른 시간은 합산하지 않는다.");
        yield return PressSpace(1.6f);
        yield return Until(()=>flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
        yield return Until(() => GameObject.Find("DialogueNext") != null);
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");var panel=(GameObject)Field(guide,"panel");
        var dialogueCard = (RectTransform)GameObject.Find("KitchenDialogueCard").transform;
        var dialogueNext = dialogueCard.GetComponentInChildren<Button>();
        var dialogue = dialogueCard.Find("Dialogue").GetComponent<Text>();
        var portrait = dialogueCard.Find("ChefPortrait").GetComponent<RawImage>();
        var root = (RectTransform)guide.transform;
        var box = DeliveryUiLayout.Bounds(dialogueCard, root);
        Assert.Greater(box.width, root.rect.width * .7f);
        Assert.Less(box.yMax, root.rect.center.y);
        Assert.Greater(DeliveryUiLayout.Bounds(portrait.rectTransform, root).yMax, box.yMax);
        Assert.IsFalse(panel.activeSelf);
        yield return Click(Mouse.current, dialogueNext);
        Assert.IsTrue(panel.activeSelf);
        Assert.IsTrue(Stage1Run.Instance.hud.ToggleOrders());
        yield return null;yield return null;
        Assert.IsNull(GameObject.Find("BeginPractice"));
        Assert.AreEqual(1, panel.GetComponent<CanvasGroup>().alpha);
        var hud = Stage1Run.Instance.hud;
        var nextPrompt = panel.transform.Find("InstructionPanel/NextHint").GetComponent<Text>();
        Assert.AreEqual("스페이스바 · 다음으로", nextPrompt.text);
        Assert.AreEqual(FontStyle.Bold, nextPrompt.fontStyle);
        var changes = hud.ordersPanel.GetComponent<SchoolOrderBoard>().TutorialChangesRow;
        Assert.IsNotNull(changes);
        Assert.That(changes.GetComponent<Text>().text, Does.Contain("양파 빼기").And.Contain("치즈 1개 추가"));
        Assert.AreSame(changes, Field(guide,"uiTarget"));
        Assert.IsTrue(((RectTransform)Field(guide,"finishOutline")).gameObject.activeSelf);
        var body = (Text)Field(guide, "instruction");
        var lower = (RectTransform)panel.transform.Find("InstructionPanel");
        Assert.IsTrue(dialogueCard.gameObject.activeInHierarchy);
        Assert.IsFalse(panel.activeSelf);
        Assert.That(dialogue.text, Does.Contain("되겠네.").And.Not.Contain("변경 내역"));
        Assert.AreSame(Field(Field(guide,"art"),"studying"), portrait.texture);
        Capture("OrderMonologue");
        yield return Click(Mouse.current, dialogueNext);
        Assert.That(body.text, Does.Contain("변경 내역").And.Not.Contain("되겠네."));
        Assert.IsTrue(body.transform.IsChildOf(lower));
        Assert.IsTrue(nextPrompt.transform.IsChildOf(lower));
        Assert.IsNull(GameObject.Find("GuideSpeech"));
        Assert.Less(nextPrompt.fontSize, body.fontSize);
        var cardRect = (RectTransform)panel.transform;
        var position = cardRect.anchoredPosition;
        float minAlpha = 1, maxAlpha = 0;
        float end = Time.unscaledTime + 1.8f;
        while (Time.unscaledTime < end)
        {
            yield return null;
            float alpha = nextPrompt.canvasRenderer.GetAlpha();
            minAlpha = Mathf.Min(minAlpha, alpha);
            maxAlpha = Mathf.Max(maxAlpha, alpha);
            Assert.AreEqual(position, cardRect.anchoredPosition);
        }
        Assert.Greater(maxAlpha - minAlpha, .5f);
        // 튜토리얼도 넓은 Stage형 주문창을 쓰므로, 주문서가 열린 동안 설명 카드는 오른쪽 위로 비켜 선다.
        AssertTopRightBesideOrders(cardRect, (RectTransform)guide.transform);
        Assert.IsFalse(DeliveryUiLayout.Bounds(cardRect, root).Overlaps(DeliveryUiLayout.Bounds(
            (RectTransform)hud.ordersPanel.transform, root)), "상단 설명이 주문서의 재료나 닫기 버튼을 가리지 않아야 한다.");
        Capture("OrderIngredients");
        Assert.IsTrue(hud.ToggleOrders(), "재료 설명 중에도 R로 주문서를 닫을 수 있다.");
        yield return null;
        Assert.AreEqual(TutorialGuideStep.ReadOrder, flow.TutorialGuide.Step);
        Assert.IsTrue(hud.ToggleOrders());
        Assert.AreEqual(0, hud.OrderLessonPage);
        yield return null;
        yield return PressSpace();
        Assert.AreEqual(1, hud.OrderLessonPage);
        Assert.That(dialogue.text, Does.Contain("감자튀김"));
        yield return PressSpace(.4f);
        Assert.AreEqual(1, hud.OrderLessonPage, "대사를 넘긴 키로 설명까지 넘어가면 안 된다.");
        yield return PressSpace();
        Assert.AreEqual(2, hud.OrderLessonPage);
        Assert.IsFalse(dialogueCard.gameObject.activeInHierarchy);
        AssertTopRightBesideOrders(cardRect, root);
        Assert.AreEqual(DeliveryUiLayout.Bounds(cardRect, root).yMax, DeliveryUiLayout.Bounds(lower, root).yMax, 1f, "닫기 안내도 카드 맨 위에 표시한다.");
        Assert.IsFalse(DeliveryUiLayout.Bounds(cardRect, root).Overlaps(DeliveryUiLayout.Bounds((RectTransform)hud.ordersPanel.transform, root)), "닫기 안내가 주문서를 가리지 않는다.");
        var orderGuidePosition = cardRect.anchoredPosition;
        Assert.IsTrue(hud.ToggleOrders());
        guide.SendMessage("LateUpdate");
        Assert.IsFalse(panel.activeSelf, "주문서를 접은 프레임에 기존 설명도 숨긴다.");
        Assert.AreEqual(orderGuidePosition, cardRect.anchoredPosition);
        yield return Until(()=>flow.TutorialGuide.Step==TutorialGuideStep.Move);
        yield return null;
        yield return Click(Mouse.current, dialogueNext);
        Assert.IsTrue(hud.ToggleOrders(), "이동 연습 중에도 주문서를 펼칠 수 있다.");
        Assert.IsTrue(hud.ToggleOrders());
        CaptureKeys(guide,TutorialGuideStep.Move,"MovementKeys",true,false,true,false,false);
        CaptureKeys(guide,TutorialGuideStep.Move,"MovementRightKeys",false,true,false,true,false);
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {walkedDistance=1}));yield return null;
        guide.GetType().GetMethod("UpdatePressedKeys",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(guide,new object[]{TutorialGuideStep.Run,false,false,true,false,true});
        var card=(Image)Field(guide,"card");var tint=(Material)Field(guide,"keyTint");
        Assert.AreSame(tint,card.material);Assert.AreEqual(1,tint.GetFloat("_Shift"));
        Assert.AreEqual(1,tint.GetVector("_Pressed").z);
        Assert.AreEqual(0,card.transform.childCount,"원본 키와 다른 비율의 겹침 이미지는 만들지 않는다.");
        Capture("RunningKeys");Capture("RunningKeysSmall",960,540);
        CaptureKeys(guide,TutorialGuideStep.Run,"RunningRightKeys",false,false,false,true,true);
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {ranDistance=1}));
        Assert.AreEqual(TutorialGuideStep.CookPatty,flow.TutorialGuide.Step);yield return null;
        CheckOffscreenArrows(guide);
        var player=Find("PlayerMovement");player.GetComponent<Rigidbody2D>().simulated=false;
        var grill=Find("CookAndRun.Cooking.GrillSystem");var slots=(Array)Field(grill,"slots");var slot=slots.GetValue(0);
        player.transform.position=((Transform)Field(slot,"interactionPoint")).position;yield return null;
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        var model=(GrillSlotState)Field(slot,"model");
        yield return Until(()=>model.State==PattyState.Burnt);
        Assert.That(model.ElapsedSeconds, Is.InRange(1d, 1d+Time.maximumDeltaTime));
        Assert.IsFalse((bool)Call(grill,"TryInteract"), "대사가 끝날 때까지 탄 패티를 치울 수 없다.");
        Assert.IsNotNull(GameObject.Find("PattyCookingLesson"));
        yield return null; Capture("FirstBurnDialogue");
        Assert.AreSame(Field(Field(guide,"art"),"surprised"), portrait.texture);
        yield return Click(Mouse.current, dialogueNext);
        yield return PressSpace();
        Assert.IsNotNull(GameObject.Find("PattyCookingLesson"));
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        Assert.AreEqual(PattyState.Empty,model.State);
        yield return null;
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        yield return Until(()=>GameObject.Find("PattyCookingLesson")!=null);
        double elapsed=model.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.25f);Assert.Greater(model.ElapsedSeconds,elapsed);Assert.AreEqual(PattyState.Cooking,model.State);
        CheckMovementDuringCooking(player,flow);
        flow.SetPaused(true);elapsed=model.ElapsedSeconds;yield return new WaitForSecondsRealtime(.15f);
        Assert.AreEqual(elapsed,model.ElapsedSeconds);Assert.IsFalse(flow.ConfirmTutorialCookingLesson(false));flow.SetPaused(false);yield return null;
        CheckLesson(grill,false);Capture("PattyLesson");Capture("PattyLessonSmall",960,540);
        yield return PressKey(Key.S, .15f);
        yield return Until(()=>model.State==PattyState.Cooked && flow.CanAcceptActions);
        Assert.IsTrue(flow.TutorialPattyLessonRead);Assert.LessOrEqual(model.ElapsedSeconds,(double)Property(grill,"CookSeconds")+.5);
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        var inventory=Find("CookAndRun.Cooking.KitchenPattyInventory");Assert.AreEqual(1,Property(inventory,"CookedPattyCount"));
        if(flow.TutorialGuide.Step==TutorialGuideStep.CookPatty)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {cookedPatties=1}));
        var tray=Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);Call(inventory,"MoveAllCookedPattiesTo",tray);
        if(flow.TutorialGuide.Step==TutorialGuideStep.StorePatty)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {trayPatties=1}));
        Assert.AreEqual(TutorialGuideStep.FryFries,flow.TutorialGuide.Step);
        yield return FryAndTakeDrink(player, 0, checkLayout: true);
        Assert.IsTrue((bool)Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));yield return null;yield return null;
        var assembly=Find("CookAndRun.Cooking.BurgerAssemblyController");CheckGuidePlacement(assembling: true);Capture("AssemblyAboveButtons");Capture("AssemblyAboveButtonsSmall",960,540);
        PlaceRemainingIngredients(assembly);
        ((Button)Property(assembly,"TutorialFinishButton")).onClick.Invoke();yield return null;
        Assert.IsTrue((bool)Property(assembly,"TutorialExitReady"));
        ((Button)Property(assembly,"TutorialBackButton")).onClick.Invoke();yield return null;
        if(flow.TutorialGuide.Step==TutorialGuideStep.AssembleBurger)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {burgers=1}));
        var packing=Find("CookAndRun.Cooking.PackingController");var table=(Vector3)Field(packing,"table");player.transform.position=new Vector3(table.x,player.transform.position.y,0);yield return null;
        yield return null;
        Assert.IsTrue(((SpriteRenderer)Property(packing,"TutorialDepositPrompt")).enabled);
        Assert.IsFalse(((SpriteRenderer)Property(packing,"TutorialOpenPrompt")).enabled);
        Capture("PackingStationPrompts",960,540);
        Assert.AreEqual(3,Call(packing,"TryDeposit"));
        if(flow.TutorialGuide.Step==TutorialGuideStep.DepositFoods)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {packingFoods=3}));
        Assert.IsTrue((bool)Call(packing,"SetOpen",true));yield return null;yield return null;
        CheckGuidePlacement();Capture("PackingAboveButtons");Capture("PackingAboveButtonsSmall",960,540);
        var mouse=Mouse.current??InputSystem.AddDevice<Mouse>();
        foreach(var name in new[]{"PackingFood0","PackingFood10","PackingFood20"}) {
            var button=GameObject.Find(name).GetComponent<Button>();
            int index=int.Parse(name.Substring("PackingFood".Length));
            var view=Find("CookAndRun.Cooking.PackingView");
            int source=((int[])Field(view,"slotIndices"))[index];
            Assert.IsFalse((bool)Call(packing,"IsSelected",source));
            yield return Click(mouse,button);
            Assert.IsTrue((bool)Call(packing,"IsSelected",source),"첫 클릭으로 즉시 선택되어야 한다.");
        }
        var packButton=GameObject.Find("PackSelected").GetComponent<Button>();
        Assert.IsNull(((Image)packButton.targetGraphic).sprite);Assert.AreEqual(0,packButton.targetGraphic.color.a);
        Assert.IsTrue(packButton.interactable);Assert.AreEqual(1,packButton.targetGraphic.canvasRenderer.GetColor().a);
        Capture("PackingSelected");
        var packingView=Find("CookAndRun.Cooking.PackingView");
        var layout=packingView.GetType().GetMethod("LayoutFoodDetails",BindingFlags.Instance|BindingFlags.NonPublic);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<200;i++){layout.Invoke(packingView,null);guide.SendMessage("LateUpdate");}
        watch.Stop();Debug.Log("Packing UI stable layout average ms: "+watch.Elapsed.TotalMilliseconds/200);
        Assert.Less(watch.Elapsed.TotalMilliseconds/200,20,"정지 상태 UI 배치가 프레임 예산을 소비하지 않아야 한다.");
        Assert.IsTrue((bool)Call(packing,"SelectBagNote",101));
        Assert.IsTrue((bool)Call(packing,"TryPackSelected"));Assert.IsTrue((bool)Call(packing,"SetOpen",false));yield return null;
        if(flow.TutorialGuide.Step==TutorialGuideStep.PackBag)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {packedBags=1}));
        yield return null;CheckGuidePlacement();Capture("DepartureAboveButtons");
    }
    static void CheckMovementDuringCooking(Component player,GameFlowController flow)
    {
        Assert.IsTrue(flow.CanAcceptActions);Assert.AreEqual(0,flow.Session.LoadingDepth);
        var body=player.GetComponent<Rigidbody2D>();
        var field=player.GetType().GetField("moveX",BindingFlags.Instance|BindingFlags.NonPublic);
        field.SetValue(player,1f);player.SendMessage("FixedUpdate");Assert.Greater(body.linearVelocity.x,0,"조리 설명 중 이동 물리를 막지 않는다.");
        field.SetValue(player,0f);player.SendMessage("FixedUpdate");
    }
    [UnityTest] public IEnumerator PattyCooksNaturallyWithoutSpaceAndLessonCloses()
    {
        yield return new EnterPlayMode();yield return NaturalCookingJourney();yield return new ExitPlayMode();
    }
    static IEnumerator NaturalCookingJourney()
    {
        Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(()=>GameObject.Find("TutorialHint")!=null);
        Call(Find("CookAndRun.Opening.KitchenOpening"),"Skip");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
        var opening=Find("CookAndRun.Opening.KitchenOpening");((Button)Property(opening,"OrderReceiptButton")).onClick.Invoke();
        Stage1Run.Instance.hud.CloseOrders();
        yield return Until(()=>flow.TutorialGuide.Step==TutorialGuideStep.Move);
        flow.ObserveTutorialGuide(new TutorialGuideObservation {walkedDistance=1});
        flow.ObserveTutorialGuide(new TutorialGuideObservation {ranDistance=1});yield return null;
        var player=Find("PlayerMovement");player.GetComponent<Rigidbody2D>().simulated=false;
        var grill=Find("CookAndRun.Cooking.GrillSystem");var slot=((Array)Field(grill,"slots")).GetValue(0);
        player.transform.position=((Transform)Field(slot,"interactionPoint")).position;yield return null;
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        yield return Until(()=>((GrillSlotState)Field(slot,"model")).State==PattyState.Burnt);
        yield return null;
        Assert.IsFalse(flow.TutorialBurnExplained, "타는 순간 설명을 자동 확인하지 않는다.");
        var dialogue = GameObject.Find("KitchenDialogueCard");
        Assert.IsNotNull(dialogue);
        Assert.AreEqual("앗... 불조절 좀 해야겠다. 패티가 타버렸네...", dialogue.transform.Find("Dialogue").GetComponent<Text>().text);
        var guide = Find("CookAndRun.Presentation.GuidedKitchenTutorial");
        Assert.IsFalse(((GameObject)Field(guide,"panel")).activeInHierarchy, "별도 F 키 안내 카드는 표시하지 않는다.");
        var lesson = GameObject.Find("PattyCookingLesson");
        Assert.IsNotNull(lesson, "대사와 기존 패티 굽는 과정 설명을 함께 표시한다.");
        var cookingPanel = lesson.transform.Find("CookingLessonPanel");
        Assert.AreEqual("F 키를 눌러서 패티를 치우세요.", cookingPanel.Find("StationAction").GetComponent<Text>().text);
        for (int i = 0; i < 3; i++) Assert.IsNotNull(cookingPanel.Find("StateImage" + i).GetComponent<Image>().sprite);
        Assert.IsFalse((bool)Call(grill,"TryInteract"), "대사를 읽기 전에는 탄 패티를 유지한다.");
        Capture("FirstBurnDialogueRestored");
        flow.SetSystemMenuOpen(true);
        dialogue.GetComponentInChildren<Button>().onClick.Invoke();
        Assert.IsFalse(flow.TutorialBurnExplained);
        flow.SetSystemMenuOpen(false);
        dialogue.GetComponentInChildren<Button>().onClick.Invoke();yield return null;
        Assert.IsTrue(flow.TutorialBurnExplained);Assert.IsFalse(Stage1HUD.ReadingChefDialogue);
        Assert.IsTrue(lesson.activeInHierarchy, "치우기 전에는 기존 조리 과정 안내를 유지한다.");
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        Assert.AreEqual(PattyState.Empty, ((GrillSlotState)Field(slot,"model")).State);
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        yield return Until(()=>GameObject.Find("PattyCookingLesson")!=null);
        CheckMovementDuringCooking(player,flow);
        var model=(GrillSlotState)Field(slot,"model");
        yield return Until(()=>model.State==PattyState.Cooked);yield return null;
        Assert.IsFalse(flow.TutorialPattyLessonRead,"Space를 누르지 않았으므로 스킵 요청을 기록하지 않는다.");
        Assert.IsNull(GameObject.Find("PattyCookingLesson"));Assert.IsTrue((bool)Call(grill,"TryInteract"));
    }
    static void CaptureKeys(Component guide,TutorialGuideStep step,string name,bool left,bool right,bool a,bool d,bool shift)
    {
        var card=(Image)Field(guide,"card");var size=card.rectTransform.rect.size;var sprite=card.sprite;
        guide.GetType().GetMethod("UpdatePressedKeys",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(guide,new object[]{step,left,right,a,d,shift});
        Assert.IsTrue(card.preserveAspect);Assert.AreSame(sprite,card.sprite);
        Assert.AreEqual(size,card.rectTransform.rect.size);Assert.AreEqual(0,card.transform.childCount);
        Capture(name);Capture(name+"Small",960,540);
    }
    static void CheckOffscreenArrows(Component guide)
    {
        var camera=Camera.main;var original=camera.transform.position;
        var root=(RectTransform)guide.transform;var arrow=((Image)Field(guide,"targetArrow")).rectTransform;
        try {
            foreach(float offset in new[]{-100f,100f}) {
                camera.transform.position=original+Vector3.right*offset;guide.SendMessage("LateUpdate");
                Assert.IsTrue(arrow.gameObject.activeSelf);
                var panel = (RectTransform)((GameObject)Field(guide, "panel")).transform;
                Assert.IsFalse(DeliveryUiLayout.Bounds(panel, root).Overlaps(DeliveryUiLayout.Bounds(arrow, root)));
                if (offset > 0) Assert.AreEqual(0, arrow.anchoredPosition.y, .1f);
                Assert.AreEqual(-Mathf.Sign(offset),Mathf.Sign(arrow.anchoredPosition.x));
                Assert.IsFalse(((RectTransform)Field(guide,"targetLabelPanel")).gameObject.activeSelf);
                Capture(offset<0?"OffscreenRight":"OffscreenLeft",960,540);
            }
        } finally {camera.transform.position=original;guide.SendMessage("LateUpdate");}
    }
    static IEnumerator PressSpace(float seconds = 0) => PressKey(Key.Space, seconds);
    static IEnumerator TapShortcut(Component receiver, Key key)
    {
        yield return null;
        var keyboard = Keyboard.current;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        InputSystem.Update();
        Assert.IsTrue(keyboard[key].wasPressedThisFrame);
        receiver.SendMessage("Update");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
        yield return null;
    }
    static IEnumerator PressKey(Key key, float seconds = 0) {
        var keyboard=Keyboard.current??InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));InputSystem.Update();yield return null;
        if (seconds > 0) yield return new WaitForSecondsRealtime(seconds);
        yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
    }
    static IEnumerator Click(Mouse mouse,Button button) {
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;
        var position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        var hits=new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=position},hits);
        Assert.AreSame(button,hits[0].gameObject.GetComponentInParent<Button>(),"음식 첫 클릭을 다른 UI가 가로채지 않아야 한다.");
        foreach(ushort state in new ushort[]{0,1,0}) {
            InputSystem.QueueStateEvent(mouse,new MouseState{position=position,buttons=state});InputSystem.Update();
            EventSystem.current.currentInputModule.Process();yield return null;
        }
    }
    static void AssertTopRightBesideOrders(RectTransform panel, RectTransform root)
    {
        var bounds = DeliveryUiLayout.Bounds(panel, root);
        Assert.AreEqual(root.rect.xMax - 16, bounds.xMax, 1f);
        var orders = DeliveryUiLayout.Bounds((RectTransform)Stage1Run.Instance.hud.ordersPanel.transform, root);
        float available = root.rect.xMax - orders.xMax - 28;
        float top = available >= panel.rect.width * .45f ? root.rect.yMax - 24 : orders.yMin - 12;
        Assert.AreEqual(top, bounds.yMax, 1f);
    }
    static void AssertTopCenter(RectTransform panel, RectTransform root)
    {
        var bounds = DeliveryUiLayout.Bounds(panel, root);
        Assert.AreEqual(root.rect.center.x, bounds.center.x, 1f);
        Assert.AreEqual(root.rect.yMax - 24, bounds.yMax, 1f);
    }
    static void CheckGuidePlacement(bool assembling = false)
    {
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");var root=(RectTransform)guide.transform;
        var panel=((GameObject)Field(guide,"panel")).transform as RectTransform;
        Assert.IsTrue(DeliveryUiLayout.Visible(panel));
        if(assembling) {
            var card = DeliveryUiLayout.Bounds(panel, root);
            var assembly = Find("CookAndRun.Cooking.BurgerAssemblyController");
            var finish = (Button)Property(assembly, "TutorialFinishButton");
            var button = DeliveryUiLayout.Bounds((RectTransform)finish.transform, root);
            Assert.Less(card.xMax, button.xMin);
            var orders = (RectTransform)Stage1Run.Instance.hud.ordersPanel.transform;
            if(DeliveryUiLayout.Visible(orders))
            {
                var request = DeliveryUiLayout.Bounds(orders,root);
                Assert.That(card.yMax,Is.EqualTo(request.yMax).Within(1));
                Assert.That(card.yMin,Is.EqualTo(request.yMin).Within(1));
            }
        }
        else AssertTopCenter(panel, root);
        var packing=Find("CookAndRun.Cooking.PackingView");
        if(packing!=null)foreach(var text in packing.GetComponentsInChildren<Text>()) {
            if((text.name!="PackingMessage" && text.name!="PackingCounts") || string.IsNullOrEmpty(text.text) || !DeliveryUiLayout.Visible(text.rectTransform))continue;
            var size=new Vector2(Mathf.Min(text.rectTransform.rect.width,text.preferredWidth),Mathf.Min(text.rectTransform.rect.height,text.preferredHeight));
            var glyph=DeliveryUiLayout.Bounds(text.rectTransform,new Rect(text.rectTransform.rect.center-size*.5f,size),root);
            Assert.IsFalse(DeliveryUiLayout.Bounds(panel,root).Overlaps(glyph),"포장 상태 문구를 가리지 않는다: "+text.name);
        }
        foreach(var rect in new[]{panel,(RectTransform)Field(guide,"targetLabelPanel")}) {
            if(!DeliveryUiLayout.Visible(rect))continue;
            var bounds=DeliveryUiLayout.Bounds(rect,root);
            foreach(var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if(!button.transform.IsChildOf(rect) && DeliveryUiLayout.Visible(button.transform as RectTransform))
                    Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(button.transform as RectTransform,root)),"안내가 기존 버튼을 가리지 않는다: "+button.name);
        }
    }
    static void CheckShortcutHint(Component guide, string expected, bool besideArrow = true)
    {
        var hint = GameObject.Find("TutorialButtonShortcut").GetComponent<Text>();
        Assert.AreEqual(expected, hint.text);
        Assert.AreEqual(besideArrow ? Color.white : DeliveryReadableStyle.Ink, hint.color);
        Assert.AreEqual(besideArrow, hint.GetComponent<Outline>().enabled);
        var root = (RectTransform)guide.transform;
        var hintBounds = DeliveryUiLayout.Bounds(hint.rectTransform, root);
        var arrowBounds = DeliveryUiLayout.Bounds(((Image)Field(guide, "targetArrow")).rectTransform, root);
        Assert.IsFalse(hintBounds.Overlaps(arrowBounds), $"문구 {hintBounds}, 화살표 {arrowBounds}");
        var dx = Mathf.Max(0, hintBounds.xMin - arrowBounds.xMax, arrowBounds.xMin - hintBounds.xMax);
        var dy = Mathf.Max(0, hintBounds.yMin - arrowBounds.yMax, arrowBounds.yMin - hintBounds.yMax);
        if (besideArrow) Assert.Less(Mathf.Sqrt(dx * dx + dy * dy), 64, "안내 문구는 화살표 바로 옆에 표시한다.");
        Assert.IsTrue(root.rect.Contains(hintBounds.min) && root.rect.Contains(hintBounds.max));
    }

    static void CheckLesson(Component station,bool fries)
    {
        var lesson=Find("CookAndRun.Presentation.TutorialCookingLesson");var card=(RectTransform)Property(lesson,"Panel");var root=(RectTransform)lesson.transform;
        var timing=string.Join(" ",card.GetComponentsInChildren<Text>().Select(t=>t.text));
        Assert.IsEmpty(card.GetComponentsInChildren<Button>());Assert.IsNull(GameObject.Find("HoldToSkip"));
        StringAssert.Contains("S 키를 누르면", timing);
        Assert.IsFalse(card.GetComponentsInChildren<Graphic>().Any(g=>g.raycastTarget),"조리 설명이 클릭을 가로채지 않아야 한다.");
        StringAssert.Contains(((double)Property(station,"CookSeconds")).ToString("0.#")+"초",timing);
        StringAssert.Contains(((double)Property(station,"BurnAfterSeconds")).ToString("0.#")+"초 후 탐",timing);
        Assert.AreEqual(3,card.GetComponentsInChildren<Image>().Count(i=>i.name.StartsWith("StateImage")));
        Assert.AreEqual(3,card.GetComponentsInChildren<Image>().Count(i=>i.name.StartsWith("Gauge")));
        var bounds=DeliveryUiLayout.Bounds(card,root);AssertTopCenter(card, root);
        foreach(var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            if(!button.transform.IsChildOf(card) && DeliveryUiLayout.Visible(button.transform as RectTransform))
                Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(button.transform as RectTransform,root)),"조리 설명이 버튼을 가리지 않는다: "+button.name);
        var camera=Camera.main;var target=(Vector3)Property(station,"TutorialTargetPosition");
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,camera.WorldToScreenPoint(target),null,out var point);
        Assert.IsFalse(bounds.Contains(point),"오른쪽 설명이 실제 조리 기구를 가리지 않는다.");
    }
}
