using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class Stage1OpeningTests
{
    [SetUp] public void PrepareSavedProfile()
    {
        TutorialTestActions.BeginSavedProfile(nameof(Stage1OpeningTests), 3);
        var store = new PlayerProgressStore();
        store.Save(0, 3, new System.Collections.Generic.Dictionary<string, int>(), playerName: "하늘");
    }
    [TearDown] public void RestoreSavedProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage1OpeningTests));
    static Type OpeningType => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CookAndRun.Opening.Stage1Opening")).First(t => t != null);
    static T Field<T>(object value, string name) => (T)value.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(value);

    [Test]
    public void AllSixOpeningBannersUseTheSameBlankFrameSizeAndBoldGameFont()
    {
        var root = new GameObject("OpeningBannerTest", typeof(RectTransform)).GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(1920, 1080);
        try
        {
            var titles = new[] { "새로운 출발", "밀린 월세 해결하기", "특별한 주문", "다가오는 그림자", "그림자의 정체", "정면 승부" };
            var artwork = Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork").stageInfoPanel;
            for (int stage = 0; stage < titles.Length; stage++)
            {
                var banner = StageOpeningBanner.Create(root, stage);
                var rect = (RectTransform)banner.transform;
                Assert.AreEqual(new Vector2(570, 142.5f), rect.sizeDelta);
                Assert.AreEqual(new Vector2(0, -56), rect.anchoredPosition);
                Assert.AreSame(artwork.texture, banner.GetComponent<RawImage>().texture);
                Assert.AreEqual($"STAGE {stage}", rect.Find("StageBannerNumber").GetComponent<Text>().text);
                Assert.AreEqual(titles[stage], rect.Find("StageBannerTitle").GetComponent<Text>().text);
                foreach (var text in rect.GetComponentsInChildren<Text>())
                {
                    Assert.AreSame(DeliveryReadableStyle.GameFont, text.font);
                    Assert.AreEqual(FontStyle.Bold, text.fontStyle);
                    Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width);
                }
            }
        }
        finally { Object.DestroyImmediate(root.gameObject); }
    }

    [Test]
    public void ArtHasTwelveFootAlignedFramesAndIndividualPropsWithTutorialFont()
    {
        var settings = Resources.Load<ScriptableObject>("Stage1OpeningSettings");
        Assert.IsNotNull(settings);
        var frames = Field<Sprite[]>(settings, "characterFrames"); Assert.AreEqual(12, frames.Length);
        Assert.IsTrue(frames.All(s => s != null && s.rect.width == 362 && s.rect.height == 362));
        float[] bottoms = {27,27,27,27,55,55,55,55,64,64,64,64};
        for (int i = 0; i < frames.Length; i++) Assert.AreEqual(bottoms[i], frames[i].pivot.y, .01f);
        Assert.AreSame(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Tutorial/Opening/SpeechBubble.png"), Field<Texture2D>(settings, "tutorialBubble"));
        Assert.AreSame(DeliveryReadableStyle.GameFont, Field<Font>(settings, "dialogueFont"));
        Assert.IsFalse(System.IO.File.Exists("Assets/Sprites/stage1/Ani/RentChef.png"));
        StringAssert.Contains("월세 고지서를 든 햄버거 캐릭터".Normalize(),AssetDatabase.GetAssetPath(frames[0]).Normalize());
        foreach (string path in new[] { AssetDatabase.GetAssetPath(frames[0]), "Assets/Sprites/stage1/Ani/RentProps.png" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            Assert.IsFalse(importer.mipmapEnabled);
        }
        var props = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/stage1/Ani/RentProps.png").OfType<Sprite>().ToArray();
        Assert.AreEqual(15, props.Length); Assert.Greater(props.Select(s => s.rect.size).Distinct().Count(), 10);
        float total=Field<float>(settings,"openingHoldSeconds")+Field<float[]>(settings,"frameSeconds").Sum()+Field<float>(settings,"returnCameraSeconds");
        Assert.AreEqual(8,total,.001f);
        Assert.AreEqual(2.4f, Field<float[]>(settings, "frameSeconds").Take(8).Sum(), .001f);
        Assert.AreEqual(1f, Field<float>(settings, "afterSighHoldSeconds"), .001f);
        Assert.AreEqual(2.4f,Field<float>(settings,"stampSeconds"),.001f);
        Assert.AreEqual(.97f,Field<float>(settings,"characterScale"),.001f);
        Assert.AreEqual(1f,Field<float>(settings,"stampWaitSeconds")+Field<float>(settings,"stampDescentSeconds"),.001f);
        CollectionAssert.AreEqual(new[]{"Sigh2","Sigh1","Sigh0"},Field<Sprite[]>(settings,"sighFrames").Select(s=>s.name).ToArray());
        foreach(var name in new[]{"invoice","overdueInvoice","stampTool","stampImpact"})Assert.IsNotNull(Field<Sprite>(settings,name));
    }

    [UnityTest]
    public IEnumerator DirectStageOneStartKeepsTitleWhenSkipped()
    {
        yield return new EnterPlayMode();
        yield return DirectOpeningJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator DirectOpeningJourney()
    {
        Application.runInBackground = true;
        var loading = SceneManager.LoadSceneAsync("Stage1_Start");
        while (!loading.isDone) yield return null;
        yield return Until(() => GameObject.Find("RentChef") != null);
        var flow = GameFlowController.Instance;
        Assert.IsTrue(flow.IsStage1OpeningPending, "준비 씬 직접 실행도 연출을 예약한다.");
        Assert.IsFalse(flow.CanAcceptActions);
        Assert.AreEqual(0, Stage1Run.Instance.Batch.OrderIds.Length);
        ((Component)Object.FindFirstObjectByType(OpeningType)).SendMessage("Skip");
        yield return Until(() => GameObject.Find("Stage1Banner") != null);
        Assert.IsFalse(flow.CanAcceptActions);
        Assert.AreEqual("Stage1OpeningCanvas", Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Single(c => c.enabled && c.gameObject.activeInHierarchy).name);
        Assert.AreEqual(180, flow.Session.RemainingSeconds, .01f);
        yield return Until(() => !flow.IsStage1OpeningPending);
        yield return null;
        Assert.IsTrue(flow.CanAcceptActions);
        Assert.AreEqual(3, Stage1Run.Instance.Batch.OrderIds.Length);
        Assert.IsFalse(Stage1Run.Instance.hud.ordersPanel.activeSelf);
        Assert.IsTrue(Stage1Run.Instance.hud.GetComponent<Canvas>().enabled);
    }

    [UnityTest]
    public IEnumerator SelectionOneShowsOnlyTitleForThreeSecondsAndStartsExactlyOneBatch()
    {
        yield return new EnterPlayMode();
        yield return OpeningJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator OpeningJourney()
    {
        Application.runInBackground = true;
        var selectionLoad = SceneManager.LoadSceneAsync("Stage_Select");
        Assert.IsNotNull(selectionLoad);
        while (!selectionLoad.isDone) yield return null;
        yield return null;
        var flow = GameFlowController.EnsureExists();
        Assert.IsNotNull(flow);
        var stageButton = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(b => b.name == "Stage1Button");
        stageButton.onClick.Invoke();
        Assert.IsTrue(flow.IsStage1OpeningPending);
        Assert.IsFalse(flow.TrySelectStage(1), "버튼 연타로 연출을 중복 예약하지 않는다.");
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen"&&GameObject.Find("RentChef")!=null);
        var preparation=Object.FindFirstObjectByType(OpeningType);
        if(GameplayLoadingBridge.IsTransitionActive||GameplayLoadingBridge.IsSceneLoading)
        {
            Assert.IsTrue(Field<CanvasGroup>(preparation,"invoiceGroup").gameObject.activeSelf,"페이드가 걷히기 전에 고지서 첫 컷을 준비한다.");
            Assert.IsFalse(GameObject.Find("RentChef").GetComponent<SpriteRenderer>().enabled,"고지서 전에 인물이 깜빡이지 않는다.");
        }
        var transition=GameObject.Find("SceneTransition").GetComponentsInChildren<CanvasGroup>().Single();
        yield return Until(() => transition.alpha < 1);
        double paperAt=Time.realtimeSinceStartupAsDouble;
        yield return Until(() => SceneManager.GetActiveScene().name == "Kitchen" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return Until(() => Object.FindFirstObjectByType(OpeningType) != null && GameObject.Find("RentChef") != null && Stage1Run.Instance!=null && Stage1Run.Instance.Batch!=null);
        var run = Stage1Run.Instance;
        var player = GameObject.Find("Player");
        Vector3 position = player.transform.position, scale = player.transform.lossyScale;
        float remaining = (float)flow.Session.RemainingSeconds;
        Assert.AreEqual(180, remaining, .01f);
        Assert.AreEqual(0, run.Batch.OrderIds.Length, "오프닝 전에 주문을 중복 생성하지 않는다.");
        Assert.IsFalse(flow.CanAcceptActions); Assert.IsTrue(GameplayLoadingBridge.IsLoading);
        Assert.IsFalse(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsFalse(player.GetComponents<Behaviour>().Single(b => b.GetType().Name == "PlayerMovement").enabled);
        Assert.IsFalse(GameplayLoadingBridge.CanUseOwnedOverlay(run.AttemptToken));
        Assert.IsFalse(GameplayLoadingBridge.CanAdvanceBackgroundCooking(false));
        Assert.AreEqual(1, Time.timeScale, "연출 잠금은 timeScale을 멈추지 않는다.");
        Assert.IsFalse(run.Travel(run.DeliveryScene));
        Assert.IsFalse(run.hud.GetComponent<Canvas>().enabled);
        Assert.IsNull(GameObject.Find("KitchenOpening"), "튜토리얼 오프닝과 겹치지 않는다.");
        yield return Until(()=>GameObject.Find("RentInvoice")!=null);
        var invoice=GameObject.Find("RentInvoice").GetComponent<Image>();
        var settings=Resources.Load<ScriptableObject>("Stage1OpeningSettings");
        Assert.AreSame(Field<Sprite>(settings,"invoice"),invoice.sprite);
        Assert.IsFalse(GameObject.Find("RentChef").GetComponent<SpriteRenderer>().enabled);
        yield return Until(()=>invoice.sprite==Field<Sprite>(settings,"overdueInvoice"));
        Assert.That(Time.realtimeSinceStartupAsDouble-paperAt,Is.InRange(.85,1.2),"종이 표시 후 약 1초에 도장이 찍혀야 한다.");
        Assert.IsTrue(GameObject.Find("RentStampTool").activeInHierarchy);
        Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01f);
        yield return Until(()=>!invoice.transform.parent.gameObject.activeSelf);
        Assert.IsTrue(GameObject.Find("RentChef").GetComponent<SpriteRenderer>().enabled);
        yield return Until(()=>GameObject.Find("Dialogue")!=null);
        StagePortraitAssertions.Shows("Dialogue","하늘","01_rent_worry");
        Vector3 closePosition=Camera.main.transform.position;float closeSize=Camera.main.orthographicSize;
        yield return new WaitForSecondsRealtime(2);
        Assert.That(Vector3.Distance(closePosition,Camera.main.transform.position),Is.LessThan(.001f),"걱정 대사 중에는 튜토리얼처럼 인물 구도를 고정한다.");
        Assert.AreEqual(closeSize,Camera.main.orthographicSize,.001f);
        var chef = GameObject.Find("RentChef").GetComponent<SpriteRenderer>();
        var breath = GameObject.Find("OpeningEffect").GetComponent<SpriteRenderer>();
        var crouched = Field<Sprite[]>(settings, "characterFrames")[6];
        yield return Until(() => chef.sprite == crouched && !breath.enabled);
        double crouchedAt = Time.realtimeSinceStartupAsDouble;
        yield return Until(() => chef.sprite != crouched);
        Assert.That(Time.realtimeSinceStartupAsDouble - crouchedAt, Is.InRange(.9, 1.15));
        yield return Until(() => GameObject.Find("Stage1Banner") != null);
        var banner = GameObject.Find("Stage1Banner").GetComponent<RawImage>();
        var group = banner.GetComponent<CanvasGroup>();
        Assert.AreEqual(1, group.alpha);
        Assert.AreEqual(new Vector2(.5f,1),banner.rectTransform.anchorMin);
        Assert.AreEqual(new Vector2(.5f,1),banner.rectTransform.pivot);
        Assert.AreEqual(new Vector2(570, 142.5f),banner.rectTransform.sizeDelta);
        Assert.AreEqual(new Vector2(0,-56),banner.rectTransform.anchoredPosition);
        Assert.AreEqual("Stage1OpeningCanvas", Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Single(c => c.enabled && c.gameObject.activeInHierarchy).name);
        Assert.IsTrue(player.GetComponent<SpriteRenderer>().enabled);
        Assert.IsFalse(GameObject.Find("RentChef").GetComponent<SpriteRenderer>().enabled);
        Assert.AreEqual(remaining, flow.Session.RemainingSeconds, .01f);
        double bannerAt = Time.realtimeSinceStartupAsDouble;
        bool faded = false;
        float previousAlpha = 1;
        while (banner != null && banner.gameObject.activeInHierarchy)
        {
            Assert.LessOrEqual(group.alpha, previousAlpha + .001f);
            Assert.IsFalse(flow.CanAcceptActions);
            faded |= group.alpha > 0 && group.alpha < .98f;
            previousAlpha = group.alpha;
            Assert.AreEqual(remaining, flow.Session.RemainingSeconds, .01f);
            Assert.AreEqual(1, Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Count(c => c.enabled && c.gameObject.activeInHierarchy));
            yield return null;
        }
        Assert.IsTrue(faded, "팻말이 사라지기 전에 중간 투명도를 거친다.");
        yield return Until(() => !flow.IsStage1OpeningPending);
        Assert.That(Time.realtimeSinceStartupAsDouble - bannerAt, Is.InRange(2.9, 3.3));
        Assert.IsTrue(flow.CanAcceptActions);
        Assert.AreEqual(3, run.Batch.OrderIds.Length); Assert.AreEqual(1, run.Batch.BatchNumber);
        Assert.IsFalse(flow.CompleteStage1Opening(run.AttemptToken));
        Assert.AreEqual(position, player.transform.position); Assert.AreEqual(scale, player.transform.lossyScale);
        Assert.IsTrue(player.GetComponent<SpriteRenderer>().enabled);
        Assert.IsTrue(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsTrue(player.GetComponents<Behaviour>().Single(b => b.GetType().Name == "PlayerMovement").enabled);
        Assert.IsTrue(Camera.main.GetComponents<Behaviour>().Single(b => b.GetType().Name == "CinemachineBrain").enabled);
        yield return null;
        Assert.IsTrue(run.hud.GetComponent<Canvas>().enabled);
        Assert.AreEqual("중앙 타이머",run.hud.TimerRect.name);
        Assert.IsTrue(run.hud.TimerRect.gameObject.activeSelf);
        Assert.AreEqual(new Vector2(0,1),((RectTransform)run.hud.orders.transform).anchorMin);
        Assert.IsFalse(run.hud.ordersPanel.activeSelf, "요청사항은 버튼으로 직접 연다.");
        run.hud.OpenOrders();yield return null;
        Assert.GreaterOrEqual(((RectTransform)run.hud.ordersPanel.transform).rect.width, SchoolOrderBoard.PanelWidth);
        Assert.AreEqual(3,run.hud.ordersPanel.transform.Find("Orders").GetComponentsInChildren<Button>().Length);
        var hudRoot = (RectTransform)run.hud.transform;
        var inventory = (RectTransform)GameObject.Find("CookInven").transform;
        var travel = DeliveryUiLayout.Bounds((RectTransform)run.hud.travel.transform, hudRoot);
        var inventoryBounds = DeliveryUiLayout.Bounds(inventory, hudRoot);
        Assert.Greater(travel.xMin, inventoryBounds.xMax);
        Assert.That(travel.center.y, Is.InRange(inventoryBounds.yMin, inventoryBounds.yMax));
        Assert.AreEqual(run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]).destinationId+"호 · 주문 음식",run.hud.ordersPanel.transform.Find("OrderViewport/Details/Destination").GetComponent<Text>().text);
        run.hud.ordersPanel.transform.Find("Orders/Order1").GetComponent<Button>().onClick.Invoke();yield return null;
        Assert.AreEqual(run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[1]).destinationId+"호 · 주문 음식",run.hud.ordersPanel.transform.Find("OrderViewport/Details/Destination").GetComponent<Text>().text);
        run.hud.CloseOrders();
        yield return new WaitForSecondsRealtime(.15f);
        Assert.Less(flow.Session.RemainingSeconds, remaining);
        // 같은 회차의 주방 왕복에서는 반복 재생/주문 재생성을 하지 않는다.
        string[] ids = run.Batch.OrderIds.ToArray();
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
        yield return Until(() => !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsFalse(flow.IsStage1OpeningPending); Assert.IsNull(Object.FindFirstObjectByType(OpeningType));
        CollectionAssert.AreEqual(ids, run.Batch.OrderIds);
        // 선택 화면 1번을 다시 누른 새 진입에서는 재생되며 취소해도 잠금/플레이어가 복구된다.
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && !flow.IsSwitchingScene);
        Assert.IsTrue(flow.TrySelectStage(2));
        yield return Until(() => SceneManager.GetActiveScene().name == "Kitchen" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && GameObject.Find("WakeChef") != null);
        Assert.IsFalse(flow.IsStage1OpeningPending); Assert.IsNull(Object.FindFirstObjectByType(OpeningType));
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && !flow.IsSwitchingScene);
        Assert.IsTrue(flow.TrySelectStage(1));
        yield return Until(() => SceneManager.GetActiveScene().name == "Kitchen" && !flow.IsSwitchingScene && GameObject.Find("RentChef") != null);
        var opening = (Behaviour)Object.FindFirstObjectByType(OpeningType);
        opening.enabled = false;
        yield return null;
        Assert.IsFalse(flow.IsStage1OpeningPending); Assert.IsTrue(flow.CanAcceptActions);
        Assert.IsTrue(GameObject.Find("Player").GetComponent<SpriteRenderer>().enabled);
        Assert.AreEqual(1, Stage1Run.Instance.Batch.BatchNumber);
    }
    static IEnumerator Until(Func<bool> condition)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 35;
        while (!condition()) { Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, "오프닝 검증 대기 시간 초과"); yield return null; }
    }
    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }
}
