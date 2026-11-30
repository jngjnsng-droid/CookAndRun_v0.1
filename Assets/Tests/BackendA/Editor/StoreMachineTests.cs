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
    const int FullCatalogCost = 182000;
    [SetUp] public void SaveProfile()
    {
        TutorialTestActions.BeginSavedProfile(Scope, 63);
        new PlayerProgressStore().Save(FullCatalogCost, 63, new Dictionary<string,int>());
    }
    static int ExpectedPrice(string id, int owned = 0) => id switch
    {
        ProgressionSettings.SpatulaId or ProgressionSettings.FryerSpeedMachineId => new[] { 4000, 6000, 9000 }[owned],
        ProgressionSettings.PattyBurnGuardId or ProgressionSettings.FryBurnGuardId => new[] { 2000, 4000, 6000 }[owned],
        ProgressionSettings.AutoPattyMachineId => 62000,
        ProgressionSettings.AutoFryMachineId => 58000,
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };
    [TearDown] public void RestoreProfile() => TutorialTestActions.EndSavedProfile(Scope);
    [UnityTearDown] public IEnumerator StopPlay() { if (Application.isPlaying) yield return new ExitPlayMode(); }
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    static object Read(object obj, string name)
    {
        var flags=BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var field=obj.GetType().GetField(name,flags);
        return field!=null ? field.GetValue(obj) : obj.GetType().GetProperty(name,flags).GetValue(obj);
    }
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
    static bool IsTool(string id) => ProgressionSettings.IsUpgradeable(id);
    static void CheckOwned()
    {
        foreach (var product in PurchasableProducts)
        {
            var button = (Button)Read(product, "buy"); Assert.IsFalse(button.interactable);
            int maximum = IsTool((string)Read(product, "id")) ? 3 : 1;
            Assert.AreEqual(maximum > 1 ? "최대 레벨" : "설치 완료", button.GetComponentInChildren<Text>().text);
            Assert.AreEqual(maximum, GameFlowController.Instance.Session.GetPurchaseLevel((string)Read(product, "id")));
            string name = (string)Read(product, "catalogTitle");
            Assert.AreEqual(maximum > 1 ? $"{name} - Lv. {maximum}" : name, ((Text)Read(product,"title")).text);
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
    [Test] public void SpatulaUsesThreeLevelsAndPositiveMinimumWithoutAccumulation()
    {
        var config=ScriptableObject.CreateInstance(Runtime("CookAndRun.Cooking.KitchenCookingConfig"));
        try
        {
            for(int level=0;level<=3;level++)Assert.AreEqual(8f-level,Call(config,"PattyCookSeconds",level));
            Assert.AreEqual(8f,Call(config,"PattyCookSeconds",-1));Assert.AreEqual(5f,Call(config,"PattyCookSeconds",999));
            config.GetType().GetField("cookSeconds").SetValue(config,2f);Assert.AreEqual(1f,Call(config,"PattyCookSeconds",3));Assert.AreEqual(1f,Call(config,"PattyCookSeconds",3));
            Assert.AreEqual(2f,Read(config,"cookSeconds"));Assert.AreEqual(5f,Read(config,"burnAfterSeconds"));
        }
        finally {Object.DestroyImmediate(config);}
    }

    [Test] public void SpatulaCanBePurchasedThreeTimesAndPersistsWithOtherPurchases()
    {
        var session=new GameSession(0,false);Assert.IsTrue(session.TryOpenShop());var offer=new ShopOffer(ProgressionSettings.SpatulaId,0,3);
        for(int i=1;i<=3;i++){Assert.IsTrue(session.TryPurchase(offer));Assert.AreEqual(i,session.GetPurchaseLevel(offer.Id));}
        Assert.IsFalse(session.TryPurchase(offer));Assert.AreEqual(0,session.Wallet);var storage=new PlayerProgressStore(Scope+".Spatula");
        try {storage.Save(0,63,session.PurchaseLevels);var saved=storage.Load(100,0);Assert.AreEqual(3,saved.Purchases[offer.Id]);Assert.AreEqual(0,saved.Wallet);Assert.AreEqual(63,saved.ClearedStages);}
        finally {PlayerPrefs.DeleteKey(Scope+".Spatula");PlayerPrefs.Save();}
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

    [Test] public void AppliedLevelsPersistIndependentlyAndLegacySavesUseOwnedLevel()
    {
        var session = new GameSession(0, false); Assert.IsTrue(session.TryOpenShop());
        var ids = new[] { ProgressionSettings.SpatulaId, ProgressionSettings.FryerSpeedMachineId, ProgressionSettings.PattyBurnGuardId, ProgressionSettings.FryBurnGuardId };
        foreach (var id in ids)
        {
            Assert.IsFalse(session.TrySetAppliedLevel(id, 1));
            for (int level = 1; level <= 3; level++) Assert.IsTrue(session.TryPurchase(new ShopOffer(id, 0, 3)));
            Assert.AreEqual(1, session.GetAppliedLevel(id)); Assert.IsFalse(session.TrySetAppliedLevel(id, 4));
            Assert.IsFalse(session.TrySetAppliedLevel(id, 0)); Assert.IsTrue(session.TrySetAppliedLevel(id, 2));
            Assert.AreEqual(3, session.GetPurchaseLevel(id));
        }
        var store = new PlayerProgressStore(Scope + ".Applied");
        try
        {
            store.Save(0, 63, session.PurchaseLevels, session.AppliedLevels); var saved = store.Load(100, 0);
            var restored = new GameSession(saved.Wallet, false, null, saved.Purchases, saved.AppliedLevels);
            foreach (var id in ids) { Assert.AreEqual(3, restored.GetPurchaseLevel(id)); Assert.AreEqual(2, restored.GetAppliedLevel(id)); }
            Assert.AreEqual(0, saved.Wallet); Assert.AreEqual(63, saved.ClearedStages);
            store.Save(0, 63, session.PurchaseLevels); saved = store.Load(100, 0);
            restored = new GameSession(saved.Wallet, false, null, saved.Purchases, saved.AppliedLevels);
            foreach (var id in ids) Assert.AreEqual(3, restored.GetAppliedLevel(id), "기존 저장은 보유한 효과를 유지한다.");
        }
        finally { PlayerPrefs.DeleteKey(Scope + ".Applied"); PlayerPrefs.Save(); }
    }
    [Test] public void FryerUsesTwoSecondsPerLevelAndPositiveMinimum()
    {
        var config=ScriptableObject.CreateInstance(Runtime("CookAndRun.Cooking.KitchenCookingConfig"));
        try
        {
            var expected=new[]{12f,10f,8f,6f};for(int level=0;level<=3;level++)Assert.AreEqual(expected[level],(float)Call(config,"FryerCookSeconds",level),.001);
            Assert.AreEqual(6f,Call(config,"FryerCookSeconds",99));Assert.AreEqual(12f,Call(config,"FryerCookSeconds",-1));
            config.GetType().GetField("cookSeconds").SetValue(config,2f);Assert.AreEqual(1f,Call(config,"FryerCookSeconds",3));Assert.AreEqual(1f,Call(config,"FryerCookSeconds",3));
            Assert.AreEqual(2f,Read(config,"cookSeconds"));Assert.AreEqual(5f,Read(config,"burnAfterSeconds"));
        }
        finally {Object.DestroyImmediate(config);}
    }

    [Test] public void LegacyLevelsAreClampedOnlyForFourUpgrades()
    {
        var ids=new[]{ProgressionSettings.SpatulaId,ProgressionSettings.FryerSpeedMachineId,ProgressionSettings.PattyBurnGuardId,ProgressionSettings.FryBurnGuardId};
        var purchases=new Dictionary<string,int>{{ids[0],5},{ids[1],4},{ids[2],2},{ids[3],5},{ProgressionSettings.AutoPattyMachineId,1},{ProgressionSettings.AutoFryMachineId,1},{"other-owned",7}};
        var selected=new Dictionary<string,int>{{ids[0],5},{ids[1],4},{ids[2],5},{ids[3],1},{"other-owned",6}};
        var store=new PlayerProgressStore(Scope+".Migration");
        try
        {
            store.Save(987654321,37,purchases,selected);var saved=store.Load(0,0);Assert.IsTrue(saved.HasLevelCorrections);
            CollectionAssert.AreEqual(new[]{3,3,2,3},ids.Select(id=>saved.Purchases[id]).ToArray());CollectionAssert.AreEqual(new[]{3,3,2,1},ids.Select(id=>saved.AppliedLevels[id]).ToArray());
            Assert.AreEqual(987654321,saved.Wallet);Assert.AreEqual(37,saved.ClearedStages);Assert.AreEqual(7,saved.Purchases["other-owned"]);Assert.AreEqual(6,saved.AppliedLevels["other-owned"]);
            Assert.AreEqual(1,saved.Purchases[ProgressionSettings.AutoPattyMachineId]);Assert.AreEqual(1,saved.Purchases[ProgressionSettings.AutoFryMachineId]);
            store.Save(saved.Wallet,saved.ClearedStages,saved.Purchases,saved.AppliedLevels);Assert.IsFalse(store.Load(0,0).HasLevelCorrections);
        }
        finally {PlayerPrefs.DeleteKey(Scope+".Migration");PlayerPrefs.Save();}
    }
    static string[] UpgradeIds => new[]{ProgressionSettings.SpatulaId,ProgressionSettings.FryerSpeedMachineId,ProgressionSettings.PattyBurnGuardId,ProgressionSettings.FryBurnGuardId};
    [UnityTest] public IEnumerator ControllerPersistsLegacyCorrectionAcrossManagerRestart()
    {
        yield return new EnterPlayMode();yield return StartLegacyProfile();yield return new ExitPlayMode();
    }
    static IEnumerator StartLegacyProfile()
    {
        var owned=UpgradeIds.ToDictionary(id=>id,id=>5);owned[ProgressionSettings.AutoPattyMachineId]=1;owned[ProgressionSettings.AutoFryMachineId]=1;owned["other-owned"]=7;
        var applied=UpgradeIds.ToDictionary(id=>id,id=>4);applied["other-owned"]=6;
        new PlayerProgressStore().Save(12345,63,owned,applied);
        Assert.AreEqual(3,new PlayerProgressStore().Load(0,0).Purchases[ProgressionSettings.SpatulaId],"seed profile");
        Object.DestroyImmediate(GameFlowController.Instance.gameObject);var restored=GameFlowController.EnsureExists();Assert.AreEqual(3,restored.Session.GetPurchaseLevel(ProgressionSettings.SpatulaId),"first Awake");
        yield return CheckCorrectedProfile(false);
        Object.DestroyImmediate(GameFlowController.Instance.gameObject);GameFlowController.EnsureExists();
        yield return CheckCorrectedProfile(true);
    }
    static IEnumerator CheckCorrectedProfile(bool restarted)
    {
        GameplayLoadingBridge.SceneLoader=Direct;yield return Load("Store");var flow=GameFlowController.Instance;Assert.IsNotNull(flow);
        var saved=new PlayerProgressStore().Load(0,0);Assert.IsFalse(saved.HasLevelCorrections,"관리자가 보정된 프로필을 즉시 저장해야 한다.");
        foreach(var id in UpgradeIds)
        {
            Assert.IsTrue(saved.Purchases.ContainsKey(id),$"restarted={restarted}, raw={PlayerPrefs.GetString(PlayerProgressStore.DefaultKey)}");
            Assert.AreEqual(3,saved.Purchases[id]);Assert.AreEqual(restarted?1:3,saved.AppliedLevels[id]);
            Assert.AreEqual(3,flow.Session.GetPurchaseLevel(id));Assert.AreEqual(restarted?1:3,flow.Session.GetAppliedLevel(id));
            Assert.IsFalse(flow.TryBuy(id));Assert.IsFalse(flow.TrySetAppliedLevel(id,4));
            if(!restarted)Assert.IsTrue(flow.TrySetAppliedLevel(id,1));
        }
        Assert.AreEqual(12345,flow.Session.Wallet);Assert.AreEqual(7,flow.Session.GetPurchaseLevel("other-owned"));
        Assert.AreEqual(1,flow.Session.GetPurchaseLevel(ProgressionSettings.AutoFryMachineId));Assert.AreEqual(6,flow.Session.GetAppliedLevel("other-owned"));
        Assert.AreEqual(63,saved.ClearedStages);
    }
    [Test] public void RoundedStoreSetupIsRepeatableAndKeepsOnePurchaseCallback()
    {
        var previous=UnityEditor.SceneManagement.EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var setup=Runtime("StoreSetup").GetMethod("ApplyCatalogPages");setup.Invoke(null,null);setup.Invoke(null,null);
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Store.unity",UnityEditor.SceneManagement.OpenSceneMode.Single);
            var screen=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>(true)).Single(c=>c.GetType().FullName=="CookAndRun.Presentation.StoreScreen");
            foreach(var product in ((Array)Read(screen,"products")).Cast<object>())
            {
                var buy=(Button)Read(product,"buy");Assert.AreEqual(1,buy.onClick.GetPersistentEventCount());Assert.AreEqual("BuyProduct",buy.onClick.GetPersistentMethodName(0));Assert.AreSame(screen,buy.onClick.GetPersistentTarget(0));
                if(!IsTool((string)Read(product,"id")))continue;
                var label=(Text)Read(product,"appliedLevelLabel");var background=(Component)Read(product,"levelBackground");
                Assert.Less(background.transform.GetSiblingIndex(),label.transform.GetSiblingIndex(),"배경이 적용 단계 글자를 가리지 않는다.");
            }
            var window=(RectTransform)Read(screen,"window");Assert.AreEqual(1,window.Cast<Transform>().Count(t=>t.name=="RoundedWindowBackground"));
        }
        finally
        {
            if(previous.Any(x=>x.isActive&&x.isLoaded))UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(previous);
            else UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        }
    }
    [Test] public void SixOffersChargeTheirConfiguredPriceAndRespectPurchaseLimits()
    {
        var defaults=ScriptableObject.CreateInstance<ProgressionSettings>();
        try
        {
            foreach(var settings in new[]{defaults,Resources.Load<ProgressionSettings>("ProgressionSettings")})
            {
                Assert.IsNotNull(settings); Assert.AreEqual(6,settings.shopItems.Length); Assert.AreEqual(6,settings.shopItems.Select(x=>x.id).Distinct().Count());
                var session=new GameSession(FullCatalogCost,false); Assert.IsTrue(session.TryOpenShop());
                foreach(var item in settings.shopItems)
                {
                    Assert.AreEqual(ExpectedPrice(item.id),item.price); Assert.AreEqual(IsTool(item.id)?3:1,item.maxLevel);
                    for (int level = 0; level < item.maxLevel; level++)
                    {
                        int expected = ExpectedPrice(item.id, level);
                        Assert.AreEqual(expected, item.GetNextPrice(level));
                        var offer = new ShopOffer(item.id, expected, item.maxLevel);
                        var shortWallet = new GameSession(expected - 1, false);
                        Assert.IsTrue(shortWallet.TryOpenShop());
                        Assert.IsFalse(shortWallet.TryPurchase(offer));
                        Assert.AreEqual(expected - 1, shortWallet.Wallet);
                        long before = session.Wallet;
                        Assert.IsTrue(session.TryPurchase(offer));
                        Assert.AreEqual(before - expected, session.Wallet);
                    }
                    Assert.IsNull(item.GetNextPrice(item.maxLevel));
                    Assert.IsFalse(session.TryPurchase(new ShopOffer(item.id, 0, item.maxLevel)));
                }
                Assert.AreEqual(0, session.Wallet);
            }
        }
        finally {Object.DestroyImmediate(defaults);}
    }
    [Test] public void BurnGuardsAddOneSecondPerLevelWithoutChangingCookingTimes()
    {
        var config=ScriptableObject.CreateInstance(Runtime("CookAndRun.Cooking.KitchenCookingConfig"));
        try
        {
            foreach(var method in new[]{"PattyBurnAfterSeconds","FryerBurnAfterSeconds"})
            {
                for(int level=0;level<=3;level++)Assert.AreEqual(5f+level,Call(config,method,level));
                Assert.AreEqual(8f,Call(config,method,99));Assert.AreEqual(8f,Call(config,method,3));Assert.AreEqual(5f,Call(config,method,-1));
            }
            Assert.AreEqual(8f,Read(config,"cookSeconds"));Assert.AreEqual(5f,Read(config,"burnAfterSeconds"));
            Assert.AreEqual(5f,Call(config,"PattyCookSeconds",3));Assert.AreEqual(6f,Call(config,"FryerCookSeconds",3));
        }
        finally {Object.DestroyImmediate(config);}
    }

    [Test] public void AutomaticFryUsesIndependentSlotAndExactlyOncePackingOutput()
    {
        var manual=new FryerSlotState(8,5);manual.TryInteract(null);manual.Tick(4);
        var automatic=new FryerSlotState(8,0);var packing=new PackingState();int received=0;
        Func<bool> output=()=>{if(!packing.TryAddAutomaticFries())return false;received++;return true;};
        automatic.TickAutomatic(0,output);Assert.AreEqual(PattyState.Empty,automatic.State);
        automatic.TickAutomatic(4,output);Assert.AreEqual(4,automatic.ElapsedSeconds);automatic.ConfigureTimes(1,99);Assert.AreEqual(12,automatic.CookSeconds);
        automatic.TickAutomatic(100,output);Assert.AreEqual(1,received);Assert.AreEqual(1,packing.Count);Assert.AreEqual(FoodItem.FrenchFries,packing.GetItem(0));
        Assert.AreEqual(4,manual.ElapsedSeconds);Assert.AreEqual(PattyState.Cooking,manual.State);
        automatic.TickAutomatic(100,()=>false);Assert.AreEqual(PattyState.Cooked,automatic.State);double at=automatic.ElapsedSeconds;
        automatic.TickAutomatic(100,()=>false);Assert.AreEqual(at,automatic.ElapsedSeconds);Assert.AreEqual(1,received);
        automatic.TickAutomatic(1,output);Assert.AreEqual(2,received);Assert.AreEqual(PattyState.Empty,automatic.State);
        automatic.TickAutomatic(2,output);automatic.Reset();automatic.TickAutomatic(.5,output);Assert.AreEqual(2,received);Assert.AreEqual(.5,automatic.ElapsedSeconds);
        Assert.IsTrue(packing.TryPack(new[]{0},out var bag));packing.TransferAccepted(_=>{Assert.IsFalse(packing.TryAddAutomaticFries());return false;});Assert.AreEqual(1,packing.Count);
    }
    [UnityTest] public IEnumerator AddedDevicesApplyAndAutoFrySurvivesScenesPausesAndResets()
    {yield return new EnterPlayMode();yield return AddedDeviceJourney();yield return new ExitPlayMode();}
    static IEnumerator AddedDeviceJourney()
    {
        GameplayLoadingBridge.SceneLoader=Direct;yield return Load("MainPlay");yield return Load("Store");var flow=GameFlowController.Instance;
        var ids=new[]{ProgressionSettings.PattyBurnGuardId,ProgressionSettings.AutoFryMachineId,ProgressionSettings.FryBurnGuardId};
        foreach(var id in ids)
        {
            for(int i=0;i<(IsTool(id)?3:1);i++)Assert.IsTrue(flow.TryBuy(id));Assert.IsFalse(flow.TryBuy(id));
            if(IsTool(id))Assert.IsTrue(flow.TrySetAppliedLevel(id,3));
        }
        for(int i=0;i<3;i++)Assert.IsTrue(flow.TryBuy(ProgressionSettings.FryerSpeedMachineId));Assert.IsTrue(flow.TrySetAppliedLevel(ProgressionSettings.FryerSpeedMachineId,3));
        Assert.AreEqual(FullCatalogCost-61000,flow.Session.Wallet);Button("BackToStageSelection").onClick.Invoke();yield return Ready("Stage_Select");Assert.IsTrue(flow.TrySelectStage(1));yield return Ready("Kitchen");yield return Until(()=>flow.CanAcceptActions);
        var runtime=Find("CookAndRun.Cooking.FryerCookingRuntime");yield return Until(()=>Read(runtime,"automaticSlot") is FryerSlotState state&&state.ElapsedSeconds>.05);
        var automatic=(FryerSlotState)Read(runtime,"automaticSlot");var manual=(FryerSlotState[])Read(runtime,"slots");
        Assert.AreEqual(6,automatic.CookSeconds,.001);Assert.AreEqual(8,automatic.BurnAfterSeconds);Assert.IsTrue(manual.All(x=>x.State==PattyState.Empty));
        Assert.AreEqual(8d,Read(Find("CookAndRun.Cooking.GrillSystem"),"BurnAfterSeconds"));
        var packing=Find("CookAndRun.Cooking.PackingController");var stock=(PackingState)Read(packing,"State");var inventory=Find("CookAndRun.Cooking.KitchenPattyInventory");
        flow.SetPaused(true);int count=stock.Count;double elapsed=automatic.ElapsedSeconds;yield return new WaitForSecondsRealtime(.25f);Assert.AreEqual(count,stock.Count);Assert.AreEqual(elapsed,automatic.ElapsedSeconds);flow.SetPaused(false);
        yield return Until(()=>stock.Count==count+1,10);Assert.AreEqual(FoodItem.FrenchFries,stock.GetItem(stock.Count-1));
        flow.SetPaused(true);Assert.IsTrue(manual[0].TryInteract(null));manual[0].Tick(manual[0].CookSeconds);int manualReceived=0;
        Func<bool> receive=()=>{manualReceived++;return (bool)Call(inventory,"TryAddItem",FoodItem.FrenchFries);};
        Assert.IsTrue(manual[0].TryInteract(receive));Assert.IsTrue(manual[0].TryInteract(receive));Assert.AreEqual(1,manualReceived);
        Assert.AreEqual(count+1,stock.Count);flow.SetPaused(false);
        var table=(Vector3)Read(packing,"table");var player=Find("PlayerMovement");player.transform.position=new Vector3(table.x,player.transform.position.y,0);yield return null;
        Assert.IsTrue((bool)Call(packing,"SetOpen",true));count=stock.Count;
        yield return Until(()=>stock.Count>count,10);Assert.AreEqual(1,(int)Call(inventory,"CountOf",FoodItem.FrenchFries));
        Assert.IsTrue(flow.SetSystemMenuOpen(true));count=stock.Count;elapsed=automatic.ElapsedSeconds;yield return new WaitForSecondsRealtime(.25f);Assert.AreEqual(count,stock.Count);Assert.AreEqual(elapsed,automatic.ElapsedSeconds);Assert.IsTrue(flow.SetSystemMenuOpen(false));
        Assert.IsTrue((bool)Call(packing,"SetOpen",false));yield return Load("Making_Burger");count=stock.Count;yield return Until(()=>stock.Count>count,10);
        yield return Load("Kitchen");packing=Find("CookAndRun.Cooking.PackingController");Assert.AreSame(stock,Read(packing,"State"));
        flow.Session.AdvanceTime(1000);yield return null;count=stock.Count;elapsed=automatic.ElapsedSeconds;yield return new WaitForSecondsRealtime(.25f);Assert.AreEqual(count,stock.Count);Assert.AreEqual(elapsed,automatic.ElapsedSeconds);
        Assert.IsTrue(flow.ReturnToStageSelection());yield return Ready("Stage_Select");Assert.AreEqual(PattyState.Empty,automatic.State);Assert.AreEqual(0,automatic.ElapsedSeconds);
        foreach(var id in ids)Assert.AreEqual(IsTool(id)?3:1,flow.Session.GetPurchaseLevel(id));yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(PattyState.Empty,automatic.State);
        Assert.IsTrue(flow.TrySelectStage(1));yield return Ready("Kitchen");yield return Until(()=>flow.CanAcceptActions);packing=Find("CookAndRun.Cooking.PackingController");Assert.AreNotSame(stock,Read(packing,"State"));Assert.AreEqual(0,((PackingState)Read(packing,"State")).Count);
        yield return Until(()=>automatic.ElapsedSeconds>.05);string menu=flow.MenuSceneName;flow.ReturnToMenu();yield return Ready(menu);
        Assert.AreEqual(PattyState.Empty,automatic.State);Assert.AreEqual(0,automatic.ElapsedSeconds);
    }
    [UnityTest] public IEnumerator MerchantDialogueAdvancesOnlyOnSceneEntryAndWraps()
    {
        yield return new EnterPlayMode(); GameplayLoadingBridge.SceneLoader = Direct;
        for (int i = 0; i < 6; i++)
        {
            yield return Load("Store"); var screen = Find("CookAndRun.Presentation.StoreScreen");
            var text = (Text)Read(screen, "dialogueText"); var lines = (string[])Read(screen, "merchantLines");
            Assert.AreEqual(5, lines.Length); Assert.AreEqual(lines[i % 5], text.text);
            var card = (RectTransform)Read(Products[0],"card");
            ExecuteEvents.Execute(card.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
            StringAssert.Contains("패티",text.text);
            ExecuteEvents.Execute(((Button)Read(Products[1],"buy")).gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.selectHandler);
            StringAssert.Contains("감자",text.text);
            string before = text.text;
            if (i == 0) Assert.IsTrue(GameFlowController.Instance.TryBuy(ProgressionSettings.FryerSpeedMachineId));
            screen.gameObject.SetActive(false); screen.gameObject.SetActive(true); yield return null;
            Assert.AreEqual(before, text.text, "구매와 재활성화는 대사를 넘기지 않는다.");
        }
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator RestoredShopQuotesOwnedLevelAndRejectsOneWonShort()
    {
        yield return new EnterPlayMode();
        yield return CheckRestoredUpgradePrice();
        yield return new ExitPlayMode();
    }
    static IEnumerator CheckRestoredUpgradePrice()
    {
        const string id = ProgressionSettings.SpatulaId;
        new PlayerProgressStore().Save(8999, 63,
            new Dictionary<string, int> { { id, 2 } }, new Dictionary<string, int> { { id, 1 } });
        if (GameFlowController.Instance != null)
            Object.DestroyImmediate(GameFlowController.Instance.gameObject);
        var flow = GameFlowController.EnsureExists();
        GameplayLoadingBridge.SceneLoader = Direct;
        yield return Load("Store");
        var card = PurchasableProducts.Single(product => (string)Read(product, "id") == id);
        Assert.AreEqual("9,000원", ((Text)Read(card, "price")).text);
        Assert.IsFalse(((Button)Read(card, "buy")).interactable);
        Assert.IsFalse(flow.TryBuy(id));
        Assert.AreEqual(8999, flow.Session.Wallet);
        Assert.AreEqual(2, flow.Session.GetPurchaseLevel(id));
        Assert.AreEqual(1, flow.Session.GetAppliedLevel(id));
    }

    [UnityTest] public IEnumerator ShopButtonsChargeOnceAndRestoreAfterRestart()
    {
        yield return new EnterPlayMode(); yield return ShopJourney(); yield return new ExitPlayMode();
        yield return new EnterPlayMode(); GameplayLoadingBridge.SceneLoader = Direct; yield return Load("Store");
        CheckOwned(); foreach (var p in PurchasableProducts.Where(p => IsTool((string)Read(p, "id"))))
            Assert.AreEqual(2, GameFlowController.Instance.Session.GetAppliedLevel((string)Read(p, "id")));
        Assert.AreEqual(0, GameFlowController.Instance.Session.Wallet);
        Assert.AreEqual(1, Object.FindObjectsByType<GameFlowController>(FindObjectsSortMode.None).Length);
        yield return new ExitPlayMode();
    }
    static IEnumerator ShopJourney()
    {
        GameplayLoadingBridge.SceneLoader = Direct; yield return Load("Stage_Select"); var flow = GameFlowController.Instance;
        Assert.AreEqual(FullCatalogCost, flow.Session.Wallet); Assert.IsFalse(flow.TryBuy(ProgressionSettings.AutoPattyMachineId));
        Button("ShopButton").onClick.Invoke(); Assert.IsFalse(flow.OpenStore()); yield return Ready("Store");
        int purchases = 0; flow.ItemPurchased += _ => purchases++;
        var inputBefore = InputSystem.settings; var input = Object.Instantiate(inputBefore); input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = input; var previousMouse = Mouse.current; var mouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(mouse); mouse.MakeCurrent();
        try
        {
            var screen = Find("CookAndRun.Presentation.StoreScreen"); Assert.IsTrue((bool)Read(screen, "IsCatalogOpen"));
            Assert.IsFalse(((Button)Read(screen, "openShop")).gameObject.activeSelf);
            Assert.AreEqual(6, Products.Length); Assert.AreEqual(6, PurchasableProducts.Length); Assert.IsFalse(flow.TrySetAppliedLevel(ProgressionSettings.SpatulaId, 1));
            CollectionAssert.AreEqual(new[] { ProgressionSettings.SpatulaId, ProgressionSettings.FryerSpeedMachineId,
                ProgressionSettings.PattyBurnGuardId, ProgressionSettings.FryBurnGuardId,
                ProgressionSettings.AutoPattyMachineId, ProgressionSettings.AutoFryMachineId },
                Products.Select(p => (string)Read(p, "id")).ToArray());
            foreach (var product in PurchasableProducts)
            {
                var selector = (Button)Read(product, "higherLevel");
                if (selector != null) Assert.IsFalse(selector.gameObject.activeSelf);
                string id = (string)Read(product, "id"); bool tool = IsTool(id);
                int maximum = tool ? 3 : 1;
                var buy = (Button)Read(product, "buy");
                var price = (Text)Read(product, "price");
                Assert.AreEqual(tool ? "강화하기" : "설치하기", buy.GetComponentInChildren<Text>().text);
                var title = (Text)Read(product, "title");
                string name = (string)Read(product, "catalogTitle");
                Assert.AreEqual(tool ? name + " - Lv. 0" : name, title.text);
                for (int level = 1; level <= maximum; level++)
                {
                    int expected = ExpectedPrice(id, level - 1);
                    long before = flow.Session.Wallet;
                    Assert.IsTrue(buy.interactable);
                    Assert.AreEqual(expected.ToString("N0") + "원", price.text);
                    yield return Click(mouse, buy); Assert.AreEqual(level, flow.Session.GetPurchaseLevel(id));
                    Assert.AreEqual(before - expected, flow.Session.Wallet);
                    Assert.AreEqual(tool ? $"{name} - Lv. {level}" : name, title.text);
                    Assert.AreEqual(!tool ? "설치 완료" : level < maximum ? "강화하기" : "최대 레벨", buy.GetComponentInChildren<Text>().text);
                    if (IsTool(id))
                    {
                        var text=((Text)Read(product,"description")).text;
                        Assert.AreEqual(level < maximum, text.Contains("→"));
                        Assert.AreEqual(level >= 2, ((Button)Read(product,"higherLevel")).gameObject.activeSelf);
                    }
                }
                Assert.IsFalse(buy.interactable);
                Assert.IsEmpty(price.text);
                buy.onClick.Invoke(); buy.onClick.Invoke();
                if (!IsTool(id))
                {
                    Assert.AreEqual(id==ProgressionSettings.AutoPattyMachineId?"구운 패티 → 트레이":"튀긴 감자 → 포장대",((Text)Read(product,"description")).text);
                    continue;
                }
                Assert.AreEqual(1, flow.Session.GetAppliedLevel(id));
                yield return Click(mouse, (Button)Read(product, "higherLevel"));
                yield return Click(mouse, (Button)Read(product, "higherLevel"));
                StringAssert.DoesNotContain("→",((Text)Read(product,"description")).text);
                yield return Click(mouse, (Button)Read(product, "lowerLevel"));
                StringAssert.DoesNotContain("→",((Text)Read(product,"description")).text);
                Assert.AreEqual(2, flow.Session.GetAppliedLevel(id)); Assert.AreEqual(3, flow.Session.GetPurchaseLevel(id));
                Assert.AreEqual("적용 단계 2", ((Text)Read(product, "appliedLevelLabel")).text);
                Assert.AreEqual(name + " - Lv. 3", title.text);
            }
            Assert.AreEqual(14, purchases, "선택 변경은 구매 이벤트를 발생시키지 않는다."); CheckOwned(); Assert.AreEqual(0, flow.Session.Wallet);
            foreach (var p in Products.Where(p => (bool)Read(p, "previewOnly"))) Assert.IsFalse(((Button)Read(p, "buy")).interactable);
            yield return Click(mouse, Button("BackToStageSelection")); yield return Ready("Stage_Select");
        }
        finally { InputSystem.RemoveDevice(mouse); if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent(); InputSystem.settings = inputBefore; Object.DestroyImmediate(input); }
        Button("ShopButton").onClick.Invoke(); yield return Ready("Store"); CheckOwned();
        foreach (var p in PurchasableProducts.Where(p => IsTool((string)Read(p, "id")))) Assert.AreEqual(2, flow.Session.GetAppliedLevel((string)Read(p, "id")));
    }
    static IEnumerator Click(Mouse mouse, Button button)
    {
        Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases(); var at = RectTransformUtility.WorldToScreenPoint(null, button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, hits);
        Assert.IsNotEmpty(hits, button.name); Assert.AreSame(button, hits[0].gameObject.GetComponentInParent<Button>(), button.name);
        foreach (ushort buttons in new ushort[] {0,1,0}) { InputSystem.QueueStateEvent(mouse, new MouseState {position=at,buttons=buttons}); InputSystem.Update(); EventSystem.current.currentInputModule.Process(); yield return null; }
    }
    [UnityTest] public IEnumerator PurchasedMachinesCookPauseTransferAndResetWithoutLosingOwnership()
    { yield return new EnterPlayMode(); yield return CookingJourney(); yield return new ExitPlayMode(); }
    [UnityTest] public IEnumerator UnpurchasedStage3RejectsAutomaticOutputAndClearsLeftoverWork()
    {
        yield return new EnterPlayMode();
        GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage3_Start");
        yield return Until(() => GameObject.Find("Stage3Chef") != null && !GameFlowController.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Call(Find("CookAndRun.Opening.Stage3Opening"), "Skip");
        yield return Until(() => { TutorialTestActions.ClickBriefingIfVisible(); return GameFlowController.Instance.CanAcceptActions; });
        Assert.AreEqual(0, GameFlowController.Instance.Session.GetPurchaseLevel(ProgressionSettings.AutoPattyMachineId));
        var tray = RuntimeStock;
        Assert.IsFalse((bool)Call(tray, "TryAddCookedPatty"), "입고 창구에서도 미구매 자동 생성을 거절한다.");
        Assert.AreEqual(0, Read(tray, "Count"));

        // 이전 회차에서 보존된 기계와 조리 중 작업이 남아 있는 상황을 재현한다.
        var machine = new GameObject("LeftoverAutomaticPattyCooker").AddComponent(Runtime("CookAndRun.Cooking.AutomaticPattyCooker"));
        machine.GetType().GetField("config", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(machine, Resources.Load<ScriptableObject>("KitchenCookingConfig"));
        var work = (AutomaticPattyState)Read(machine, "slot");
        work.Tick(7.9, 8, 5, () => false);
        yield return null;
        Assert.AreEqual(PattyState.Empty, work.State);
        Assert.AreEqual(0, work.ElapsedSeconds);
        yield return new WaitForSeconds(8.2f);
        Assert.AreEqual(0, Read(tray, "Count"), "조리 한 주기가 지나도 미구매 트레이는 늘어나지 않는다.");
        Assert.AreEqual(0, GameObject.Find("PattyTrayStack").transform.childCount);

        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        Assert.IsTrue((bool)Call(inventory, "TryAddCookedPatty"));
        Assert.AreEqual(1, Call(inventory, "MoveAllCookedPattiesTo", tray), "수동으로 구운 패티 이동은 구매와 무관하게 유지한다.");
        Assert.AreEqual(1, Read(tray, "Count"));
        yield return new ExitPlayMode();
    }
    static IEnumerator CookingJourney()
    {
        GameplayLoadingBridge.SceneLoader = Direct; yield return Load("Stage1_Delivery");
        Assert.IsTrue(GameFlowController.Instance.LoadGameplayScene("Kitchen"));yield return Ready("Kitchen");
        yield return Until(() => GameFlowController.Instance.CanAcceptActions);
        var config = Resources.Load<ScriptableObject>("KitchenCookingConfig"); var runtimeType = Runtime("CookAndRun.Cooking.FryerCookingRuntime"); var connect = runtimeType.GetMethod("ConnectSlot");
        var originalBasket = (FryerSlotState)connect.Invoke(null, new object[] {0,config}); Assert.AreEqual(12, originalBasket.CookSeconds);
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
        Button("ShopButton").onClick.Invoke(); yield return Ready("Store");
        foreach (var p in PurchasableProducts.Where(p => new[]{ProgressionSettings.SpatulaId,ProgressionSettings.FryerSpeedMachineId,ProgressionSettings.AutoPattyMachineId}.Contains((string)Read(p,"id"))))
        {
            string id = (string)Read(p, "id"); for (int i = 0; i < (IsTool(id) ? 3 : 1); i++) Assert.IsTrue(flow.TryBuy(id));
            if (IsTool(id)) Assert.IsTrue(flow.TrySetAppliedLevel(id, 3));
        }
        Button("BackToStageSelection").onClick.Invoke(); yield return Ready("Stage_Select"); Assert.IsTrue(flow.TrySelectStage(1)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        var basket = (FryerSlotState)connect.Invoke(null, new object[] {0,config}); Assert.AreSame(originalBasket,basket); Assert.AreEqual(6,basket.CookSeconds,.001); Assert.AreEqual(5,basket.BurnAfterSeconds);
        var auto = Find("CookAndRun.Cooking.AutomaticPattyCooker"); var grill = Find("CookAndRun.Cooking.GrillSystem");
        Assert.IsNotNull(auto); Assert.AreEqual(5d,Read(grill,"CookSeconds")); var slots=(Array)Read(grill,"slots"); var first=slots.GetValue(0); var manual=(GrillSlotState)Read(first,"model");
        Assert.IsTrue(manual.TryInteract(null)); Assert.IsTrue(basket.TryInteract(null)); yield return Until(() => (double)Read(auto,"ElapsedSeconds")>.1);
        Assert.AreEqual(5d,Read(auto,"CookSeconds"));
        // 테스트에서만 직접 변경하여 진행 중 조리의 시간 고정을 검증한다.
        foreach (var id in new[]{ProgressionSettings.SpatulaId,ProgressionSettings.FryerSpeedMachineId}) Assert.IsTrue(flow.Session.TrySetAppliedLevel(id,2));
        yield return null; Assert.AreEqual(5f,Read(first,"activeCookSeconds")); Assert.AreEqual(5d,Read(auto,"CookSeconds")); Assert.AreEqual(6,basket.CookSeconds,.001);
        Assert.IsFalse(flow.TrySetAppliedLevel(ProgressionSettings.SpatulaId,1), "조리 씬에서는 관리자 변경 요청을 거절한다.");
        flow.SetPaused(true); double at=(double)Read(auto,"ElapsedSeconds"); int stock=(int)Read(RuntimeStock,"Count");
        yield return new WaitForSecondsRealtime(.25f); Assert.AreEqual(at,Read(auto,"ElapsedSeconds")); Assert.AreEqual(stock,Read(RuntimeStock,"Count")); flow.SetPaused(false);
        yield return Until(() => (int)Read(RuntimeStock,"Count")==1,12); Assert.AreEqual(PattyState.Cooked,manual.State);
        Assert.AreEqual(0,(int)Read(Find("CookAndRun.Cooking.KitchenPattyInventory"),"CookedPattyCount")); Assert.AreEqual(1,GameObject.Find("PattyTrayStack").transform.childCount);
        yield return Until(() => (double)Read(auto,"CookSeconds")==6 && (double)Read(auto,"ElapsedSeconds")>.1);
        var second=slots.GetValue(1); Assert.IsTrue(((GrillSlotState)Read(second,"model")).TryInteract(null)); yield return null;
        Assert.AreEqual(6f,Read(second,"activeCookSeconds")); var nextBasket=(FryerSlotState)connect.Invoke(null,new object[]{1,config}); Assert.AreEqual(8,nextBasket.CookSeconds,.001);
        yield return Load("Making_Burger"); Assert.AreSame(auto,Find("CookAndRun.Cooking.AutomaticPattyCooker")); Assert.AreEqual(1,Object.FindObjectsByType(Runtime("CookAndRun.Cooking.AutomaticPattyCooker"),FindObjectsSortMode.None).Length);
        flow.Session.AdvanceTime(1000); yield return null; Assert.AreEqual(SessionState.Result,flow.Session.State); at=(double)Read(auto,"ElapsedSeconds"); stock=(int)Read(RuntimeStock,"Count");
        yield return new WaitForSecondsRealtime(.25f); Assert.AreEqual(at,Read(auto,"ElapsedSeconds")); Assert.AreEqual(stock,Read(RuntimeStock,"Count"));
        Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select"); Assert.AreEqual(0,Read(RuntimeStock,"Count")); Assert.AreEqual(0d,Read(auto,"ElapsedSeconds"));
        foreach (var id in new[]{ProgressionSettings.SpatulaId,ProgressionSettings.FryerSpeedMachineId}) { Assert.AreEqual(3,flow.Session.GetPurchaseLevel(id)); Assert.AreEqual(2,flow.Session.GetAppliedLevel(id)); }
        yield return new WaitForSecondsRealtime(.2f); Assert.AreEqual(0,Read(RuntimeStock,"Count")); Assert.IsTrue(flow.TrySelectStage(1)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        Assert.AreEqual(6d,Read(Find("CookAndRun.Cooking.GrillSystem"),"CookSeconds")); Assert.AreEqual(0,GameObject.Find("PattyTrayStack").transform.childCount);
    }
    static object RuntimeStock => Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
    [Test] public void StoreProductAndMechanicSpritesKeepTransparentPngImports()
    {
        foreach(string name in new[]{"PattySpeedMachine","FrySpeedMachine","AutoPattyTrayMachine","PattyBurnGuard","AutoFryPackingMachine","FryBurnGuard","StoreMechanic"})
        {
            string path="Assets/Sprites/Store/"+name+".png";var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
            Assert.IsTrue(importer.DoesSourceTextureHaveAlpha(),name);Assert.IsTrue(importer.alphaIsTransparency,name);
            Assert.AreEqual(UnityEditor.SpriteImportMode.Single,importer.spriteImportMode,name);Assert.AreEqual(FilterMode.Point,importer.filterMode,name);
        }
    }
    [Test] public void UpgradeDescriptionsUseSelectedLevelAndHideNextAtMaximum()
    {
        var config=Object.Instantiate(Resources.Load<ScriptableObject>("KitchenCookingConfig"));
        var go=new GameObject("StoreDescriptionProbe",typeof(RectTransform));go.SetActive(false);
        try
        {
            var screen=go.AddComponent(Runtime("CookAndRun.Presentation.StoreScreen"));screen.GetType().GetField("cooking").SetValue(screen,config);
            foreach(string id in UpgradeIds)
            {
                string method=id==ProgressionSettings.SpatulaId?"PattyCookSeconds":id==ProgressionSettings.FryerSpeedMachineId?"FryerCookSeconds":id==ProgressionSettings.PattyBurnGuardId?"PattyBurnAfterSeconds":"FryerBurnAfterSeconds";
                for(int owned=0;owned<=3;owned++)for(int applied=owned==0?0:1;applied<=owned;applied++)
                {
                    string text=(string)Call(screen,"GetUpgradeDescription",id,owned,applied,3);
                    string prefix = id == ProgressionSettings.PattyBurnGuardId || id == ProgressionSettings.FryBurnGuardId ? "완성 후 여유\n" : "";
                    string expected=$"{prefix}{Call(config,method,applied):0.#}초";
                    if(owned<3)expected+=" → "+(owned==applied?"":$"{owned+1}단계 ")+$"{Call(config,method,owned+1):0.#}초";
                    Assert.AreEqual(expected,text,$"{id} owned={owned}, selected={applied}");
                }
            }
            config.GetType().GetField("cookSeconds").SetValue(config,10f);config.GetType().GetField("burnAfterSeconds").SetValue(config,9f);
            Assert.AreEqual("9초",Call(screen,"GetUpgradeDescription",ProgressionSettings.SpatulaId,3,1,3));
            Assert.AreEqual("13초",Call(screen,"GetUpgradeDescription",ProgressionSettings.FryerSpeedMachineId,3,1,3));
            foreach(var id in new[]{ProgressionSettings.PattyBurnGuardId,ProgressionSettings.FryBurnGuardId})
            {Assert.AreEqual("완성 후 여유\n10초",Call(screen,"GetUpgradeDescription",id,3,1,3));Assert.AreEqual("완성 후 여유\n12초",Call(screen,"GetUpgradeDescription",id,3,3,3));}
            Assert.AreEqual(10f,Read(config,"cookSeconds"));Assert.AreEqual(9f,Read(config,"burnAfterSeconds"));
        }
        finally{Object.DestroyImmediate(go);Object.DestroyImmediate(config);}
    }
    [UnityTest] public IEnumerator StoreLayoutFitsWideSquareAndPortraitAndUsesGeneratedSprites()
    {
        yield return new EnterPlayMode(); GameplayLoadingBridge.SceneLoader=Direct; yield return Load("Store");
        var camera=Camera.main; var canvas=GameObject.Find("StoreCanvas").GetComponent<Canvas>(); var scaler=canvas.GetComponent<CanvasScaler>(); var screen=Find("CookAndRun.Presentation.StoreScreen");
        Assert.AreEqual(6,Products.Length); Assert.AreEqual(6,Products.Select(p=>(string)Read(p,"id")).Distinct().Count());
        foreach(var p in Products) { var image=(Image)Read(p,"artwork"); Assert.IsTrue(image.preserveAspect); Assert.IsNotNull(image.sprite); }
        var window=(RectTransform)Read(screen,"window"); foreach(var name in new[]{"PreviousStorePage","NextStorePage","StorePageIndicator"}) Assert.IsNull(window.Find(name));
        Assert.IsFalse(((Image)Read(screen,"originalComposition")).gameObject.activeSelf);
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),new Vector2Int(960,540),new Vector2Int(900,900),new Vector2Int(720,1280)})
        {
            var old=camera.targetTexture; float oldAspect=camera.aspect; var target=new RenderTexture(size.x,size.y,24); camera.targetTexture=target;camera.aspect=(float)size.x/size.y;
            var mode=canvas.renderMode; var scale=canvas.scaleFactor; scaler.enabled=false; canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1; canvas.scaleFactor=Mathf.Sqrt(size.x/1920f*size.y/1080f);
            try
            {
                Canvas.ForceUpdateCanvases(); screen.SendMessage("LateUpdate"); Canvas.ForceUpdateCanvases(); yield return null;
                var bg=(Image)Read(screen,"shopBackdrop"); Assert.IsFalse(bg.raycastTarget); StringAssert.Contains("LeftMerchant",bg.sprite.name);
                Assert.AreEqual(bg.sprite.rect.width/bg.sprite.rect.height,bg.rectTransform.rect.width/bg.rectTransform.rect.height,.001);
                var windowBounds=Bounds(window,camera); Inside(windowBounds,size); Assert.Greater(windowBounds.xMin,size.x*.30f);
                var bubble=(Image)Read(screen,"dialogueBubble"); Assert.IsFalse(bubble.raycastTarget); Inside(Bounds(bubble.rectTransform,camera),size); Assert.IsFalse(Bounds(bubble.rectTransform,camera).Overlaps(windowBounds));
                var merchant=(Image)Read(screen,"merchant");var merchantClip=(RectTransform)Read(screen,"merchantOcclusion");Assert.IsNotNull(merchant);Assert.IsNotNull(merchantClip.GetComponent<RectMask2D>());
                Assert.IsFalse(merchant.raycastTarget);Assert.IsTrue(merchant.preserveAspect);StringAssert.Contains("StoreMechanic",merchant.sprite.name);
                Assert.AreSame(bg.transform,merchantClip.parent);Assert.AreSame(merchantClip,merchant.transform.parent);
                Assert.AreEqual(1,canvas.GetComponentsInChildren<Image>().Count(x=>x.name=="StoreMechanic"));
                var actorBounds=Bounds(merchant.rectTransform,camera);Inside(actorBounds,size);Assert.IsFalse(actorBounds.Overlaps(windowBounds));
                Assert.Less(actorBounds.yMin,Bounds(merchantClip,camera).yMin,"하체는 카운터 마스크 아래에 있어야 한다.");
                var dialogueBounds=Bounds(bubble.rectTransform,camera);Assert.Greater(dialogueBounds.yMin,actorBounds.yMax);Assert.AreEqual(actorBounds.center.x,dialogueBounds.center.x,1);
                var cards=new List<Rect>(); foreach(var p in Products) { var card=(RectTransform)Read(p,"card"); Assert.IsTrue(card.gameObject.activeInHierarchy); var rect=Bounds(card,camera); Inside(rect,size); Assert.IsFalse(cards.Any(other=>other.Overlaps(rect))); cards.Add(rect); }
                var rectangles=new List<Rect>(); foreach(var button in canvas.GetComponentsInChildren<Button>()) { var rect=Bounds((RectTransform)button.transform,camera); Inside(rect,size); Assert.IsFalse(rectangles.Any(other=>other.Overlaps(rect)),button.name); rectangles.Add(rect); }
                var balance=Bounds((RectTransform)Read(screen,"walletBadge"),camera); var back=Bounds((RectTransform)((Button)Read(screen,"back")).transform,camera);
                Assert.AreEqual(balance.xMax,back.xMax,1); Assert.Less(back.yMax,balance.yMin);
                var title=(Text)Read(screen,"heading"); var titleBounds=Bounds(title.rectTransform,camera);
                Assert.AreEqual("상점",title.text); Inside(titleBounds,size); Assert.Less(titleBounds.xMax, size.x * .5f);
                var marquee = title.transform.Find("Marquee").GetComponent<Image>();
                Assert.AreEqual("ShopMarquee", marquee.sprite.name); Assert.IsFalse(marquee.raycastTarget);
                Assert.IsFalse(titleBounds.Overlaps(dialogueBounds));
                Assert.AreEqual("money_UI_0", ((RectTransform)Read(screen,"walletBadge")).GetComponent<Image>().sprite.name);
                Assert.IsFalse(titleBounds.Overlaps(balance)); Assert.IsFalse(titleBounds.Overlaps(back)); Assert.IsFalse(cards.Any(card=>card.Overlaps(titleBounds)));
                Assert.IsNull(Read(screen,"closeCatalog")); Assert.IsNull(window.Find("CloseCatalog"));
                Assert.IsFalse(canvas.GetComponentsInChildren<Button>(true).Any(button=>button.name=="CloseCatalog"));
                var returnButton=(Button)Read(screen,"back"); var returnText=returnButton.GetComponentInChildren<Text>(true);
                Assert.AreEqual("뒤로 가기",returnText.text);
                Assert.AreEqual("Go_To_Back_UI_0", ((Image)returnButton.targetGraphic).sprite.name);
                var font=Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0"); Assert.IsNotNull(font);
                foreach(var text in canvas.GetComponentsInChildren<Text>(true))
                {
                    Assert.AreSame(font,text.font,text.name);
                    foreach(char character in text.text.Where(c=>c>='가'&&c<='힣').Distinct()) Assert.IsTrue(font.HasCharacter(character),text.name+": "+character);
                }
                Assert.IsEmpty(canvas.GetComponentsInChildren<MonoBehaviour>(true).Where(c=>c.GetType().FullName=="CookAndRun.Delivery.DeliveryPixelButton"));
                Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/StoreVisualValidation/Store_"+size.x+"x"+size.y+".png",size.x,size.y});
                var roundedType=Runtime("CookAndRun.Presentation.StoreRoundedGraphic");
                foreach(var product in Products)
                {
                    Assert.AreEqual(ExpectedPrice((string)Read(product,"id")).ToString("N0")+"원",((Text)Read(product,"price")).text);
                    Assert.IsNotNull(((RectTransform)Read(product,"card")).Find("CasualFrame").GetComponent(roundedType));
                    var titleText=(Text)Read(product,"title");var description=(Text)Read(product,"description");var price=(Text)Read(product,"price");var buyLabel=((Button)Read(product,"buy")).GetComponentInChildren<Text>(true);
                    bool portrait=size.x<size.y;
                    foreach(var pair in new[]{(titleText,portrait?44:32),(description,portrait?38:26),(price,portrait?42:28),(buyLabel,portrait?38:26)})
                    {
                        var text=pair.Item1;var settings=text.GetGenerationSettings(text.rectTransform.rect.size);
                        using(var generator=new TextGenerator())
                        {
                            Assert.IsTrue(generator.Populate(text.text,settings));
                            Assert.GreaterOrEqual(generator.fontSizeUsedForBestFit,Mathf.FloorToInt(pair.Item2*text.pixelsPerUnit),$"{Read(product, "id")} {size} {text.name}: enlarged font; rect={text.rectTransform.rect.size}, min={text.resizeTextMinSize}, max={text.resizeTextMaxSize}, ppu={text.pixelsPerUnit}, settingsMin={settings.resizeTextMinSize}");
                            var renderedVertices=generator.verts.Count;
                            settings.resizeTextForBestFit=false;settings.fontSize=Mathf.RoundToInt(generator.fontSizeUsedForBestFit/text.pixelsPerUnit);settings.verticalOverflow=VerticalWrapMode.Overflow;
                            Assert.IsTrue(generator.Populate(text.text,settings));
                            Assert.GreaterOrEqual(renderedVertices,generator.verts.Count,$"{Read(product, "id")} {size} {text.name}, ppu={text.pixelsPerUnit}, used={settings.fontSize}, text={text.text}: all text must be rendered");
                            var vertices=generator.verts.Take(Math.Max(0,generator.verts.Count-4)).Select(v=>(Vector2)v.position/text.pixelsPerUnit).ToArray();
                            if(vertices.Length>0)
                            {
                                Assert.GreaterOrEqual(vertices.Min(v=>v.y),text.rectTransform.rect.yMin-1.5f,text.name+": lower glyph edge must fit");
                                Assert.LessOrEqual(vertices.Max(v=>v.y),text.rectTransform.rect.yMax+1.5f,text.name+": upper glyph edge must fit");
                            }
                        }
                    }
                    if(IsTool((string)Read(product,"id"))) Assert.IsNotNull(Read(product,"levelBackground"));
                }
                foreach(var button in canvas.GetComponentsInChildren<Button>())
                {
                    if (button == returnButton) { Assert.IsTrue(button.targetGraphic.raycastTarget); continue; }
                    Assert.AreEqual(roundedType,button.targetGraphic.GetType());
                    var graphic=button.targetGraphic; var rect=graphic.rectTransform.rect;
                    var center=RectTransformUtility.WorldToScreenPoint(camera,graphic.transform.TransformPoint(rect.center));
                    var corner=RectTransformUtility.WorldToScreenPoint(camera,graphic.transform.TransformPoint(rect.min+Vector2.one*.1f));
                    Assert.IsTrue(graphic.Raycast(center,camera),button.name); Assert.IsFalse(graphic.Raycast(corner,camera),button.name);
                }
                var clip=window.Find("RoundedWindowBackground"); Assert.IsNotNull(clip); Assert.IsFalse(clip.GetComponent<Mask>().showMaskGraphic);
                Assert.AreEqual(Image.Type.Sliced,clip.Find("OriginalFrame").GetComponent<Image>().type);
            }
            finally { canvas.renderMode=mode; canvas.scaleFactor=scale; scaler.enabled=true; camera.targetTexture=old;camera.aspect=oldAspect; Object.Destroy(target); }
        }
        yield return new ExitPlayMode();
    }
    static Rect Bounds(RectTransform rect,Camera camera)
    {
        var corners=new Vector3[4]; rect.GetWorldCorners(corners); var min=RectTransformUtility.WorldToScreenPoint(camera,corners[0]); var max=RectTransformUtility.WorldToScreenPoint(camera,corners[2]); return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    static void Inside(Rect rect,Vector2Int size)
    { Assert.GreaterOrEqual(rect.xMin,-.5f); Assert.GreaterOrEqual(rect.yMin,-.5f); Assert.LessOrEqual(rect.xMax,size.x+.5f); Assert.LessOrEqual(rect.yMax,size.y+.5f); }
}
