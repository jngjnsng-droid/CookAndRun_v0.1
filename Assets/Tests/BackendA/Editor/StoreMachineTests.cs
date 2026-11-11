using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class StoreMachineTests
{
    const string Scope = "StoreMachineTests";
    [SetUp] public void SaveProfile() => TutorialTestActions.BeginSavedProfile(Scope, 63);
    [TearDown] public void RestoreProfile() => TutorialTestActions.EndSavedProfile(Scope);
    [UnityTearDown] public IEnumerator StopPlay() { if (Application.isPlaying) yield return new ExitPlayMode(); }
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    static object Read(object obj, string name) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(obj)
        ?? obj.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(obj);
    static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(obj, args);
    static Component Find(string name) => (Component)Object.FindFirstObjectByType(Runtime(name));
    static IEnumerator Until(Func<bool> condition, float seconds = 35)
    { float end = Time.realtimeSinceStartup + seconds; while (!condition() && Time.realtimeSinceStartup < end) yield return null; Assert.IsTrue(condition()); }
    static IEnumerator Load(string name)
    { var op = SceneManager.LoadSceneAsync(name); while (!op.isDone) yield return null; yield return null; yield return Ready(name); }
    static IEnumerator Ready(string name) => Until(() => SceneManager.GetActiveScene().name == name && !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsTransitionActive && !GameplayLoadingBridge.IsSceneSwitching);
    static IEnumerator Direct(string name) { var op = SceneManager.LoadSceneAsync(name); while (!op.isDone) yield return null; }
    static Button Button(string name) { var found = GameObject.Find(name); Assert.IsNotNull(found, name + " in " + SceneManager.GetActiveScene().name); return found.GetComponent<Button>(); }
    static object[] Products => ((Array)Read(Find("CookAndRun.Presentation.StoreScreen"), "products")).Cast<object>().ToArray();
    static object[] PurchasableProducts => Products.Where(x => !(bool)Read(x, "previewOnly")).ToArray();
    static void CheckOwned()
    {
        foreach (var product in PurchasableProducts)
        {
            var button = (Button)Read(product, "buy"); Assert.IsFalse(button.interactable);
            bool spatula = (string)Read(product, "id") == ProgressionSettings.SpatulaId;
            Assert.AreEqual(spatula ? "최대 레벨" : "구매 완료", button.GetComponentInChildren<Text>().text);
            Assert.AreEqual(spatula ? 5 : 1, GameFlowController.Instance.Session.GetPurchaseLevel((string)Read(product, "id")));
        }
    }
    [Test] public void FreeOffersAreSinglePurchaseAndPaidOffersRequireFunds()
    {
        var session = new GameSession(0, false);
        Assert.IsTrue(session.TryOpenShop()); Assert.IsFalse(session.TryOpenShop());
        foreach (var id in new[] { ProgressionSettings.FryerSpeedMachineId, ProgressionSettings.AutoPattyMachineId })
        { var offer = new ShopOffer(id, 0); Assert.IsTrue(session.TryPurchase(offer)); Assert.IsFalse(session.TryPurchase(offer)); }
        Assert.AreEqual(0, session.Wallet); Assert.IsFalse(session.TryPurchase(new ShopOffer("paid", 1)));
        var store = new PlayerProgressStore(Scope + ".Model");
        try
        { store.Save(session.Wallet, 7, session.PurchaseLevels); var saved = store.Load(999, 0); Assert.AreEqual(0, saved.Wallet); Assert.AreEqual(7, saved.ClearedStages); Assert.AreEqual(2, saved.Purchases.Count); }
        finally { PlayerPrefs.DeleteKey(Scope + ".Model"); PlayerPrefs.Save(); }
        var playing = new GameSession(); playing.StartChapter(); Assert.IsFalse(playing.TryOpenShop());
    }
    [Test] public void AutomaticChamberUsesExistingCookAndExactlyOnceTransfer()
    {
        var slot = new AutomaticPattyState(); int count = 0;
        Func<bool> output = () => { count++; return true; };
        slot.Tick(4, 8, 5, output); Assert.AreEqual(PattyState.Cooking, slot.State);
        slot.Tick(0, 8, 5, output); Assert.AreEqual(4, slot.ElapsedSeconds); Assert.AreEqual(0, count);
        slot.Tick(4, 8, 5, output); Assert.AreEqual(1, count); Assert.AreEqual(PattyState.Empty, slot.State);
        slot.Tick(100, 8, 5, () => false); Assert.AreEqual(PattyState.Cooked, slot.State);
        slot.Tick(100, 8, 5, () => false); Assert.AreEqual(PattyState.Cooked, slot.State); Assert.AreEqual(1, count);
        slot.Tick(.01, 8, 5, output); Assert.AreEqual(2, count); Assert.AreEqual(PattyState.Empty, slot.State);
        slot.Tick(3, 8, 5, output); slot.Reset(); Assert.AreEqual(0, slot.ElapsedSeconds); Assert.AreEqual(PattyState.Empty, slot.State);
        slot.Tick(8, 8, 0, output); Assert.AreEqual(3, count, "긴 프레임/탐 유예 0도 완성 순간에 한 번만 회수한다.");
    }
    [Test] public void FryerUpgradeKeepsBurnWindowAndDoesNotRetimeCookingFood()
    {
        var slot = new FryerSlotState(8, 5); Assert.AreEqual(12, slot.CookSeconds);
        slot.ConfigureTimes(4, 5); Assert.AreEqual(6, slot.CookSeconds); Assert.AreEqual(5, slot.BurnAfterSeconds);
        slot.TryInteract(null); slot.ConfigureTimes(8, 99); Assert.AreEqual(6, slot.CookSeconds); Assert.AreEqual(5, slot.BurnAfterSeconds);
        slot.Tick(5.9); Assert.AreEqual(PattyState.Cooking, slot.State); slot.Tick(.2); Assert.AreEqual(PattyState.Cooked, slot.State);
        slot.Tick(4.8); Assert.AreEqual(PattyState.Cooked, slot.State); slot.Tick(.2); Assert.AreEqual(PattyState.Burnt, slot.State);
    }
    [Test] public void DirectTrayOutputCannotOverflowOrConsumeManualInventory()
    {
        var tray = new PattyTrayState(int.MaxValue); Assert.IsFalse(tray.TryAddCookedPatty()); Assert.AreEqual(int.MaxValue, tray.Count);
        tray = new PattyTrayState(); var inventory = new KitchenInventoryState(8); inventory.TryAdd(FoodItem.CookedPatty);
        Assert.IsTrue(tray.TryAddCookedPatty()); Assert.AreEqual(1, tray.Count); Assert.AreEqual(1, inventory.CountOf(FoodItem.CookedPatty));
        Assert.AreEqual(1, tray.DepositAll(inventory)); Assert.AreEqual(2, tray.Count); Assert.AreEqual(0, inventory.Count);
    }
    [Test] public void SpatulaUsesBaseTimeAndMinimumWithoutAccumulation()
    {
        var config = ScriptableObject.CreateInstance(Runtime("CookAndRun.Cooking.KitchenCookingConfig"));
        try
        {
            for (int level = 0; level <= 5; level++) Assert.AreEqual(8f - level, Call(config, "PattyCookSeconds", level));
            Assert.AreEqual(8f, Call(config, "PattyCookSeconds", -1));
            Assert.AreEqual(3f, Call(config, "PattyCookSeconds", 999));
            config.GetType().GetField("cookSeconds").SetValue(config, 3f);
            Assert.AreEqual(1f, Call(config, "PattyCookSeconds", 5));
            Assert.AreEqual(1f, Call(config, "PattyCookSeconds", 5));
            Assert.AreEqual(3f, Read(config, "cookSeconds")); Assert.AreEqual(5f, Read(config, "burnAfterSeconds"));
        }
        finally { Object.DestroyImmediate(config); }
    }
    [Test] public void SpatulaCanBePurchasedFiveTimesAndPersistsWithOtherPurchases()
    {
        var session = new GameSession(0, false); Assert.IsTrue(session.TryOpenShop());
        var offer = new ShopOffer(ProgressionSettings.SpatulaId, 0, 5);
        for (int i = 1; i <= 5; i++) { Assert.IsTrue(session.TryPurchase(offer)); Assert.AreEqual(i, session.GetPurchaseLevel(offer.Id)); }
        Assert.IsFalse(session.TryPurchase(offer)); Assert.AreEqual(0, session.Wallet);
        var storage = new PlayerProgressStore(Scope + ".Spatula");
        try
        {
            storage.Save(session.Wallet, 63, session.PurchaseLevels); var saved = storage.Load(100, 0);
            Assert.AreEqual(5, saved.Purchases[ProgressionSettings.SpatulaId]); Assert.AreEqual(0, saved.Wallet); Assert.AreEqual(63, saved.ClearedStages);
        }
        finally { PlayerPrefs.DeleteKey(Scope + ".Spatula"); PlayerPrefs.Save(); }
    }
    [Test] public void AutomaticCookingSnapshotsEachPattyAndResetCannotPayOldWork()
    {
        var slot = new AutomaticPattyState(); int output = 0; Func<bool> receive = () => { output++; return true; };
        slot.Tick(1, 8, 5, receive); slot.Tick(5, 3, 5, receive);
        Assert.AreEqual(8, slot.CookSeconds); Assert.AreEqual(PattyState.Cooking, slot.State); Assert.AreEqual(0, output);
        slot.Tick(2, 3, 5, receive); Assert.AreEqual(1, output);
        slot.Tick(3, 3, 5, receive); Assert.AreEqual(2, output);
        slot.Tick(2.5, 3, 5, receive); slot.Reset(); slot.Tick(.5, 3, 5, receive);
        Assert.AreEqual(2, output); Assert.AreEqual(.5, slot.ElapsedSeconds); Assert.AreEqual(PattyState.Cooking, slot.State);
    }
    [UnityTest] public IEnumerator MerchantDialogueAdvancesOnlyOnSceneEntryAndWraps()
    { yield return new EnterPlayMode(); yield return DialogueJourney(); yield return new ExitPlayMode(); }
    static IEnumerator DialogueJourney()
    {
        GameplayLoadingBridge.SceneLoader = Direct;
        for (int i = 0; i < 6; i++)
        {
            yield return Load("Store");
            var screen = Find("CookAndRun.Presentation.StoreScreen"); var text = (Text)Read(screen, "dialogueText");
            var lines = (string[])Read(screen, "merchantLines"); Assert.AreEqual(5, lines.Length); Assert.AreEqual(lines[i % 5], text.text);
            string before = text.text;
            Assert.IsTrue((bool)Read(screen, "IsCatalogOpen")); yield return null;
            if (i == 0) Assert.IsTrue(GameFlowController.Instance.TryBuy(ProgressionSettings.FryerSpeedMachineId));
            Button("CloseCatalog").onClick.Invoke(); screen.gameObject.SetActive(false); screen.gameObject.SetActive(true); yield return null;
            Assert.AreEqual(before, text.text, "갱신/구매/동일 오브젝트 재활성화는 대사를 넘기지 않는다.");
        }
    }
    [UnityTest] public IEnumerator ShopButtonsBuyAtZeroOnceAndRestoreAfterRestart()
    {
        yield return new EnterPlayMode(); yield return ShopJourney(); yield return new ExitPlayMode();
        yield return new EnterPlayMode(); yield return RestoredJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator ShopJourney()
    {
        Assert.IsTrue(Application.isPlaying); GameplayLoadingBridge.SceneLoader = Direct;
        yield return Load("Stage_Select"); var flow = GameFlowController.Instance;
        Assert.AreEqual(0, flow.Session.Wallet); Assert.IsFalse(flow.TryBuy(ProgressionSettings.AutoPattyMachineId));
        Button("ShopButton").onClick.Invoke(); Assert.IsFalse(flow.OpenStore(), "전환 중 중복 진입 거절"); yield return Ready("Store");
        int purchases = 0; flow.ItemPurchased += _ => purchases++;
        var inputBefore = InputSystem.settings; var input = Object.Instantiate(inputBefore); input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = input; var previousMouse = Mouse.current; var mouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(mouse); mouse.MakeCurrent();
        try
        {
            var screen = Find("CookAndRun.Presentation.StoreScreen");
            Assert.IsTrue((bool)Read(screen, "IsCatalogOpen"));
            Assert.IsFalse(((Button)Read(screen, "openShop")).gameObject.activeSelf);
            var cards = Products.Select(x => ((RectTransform)Read(x, "card")).GetInstanceID()).ToArray();
            Assert.IsTrue((bool)Read(screen, "IsCatalogOpen"));
            yield return Click(mouse, Button("CloseCatalog")); Assert.IsFalse((bool)Read(screen, "IsCatalogOpen"));
            Assert.AreEqual(0, purchases); Assert.AreEqual(0, flow.Session.Wallet);
            yield return Click(mouse, Button("OpenStoreCatalog"));
            CollectionAssert.AreEqual(cards, Products.Select(x => ((RectTransform)Read(x, "card")).GetInstanceID()).ToArray());
            foreach (var product in PurchasableProducts)
            {
                yield return RevealProduct(mouse, product);
                var buy = (Button)Read(product, "buy"); Assert.IsTrue(buy.interactable);
                Assert.AreEqual("0원", ((Text)Read(product, "price")).text);
                string line = ((Text)Read(screen, "dialogueText")).text;
                string id = (string)Read(product, "id"); int maximum = id == ProgressionSettings.SpatulaId ? 5 : 1;
                for (int level = 1; level <= maximum; level++)
                {
                    yield return Click(mouse, buy);
                    Assert.AreEqual(level, flow.Session.GetPurchaseLevel(id));
                    Assert.AreEqual(line, ((Text)Read(screen, "dialogueText")).text, "구매는 대사를 진행하지 않는다.");
                    if (id == ProgressionSettings.SpatulaId)
                    {
                        StringAssert.Contains($"Lv.{level}/5", ((Text)Read(product, "title")).text);
                        if (level < 5) StringAssert.Contains($"다음 Lv.{level + 1}", ((Text)Read(product, "description")).text);
                    }
                }
                buy.onClick.Invoke(); buy.onClick.Invoke();
            }
            Assert.AreEqual(7, purchases); Assert.AreEqual(0, flow.Session.Wallet); CheckOwned();
            yield return Click(mouse, Button("BackToStageSelection")); yield return Ready("Stage_Select");
        }
        finally { InputSystem.RemoveDevice(mouse); if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent(); InputSystem.settings = inputBefore; Object.DestroyImmediate(input); }
        foreach (var id in new[] { ProgressionSettings.AutoPattyMachineId, ProgressionSettings.FryerSpeedMachineId }) Assert.AreEqual(1, flow.Session.GetPurchaseLevel(id));
        Button("ShopButton").onClick.Invoke(); yield return Ready("Store");
        Assert.IsTrue((bool)Read(Find("CookAndRun.Presentation.StoreScreen"), "IsCatalogOpen")); CheckOwned();
    }
    static IEnumerator RestoredJourney()
    {
        Assert.IsTrue(Application.isPlaying); GameplayLoadingBridge.SceneLoader = Direct;
        yield return Load("Store"); CheckOwned(); Assert.AreEqual(0, GameFlowController.Instance.Session.Wallet);
        Assert.AreEqual(1, Object.FindObjectsByType<GameFlowController>(FindObjectsSortMode.None).Length);
    }
    static IEnumerator RevealProduct(Mouse mouse, object product)
    {
        int target = Array.IndexOf(Products, product) / 2;
        var screen = Find("CookAndRun.Presentation.StoreScreen");
        while ((int)Read(screen, "CurrentPage") > target) yield return Click(mouse, (Button)Read(screen, "previousPage"));
        while ((int)Read(screen, "CurrentPage") < target) yield return Click(mouse, (Button)Read(screen, "nextPage"));
    }
    static IEnumerator Click(Mouse mouse, Button button)
    {
        Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases(); var at = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, hits);
        Assert.IsNotEmpty(hits, $"{button.name}: at={at}, screen={Screen.width}x{Screen.height}, active={button.gameObject.activeInHierarchy}, enabled={button.interactable}"); Assert.AreSame(button, hits[0].gameObject.GetComponentInParent<Button>());
        foreach (ushort buttons in new ushort[] { 0, 1, 0 }) { InputSystem.QueueStateEvent(mouse, new MouseState { position = at, buttons = buttons }); InputSystem.Update(); EventSystem.current.currentInputModule.Process(); yield return null; }
    }
    [UnityTest] public IEnumerator PurchasedMachinesCookPauseTransferAndResetWithoutLosingOwnership()
    { yield return new EnterPlayMode(); yield return CookingJourney(); yield return new ExitPlayMode(); }
    static IEnumerator CookingJourney()
    {
        Assert.IsTrue(Application.isPlaying); GameplayLoadingBridge.SceneLoader = Direct;
        yield return Load("Kitchen"); yield return Until(() => GameFlowController.Instance.CanAcceptActions);
        var config = Resources.Load<ScriptableObject>("KitchenCookingConfig");
        var runtimeType = Runtime("CookAndRun.Cooking.FryerCookingRuntime"); var connect = runtimeType.GetMethod("ConnectSlot");
        var originalBasket = (FryerSlotState)connect.Invoke(null, new object[] { 0, config }); Assert.AreEqual(12, originalBasket.CookSeconds);
        Assert.IsNull(Object.FindFirstObjectByType(Runtime("CookAndRun.Cooking.AutomaticPattyCooker")));
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
        Button("ShopButton").onClick.Invoke(); yield return Ready("Store"); foreach (var p in PurchasableProducts) Assert.IsTrue(flow.TryBuy((string)Read(p, "id")));
        for (int i = 1; i < 5; i++) Assert.IsTrue(flow.TryBuy(ProgressionSettings.SpatulaId));
        Button("BackToStageSelection").onClick.Invoke(); yield return Ready("Stage_Select");
        Assert.IsTrue(flow.TrySelectStage(1)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        var basket = (FryerSlotState)connect.Invoke(null, new object[] { 0, config }); Assert.AreSame(originalBasket, basket); Assert.AreEqual(6, basket.CookSeconds); Assert.AreEqual(5, basket.BurnAfterSeconds);
        var auto = Find("CookAndRun.Cooking.AutomaticPattyCooker"); Assert.IsNotNull(auto);
        var grill = Find("CookAndRun.Cooking.GrillSystem"); Assert.AreEqual(3d, Read(grill, "CookSeconds")); Assert.AreEqual(5d, Read(grill, "BurnAfterSeconds")); var slots = (Array)Read(grill, "slots"); var manual = (GrillSlotState)Read(slots.GetValue(0), "model");
        Assert.IsTrue(manual.TryInteract(null));
        yield return Until(() => (double)Read(auto, "ElapsedSeconds") > .1); Assert.AreEqual(3d, Read(auto, "CookSeconds"));
        flow.SetPaused(true); double at = (double)Read(auto, "ElapsedSeconds"); int stock = (int)Read(RuntimeStock, "Count");
        yield return new WaitForSecondsRealtime(.25f); Assert.AreEqual(at, (double)Read(auto, "ElapsedSeconds")); Assert.AreEqual(stock, (int)Read(RuntimeStock, "Count"));
        flow.SetPaused(false); yield return Until(() => (int)Read(RuntimeStock, "Count") == 1, 12);
        Assert.AreEqual(PattyState.Cooked, manual.State); Assert.AreEqual(0, (int)Read(Find("CookAndRun.Cooking.KitchenPattyInventory"), "CookedPattyCount"));
        Assert.AreEqual(1, GameObject.Find("PattyTrayStack").transform.childCount);
        yield return Until(() => (double)Read(auto, "ElapsedSeconds") > .25);
        double before = (double)Read(auto, "ElapsedSeconds"); yield return Load("Making_Burger");
        Assert.AreSame(auto, Find("CookAndRun.Cooking.AutomaticPattyCooker")); Assert.GreaterOrEqual((double)Read(auto, "ElapsedSeconds"), before);
        Assert.AreEqual(1, Object.FindObjectsByType(Runtime("CookAndRun.Cooking.AutomaticPattyCooker"), FindObjectsSortMode.None).Length);
        flow.Session.AdvanceTime(1000); yield return null; Assert.AreEqual(SessionState.Result, flow.Session.State);
        at = (double)Read(auto, "ElapsedSeconds"); stock = (int)Read(RuntimeStock, "Count"); yield return new WaitForSecondsRealtime(.25f);
        Assert.AreEqual(at, (double)Read(auto, "ElapsedSeconds")); Assert.AreEqual(stock, (int)Read(RuntimeStock, "Count"));
        Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select"); Assert.AreEqual(0, (int)Read(RuntimeStock, "Count")); Assert.AreEqual(0, (double)Read(auto, "ElapsedSeconds"));
        Assert.AreEqual(PattyState.Empty, (PattyState)Read(auto, "State")); Assert.AreEqual(1, flow.Session.GetPurchaseLevel(ProgressionSettings.AutoPattyMachineId)); Assert.AreEqual(5, flow.Session.GetPurchaseLevel(ProgressionSettings.SpatulaId));
        yield return new WaitForSecondsRealtime(.2f); Assert.AreEqual(0, (int)Read(RuntimeStock, "Count"));
        Assert.IsTrue(flow.TrySelectStage(1)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions); Assert.AreEqual(0, (int)Read(RuntimeStock, "Count"));
        Assert.IsNotNull(GameObject.Find("PattyTrayStack")); Assert.AreEqual(0, GameObject.Find("PattyTrayStack").transform.childCount);
        Assert.AreEqual(3d, Read(Find("CookAndRun.Cooking.GrillSystem"), "CookSeconds"), "주방 재진입 시 강화 효과를 다시 차감하지 않는다.");
    }
    static object RuntimeStock => Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
    [UnityTest] public IEnumerator StoreLayoutFitsWideSquareAndPortraitAndUsesGeneratedSprites()
    { yield return new EnterPlayMode(); yield return LayoutJourney(); yield return new ExitPlayMode(); }
    static IEnumerator LayoutJourney()
    {
        Assert.IsTrue(Application.isPlaying); GameplayLoadingBridge.SceneLoader = Direct; yield return Load("Store");
        var camera = Camera.main; var canvas = GameObject.Find("StoreCanvas").GetComponent<Canvas>(); var scaler = canvas.GetComponent<CanvasScaler>();
        var screen = Find("CookAndRun.Presentation.StoreScreen");
        Assert.IsTrue((bool)Read(screen, "IsCatalogOpen"));
        Assert.IsFalse(((Button)Read(screen, "openShop")).gameObject.activeSelf);
        Assert.IsNotNull(((RectTransform)Read(screen, "window")).GetComponent<Image>().sprite);
        foreach (var p in Products) { var image = (Image)Read(p, "artwork"); Assert.IsTrue(image.preserveAspect); Assert.IsNotNull(image.sprite); }
        foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(1280,720), new Vector2Int(960,540), new Vector2Int(900,900), new Vector2Int(720,1280) })
        {
            var old = camera.targetTexture; var target = new RenderTexture(size.x, size.y, 24); camera.targetTexture = target;
            var mode = canvas.renderMode; var scale = canvas.scaleFactor; scaler.enabled = false; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1; canvas.scaleFactor = Mathf.Sqrt(size.x/1920f * size.y/1080f);
            try
            {
                foreach (int page in new[] { -1, 0, 1, 2 })
                {
                    Call(screen, "CloseCatalog");
                    bool opened = page >= 0;
                    if (opened)
                    {
                        Call(screen, "OpenCatalog");
                        while ((int)Read(screen, "CurrentPage") > page) Call(screen, "PreviousPage");
                        while ((int)Read(screen, "CurrentPage") < page) Call(screen, "NextPage");
                    }
                    Canvas.ForceUpdateCanvases(); screen.SendMessage("LateUpdate"); Canvas.ForceUpdateCanvases(); yield return null;
                    var background = (Image)Read(screen, "shopBackdrop");
                    Assert.AreEqual(16f / 9f, background.sprite.rect.width / background.sprite.rect.height, .002f);
                    Assert.AreEqual(background.sprite.rect.width / background.sprite.rect.height,
                        background.rectTransform.rect.width / background.rectTransform.rect.height, .001f);
                    if (size.x * 9 == size.y * 16)
                    {
                        var filled = Bounds(background.rectTransform, camera);
                        Assert.AreEqual(0, filled.xMin, 1); Assert.AreEqual(0, filled.yMin, 1);
                        Assert.AreEqual(size.x, filled.width, 2); Assert.AreEqual(size.y, filled.height, 1);
                    }
                    var original = (Image)Read(screen, "originalComposition");
                    Assert.IsFalse(background.raycastTarget); Assert.IsFalse(original.raycastTarget);
                    Assert.AreEqual(3f, original.sprite.rect.width / original.sprite.rect.height, .001f);
                    Assert.AreEqual(Mathf.Min(size.x / 3f, size.y), Bounds(original.rectTransform, camera).height, 1);
                    var bubble = (Image)Read(screen, "dialogueBubble"); var dialogue = (Text)Read(screen, "dialogueText");
                    Assert.IsNotNull(bubble.sprite); Assert.IsFalse(bubble.raycastTarget); Assert.IsFalse(dialogue.raycastTarget);
                    Inside(Bounds(bubble.rectTransform, camera), size);
                    Assert.IsFalse(Bounds(bubble.rectTransform, camera).Overlaps(Bounds(((Text)Read(screen, "wallet")).rectTransform, camera)));
                    Assert.AreEqual(6, Products.Length); Assert.AreEqual(3, (int)Read(screen, "PageCount"));
                    var balance = Bounds((RectTransform)Read(screen, "walletBadge"), camera);
                    var back = Bounds((RectTransform)((Button)Read(screen, "back")).transform, camera);
                    Assert.Greater(back.xMin, balance.xMin); Assert.AreEqual(balance.xMax, back.xMax, 1);
                    var returnButton = (Button)Read(screen, "back"); var label = returnButton.GetComponentInChildren<Text>(true);
                    var returnRect = (RectTransform)returnButton.transform;
                    Assert.AreEqual(label.preferredWidth + 32, returnRect.rect.width, 1);
                    Assert.GreaterOrEqual(label.rectTransform.rect.height, label.preferredHeight - 1);
                    var frame = (RectTransform)returnButton.transform.Find("PixelFrame");
                    Assert.AreEqual(returnRect.rect.size, frame.rect.size, "배경과 클릭 영역 크기가 일치한다.");
                    Assert.Less(back.yMax, balance.yMin); Inside(back, size);
                    if (opened)
                    {
                        Assert.AreEqual(2, Products.Count(p => ((RectTransform)Read(p, "card")).gameObject.activeInHierarchy));
                        Assert.AreEqual($"{page + 1} / 3", ((Text)Read(screen, "pageIndicator")).text);
                    }
                    Assert.AreEqual(opened, (bool)Read(screen, "IsCatalogOpen"));
                    var controls = canvas.GetComponentsInChildren<Button>(); var rectangles = new List<Rect>();
                    foreach (var button in controls)
                    {
                        var rect = Bounds((RectTransform)button.transform, camera);
                        Inside(rect, size); Assert.IsFalse(rectangles.Any(other => other.Overlaps(rect)), button.name); rectangles.Add(rect);
                    }
                    if (opened)
                    {
                        var bounds = Bounds((RectTransform)Read(screen, "window"), camera); Inside(bounds, size);
                        var title = (Text)Read(screen, "heading"); Assert.AreEqual(64, title.fontSize);
                        Assert.GreaterOrEqual(title.rectTransform.rect.height, title.preferredHeight - 1);
                        var titleBounds = Bounds(title.rectTransform, camera);
                        Assert.IsFalse(titleBounds.Overlaps(Bounds((RectTransform)((Button)Read(screen, "closeCatalog")).transform, camera)));
                        foreach (var product in Products.Where(p => ((RectTransform)Read(p, "card")).gameObject.activeInHierarchy))
                            Assert.IsFalse(titleBounds.Overlaps(Bounds((RectTransform)Read(product, "card"), camera)));
                        var imageBounds = Bounds(background.rectTransform, camera);
                        float sourceHeight = Mathf.Min(size.x / 3f, size.y);
                        Assert.AreEqual(size.y * .5f + sourceHeight * (.43f - .5f), bounds.yMax, 1, "목록의 기존 화면 위치를 유지한다.");
                    }
                    else
                    {
                        var imageBounds = Bounds(background.rectTransform, camera);
                        var open = Bounds((RectTransform)((Button)Read(screen, "openShop")).transform, camera);
                        float sourceHeight = Mathf.Min(size.x / 3f, size.y);
                        Assert.AreEqual(size.x * .5f, open.center.x, 1);
                        Assert.AreEqual(size.y * .5f + sourceHeight * (.325f - .5f), open.center.y, 1, "탁자 버튼의 기존 화면 위치를 유지한다.");
                        Assert.IsFalse(((GameObject)Read(screen, "catalogLayer")).activeSelf);
                    }
                    Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene").Invoke(null,
                        new object[]{"UserSettings/StoreBackgroundValidation/" + (opened ? "CatalogPage" + (page + 1) + "_" : "Counter_") + size.x + "x" + size.y + ".png",size.x,size.y});
                }
            }
            finally { canvas.renderMode = mode; canvas.scaleFactor = scale; scaler.enabled = true; camera.targetTexture = old; Object.Destroy(target); }
        }
    }
    [UnityTest] public IEnumerator ProductPagesReuseCardsAndBlockHiddenAndPreviewPurchases()
    { yield return new EnterPlayMode(); yield return PageJourney(); yield return new ExitPlayMode(); }
    static IEnumerator PageJourney()
    {
        GameplayLoadingBridge.SceneLoader = Direct; yield return Load("Store");
        var flow = GameFlowController.Instance; var screen = Find("CookAndRun.Presentation.StoreScreen");
        Assert.AreEqual(3, flow.Settings.shopItems.Length, "이번 표시는 기존 구매 상품을 추가 등록하지 않는다.");
        var cards = Products.Select(x => ((RectTransform)Read(x, "card")).GetInstanceID()).ToArray();
        Assert.AreEqual(6, Products.Select(x => (string)Read(x, "id")).Distinct().Count());
        Assert.AreEqual(6, Products.Select(x => ((Image)Read(x, "artwork")).sprite).Distinct().Count());
        string dialogue = ((Text)Read(screen, "dialogueText")).text;
        var inputBefore = InputSystem.settings; var input = Object.Instantiate(inputBefore); input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = input; var previousMouse = Mouse.current; var mouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(mouse); mouse.MakeCurrent();
        try
        {
            Assert.IsTrue((bool)Read(screen, "IsCatalogOpen"));
            Assert.IsFalse(((Button)Read(screen, "openShop")).gameObject.activeSelf);
            for (int page = 0; page < 3; page++)
            {
                Assert.AreEqual("Store", SceneManager.GetActiveScene().name); Assert.AreEqual(page, (int)Read(screen, "CurrentPage"));
                var previous = (Button)Read(screen, "previousPage"); var next = (Button)Read(screen, "nextPage");
                Assert.AreEqual(page > 0, previous.gameObject.activeSelf); Assert.AreEqual(page < 2, next.gameObject.activeSelf);
                for (int i = 0; i < Products.Length; i++)
                {
                    var product = Products[i]; var card = (RectTransform)Read(product, "card"); var buy = (Button)Read(product, "buy");
                    Assert.AreEqual(i / 2 == page, card.gameObject.activeInHierarchy);
                    if (i / 2 != page) Assert.IsFalse(buy.interactable);
                    if ((bool)Read(product, "previewOnly"))
                    {
                        Assert.IsFalse(buy.interactable); Assert.AreEqual("준비 중", buy.GetComponentInChildren<Text>().text);
                        Assert.AreEqual("가격 미정", ((Text)Read(product, "price")).text); buy.onClick.Invoke();
                    }
                }
                Assert.AreEqual(dialogue, ((Text)Read(screen, "dialogueText")).text);
                if (page < 2)
                {
                    var old = Products[page * 2]; var oldBuy = (Button)Read(old, "buy"); string id = (string)Read(old, "id");
                    int before = flow.Session.GetPurchaseLevel(id);
                    yield return Click(mouse, next);
                    oldBuy.onClick.Invoke(); Assert.AreEqual(before, flow.Session.GetPurchaseLevel(id), "이전 페이지 이벤트는 구매하지 않는다.");
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, oldBuy.transform.position) }, hits);
                    Assert.IsFalse(hits.Any(hit => hit.gameObject.transform.IsChildOf(((RectTransform)Read(old, "card")))));
                }
            }
            Call(screen, "NextPage"); Assert.AreEqual(2, (int)Read(screen, "CurrentPage"));
            yield return Click(mouse, (Button)Read(screen, "previousPage")); yield return Click(mouse, (Button)Read(screen, "previousPage"));
            Call(screen, "PreviousPage"); Assert.AreEqual(0, (int)Read(screen, "CurrentPage"));
            EventSystem.current.SetSelectedGameObject(((Button)Read(Products[0], "buy")).gameObject);
            Call(screen, "NextPage"); Assert.IsNull(EventSystem.current.currentSelectedGameObject);
            CollectionAssert.AreEqual(cards, Products.Select(x => ((RectTransform)Read(x, "card")).GetInstanceID()).ToArray());
            Assert.AreEqual(0, flow.Session.Wallet); Assert.AreEqual(0, flow.Session.PurchaseLevels.Count);
        }
        finally { InputSystem.RemoveDevice(mouse); if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent(); InputSystem.settings = inputBefore; Object.DestroyImmediate(input); }
    }
    static Rect Bounds(RectTransform rect, Camera camera)
    {
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]); var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
    static void Inside(Rect rect, Vector2Int size)
    {
        Assert.GreaterOrEqual(rect.xMin, -.5f); Assert.GreaterOrEqual(rect.yMin, -.5f);
        Assert.LessOrEqual(rect.xMax, size.x + .5f); Assert.LessOrEqual(rect.yMax, size.y + .5f);
    }

}
