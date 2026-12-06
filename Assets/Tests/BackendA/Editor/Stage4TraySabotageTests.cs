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
        while (!condition() && Time.realtimeSinceStartup < end) {
            if(GameplayLoadingBridge.CurrentChapterNumber==4) {
                var opening=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c=>c.GetType().Name=="Stage3Opening");
                opening?.GetType().GetMethod("Skip").Invoke(opening,null);
            }
            yield return null;
        }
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
    [Test] public void SettingsUseTransparentEventAnimationAssets()
    {
        var data = Resources.Load<ScriptableObject>("Stage4Sabotage/Settings"); Assert.IsNotNull(data);
        var atlas = (Texture2D)Read(data, "overturnAtlas"); Assert.AreEqual(1536, atlas.width); Assert.AreEqual(1024, atlas.height);
        Assert.AreSame(Resources.Load<Texture2D>("Stage3Tug/ThiefRevealedMotionV1"), Read(data, "escapeAtlas"));
        Assert.IsNotNull(Read(data, "restoredCountertop"));
        Assert.AreEqual("Assets/Sprites/Stage4/Kitchen/Stage4_Thief_Crawl_Rise.png", UnityEditor.AssetDatabase.GetAssetPath((Texture2D)Read(data, "crawlRiseAtlas")));
        Assert.AreEqual("Assets/Sprites/Stage4/Kitchen/Stage4_Thief_Tray_Throw.png", UnityEditor.AssetDatabase.GetAssetPath((Texture2D)Read(data, "trayLiftAtlas")));
        Assert.AreEqual(new Rect(211, 166, 174, 77), Read(data, "doorMapRect"));
        Assert.AreEqual(.10f, Read(data, "approachSeconds"));
        Assert.AreEqual(.10f, Read(data, "overturnSeconds"));
        Assert.AreEqual(.25f, Read(data, "escapeSeconds"));
        Assert.AreEqual(.42f, Read(data, "emergeSeconds"));
        Assert.AreEqual(.35f, Read(data, "riseSeconds"));
        Assert.AreEqual(.61f, Read(data, "glassHoldSeconds"));
        foreach (var field in new[] { "escapeAtlas", "crawlRiseAtlas", "trayLiftAtlas" })
        {
            var texture = (Texture2D)Read(data, field);
            var path = UnityEditor.AssetDatabase.GetAssetPath(texture);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
            Assert.IsNotNull(importer, field);
            Assert.IsTrue(importer.DoesSourceTextureHaveAlpha()); Assert.IsTrue(importer.alphaIsTransparency);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
        }
    }
    [UnityTest] public IEnumerator Stage4SelectionSpillsOnceAndPreservesWorkAcrossScenesAndPause()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float step = Time.captureDeltaTime;
        try { Time.captureDeltaTime = 1f / 60; yield return Stage4Journey(); }
        finally { Time.captureDeltaTime = step; }
        yield return new ExitPlayMode();
    }
    static IEnumerator Stage4Journey()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.IsStageUnlocked(4)); Assert.IsTrue(flow.IsStageUnlocked(5));
        var button = GameObject.Find("Stage4Button").GetComponent<Button>(); Assert.IsTrue(button.interactable); button.onClick.Invoke();
        yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        Assert.AreEqual(4, flow.Session.ChapterNumber); Assert.IsNull(GameObject.Find("KitchenOpening"));
        var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); Assert.IsNotNull(work);
        Assert.AreSame(UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Backgrounds/verification_restored.png"),
            ((SpriteRenderer)Read(work, "map")).sprite.texture, "공용 배경 원본은 교체하지 않는다.");
        Assert.IsTrue(((SpriteRenderer)Read(work, "restoredCountertop")).enabled);
        Assert.IsTrue(((SpriteRenderer)Read(work, "movingTray")).enabled); Capture("SeparatedTrayAtRest");
        Deposit(2);
        float stockCheckAt = Time.time + .2f;
        yield return Until(() => Time.time >= stockCheckAt);
        Assert.IsFalse((bool)Read(work, "IsPerforming"));
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        Assert.IsTrue((bool)Call(inventory, "TryAddItem", FoodItem.CookedPatty));
        Deposit(1); yield return Until(() => (bool)Read(work, "IsPerforming"));
        yield return Until(() => Read(work, "phase").ToString() == "OpeningDoor" && (float)Read(work, "doorOpen") > .1f);
        Assert.IsTrue(((SpriteRenderer)Read(work, "actor")).enabled, "문이 열리는 동안부터 엎드린 모습이 표시된다.");
        Assert.IsTrue(((SpriteRenderer)Read(work, "actor")).sprite.name.StartsWith("Crawl"));
        Capture("DoorOpening");
        Assert.IsFalse((bool)Read(work, "HasOverturned"));
        Assert.AreEqual(3, Read(Stock, "Count"));
        yield return Until(() => Read(work, "phase").ToString() == "Crawling" && (float)Read(work, "age") >= .08f, 2);
        Assert.IsTrue(((SpriteRenderer)Read(work, "actor")).enabled);
        var emerging = (SpriteRenderer)Read(work, "actor");
        Assert.AreEqual(((Vector3)Read(work, "stop")).y, emerging.transform.position.y, .001f);
        Assert.AreSame(((Sprite[])Read(work, "crawlFrames"))[0].texture, emerging.sprite.texture);
        Assert.AreEqual(SpriteMaskInteraction.None, emerging.maskInteraction);
        Assert.AreEqual(1f, Read(work, "doorOpen")); Capture("DoorExit");
        flow.SetPaused(true); float age = (float)Read(work, "age");
        yield return new WaitForSecondsRealtime(.2f); Assert.AreEqual(age, Read(work, "age")); Assert.AreEqual(3, Read(Stock, "Count"));
        flow.SetPaused(false);
        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger")); yield return Ready("Making_Burger");
        age = (float)Read(work, "age"); yield return new WaitForSeconds(.2f);
        Assert.AreEqual(age, Read(work, "age")); Assert.IsFalse(((SpriteRenderer)Read(work, "actor")).enabled);
        Assert.AreEqual(3, Read(Stock, "Count"));
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen")); yield return Ready("Kitchen");
        yield return Until(() => Read(work, "phase").ToString() == "Approaching", 8);
        var actor = (SpriteRenderer)Read(work, "actor");
        Assert.IsTrue(actor.sprite.name.StartsWith("Sprint"));
        Assert.AreEqual(((Vector3)Read(work, "stop")).y, actor.transform.position.y, .001f);
        Capture("SprintApproach");
        // 실제 장애물 앞에서 멈추고, 제거한 뒤 같은 바닥 경로로 재개하는지 확인한다.
        var obstacle = new GameObject("SabotagePathObstacle");
        var box = obstacle.AddComponent<BoxCollider2D>(); box.size = new Vector2(.15f, 3);
        float halfBody = (float)Read(work, "height") * .2f;
        float gap = Mathf.Min(.12f, (((Vector3)Read(work, "stop")).x - actor.transform.position.x) * .25f);
        obstacle.transform.position = actor.transform.position + new Vector3(halfBody + box.size.x * .5f + gap, 1, 0);
        Physics2D.SyncTransforms();
        float contactCheckAt = Time.time + .45f;
        yield return Until(() => Time.time >= contactCheckAt);
        Assert.Less(actor.transform.position.x + halfBody, box.bounds.min.x);
        Assert.AreEqual("Approaching", Read(work, "phase").ToString());
        float blocked = actor.transform.position.x, stoppedCheckAt = Time.time + .2f;
        yield return Until(() => Time.time >= stoppedCheckAt);
        Assert.AreEqual(blocked, actor.transform.position.x, .001f);
        Object.Destroy(obstacle);
        yield return Until(() => actor.transform.position.x > blocked + .02f, 2);
        yield return Until(() => (bool)Read(work, "trayHeld") && (int)Read(work, "carryFrame") == 6, 8);
        Assert.AreEqual(3, Read(Stock, "Count")); AssertGripAndPattyPose(work);
        var pose = (Transform)Read(work, "trayPose");
        Assert.Greater(Vector3.Distance(pose.position, (Vector3)Read(work, "trayCenter")), .05f);
        Capture("HoldingTray"); Deposit(6); Assert.AreEqual(9, Read(Stock, "Count"));
        Assert.AreEqual(9, GameObject.Find("PattyTrayStack").transform.childCount);
        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger")); yield return Ready("Making_Burger");
        Assert.IsFalse(((SpriteRenderer)Read(work, "movingTray")).enabled);
        Assert.AreEqual(9, Read(Stock, "Count"));
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen")); yield return Ready("Kitchen");
        AssertGripAndPattyPose(work); Assert.AreEqual(9, Read(Stock, "Count"));
        yield return Until(() => (int)Read(work, "carryFrame") == 7);
        Assert.IsFalse((bool)Read(work, "HasOverturned")); AssertGripAndPattyPose(work); Capture("TiltingWithNinePatties");
        flow.SetPaused(true); Vector3 heldPosition = pose.position; Quaternion heldRotation = pose.rotation;
        yield return new WaitForSecondsRealtime(.2f);
        Assert.AreEqual(heldPosition, pose.position); Assert.AreEqual(heldRotation, pose.rotation); Assert.AreEqual(9, Read(Stock, "Count"));
        flow.SetPaused(false);
        yield return Until(() => (bool)Read(work, "HasOverturned"), 8);
        Assert.AreEqual(0, Read(Stock, "Count")); Assert.IsFalse((bool)Read(work, "trayHeld")); Assert.IsTrue((bool)Read(work, "trayInFlight"));
        AssertDetachedAtTrayPositions(work, 9);
        Assert.AreEqual("Escaping", Read(work, "phase").ToString());
        Assert.IsTrue(actor.sprite.name.StartsWith("Sprint")); Assert.IsTrue(actor.flipX);
        float escapeStartX = actor.transform.position.x;
        var home = (Transform)Read(work, "trayHome");
        Assert.AreEqual(home.position, GameObject.Find("PattyTrayStack").transform.position);
        Vector3 origin = (Vector3)Read(work, "throwOrigin"), velocity = (Vector3)Read(work, "throwVelocity");
        yield return new WaitForSeconds(.12f);
        float flight = (float)Read(work, "trayFlightAge");
        Vector3 expected = origin + velocity * flight + Vector3.down * (float)Read(work, "height") * 2.5f * flight * flight;
        Assert.Less(Vector3.Distance(expected, pose.position), .003f, "손을 놓은 트레이는 고정된 투척 속도와 중력만 따른다.");
        Capture("IndependentTrayFlight"); yield return null;
        Assert.AreEqual(0, GameObject.Find("PattyTrayStack").transform.childCount);
        Assert.AreEqual(1, Read(Find("CookAndRun.Cooking.KitchenPattyInventory"), "CookedPattyCount"));
        Capture("Overturned"); Deposit(3);
        Assert.Less(actor.transform.position.x, escapeStartX);
        Capture("Escaping");
        yield return Until(() => !(bool)Read(work, "IsPerforming"), 8);
        Assert.Less(Camera.main.WorldToViewportPoint(new Vector3(actor.bounds.max.x, actor.bounds.center.y, 0)).x, 0,
            "왼쪽 화면에서 몸 전체가 벗어난 뒤에만 직원을 숨긴다.");
        Assert.IsFalse(actor.enabled); Assert.AreEqual(0f, Read(work, "doorOpen"));
        // 직원이 먼저 나가도 날아간 트레이는 원래 궤적을 마친 뒤 제자리로 돌아온다.
        yield return Until(() => !(bool)Read(work, "trayInFlight"), 2);
        Assert.AreEqual((Vector3)Read(work, "trayCenter"), pose.position); Assert.Less(Quaternion.Angle(Quaternion.identity, pose.rotation), .01f);
        Assert.IsTrue(((SpriteRenderer)Read(work, "movingTray")).enabled); Capture("LeftExitTrayRestored");
        yield return new WaitForSeconds(.3f); Assert.AreEqual(3, Read(Stock, "Count"));
        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger")); yield return Ready("Making_Burger");
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen")); yield return Ready("Kitchen");
        yield return new WaitForSeconds(.3f); Assert.IsTrue((bool)Read(work, "HasOverturned")); Assert.AreEqual(3, Read(Stock, "Count"));
        Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select"); Assert.AreEqual(0, Read(Stock, "Count"));
        Assert.IsFalse((bool)Read(work, "HasOverturned"));
        Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        Deposit(3); yield return Until(() => (bool)Read(work, "HasOverturned"), 8); Assert.AreEqual(0, Read(Stock, "Count"));
        Assert.AreEqual(1, Object.FindObjectsByType(Runtime("CookAndRun.Cooking.KitchenTraySabotage"), FindObjectsSortMode.None).Length);
        Assert.AreEqual(1, Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.name == "Stage4PattyTray"));
        Assert.AreEqual(1, Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.name == "Stage4RestoredCountertop"));
    }
    [UnityTest] public IEnumerator ProneAppearsWithDoorThenCrawlsAndRisesAtOneGroundAnchor()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode(); yield return ProneEntranceJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator ProneEntranceJourney()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        float oldDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60;
            var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); Deposit(3);
            yield return Until(() => Read(work, "phase").ToString() == "OpeningDoor" && (float)Read(work, "doorOpen") > .05f);
            var actor = (SpriteRenderer)Read(work, "actor"); var ground = ((Vector3)Read(work, "stop")).y;
            Assert.IsTrue(actor.enabled); Assert.IsTrue(actor.sprite.name.StartsWith("Crawl"));
            AssertEntranceDrawingOrder(work);
            Assert.Greater(actor.color.a, 0);
            Capture("ProneDuringDoorOpening"); Vector3 scale = actor.transform.localScale; float x = actor.transform.position.x;
            yield return Until(() => Read(work, "phase").ToString() == "Crawling");
            Assert.Greater(actor.transform.position.x, x); x = actor.transform.position.x;
            yield return new WaitForSeconds(.15f); Assert.Greater(actor.transform.position.x, x);
            Assert.AreEqual(ground, actor.transform.position.y, .001f); Assert.AreEqual(scale, actor.transform.localScale);
            Capture("BellyCrawl");
            yield return Until(() => Read(work, "phase").ToString() == "ClosingDoor");
            Vector3 planted = actor.transform.position;
            var seen = new System.Collections.Generic.HashSet<string>();
            while (!actor.sprite.name.StartsWith("Sprint"))
            {
                Assert.AreEqual(planted, actor.transform.position);
                Assert.AreEqual(scale, actor.transform.localScale);
                Assert.AreEqual(Quaternion.identity, actor.transform.rotation);
                Assert.AreEqual(ground, actor.transform.position.y, .001f);
                Assert.AreEqual(3, Read(Stock, "Count"));
                seen.Add(actor.sprite.name);
                yield return null;
            }
            for (int i = 0; i < 8; i++) Assert.IsTrue(seen.Contains("Rise" + i), "기상 자세 " + i);
            yield return Until(() => Read(work, "phase").ToString() == "Approaching");
            Assert.IsTrue(actor.sprite.name.StartsWith("Sprint")); Assert.AreEqual(ground, actor.transform.position.y, .001f);
            Assert.IsFalse((bool)Read(work, "HasOverturned"));
        }
        finally { Time.captureDeltaTime = oldDelta; }
    }
    [UnityTest] public IEnumerator EntranceKeepsWholeSpriteAheadOfBackgroundForEveryPose()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode(); yield return EntranceOrderJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator EntranceOrderJourney()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        float oldDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60;
            var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); Deposit(3);
            yield return Until(() => Read(work, "phase").ToString() == "OpeningDoor" && (float)Read(work, "doorOpen") > .05f);
            Assert.IsTrue(Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Any(c => c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay));
            var poses = new System.Collections.Generic.HashSet<string>();
            float end = Time.realtimeSinceStartup + 8;
            while (Read(work, "phase").ToString() != "Approaching" && Time.realtimeSinceStartup < end)
            {
                AssertEntranceDrawingOrder(work);
                poses.Add(((SpriteRenderer)Read(work, "actor")).sprite.name);
                yield return null;
            }
            Assert.AreEqual("Approaching", Read(work, "phase").ToString());
            for (int i = 0; i < 4; i++) Assert.IsTrue(poses.Contains("Crawl" + i));
            for (int i = 0; i < 8; i++) Assert.IsTrue(poses.Contains("Rise" + i));
            Assert.IsFalse((bool)Read(work, "HasOverturned")); Assert.AreEqual(3, Read(Stock, "Count"));
        }
        finally { Time.captureDeltaTime = oldDelta; }
    }
    static void AssertEntranceDrawingOrder(object work)
    {
        var actor = (SpriteRenderer)Read(work, "actor"); var background = (SpriteRenderer)Read(work, "map");
        Assert.IsTrue(actor.enabled); Assert.AreEqual(background.sortingLayerID, actor.sortingLayerID);
        Assert.Greater(actor.sortingOrder, background.sortingOrder);
        Assert.Greater(actor.sortingOrder, ((SpriteRenderer)Read(work, "restoredCountertop")).sortingOrder);
        Assert.Greater(actor.sortingOrder, ((SpriteRenderer)Read(work, "doorLeaf")).sortingOrder);
        Assert.AreEqual(SpriteMaskInteraction.None, actor.maskInteraction);
        Assert.IsFalse(((SpriteRenderer)Read(work, "proneFront")).enabled);
        Assert.IsFalse(((SpriteMask)Read(work, "doorMask")).enabled); Assert.IsFalse(((SpriteMask)Read(work, "frontExitMask")).enabled);
        Assert.Greater(GameObject.Find("PattyTrayPrompt").GetComponent<SpriteRenderer>().sortingOrder, actor.sortingOrder);
    }
    [UnityTest] public IEnumerator UltrawideEscapeLeavesEntireCameraWithoutDisablingPlayerBoundary()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previous = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60;
            yield return EscapeAspectJourney(new[] { 4f / 3, 16f / 9, 21f / 9, 32f / 9 });
        }
        finally { Time.captureDeltaTime = previous; }
        yield return new ExitPlayMode();
    }
    static IEnumerator EscapeAspectJourney(float[] aspects)
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance;
        var timings = new System.Text.StringBuilder("aspect,approachSeconds,escapeSeconds,conditions\n");
        foreach (float aspect in aspects)
        {
            Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
            Camera.main.aspect = aspect;
            var boundary = GameObject.Find("SideConfider1").GetComponent<Collider2D>(); Assert.IsTrue(boundary.enabled);
            var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); Deposit(3);
            yield return Until(() => Read(work, "phase").ToString() == "Approaching");
            float approachStarted = Time.time;
            yield return Until(() => Read(work, "phase").ToString() == "Overturning");
            float approachSeconds = Time.time - approachStarted;
            Assert.That(approachSeconds, Is.EqualTo(.10f).Within(.017f));
            yield return Until(() => Read(work, "phase").ToString() == "Escaping");
            float escapeStarted = Time.time;
            var movingActor = (SpriteRenderer)Read(work, "actor");
            if (aspect == 4f / 3)
            {
                var obstacle = new GameObject("RealEscapeObstacle"); var solid = obstacle.AddComponent<BoxCollider2D>(); solid.size = new Vector2(.12f, 3);
                obstacle.transform.position = movingActor.transform.position + new Vector3(-.65f, 1, 0); Physics2D.SyncTransforms();
                float contactX = solid.bounds.max.x + (float)Read(work, "height") * .2f + .025f;
                yield return Until(() => movingActor.transform.position.x <= contactX, 2);
                float stopped = movingActor.transform.position.x;
                Assert.Greater(stopped, solid.bounds.max.x);
                yield return new WaitForSeconds(.15f); Assert.AreEqual(stopped, movingActor.transform.position.x, .006f);
                Object.Destroy(obstacle); yield return null;
            }
            if (aspect == 16f / 9) { Camera.main.aspect = 21f / 9; yield return null; }
            yield return Until(() => !(bool)Read(work, "IsPerforming"), 8);
            float escapeSeconds = Time.time - escapeStarted;
            if (aspect != 4f / 3) Assert.That(escapeSeconds, Is.EqualTo(.25f).Within(.017f));
            string conditions = aspect == 4f / 3 ? "temporary obstacle" : aspect == 16f / 9 ? "resized to 21:9" : "clear path";
            timings.AppendLine(FormattableString.Invariant($"{aspect:F6},{approachSeconds:F4},{escapeSeconds:F4},{conditions}"));
            var actor = (SpriteRenderer)Read(work, "actor");
            Assert.Less(Camera.main.WorldToViewportPoint(new Vector3(actor.bounds.max.x, actor.bounds.center.y, 0)).x, 0,
                "화면 비율 " + aspect + "에서 몸 전체가 나가야 한다.");
            Assert.IsTrue(boundary.enabled, "플레이어 경계는 변경하지 않는다.");
            Assert.AreEqual(0, Read(Stock, "Count"));
            Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
        }
        string path = "UserSettings/Stage4TraySabotageVerification";
        System.IO.Directory.CreateDirectory(path);
        System.IO.File.WriteAllText(path + "/AspectTimings.csv", timings.ToString());
    }
    [UnityTest] public IEnumerator PickupAndReleaseKeepHandContactAndLoseStockOnlyOnce()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode(); yield return PickupContinuityJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator PickupContinuityJourney()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.TrySelectStage(4));
        yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        var work = Find("CookAndRun.Cooking.KitchenTraySabotage");
        var tray = (Transform)Read(work, "trayPose"); var actor = (SpriteRenderer)Read(work, "actor");
        var seen = new System.Collections.Generic.HashSet<int>(); int stockLosses = 0, previousStock = 3;
        float oldDelta = Time.captureDeltaTime; Vector3 lastGrip = Vector3.zero;
        float lastTilt = 0;
        try
        {
            Time.captureDeltaTime = 1f / 60; Deposit(3);
            yield return Until(() => Read(work, "phase").ToString() == "Overturning");
            Vector3 feet = actor.transform.position;
            float grabbed = Time.time;
            while (Read(work, "phase").ToString() == "Overturning")
            {
                int pose = (int)Read(work, "carryFrame"), stock = (int)Read(Stock, "Count"); seen.Add(pose);
                if (stock != previousStock) stockLosses++;
                previousStock = stock;
                Assert.AreEqual(feet, actor.transform.position, "들기 전후 바닥 기준점이 고정된다.");
                Assert.IsTrue((bool)Read(work, "trayHeld")); Assert.AreEqual(3, stock);
                AssertGripAndPattyPose(work);
                Vector3 grip = tray.TransformPoint((Vector3)Read(work, "trayGripOffset"));
                if (pose == 5) Assert.Less(Vector3.Distance(grip, (Vector3)Read(work, "trayCenter") + (Vector3)Read(work, "trayGripOffset")), .003f,
                    "첫 잡기 접점은 원래 트레이 가장자리와 일치해야 한다.");
                if (pose == 6)
                {
                    Assert.Less(Quaternion.Angle(Quaternion.identity, tray.rotation), .01f, "기울이기 전에 수평으로 들어 올리는 자세를 보여 준다.");
                    Assert.Greater(grip.y, ((Vector3)Read(work, "trayCenter") + (Vector3)Read(work, "trayGripOffset")).y + .05f);
                }
                if (pose == 7)
                    lastTilt = Quaternion.Angle(Quaternion.identity, tray.rotation);
                lastGrip = grip;
                yield return null;
            }
            Assert.AreEqual("Escaping", Read(work, "phase").ToString());
            Assert.That(Time.time - grabbed, Is.EqualTo(.10f).Within(.001f));
            Assert.GreaterOrEqual(lastTilt, 74.9f);
            Assert.IsTrue(actor.flipX); Assert.IsFalse((bool)Read(work, "trayHeld"));
            Assert.AreEqual(0, Read(Stock, "Count")); Assert.AreEqual(0, stockLosses);
            CollectionAssert.AreEquivalent(new[] { 5, 6, 7 }, seen);
            float angle = Mathf.Abs(Mathf.DeltaAngle(0, (float)Read(work, "releaseAngle")));
            Assert.GreaterOrEqual(angle, 74.9f);
            Vector3 release = (Vector3)Read(work, "throwOrigin") + Quaternion.Euler(0, 0, (float)Read(work, "releaseAngle")) * (Vector3)Read(work, "trayGripOffset");
            Assert.Less(Vector3.Distance(lastGrip, release), (float)Read(work, "height") * .06f,
                "손을 놓을 때 직전 접점에서 트레이가 순간이동하지 않는다.");
            AssertDetachedAtTrayPositions(work, 3);
            foreach (var patty in (System.Collections.IList)Read(work, "fallingPatties"))
            {
                var renderer = (SpriteRenderer)Read(patty, "renderer");
                Assert.Less(Vector3.Distance((Vector3)Read(patty, "start"), renderer.transform.position), .001f);
                Assert.AreEqual(Read(patty, "initialScale"), renderer.transform.localScale);
            }
            Deposit(2); yield return Until(() => !(bool)Read(work, "IsPerforming"));
            Assert.AreEqual(2, Read(Stock, "Count"));
        }
        finally { Time.captureDeltaTime = oldDelta; }
    }
    [UnityTest] public IEnumerator DoorOpensAndClosesOnceAfterWholeBodyExitEvenAcrossPauseAndSceneResume()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode(); yield return DoorCycleJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator DoorCycleJourney()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.TrySelectStage(4));
        yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        var work = Find("CookAndRun.Cooking.KitchenTraySabotage");
        var actor = (SpriteRenderer)Read(work, "actor");
        Rect door = (Rect)Read(Read(work, "settings"), "doorMapRect");
        float doorRight = ((Vector3)Call(work, "MapPoint", door.max)).x;
        int openingRuns = 0, closingRuns = 0, direction = 0, stockLosses = 0, previousStock = 3;
        float previousOpen = 0, oldDelta = Time.captureDeltaTime; bool checkedResume = false, sawFullyOpen = false, finished = false;
        var phases = new System.Collections.Generic.List<string>();
        try
        {
            Time.captureDeltaTime = 1f / 60; Deposit(3);
            float end = Time.realtimeSinceStartup + 35;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                string phase = Read(work, "phase").ToString();
                if (phases.Count == 0 || phases[phases.Count - 1] != phase) phases.Add(phase);
                float open = (float)Read(work, "doorOpen");
                if (open > previousOpen + .0001f) { if (direction != 1) openingRuns++; direction = 1; }
                if (open < previousOpen - .0001f) { if (direction != -1) closingRuns++; direction = -1; }
                previousOpen = open; if (open >= .9999f) sawFullyOpen = true;
                int stock = (int)Read(Stock, "Count"); if (stock != previousStock) stockLosses++; previousStock = stock;
                if (phase == "OpeningDoor")
                {
                    Assert.IsTrue(actor.enabled); Assert.AreEqual(1, actor.color.a, .0001f);
                    Assert.IsTrue(actor.sprite.name.StartsWith("Crawl")); AssertEntranceDrawingOrder(work);
                }
                if (phase == "Crawling") Assert.AreEqual(1, open, .0001f);
                if (phase == "ClosingDoor")
                {
                    Assert.Greater(actor.bounds.min.x, doorRight, "뒤쪽 몸 전체가 문틀을 지난 후에만 닫는다.");
                    AssertEntranceDrawingOrder(work); Assert.AreEqual(3, stock);
                    if (!checkedResume && open < .85f && open > .15f)
                    {
                        checkedResume = true; float closeAge = (float)Read(work, "age");
                        flow.SetPaused(true); yield return new WaitForSecondsRealtime(.15f);
                        Assert.AreEqual(closeAge, Read(work, "age")); Assert.AreEqual(open, Read(work, "doorOpen"));
                        flow.SetPaused(false);
                        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger")); yield return Ready("Making_Burger");
                        Assert.IsFalse(actor.enabled); Assert.AreEqual(open, Read(work, "doorOpen"));
                        Assert.IsTrue(flow.LoadGameplayScene("Kitchen")); yield return Ready("Kitchen");
                        Assert.LessOrEqual((float)Read(work, "doorOpen"), open + .0001f, "복귀해도 닫기 시간이 처음부터 시작되지 않는다.");
                        AssertEntranceDrawingOrder(work);
                    }
                }
                if (phase == "Rising" || phase == "Approaching" || phase == "Overturning" || phase == "Escaping" || phase == "Finished")
                {
                    Assert.AreEqual(0, open, .0001f, "기상 이후 문을 다시 열지 않는다.");
                    Assert.IsFalse(((SpriteRenderer)Read(work, "doorLeaf")).enabled);
                }
                if (phase == "Finished" && !(bool)Read(work, "trayInFlight")) { finished = true; break; }
            }
            Assert.IsTrue(finished); Assert.IsTrue(sawFullyOpen); Assert.IsTrue(checkedResume);
            Assert.AreEqual(1, openingRuns); Assert.AreEqual(1, closingRuns);
            CollectionAssert.AreEqual(new[] { "OpeningDoor", "Crawling", "ClosingDoor", "Rising", "Approaching", "Overturning", "Escaping", "Finished" }, phases);
            Assert.AreEqual(1, stockLosses); Assert.AreEqual(0, Read(Stock, "Count"));
            Assert.Less(Camera.main.WorldToViewportPoint(new Vector3(actor.bounds.max.x, actor.bounds.center.y, 0)).x, 0);
            Assert.IsFalse(actor.enabled);
        }
        finally { Time.captureDeltaTime = oldDelta; }
    }
    [UnityTest] public IEnumerator RecordCompleteDrawerThrowAndLeftExitSequence()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode(); yield return RecordSequence(); yield return new ExitPlayMode();
    }
    static IEnumerator RecordSequence()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.TrySelectStage(4));
        yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); var view = Camera.main;
        string path = "UserSettings/Stage4TraySabotageVerification/Sequence"; System.IO.Directory.CreateDirectory(path);
        foreach (var frame in System.IO.Directory.GetFiles(path, "Frame*.jpg")) System.IO.File.Delete(frame);
        var target = new RenderTexture(768, 432, 24); var pixels = new Texture2D(768, 432, TextureFormat.RGB24, false);
        var previous = view.targetTexture; var active = RenderTexture.active; float oldAspect = view.aspect, oldDelta = Time.captureDeltaTime;
        var frames = new System.Text.StringBuilder("frame,phase,pose,stock,held,flight,doorOpen,actorLeft,doorRight\n"); int tail = 0; bool complete = false;
        var actor = (SpriteRenderer)Read(work, "actor");
        Rect door = (Rect)Read(Read(work, "settings"), "doorMapRect");
        float doorRight = ((Vector3)Call(work, "MapPoint", door.max)).x;
        const int fps = 60;
        var phaseStarts = new System.Collections.Generic.Dictionary<string, int>();
        int runStart = -1, arriveFrame = -1, grabStart = -1, spillFrame = -1, escapeStart = -1, finishFrame = -1;
        const float glassImpactTime = .34f;
        float glassHoldSeconds = (float)Read(Read(work, "settings"), "glassHoldSeconds");
        int impactFrame = -1, slideFrame = -1;
        bool foundApproachToGlass = false, foundSquash = false, foundSlide = false, foundFade = false;
        float stuckY = float.NaN, previousGrowth = 1;
        Vector2? lastViewport = null;
        Quaternion? lastGlassRotation = null;
        var runPoses = new System.Collections.Generic.HashSet<string>();
        var sharedRunAtlas = Resources.Load<Texture2D>("Stage3Tug/ThiefRevealedMotionV1");
        try
        {
            Time.captureDeltaTime = 1f / fps; view.targetTexture = target; view.aspect = 16f / 9; Deposit(3);
            for (int i = 0; i < 300; i++)
            {
                yield return null;
                view.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 768, 432), 0, 0); pixels.Apply();
                System.IO.File.WriteAllBytes(path + "/Frame" + i.ToString("D4") + ".jpg", pixels.EncodeToJPG(90));
                frames.AppendLine(i + "," + Read(work, "phase") + "," + Read(work, "carryFrame") + "," + Read(Stock, "Count") + "," + Read(work, "trayHeld") + "," + Read(work, "trayInFlight") + "," +
                    ((float)Read(work, "doorOpen")).ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "," +
                    actor.bounds.min.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "," +
                    doorRight.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                string phase = Read(work, "phase").ToString();
                if (!phaseStarts.ContainsKey(phase)) phaseStarts.Add(phase, i);
                if (phase == "Approaching" || phase == "Escaping" && escapeStart >= 0)
                {
                    Assert.AreSame(sharedRunAtlas, actor.sprite.texture);
                    Assert.AreEqual(new Vector2(128, 14), actor.sprite.pivot);
                    Assert.AreEqual(724, actor.sprite.rect.y);
                    Assert.AreEqual("CookAndRun/TugSprite", actor.sharedMaterial.shader.name);
                }
                if (phase == "Approaching")
                {
                    if (runStart < 0) runStart = i;
                    Assert.IsFalse(actor.flipX);
                    Assert.IsTrue(actor.sprite.name.StartsWith("Sprint"));
                    runPoses.Add(actor.sprite.name);
                }
                if (arriveFrame < 0 && phase == "Overturning") arriveFrame = i;
                var falling = (System.Collections.IList)Read(work, "fallingPatties");
                if (falling.Count > 0)
                {
                    var glass = falling.Cast<object>().Where(p => (bool)Read(p, "hitsGlass")).ToArray();
                    Assert.AreEqual(2, glass.Length);
                    var splat = (SpriteRenderer)Read(glass[0], "renderer");
                    var initial = (Vector3)Read(glass[0], "initialScale");
                    var scale = splat.transform.localScale;
                    var viewport = view.WorldToViewportPoint(splat.transform.position);
                    float effectAge = (float)Read(work, "fallingAge");
                    Assert.Greater(splat.sortingOrder, actor.sortingOrder);
                    Assert.AreEqual(RenderMode.ScreenSpaceOverlay, Stage1Run.Instance.hud.GetComponent<Canvas>().renderMode);
                    float growth = scale.x / initial.x;
                    if (lastViewport.HasValue)
                        Assert.Less(Vector2.Distance(lastViewport.Value, viewport), .15f, "패티가 화면에서 순간이동하지 않는다.");
                    Assert.Less(Mathf.Abs(previousGrowth - growth), 1.15f, "패티 크기가 한 프레임에 급변하지 않는다.");
                    if (lastGlassRotation.HasValue)
                        Assert.Less(Quaternion.Angle(lastGlassRotation.Value, splat.transform.rotation), 25f, "패티의 회전이 연속적으로 이어진다.");
                    lastViewport = viewport; lastGlassRotation = splat.transform.rotation; previousGrowth = growth;
                    if (effectAge > .10f && effectAge < glassImpactTime && growth > 1.25f)
                        foundApproachToGlass = true;
                    if (effectAge >= glassImpactTime && impactFrame < 0)
                    {
                        impactFrame = i;
                        stuckY = viewport.y;
                    }
                    if (effectAge >= .40f && effectAge < .46f)
                        foundSquash |= growth > scale.y / initial.y + 1;
                    if (impactFrame >= 0 && effectAge <= glassImpactTime + glassHoldSeconds)
                    {
                        Assert.AreEqual(stuckY, viewport.y, .00005f, "대기 중에는 부착 위치가 유지된다.");
                        Assert.AreEqual(1f, splat.color.a, "대기 중에는 패티가 선명하게 표시된다.");
                    }
                    if (impactFrame >= 0 && viewport.y < stuckY - .00005f)
                    {
                        if (slideFrame < 0) slideFrame = i;
                        foundSlide |= viewport.y < stuckY - .025f;
                        foundFade |= splat.color.a > 0 && splat.color.a < 1;
                    }
                }
                if (grabStart < 0 && (bool)Read(work, "trayHeld") && Read(Stock, "Count").Equals(3)) grabStart = i;
                if (spillFrame < 0 && (bool)Read(work, "HasOverturned")) spillFrame = i;
                if (escapeStart < 0 && phase == "Escaping") { escapeStart = i; Assert.IsTrue(actor.flipX); }
                if (finishFrame < 0 && phase == "Finished") finishFrame = i;
                complete = (bool)Read(work, "HasOverturned") && !(bool)Read(work, "IsPerforming") &&
                    !(bool)Read(work, "trayInFlight") && falling.Count == 0;
                if (complete && ++tail >= 12) break;
            }
            Assert.IsTrue(complete); Assert.AreEqual(0, Read(Stock, "Count"));
            float Seconds(string from, string to) => (phaseStarts[to] - phaseStarts[from]) / (float)fps;
            float doorOpen = Seconds("OpeningDoor", "Crawling");
            float crawl = Seconds("Crawling", "ClosingDoor");
            float doorClose = Seconds("ClosingDoor", "Rising");
            float rise = Seconds("ClosingDoor", "Approaching"); // 문이 닫히는 동안 이미 일어나기 시작한다.
            Assert.That(doorOpen, Is.InRange(.12f, .18f));
            Assert.That(crawl, Is.InRange(.27f, .37f));
            Assert.That(doorClose, Is.InRange(.10f, .15f));
            Assert.That(rise, Is.InRange(.33f, .38f));
            Assert.GreaterOrEqual(runPoses.Count, 2, "실제 이동에서 달리기 자세가 바뀐다.");
            Assert.Greater(grabStart, runStart);
            Assert.AreEqual(arriveFrame, grabStart, "도착한 프레임에 잡는다.");
            Assert.AreEqual(6, arriveFrame - runStart);
            Assert.AreEqual(15, finishFrame - escapeStart);
            Assert.AreEqual(27, finishFrame - runStart);
            Assert.IsTrue(foundApproachToGlass && foundSquash && foundSlide && foundFade,
                "패티가 커지며 접근하고, 유리에 눌린 뒤 아래로 미끄러지며 사라진다.");
            float measuredHold = (slideFrame - impactFrame) / (float)fps;
            Assert.That(measuredHold, Is.EqualTo(glassHoldSeconds).Within(1.01f / fps));
            Assert.AreEqual(6, spillFrame - grabStart);
            Assert.AreEqual(spillFrame, escapeStart, "해제한 프레임부터 도주한다.");
            Assert.That(finishFrame, Is.InRange(escapeStart + 1, 102), "전체 방해 동작은 1.7초 이내에 끝난다.");
            System.IO.File.WriteAllText(path + "/GlassTimings.csv", "fps,impactFrame,slideFrame,holdSeconds\n" +
                FormattableString.Invariant($"{fps},{impactFrame},{slideFrame},{measuredHold:F4}\n"));
            System.IO.File.WriteAllText(path + "/Timeline.csv", frames.ToString());
            System.IO.File.WriteAllText(path + "/RunTimings.csv", "fps,doorOpenSeconds,crawlSeconds,doorCloseSeconds,riseSeconds,approachSeconds,throwSeconds,escapeSeconds,actionSeconds,releaseToEscapeSeconds\n" +
                FormattableString.Invariant($"{fps},{doorOpen:F4},{crawl:F4},{doorClose:F4},{rise:F4},{(arriveFrame - runStart) / (float)fps:F4},{(spillFrame - grabStart) / (float)fps:F4},{(finishFrame - escapeStart) / (float)fps:F4},{(finishFrame - runStart) / (float)fps:F4},{(escapeStart - spillFrame) / (float)fps:F4}\n"));
        }
        finally
        {
            Time.captureDeltaTime = oldDelta; view.targetTexture = previous; view.aspect = oldAspect; RenderTexture.active = active;
            Object.Destroy(pixels); target.Release(); Object.Destroy(target);
        }
    }
    static void AssertGripAndPattyPose(object work)
    {
        var actor = (SpriteRenderer)Read(work, "actor"); var pose = (Transform)Read(work, "trayPose");
        Vector3 palm = actor.transform.TransformPoint((Vector3)Call(work, "HandLocalPosition", (int)Read(work, "carryFrame")));
        Assert.Less(Vector3.Distance(palm, pose.TransformPoint((Vector3)Read(work, "trayGripOffset"))), .002f);
        var stack = GameObject.Find("PattyTrayStack").transform;
        Assert.Less(Vector3.Distance(pose.position, stack.position), .002f);
        Assert.Less(Quaternion.Angle(pose.rotation, stack.rotation), .01f);
        Assert.IsTrue(((SpriteRenderer)Read(work, "movingTray")).enabled);
    }
    static void AssertDetachedAtTrayPositions(object work, int count)
    {
        var list = (System.Collections.IList)Read(work, "fallingPatties"); Assert.AreEqual(count, list.Count);
        var pose = (Transform)Read(work, "trayPose"); var config = Read(work, "cooking");
        Vector2 center = (Vector2)Read(config, "pattyTrayCenter");
        float spacing = (float)Read(config, "pattyTrayColumnSpacing"), layer = (float)Read(config, "pattyTrayLayerHeight");
        Matrix4x4 release = Matrix4x4.TRS((Vector3)Read(work, "throwOrigin"), Quaternion.Euler(0, 0, (float)Read(work, "releaseAngle")), Vector3.one);
        for (int i = 0; i < count; i++)
        {
            Vector2 pixels = center + new Vector2((i % 2 == 0 ? -.5f : .5f) * spacing, (i / 2) * layer);
            Vector3 local = (Vector3)Call(work, "MapPoint", pixels) - (Vector3)Read(work, "trayCenter");
            Assert.Less(Vector3.Distance(release.MultiplyPoint3x4(local), (Vector3)Read(list[i], "start")), .003f,
                "모든 패티는 기울어진 트레이 위의 실제 위치에서 날아간다.");
        }
    }
    [UnityTest] public IEnumerator LeavingStageDuringApproachClearsDoorActorAndPendingStockLoss()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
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
        Assert.IsFalse(((SpriteRenderer)Read(work, "proneFront")).enabled);
        Assert.IsFalse(((SpriteRenderer)Read(work, "movingTray")).enabled);
        Assert.IsFalse(((SpriteRenderer)Read(work, "restoredCountertop")).enabled);
        Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
        Deposit(2); yield return new WaitForSeconds(4);
        Assert.AreEqual(2, Read(Stock, "Count")); Assert.IsFalse((bool)Read(work, "HasOverturned"));
    }
    [UnityTest] public IEnumerator Stage1TrayCannotBeSpilledEvenWithStage4Available()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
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
        Assert.IsNull(GameObject.Find("Stage4PattyTray")); Assert.IsNull(GameObject.Find("Stage4RestoredCountertop"));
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
