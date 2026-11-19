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
        Assert.IsNotNull(Read(data, "trayLiftAtlas")); Assert.IsNotNull(Read(data, "restoredCountertop"));
        Assert.IsNotNull(Read(data, "walkingAtlas")); Assert.IsNotNull(Read(data, "crawlRiseAtlas"));
        Assert.AreEqual(new Rect(211, 166, 174, 77), Read(data, "doorMapRect"));
        Assert.Greater((float)Read(data, "escapeSpeed"), (float)Read(data, "walkSpeed"));
        foreach (var name in new[] { "RivalWalkV1", "RivalProneCrawlRiseV1", "RivalTrayThrowV2" })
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
        Assert.AreSame(UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Backgrounds/verification_restored.png"),
            ((SpriteRenderer)Read(work, "map")).sprite.texture, "공용 배경 원본은 교체하지 않는다.");
        Assert.IsTrue(((SpriteRenderer)Read(work, "restoredCountertop")).enabled);
        Assert.IsTrue(((SpriteRenderer)Read(work, "movingTray")).enabled); Capture("SeparatedTrayAtRest");
        Deposit(2); yield return new WaitForSeconds(.2f); Assert.IsFalse((bool)Read(work, "IsPerforming"));
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        Assert.IsTrue((bool)Call(inventory, "TryAddItem", FoodItem.CookedPatty));
        Deposit(1); yield return Until(() => (bool)Read(work, "IsPerforming"));
        yield return Until(() => Read(work, "phase").ToString() == "OpeningDoor" && (float)Read(work, "doorOpen") > .1f);
        Assert.IsTrue(((SpriteRenderer)Read(work, "actor")).enabled, "문이 열리는 동안부터 엎드린 모습이 표시된다.");
        Assert.IsTrue(((SpriteRenderer)Read(work, "actor")).sprite.name.StartsWith("Crawl"));
        Capture("DoorOpening");
        Assert.IsFalse((bool)Read(work, "HasOverturned"));
        Assert.AreEqual(3, Read(Stock, "Count"));
        yield return Until(() => Read(work, "phase").ToString() == "Crawling" && (float)Read(work, "age") >= .45f, 2);
        Assert.IsTrue(((SpriteRenderer)Read(work, "actor")).enabled);
        var emerging = (SpriteRenderer)Read(work, "actor");
        Assert.AreEqual(((Vector3)Read(work, "stop")).y, emerging.transform.position.y, .001f);
        Assert.AreEqual((float)Read(work, "height") / 3.95f, emerging.transform.localScale.x, .001f);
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
        yield return Until(() => (bool)Read(work, "trayHeld") && (int)Read(work, "carryFrame") == 2, 8);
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
        yield return Until(() => (int)Read(work, "carryFrame") == 4);
        Assert.IsFalse((bool)Read(work, "HasOverturned")); AssertGripAndPattyPose(work); Capture("TiltingWithNinePatties");
        flow.SetPaused(true); Vector3 heldPosition = pose.position; Quaternion heldRotation = pose.rotation;
        yield return new WaitForSecondsRealtime(.2f);
        Assert.AreEqual(heldPosition, pose.position); Assert.AreEqual(heldRotation, pose.rotation); Assert.AreEqual(9, Read(Stock, "Count"));
        flow.SetPaused(false);
        yield return Until(() => (bool)Read(work, "HasOverturned"), 8);
        Assert.AreEqual(0, Read(Stock, "Count")); Assert.IsFalse((bool)Read(work, "trayHeld")); Assert.IsTrue((bool)Read(work, "trayInFlight"));
        AssertDetachedAtTrayPositions(work, 9);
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
        yield return Until(() => Read(work, "phase").ToString() == "Escaping" && (float)Read(work, "age") > .04f);
        Assert.IsTrue(actor.sprite.name.StartsWith("Escape")); Assert.IsTrue(actor.flipX); Capture("Escaping");
        float escapeStartX = actor.transform.position.x, escapeStartTime = Time.time;
        yield return new WaitForSeconds(.1f);
        Assert.AreEqual((float)Read(settings, "escapeSpeed"), (escapeStartX - actor.transform.position.x) / (Time.time - escapeStartTime), .25f);
        yield return Until(() => !(bool)Read(work, "IsPerforming"), 8);
        Assert.Less(Camera.main.WorldToViewportPoint(new Vector3(actor.bounds.max.x, actor.bounds.center.y, 0)).x, 0,
            "왼쪽 화면에서 몸 전체가 벗어난 뒤에만 직원을 숨긴다.");
        Assert.IsFalse(actor.enabled); Assert.AreEqual(0f, Read(work, "doorOpen"));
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
        yield return new EnterPlayMode(); yield return ProneEntranceJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator ProneEntranceJourney()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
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
        yield return Until(() => Read(work, "phase").ToString() == "Rising");
        Vector3 planted = actor.transform.position;
        for (int i = 0; i < 4; i++)
        {
            string pose = "Rise" + i;
            yield return Until(() => actor.sprite.name == pose, 2);
            Assert.AreEqual(planted, actor.transform.position); Assert.AreEqual(scale, actor.transform.localScale);
            Assert.AreEqual(Quaternion.identity, actor.transform.rotation);
            Assert.AreEqual(ground, actor.transform.position.y, .001f);
            Assert.AreEqual(3, Read(Stock, "Count")); Capture(pose);
        }
        yield return Until(() => Read(work, "phase").ToString() == "Approaching");
        Assert.IsTrue(actor.sprite.name.StartsWith("Walk")); Assert.AreEqual(ground, actor.transform.position.y, .001f);
        Assert.IsFalse((bool)Read(work, "HasOverturned"));
    }
    [UnityTest] public IEnumerator EntranceKeepsWholeSpriteAheadOfBackgroundForEveryPose()
    {
        yield return new EnterPlayMode(); yield return EntranceOrderJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator EntranceOrderJourney()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance; Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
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
        for (int i = 0; i < 4; i++) { Assert.IsTrue(poses.Contains("Crawl" + i)); Assert.IsTrue(poses.Contains("Rise" + i)); }
        Assert.IsFalse((bool)Read(work, "HasOverturned")); Assert.AreEqual(3, Read(Stock, "Count"));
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
        yield return new EnterPlayMode(); yield return EscapeAspectJourney(new[] { 4f / 3, 16f / 9, 21f / 9, 32f / 9 }); yield return new ExitPlayMode();
    }
    static IEnumerator EscapeAspectJourney(float[] aspects)
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance;
        foreach (float aspect in aspects)
        {
            Assert.IsTrue(flow.TrySelectStage(4)); yield return Ready("Kitchen"); yield return Until(() => flow.CanAcceptActions);
            Camera.main.aspect = aspect;
            var boundary = GameObject.Find("SideConfider1").GetComponent<Collider2D>(); Assert.IsTrue(boundary.enabled);
            var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); Deposit(3);
            yield return Until(() => Read(work, "phase").ToString() == "Escaping");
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
            var actor = (SpriteRenderer)Read(work, "actor");
            Assert.Less(Camera.main.WorldToViewportPoint(new Vector3(actor.bounds.max.x, actor.bounds.center.y, 0)).x, 0,
                "화면 비율 " + aspect + "에서 몸 전체가 나가야 한다.");
            Assert.IsTrue(boundary.enabled, "플레이어 경계는 변경하지 않는다.");
            Assert.AreEqual(0, Read(Stock, "Count"));
            Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
        }
    }
    [UnityTest] public IEnumerator RecordCompleteDrawerThrowAndLeftExitSequence()
    {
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
        var frames = new System.Text.StringBuilder("frame,phase,pose,stock,held,flight\n"); int tail = 0; bool complete = false;
        try
        {
            Time.captureDeltaTime = 1f / 24; view.targetTexture = target; view.aspect = 16f / 9; Deposit(3);
            for (int i = 0; i < 300; i++)
            {
                yield return null;
                view.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 768, 432), 0, 0); pixels.Apply();
                System.IO.File.WriteAllBytes(path + "/Frame" + i.ToString("D4") + ".jpg", pixels.EncodeToJPG(90));
                frames.AppendLine(i + "," + Read(work, "phase") + "," + Read(work, "carryFrame") + "," + Read(Stock, "Count") + "," + Read(work, "trayHeld") + "," + Read(work, "trayInFlight"));
                complete = (bool)Read(work, "HasOverturned") && !(bool)Read(work, "IsPerforming") && !(bool)Read(work, "trayInFlight");
                if (complete && ++tail >= 12) break;
            }
            Assert.IsTrue(complete); Assert.AreEqual(0, Read(Stock, "Count"));
            System.IO.File.WriteAllText(path + "/Timeline.csv", frames.ToString());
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
