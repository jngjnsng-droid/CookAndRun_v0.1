using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class Stage4TraySabotageTests
{
    const string Scope = nameof(Stage4TraySabotageTests);
    [SetUp] public void SaveProfile() => TutorialTestActions.BeginSavedProfile(Scope, 15);
    [TearDown] public void RestoreProfile() => TutorialTestActions.EndSavedProfile(Scope);
    [UnityTearDown] public IEnumerator StopPlay() { if (Application.isPlaying) yield return new ExitPlayMode(); }
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    static Component Find(string name) => (Component)Object.FindFirstObjectByType(Runtime(name));
    static object Read(object obj, string name)
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var field = obj.GetType().GetField(name, flags);
        return field != null ? field.GetValue(obj) : obj.GetType().GetProperty(name, flags).GetValue(obj);
    }
    static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name,
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(obj, args);
    static object Stock => Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
    static IEnumerator Until(Func<bool> condition, float seconds = 35)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(condition());
    }
    static IEnumerator Direct(string scene)
    { var op = SceneManager.LoadSceneAsync(scene); while (!op.isDone) yield return null; }
    static IEnumerator Ready(string scene) => Until(() => SceneManager.GetActiveScene().name == scene &&
        !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsSceneSwitching && !GameplayLoadingBridge.IsTransitionActive);
    static void Deposit(int amount)
    {
        var inventory = new KitchenInventoryState(amount);
        for (int i = 0; i < amount; i++) Assert.IsTrue(inventory.TryAdd(FoodItem.CookedPatty));
        Assert.AreEqual(amount, Call(Stock, "Deposit", inventory)); Call(Stock, "NotifyChanged");
    }
    [Test] public void SettingsUseTransparentNewAssetsAndOriginalEscapeAnimation()
    {
        var data = Resources.Load<ScriptableObject>("Stage4Sabotage/Settings"); Assert.IsNotNull(data);
        var atlas = (Texture2D)Read(data, "overturnAtlas"); Assert.AreEqual(1536, atlas.width); Assert.AreEqual(1024, atlas.height);
        Assert.AreSame(Resources.Load<Texture2D>("Stage3Tug/ThiefRevealedMotionV1"), Read(data, "escapeAtlas"));
        Assert.IsNotNull(Read(data, "emptyTray"));
        Assert.IsNotNull(Read(data, "walkingAtlas")); Assert.IsNotNull(Read(data, "cabinetMotionAtlas"));
        Assert.AreEqual(new Rect(211, 166, 174, 77), Read(data, "doorMapRect"));
        Assert.Greater((float)Read(data, "escapeSpeed"), (float)Read(data, "walkSpeed"));
        foreach (var name in new[] { "RivalWalkV1", "RivalCabinetMotionV1", "EmptyPattyTrayV1" })
        {
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath("Assets/Resources/Stage4Sabotage/" + name + ".png");
            Assert.IsTrue(importer.DoesSourceTextureHaveAlpha()); Assert.IsTrue(importer.alphaIsTransparency);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
        }
    }
    [UnityTest] public IEnumerator Stage4SelectionSpillsOnceAndPreservesWorkAcrossScenesAndPause()
    {
        yield return new EnterPlayMode(); yield return Stage4Journey(); yield return new ExitPlayMode();
    }
    static IEnumerator Stage4Journey()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.IsStageUnlocked(4)); Assert.IsFalse(flow.IsStageUnlocked(5));
        var button = GameObject.Find("Stage4Button").GetComponent<Button>(); Assert.IsTrue(button.interactable); button.onClick.Invoke();
        yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        Assert.AreEqual(4, flow.Session.ChapterNumber); Assert.IsNull(GameObject.Find("KitchenOpening"));
        var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); Assert.IsNotNull(work);
        Deposit(2); yield return new WaitForSeconds(.2f); Assert.IsFalse((bool)Read(work, "IsPerforming"));
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        Assert.IsTrue((bool)Call(inventory, "TryAddItem", FoodItem.CookedPatty));
        Deposit(1); yield return Until(() => (bool)Read(work, "IsPerforming"));
        yield return Until(() => Read(work, "phase").ToString() == "OpeningDoor" && (float)Read(work, "doorOpen") > .1f);
        Assert.IsFalse(((SpriteRenderer)Read(work, "actor")).enabled, "닫힌 문을 통과하기 전에 먼저 문을 연다.");
        Capture("DoorOpening");
        Assert.IsFalse((bool)Read(work, "HasOverturned"));
        Assert.AreEqual(3, Read(Stock, "Count"));
        yield return Until(() => Read(work, "phase").ToString() == "Emerging" && (float)Read(work, "age") >= .45f, 2);
        Assert.IsTrue(((SpriteRenderer)Read(work, "actor")).enabled);
        Assert.AreEqual(1f, Read(work, "doorOpen")); Capture("DoorExit");
        flow.SetPaused(true); float age = (float)Read(work, "age");
        yield return new WaitForSecondsRealtime(.2f); Assert.AreEqual(age, Read(work, "age")); Assert.AreEqual(3, Read(Stock, "Count"));
        flow.SetPaused(false);
        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger")); yield return Ready("Making_Burger");
        age = (float)Read(work, "age"); yield return new WaitForSeconds(.2f);
        Assert.AreEqual(age, Read(work, "age")); Assert.IsFalse(((SpriteRenderer)Read(work, "actor")).enabled);
        Assert.AreEqual(3, Read(Stock, "Count"));
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen")); yield return Ready("Kitchen");
        yield return Until(() => Read(work, "phase").ToString() == "Approaching" && (float)Read(work, "age") > .08f, 8);
        var actor = (SpriteRenderer)Read(work, "actor");
        var settings = Read(work, "settings");
        Assert.IsTrue(actor.sprite.name.StartsWith("Walk"));
        Assert.AreEqual(((Vector3)Read(work, "stop")).y, actor.transform.position.y, .001f);
        Capture("Walking");
        // 실제 장애물 앞에서 멈추고, 제거한 뒤 같은 바닥 경로로 재개하는지 확인한다.
        var obstacle = new GameObject("SabotagePathObstacle");
        var box = obstacle.AddComponent<BoxCollider2D>(); box.size = new Vector2(.15f, 3);
        obstacle.transform.position = actor.transform.position + new Vector3(.65f, 1, 0);
        Physics2D.SyncTransforms();
        yield return new WaitForSeconds(.45f);
        Assert.Less(actor.transform.position.x, box.bounds.min.x);
        Assert.AreEqual("Approaching", Read(work, "phase").ToString());
        float blocked = actor.transform.position.x;
        yield return new WaitForSeconds(.2f); Assert.AreEqual(blocked, actor.transform.position.x, .001f);
        Object.Destroy(obstacle); yield return null;
        float walkStartX = actor.transform.position.x, walkStartTime = Time.time;
        yield return new WaitForSeconds(.1f);
        Assert.AreEqual((float)Read(settings, "walkSpeed"), (actor.transform.position.x - walkStartX) / (Time.time - walkStartTime), .15f);
        yield return Until(() => (bool)Read(work, "HasOverturned"), 8);
        Assert.AreEqual(0, Read(Stock, "Count")); yield return null;
        Assert.AreEqual(0, GameObject.Find("PattyTrayStack").transform.childCount);
        Assert.AreEqual(1, Read(Find("CookAndRun.Cooking.KitchenPattyInventory"), "CookedPattyCount"));
        Capture("Overturned"); Deposit(3);
        yield return Until(() => Read(work, "phase").ToString() == "Escaping" && (float)Read(work, "age") > .04f);
        Assert.IsTrue(actor.sprite.name.StartsWith("Escape")); Assert.IsTrue(actor.flipX); Capture("Escaping");
        float escapeStartX = actor.transform.position.x, escapeStartTime = Time.time;
        yield return new WaitForSeconds(.1f);
        Assert.AreEqual((float)Read(settings, "escapeSpeed"), (escapeStartX - actor.transform.position.x) / (Time.time - escapeStartTime), .25f);
        yield return Until(() => Read(work, "phase").ToString() == "EnteringDoor");
        Capture("ReturningThroughDoor");
        yield return Until(() => Read(work, "phase").ToString() == "ClosingDoor");
        Assert.IsFalse(actor.enabled, "문 안으로 완전히 들어간 뒤 사라진다.");
        yield return Until(() => !(bool)Read(work, "IsPerforming"), 8);
        Assert.AreEqual(0f, Read(work, "doorOpen"));
        Assert.IsFalse(((SpriteRenderer)Read(work, "doorInterior")).enabled); Capture("DoorClosed");
        yield return new WaitForSeconds(.3f); Assert.AreEqual(3, Read(Stock, "Count"));
        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger")); yield return Ready("Making_Burger");
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen")); yield return Ready("Kitchen");
        yield return new WaitForSeconds(.3f); Assert.IsTrue((bool)Read(work, "HasOverturned")); Assert.AreEqual(3, Read(Stock, "Count"));
        Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select"); Assert.AreEqual(0, Read(Stock, "Count"));
        Assert.IsFalse((bool)Read(work, "HasOverturned"));
        Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        Deposit(3); yield return Until(() => (bool)Read(work, "HasOverturned"), 8); Assert.AreEqual(0, Read(Stock, "Count"));
        Assert.AreEqual(1, Object.FindObjectsByType(Runtime("CookAndRun.Cooking.KitchenTraySabotage"), FindObjectsSortMode.None).Length);
    }
    [UnityTest] public IEnumerator LeavingStageDuringApproachClearsDoorActorAndPendingStockLoss()
    {
        yield return new EnterPlayMode(); yield return LeaveDuringApproach(); yield return new ExitPlayMode();
    }
    static IEnumerator LeaveDuringApproach()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance;
        Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); Deposit(3);
        yield return Until(() => Read(work, "phase").ToString() == "Approaching");
        Assert.IsFalse((bool)Read(work, "HasOverturned"));
        Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
        Assert.IsFalse((bool)Read(work, "IsPerforming")); Assert.AreEqual(0f, Read(work, "doorOpen"));
        Assert.IsFalse(((SpriteRenderer)Read(work, "actor")).enabled);
        Assert.IsFalse(((SpriteRenderer)Read(work, "doorLeaf")).enabled);
        Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        Deposit(2); yield return new WaitForSeconds(4);
        Assert.AreEqual(2, Read(Stock, "Count")); Assert.IsFalse((bool)Read(work, "HasOverturned"));
    }
    [UnityTest] public IEnumerator Stage1TrayCannotBeSpilledEvenWithStage4Available()
    {
        yield return new EnterPlayMode(); yield return OtherStageJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator OtherStageJourney()
    {
        new PlayerProgressStore().Save(0, 0, new System.Collections.Generic.Dictionary<string, int>());
        PlayerPrefs.SetInt("CookAndRun.ClearedStages", 0); PlayerPrefs.Save();
        if (GameFlowController.Instance != null) Object.DestroyImmediate(GameFlowController.Instance.gameObject);
        GameFlowController.EnsureExists();
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.IsStageUnlocked(4)); Assert.IsFalse(flow.IsStageCleared(3));
        Assert.IsTrue(flow.TrySelectStage(1)); yield return Ready("Kitchen");
        yield return Until(() => { TutorialTestActions.ClickBriefingIfVisible(); return flow.CanAcceptActions; });
        Deposit(4); yield return new WaitForSeconds(5.5f); Assert.AreEqual(4, Read(Stock, "Count"));
        var work = Find("CookAndRun.Cooking.KitchenTraySabotage");
        Assert.IsTrue(work == null || !(bool)Read(work, "IsPerforming"));
    }
    static void Capture(string name)
    {
        var camera = Camera.main; var previous = camera.targetTexture; var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGBA32, false); var active = RenderTexture.active;
        try
        {
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            string path = "UserSettings/Stage4TraySabotageVerification"; System.IO.Directory.CreateDirectory(path);
            System.IO.File.WriteAllBytes(path + "/" + name + ".png", image.EncodeToPNG());
        }
        finally { camera.targetTexture = previous; RenderTexture.active = active; Object.Destroy(image); target.Release(); Object.Destroy(target); }
    }
}
