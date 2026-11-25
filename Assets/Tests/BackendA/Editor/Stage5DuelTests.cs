using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;
using Flow = CookAndRun.Progression.GameFlowController;

public sealed class Stage5DuelTests
{
    [TearDown]
    public void RestoreProfile()
    {
        if (TestContext.CurrentContext.Test.Name == nameof(Stage5KeepsKitchenAndDeliveryInOneAttempt))
            TutorialTestActions.EndSavedProfile("Stage5DuelTests");
        if (TestContext.CurrentContext.Test.Name == nameof(StageFiveKeepsPurchasedMachinesThroughAssemblyAndRetry))
            TutorialTestActions.EndSavedProfile("Stage5Machines");
        if (TestContext.CurrentContext.Test.Name == nameof(DirectKitchenAndSelectionStartUseTheSameSavedDuel))
            TutorialTestActions.EndSavedProfile("Stage5Direct");
    }
    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }
    [Test]
    public void BothSavedScenesAlreadyContainTheDuelKitchen()
    {
        foreach (string file in new[] { "ProtagonistRunV3", "RivalRunV3" })
        {
            var texture = Resources.Load<Texture2D>("Stage5/" + file);
            Assert.AreEqual(1536, texture.width, "기존 3열 원본 폭을 보존한다.");
            Assert.AreEqual(1024, texture.height);
        }
        foreach (string name in new[] { "Stage5_Start", "Stage5_Kitchen" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            var renderers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>(true)).ToArray();
            Assert.AreEqual("DuelKitchenLeft", renderers.First(r => r.name == "Kitchen").sprite.name);
            Assert.AreEqual("DuelKitchenRight", renderers.First(r => r.name == "Boss Kitchen").sprite.name);
            Assert.IsTrue(renderers.Any(r => r.name == "Stage5 Editor Player" && r.enabled));
            Assert.IsTrue(renderers.Any(r => r.name == "Boss Chef"));
            Assert.AreEqual("ProtagonistKitchenIdleWalk", renderers.First(r => r.name == "Stage5 Editor Player").sprite.texture.name);
            Assert.AreEqual("RivalKitchenIdleWalk", renderers.First(r => r.name == "Boss Chef").sprite.texture.name);
            Assert.IsFalse(renderers.First(r => r.name == "Player").enabled, "편집 상태에 기본 코스튬이 겹치지 않는다.");
            var left = renderers.First(r => r.name == "Kitchen").bounds;
            var right = renderers.First(r => r.name == "Boss Kitchen").bounds;
            var colliders = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BoxCollider2D>()).ToArray();
            Assert.Greater(colliders.First(c => c.name == "Ground").bounds.max.x, right.max.x, "저장된 오른쪽 주방에도 바닥 존재");
            Assert.Greater(colliders.First(c => c.name == "SideConfider2").bounds.min.x, right.max.x, "끝 벽은 사장 주방 바깥에 존재");
            Assert.AreEqual(left.min.y + left.size.y * (132f / 682f) + .02f,
                renderers.First(r => r.name == "Stage5 Editor Player").transform.position.y, .001f, "발 기준은 맵 바닥 윗면과 일치한다.");
            Assert.IsFalse(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                .Any(t => t.text.Contains("준비되지") || t.text.Contains("준비 중")));
            Assert.IsTrue(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true))
                .Any(c => c != null && c.GetType().Name == "Stage5Entry"));
            Capture("Saved" + name);
        }
    }
    [UnityTest]
    public IEnumerator DirectKitchenAndSelectionStartUseTheSameSavedDuel()
    {
        TutorialTestActions.BeginSavedProfile("Stage5Direct", 63);
        EditorSceneManager.OpenScene("Assets/Scenes/MainPlay.unity");
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return SceneManager.LoadSceneAsync("MainPlay");
        yield return SceneManager.LoadSceneAsync("Stage5_Kitchen");
        yield return Until(() => Flow.Instance.Stage5Mode && Flow.Instance.CanAcceptActions && Stage1Run.Instance?.Batch != null);
        Assert.AreEqual(5, Flow.Instance.Session.ChapterNumber);
        Assert.IsNotNull(GameObject.Find("Boss Chef")); Capture("DirectKitchen");
        Assert.IsTrue(Flow.Instance.ReturnToStageSelection());
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return TutorialTestActions.AcceptStageIntroduction();
        Assert.IsTrue(Flow.Instance.TrySelectStage(5));
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Kitchen" && Flow.Instance.Stage5Mode && Flow.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        Assert.AreEqual(0, Flow.Instance.Session.LoadingDepth, "전환/주방 소개 토큰을 각각 해제한다.");
        Assert.IsNotNull(Stage1Run.Instance.Batch); Capture("SelectedStart");
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator StageFiveKeepsPurchasedMachinesThroughAssemblyAndRetry()
    {
        TutorialTestActions.BeginSavedProfile("Stage5Machines",63);
        new PlayerProgressStore().Save(1234,63,new System.Collections.Generic.Dictionary<string,int> {
            {ProgressionSettings.AutoPattyMachineId,1},{ProgressionSettings.AutoFryMachineId,1},
            {ProgressionSettings.SpatulaId,1},{ProgressionSettings.FryerSpeedMachineId,1} });
        EditorSceneManager.OpenScene("Assets/Scenes/MainPlay.unity");
        yield return new EnterPlayMode();
        yield return PurchasedMachinesJourney();
        yield return new ExitPlayMode();
    }
    // Play 모드 도메인 재로드 뒤에 캡처 로컬을 생성한다. 진입 전에 만든 클로저는 Unity가 복원하지 않는다.
    static IEnumerator PurchasedMachinesJourney()
    {
        Application.runInBackground=true;
        yield return SceneManager.LoadSceneAsync("MainPlay");yield return null;
        Flow.EnsureExists();
        yield return SceneManager.LoadSceneAsync("Stage5_Start");
        yield return Until(()=>Flow.Instance!=null && Flow.Instance.Stage5Mode && Flow.Instance.CanAcceptActions && Stage1Run.Instance?.Batch!=null);
        yield return null;yield return null;
        var flow=Flow.Instance;var run=Stage1Run.Instance;
        Assert.IsNotNull(flow);Assert.IsNotNull(run);
        var machine=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c=>c!=null && c.GetType().Name=="AutomaticPattyCooker");
        Assert.IsNotNull(machine,"구매한 자동 패티 기계가 5번 주방에 연결된다.");
        var elapsed=machine.GetType().GetProperty("ElapsedSeconds");Assert.IsNotNull(elapsed);
        yield return Until(()=>(double)elapsed.GetValue(machine)>.1);
        Assert.AreEqual(7d,machine.GetType().GetProperty("CookSeconds").GetValue(machine),"5번에도 구매한 뒤집개 조리 가속 적용");
        flow.SetPaused(true);double held=(double)elapsed.GetValue(machine);
        yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(held,elapsed.GetValue(machine));flow.SetPaused(false);
        Assert.IsTrue(run.Travel("Making_Burger"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Making_Burger" && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        var assembly = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .First(component => component.GetType().Name == "BurgerAssemblyController");
        var hud = run.hud;
        yield return Until(()=>hud.GetComponent<Canvas>().enabled && hud.orders.isActiveAndEnabled && hud.orders.interactable);
        yield return null;yield return null;
        Assert.IsFalse(hud.ordersPanel.activeSelf,"조립 진입 시 왼쪽 위 요청 버튼만 보인다.");
        var toolbar=(RectTransform)GameObject.Find("BurgerDraftControls").transform;
        var hudRoot=(RectTransform)hud.transform;
        var closedTools=DeliveryUiLayout.Bounds(toolbar,hudRoot);
        hud.orders.onClick.Invoke();
        yield return null;
        for (int i = 0; i < run.Batch.OrderIds.Length; i++)
        {
            var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
            hud.ordersPanel.transform.Find("Orders/Order" + i).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            yield return null;
            OrderPanelReadabilityTests.Check(hud, assembly, order);
            var card=(RectTransform)hud.ordersPanel.transform;
            var bounds=DeliveryUiLayout.Bounds(card,hudRoot);
            Assert.Less(bounds.xMax,DeliveryUiLayout.Bounds(toolbar,hudRoot).xMin,"조립 도구는 주문서 오른쪽에 남는다.");
            Assert.Less(hudRoot.rect.yMax-bounds.yMax,24,"주문서는 왼쪽 위에서 펼친다.");
            var scroll=card.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            Assert.LessOrEqual(scroll.content.rect.height,scroll.viewport.rect.height+1,"결제 문장과 마지막 재료까지 바로 보인다.");
            Assert.AreEqual("조립 순서 무관",scroll.content.Find("BasicConvention").GetComponent<UnityEngine.UI.Text>().text);
            if(!order.awkwardKorean)
            {
                Assert.AreEqual(order.requestText.Replace('\n',' '),scroll.content.Find("SpecialRequest").GetComponent<UnityEngine.UI.Text>().text);
                foreach(var food in scroll.content.Cast<Transform>().Where(t=>t.name.StartsWith("Food_")))
                {
                    var name=food.Find("Name").GetComponent<UnityEngine.UI.Text>();
                    Assert.LessOrEqual(name.preferredHeight,name.rectTransform.rect.height+1,name.text);
                }
            }
        }
        hud.ordersClose.onClick.Invoke();
        yield return null;yield return null;
        Assert.IsFalse(hud.ordersPanel.activeSelf);
        Assert.AreEqual(closedTools.xMin,DeliveryUiLayout.Bounds(toolbar,hudRoot).xMin,2,"닫으면 원래 도구 위치로 복원한다.");
        Assert.IsTrue(machine!=null);
        var config=machine.GetType().GetField("config",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(machine) as UnityEngine.Object;
        Assert.IsTrue(config!=null,"5번 배치 복제가 삭제되어도 영속 조리 설정은 유효하다.");
        double at=(double)elapsed.GetValue(machine);
        yield return Until(()=>(double)elapsed.GetValue(machine)>at+.1 || (double)elapsed.GetValue(machine)<at);
        Assert.IsTrue(run.Travel("Kitchen"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage5_Kitchen" && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        Assert.AreEqual(1,flow.Session.GetPurchaseLevel(ProgressionSettings.AutoPattyMachineId));
        Assert.AreEqual(1,flow.Session.GetPurchaseLevel(ProgressionSettings.AutoFryMachineId));
        // 종료 전환은 A의 다음 실제 틱에서 발생시켜 ChapterEnded 발행까지 검사한다.
        flow.Session.AdvanceTime(System.Math.Max(0,flow.Session.RivalCookingSeconds + flow.Session.RivalDeliverySeconds - flow.Session.ElapsedSeconds - .1));yield return Until(()=>run.Ended);
        run.Retry();yield return Until(()=>flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(flow.Stage5Mode);Assert.AreEqual(1234,flow.Session.Wallet);
        Assert.AreEqual(1,flow.Session.GetPurchaseLevel(ProgressionSettings.AutoPattyMachineId));
        Assert.AreEqual(1,flow.Session.GetPurchaseLevel(ProgressionSettings.AutoFryMachineId));
    }

    [Test]
    public void RivalUsesOnlyActiveBusinessTimeAndResetsOnRetry()
    {
        var session = new GameSession();
        Assert.IsFalse(session.PrepareSelectedChapter(6));
        Assert.IsTrue(session.PrepareSelectedChapter(5)); Assert.IsTrue(session.StartChapter());
        session.AdvanceTime(45); Assert.AreEqual(.25, session.RivalProgress01, .00001);
        session.SetPaused(true); session.AdvanceTime(30); Assert.AreEqual(.25, session.RivalProgress01, .00001);
        session.SetPaused(false); session.BeginLoading(); session.BeginLoading();
        session.AdvanceTime(30); session.EndLoading(); session.AdvanceTime(30);
        Assert.AreEqual(.25, session.RivalProgress01, .00001);
        session.EndLoading(); session.AdvanceTime(45); Assert.AreEqual(.5, session.RivalProgress01, .00001);
        Assert.IsFalse(session.PrepareSelectedChapter(1));
        session.AdvanceTime(200); Assert.AreEqual(1, session.RivalProgress01);
        session.AdvanceTime(200); Assert.AreEqual(1, session.RivalProgress01);
        int token = session.RunId; Assert.IsTrue(session.RetryChapter());
        Assert.AreNotEqual(token, session.RunId); Assert.AreEqual(0, session.RivalProgress01);
        Assert.AreEqual(5, session.ChapterNumber);
    }
    [Test]
    public void RivalTimingIsConfigurableAndFinishingFirstWinsTheDuel()
    {
        var session = new GameSession();
        Assert.IsTrue(session.PrepareSelectedChapter(5));
        Assert.IsFalse(session.ConfigureRivalTiming(double.NaN, 10));
        Assert.IsFalse(session.ConfigureRivalTiming(0, 10));
        Assert.IsTrue(session.ConfigureRivalTiming(10, 20));
        session.StartChapter(); session.AdvanceTime(15);
        Assert.AreEqual(.5, session.RivalProgress01, .00001);
        Assert.IsFalse(session.ConfigureRivalTiming(20, 20));
        session.AdvanceTime(20);
        Assert.AreEqual(1, session.RivalProgress01);
        Assert.AreEqual(SessionState.Result, session.State);
        Assert.IsFalse(session.LastResult.Passed);
        Assert.AreEqual(0, session.CompletedOrders);
    }
    [Test]
    public void OtherChaptersNeverShowRivalAndSelectionPreservesWallet()
    {
        var session = new GameSession(1234);
        Assert.IsTrue(session.PrepareSelectedChapter(5)); Assert.AreEqual(1234, session.Wallet);
        Assert.IsTrue(session.PrepareSelectedChapter(1)); session.StartChapter(); session.AdvanceTime(45);
        Assert.AreEqual(0, session.RivalProgress01);
    }
    [UnityTest]
    public IEnumerator Stage5KeepsKitchenAndDeliveryInOneAttempt()
    {
        TutorialTestActions.BeginSavedProfile("Stage5DuelTests");
        EditorSceneManager.OpenScene("Assets/Scenes/MainPlay.unity");
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float deadline = Time.realtimeSinceStartup + 45;
        while (!condition() && Time.realtimeSinceStartup < deadline)
        {
            GameObject.Find("StudioRulesUnderstood")?.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
        }
        Assert.IsTrue(condition(), $"5번 준비 시간 초과: {SceneManager.GetActiveScene().name}, 상태={Flow.Instance?.Session.State}, 정지={Flow.Instance?.Session.IsPaused}, 로딩={Flow.Instance?.Session.LoadingDepth}, 전환={Flow.Instance?.IsSwitchingScene}/{GameplayLoadingBridge.IsTransitionActive}, 소개={Flow.Instance?.IsStage5OpeningPending}");
    }
    static void Capture(string name, int width = 1280, int height = 720)
    {
        var audit = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t => t != null);
        var camera = Camera.main;
        var presentation = GameObject.Find("Stage5 Duel Kitchen");
        var component = presentation == null ? null : presentation.GetComponents<MonoBehaviour>().FirstOrDefault(c => c.GetType().Name == "Stage5KitchenPresentation");
        var refresh = component?.GetType().GetMethod("RefreshForRender", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        // 캡처 도구가 Overlay Canvas를 카메라 공간으로 바꾸기 전에 출력 비율을 반영한다.
        camera.aspect = (float)width / height; refresh?.Invoke(component, null);
        try { audit.GetMethod("CaptureScene").Invoke(null, new object[] { "Documentation/Stage5Validation/" + name + ".png", width, height }); }
        finally { camera.ResetAspect(); refresh?.Invoke(component, null); }
    }
    static void VerifyGaugeArtwork()
    {
        var component = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c => c.GetType().Name == "Stage5RivalGauge");
        var method = component.GetType().GetMethod("RenderProgress", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var refresh = component.GetType().GetMethod("Refresh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var root = GameObject.Find("사장 진행도");
        Assert.AreEqual("RivalGaugeFrameV2", root.GetComponent<UnityEngine.UI.Image>().sprite.texture.name);
        var fill = root.GetComponentsInChildren<UnityEngine.UI.Image>().First(i => i.name == "게이지 채움");
        var marker = root.transform.Find("게이지 배경/사장 얼굴").GetComponent<RectTransform>();
        var label = root.GetComponentInChildren<UnityEngine.UI.Text>();
        Assert.AreEqual("RivalGaugeFillV2", fill.sprite.texture.name);
        Assert.AreEqual("RivalGaugeFaceV2", marker.GetComponent<UnityEngine.UI.Image>().sprite.texture.name);
        Assert.IsTrue(root.GetComponentsInChildren<UnityEngine.UI.Graphic>().All(g => !g.raycastTarget));
        Assert.AreEqual(UnityEngine.UI.Image.Type.Filled, fill.type);
        Assert.AreEqual(UnityEngine.UI.Image.FillMethod.Vertical, fill.fillMethod);
        float previousY = -1;
        try
        {
            foreach (float p in new[] { 0f, .58f, 1f })
            {
                method.Invoke(component, new object[] { p });
                Assert.AreEqual(p, fill.fillAmount, .0001f);
                Assert.AreEqual(Mathf.FloorToInt(p * 100) + "%", label.text);
                Assert.GreaterOrEqual(marker.anchoredPosition.y, previousY);
                Assert.GreaterOrEqual(marker.anchoredPosition.y, 0);
                Assert.LessOrEqual(marker.anchoredPosition.y + marker.sizeDelta.y, ((RectTransform)marker.parent).sizeDelta.y + .01f);
                previousY = marker.anchoredPosition.y;
                Capture("RivalGauge" + Mathf.RoundToInt(p * 100));
                if (p == .58f) Capture("RivalGauge58Small", 960, 540);
            }
        }
        finally { refresh.Invoke(component, null); }
    }

    static IEnumerator VerifyRivalCooking()
    {
        var flow = Flow.Instance;
        var routine = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c => c.GetType().Name == "Stage5RivalCooking");
        var type = routine.GetType();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Func<string, float> time = name => (float)type.GetField(name, flags).GetValue(routine);
        var refresh = type.GetMethod("Refresh");
        Action<double> show = seconds => refresh.Invoke(routine, new object[] { seconds, 1000d, false });
        var patties = routine.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name.StartsWith("Rival Patty ")).ToArray();
        var baskets = routine.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name.StartsWith("Rival Fry Basket ")).ToArray();
        var inventory = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c => c.GetType().Name == "KitchenPattyInventory");
        var inventoryCount = inventory.GetType().GetProperty("Count");
        int count = (int)inventoryCount.GetValue(inventory), completed = flow.Session.CompletedOrders;
        double progress = flow.Session.RivalProgress01;
        var cameraPosition = Camera.main.transform.position;
        var boss = GameObject.Find("Boss Chef").transform;
        Action<string> capture = name =>
        {
            var panel = Stage1Run.Instance.hud.pausePanel;
            bool visible = panel.activeSelf; panel.SetActive(false);
            try { Capture(name); } finally { panel.SetActive(visible); }
        };
        flow.SetPaused(true);
        try
        {
            Assert.AreEqual(4, patties.Length); Assert.AreEqual(2, baskets.Length);
            var playerBasket = GameObject.Find("FryerSlot1").transform.Find("Basket").GetComponent<SpriteRenderer>().sprite;
            Assert.AreSame(playerBasket.texture, baskets[0].sprite.texture, "사장도 주인공과 동일한 튀김 원본 시트를 사용한다.");
            Assert.AreEqual(playerBasket.rect.size, baskets[0].sprite.rect.size, "음식 부분을 따로 잘라 얹지 않고 전체 바구니 프레임을 사용한다.");
            show(time("pattyPlacedAt") - .1f); Assert.IsTrue(patties.All(r => !r.enabled));
            show(time("pattyPlacedAt") + .1f); Assert.IsTrue(patties.All(r => r.enabled));
            var raw = patties[0].sprite;
            Camera.main.transform.position = new Vector3(boss.position.x, cameraPosition.y, cameraPosition.z);
            capture("RivalPlacingPatties");
            show(time("pattyCollectedAt") - .1f);
            Assert.IsTrue(patties.All(r => r.enabled && r.sprite != raw), "사장이 재방문할 때 패티가 구워져 있다.");
            var cooked = patties[0].sprite;
            var frozenPosition = boss.position;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.AreEqual(frozenPosition, boss.position); Assert.AreSame(cooked, patties[0].sprite, "일시정지 중 사장/음식 고정");
            capture("RivalCollectingPatties");
            show(time("pattyCollectedAt") + .1f); Assert.IsTrue(patties.All(r => !r.enabled), "그릴 재방문 작업 뒤 패티 회수");
            show(time("friesPlacedAt") - .1f); var emptyBasket = baskets[0].sprite;
            show(time("friesPlacedAt") + .1f); Assert.AreNotSame(emptyBasket, baskets[0].sprite, "빈 바구니에 감자를 넣는다.");
            show(time("friesCollectedAt") - .1f);
            Assert.IsTrue(baskets.All(r => r.enabled && r.sprite.name == "FrenchFry_7"), "튀김 완성 컷까지 표시한 뒤 회수한다.");
            capture("RivalCollectingFries");
            show(time("friesCollectedAt") + .1f); Assert.AreSame(emptyBasket, baskets[0].sprite, "회수 뒤 빈 바구니 복귀");
            show(time("pattyPlacedAt") + time("cycleSeconds") + .1f);
            Assert.IsTrue(patties.All(r => r.enabled && r.sprite == raw), "다음 조리 주기가 반복된다.");
            show(time("pattyPlacedAt") + .1f); var position = boss.position;
            show(time("friesCollectedAt") + .1f); show(time("pattyPlacedAt") + .1f);
            Assert.AreEqual(position, boss.position, "씬 복귀도 같은 영업 경과 시간에서 같은 위치로 복원한다.");
            Assert.AreEqual(count, inventoryCount.GetValue(inventory)); Assert.AreEqual(completed, flow.Session.CompletedOrders);
            Assert.AreEqual(progress, flow.Session.RivalProgress01, "사장 연출은 실제 음식이나 진행도를 변경하지 않는다.");
            refresh.Invoke(routine, new object[] { 150d, 100d, false });
            Assert.IsTrue(patties.All(r => !r.enabled)); Assert.AreSame(emptyBasket, baskets[0].sprite, "배달 단계에는 음식 연출 정리");
        }
        finally
        {
            refresh.Invoke(routine, new object[] { flow.Session.ElapsedSeconds, flow.Session.RivalCookingSeconds, false });
            Camera.main.transform.position = cameraPosition; flow.SetPaused(false);
        }
        yield return null;
    }

    static IEnumerator VisitRivalKitchen(SpriteRenderer costume, SpriteRenderer left, SpriteRenderer right)
    {
        var player = costume.transform.parent;
        var body = player.GetComponent<Rigidbody2D>();
        var movement = player.GetComponents<Behaviour>().First(c => c.GetType().Name == "PlayerMovement");
        var original = player.position;
        float delta = Time.captureDeltaTime;
        movement.enabled = false; Time.captureDeltaTime = 1f / 60;
        try
        {
            var start = new Vector3(left.bounds.max.x - 1, original.y, original.z);
            player.position = start; body.position = start; Physics2D.SyncTransforms(); body.WakeUp();
            float groundY = body.position.y;
            for (int i = 0; i < 240 && body.position.x < right.bounds.center.x; i++)
            { body.linearVelocity = new Vector2(10, body.linearVelocity.y); yield return null; }
            Assert.GreaterOrEqual(body.position.x, right.bounds.center.x, "중앙 경계의 벽에 막히지 않고 사장 주방까지 실제 물리 이동한다.");
            Assert.AreEqual(groundY, body.position.y, .08f, "오른쪽에도 바닥이 이어져 떨어지지 않는다.");
            body.linearVelocity = Vector2.zero;
            for (int i = 0; i < 60; i++) yield return null;
            var screen = GameObject.Find("Rival Monitor Screen").GetComponent<MeshRenderer>().bounds;
            var min = Camera.main.WorldToViewportPoint(screen.min);
            var max = Camera.main.WorldToViewportPoint(screen.max);
            Assert.That(min.x, Is.InRange(0f, 1f)); Assert.That(max.x, Is.InRange(0f, 1f));
            Assert.That(min.y, Is.InRange(0f, 1f)); Assert.That(max.y, Is.InRange(0f, 1f));
            foreach (var station in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                var property = station.GetType().GetProperty("InteractionDistanceSquared");
                if (property != null) Assert.IsTrue(float.IsPositiveInfinity((float)property.GetValue(station)), station.GetType().Name + " 사장 주방에서는 상호작용 금지");
            }
            var fridge = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c => c.GetType().Name == "RefrigeratorStation");
            Assert.IsFalse((bool)fridge.GetType().GetMethod("TryTakeDrink").Invoke(fridge, new object[] { 1 }));
            Capture("RivalKitchenVisit"); Capture("RivalKitchenVisitSmall", 960, 540);
            // 경계 바로 오른쪽도 왼쪽 냉장고의 근접 범위가 침범하지 못한다.
            var seam = new Vector3(left.bounds.max.x + .05f, original.y, original.z);
            player.position = seam; body.position = seam; Physics2D.SyncTransforms(); yield return null;
            Assert.IsFalse((bool)fridge.GetType().GetMethod("TryTakeDrink").Invoke(fridge, new object[] { 1 }));
            for (int i = 0; i < 90 && body.position.x > left.bounds.max.x - 2; i++)
            { body.linearVelocity = new Vector2(-10, body.linearVelocity.y); yield return null; }
            Assert.Less(body.position.x, left.bounds.max.x - 1, "왼쪽 주방으로도 되돌아갈 수 있다.");
        }
        finally
        {
            Time.captureDeltaTime = delta; body.linearVelocity = Vector2.zero;
            player.position = original; body.position = original; Physics2D.SyncTransforms(); movement.enabled = true;
        }
        yield return null;
    }

    static IEnumerator Journey()
    {
        Application.runInBackground = true;
        yield return SceneManager.LoadSceneAsync("MainPlay"); yield return null;
        yield return SceneManager.LoadSceneAsync("Stage5_Start");
        yield return Until(() => GameObject.Find("Stage3TitleCanvas") != null);
        Assert.IsTrue(Flow.Instance.IsStage5OpeningPending);
        Assert.AreEqual(0, Flow.Instance.Session.ElapsedSeconds, .001);
        var titleLabels = GameObject.Find("Stage3TitleCanvas").GetComponentsInChildren<UnityEngine.UI.Text>();
        Assert.IsTrue(titleLabels.Any(t => t.text == "경쟁사와 승부"));
        var leftChef = GameObject.Find("Stage5 Costume").transform;
        var rivalChef = GameObject.Find("Boss Chef").transform;
        Assert.IsTrue(Camera.main.WorldToViewportPoint(leftChef.position).x > 0);
        Assert.IsTrue(Camera.main.WorldToViewportPoint(rivalChef.position).x < 1);
        Capture("OpeningTitle");
        yield return Until(() => GameplayLoadingBridge.IsStage5KitchenScene(SceneManager.GetActiveScene().name) && Flow.Instance.Stage5Mode &&
            Flow.Instance.CanAcceptActions && Flow.Instance.Session.LoadingDepth == 0 && !GameplayLoadingBridge.IsTransitionActive);
        // 로딩 해제 프레임의 deltaTime은 0이므로 실제 첫 Update/LateUpdate 이후 검사한다.
        yield return null; yield return null;
        var flow = Flow.Instance; var session = flow.Session; var run = Stage1Run.Instance;
        Assert.IsNotNull(run); Assert.IsNotNull(run.Batch); Assert.AreEqual(5, session.ChapterNumber);
        Assert.IsNotNull(GameObject.Find("Boss Chef")); Assert.IsNotNull(GameObject.Find("사장 진행도"));
        var left = GameObject.Find("Kitchen").GetComponent<SpriteRenderer>();
        var right = GameObject.Find("Boss Kitchen").GetComponent<SpriteRenderer>();
        Assert.AreEqual(left.bounds.size, right.bounds.size);
        Assert.AreEqual(left.bounds.max.x, right.bounds.min.x, .001f);
        var costume = GameObject.Find("Stage5 Costume").GetComponent<SpriteRenderer>();
        var boss = GameObject.Find("Boss Chef").GetComponent<SpriteRenderer>();
        var whiteMotion = costume.GetComponents<MonoBehaviour>().First(c => c.GetType().Name == "Stage5CostumeMotion");
        var blackMotion = boss.GetComponents<MonoBehaviour>().First(c => c.GetType().Name == "Stage5CostumeMotion");
        Assert.AreEqual((float)whiteMotion.GetType().GetProperty("ReferenceHeight").GetValue(whiteMotion) * 1.15f,
            (float)blackMotion.GetType().GetProperty("ReferenceHeight").GetValue(blackMotion), .001f, "사장 체격 보정도 정지/달리기에서 같은 발 기준과 배율을 유지한다.");
        Assert.AreEqual(6, blackMotion.GetType().GetProperty("RunFrameCount").GetValue(blackMotion));
        Assert.Greater(boss.transform.position.x, left.bounds.max.x);
        var cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(c => c.targetTexture != null).ToArray();
        Assert.AreEqual(4, cameras.Length, "두 기본 촬영과 두 중계 촬영으로 모니터 속 모니터도 표시한다.");
        Assert.IsTrue(cameras.All(c => c.targetTexture.IsCreated() && (c.cullingMask & (1 << 31)) == 0));
        Assert.IsNotNull(run.PrepareDeparture, "공통 포장 출발 연결");
        Assert.AreEqual("Stage5_Kitchen", flow.KitchenSceneName);
        Assert.IsFalse(run.IsTutorial);
        Assert.IsFalse(run.hud.clear.gameObject.activeInHierarchy, "기존 브랜치의 공통 정산 UI를 유지한다.");
        var inventoryCanvas = GameObject.Find("InventoryHUD").GetComponent<Canvas>();
        Assert.IsTrue(inventoryCanvas.enabled, "제목 이후 기존 보관함 표시 복구");
        Capture("Kitchen"); Capture("KitchenSmall", 960, 540);
        VerifyGaugeArtwork();
        yield return VerifyRivalCooking();
        yield return VisitRivalKitchen(costume, left, right);
        run.hud.OpenOrders(); yield return null;
        var corners = new Vector3[4];
        ((RectTransform)run.hud.ordersPanel.transform).GetWorldCorners(corners);
        var orderRect = new Rect(corners[0], corners[2] - corners[0]);
        GameObject.Find("사장 진행도").GetComponent<RectTransform>().GetWorldCorners(corners);
        Assert.IsFalse(orderRect.Overlaps(new Rect(corners[0], corners[2] - corners[0])), "주문창과 사장 게이지가 겹치지 않는다.");
        Capture("KitchenOrders");
        run.hud.CloseOrders(); yield return null;
        var motion = costume.GetComponents<MonoBehaviour>().First(c => c.GetType().Name == "Stage5CostumeMotion");
        Assert.AreEqual(6, motion.GetType().GetProperty("RunFrameCount").GetValue(motion));
        var runPoses = new System.Collections.Generic.HashSet<Sprite>();
        var scaleBefore = costume.transform.localScale;
        var player = costume.transform.parent;
        Vector3 oldPosition = player.position;
        var movement = player.GetComponents<Behaviour>().First(c => c.GetType().Name == "PlayerMovement");
        var body = player.GetComponent<Rigidbody2D>();
        Assert.IsTrue(body.simulated, "주방 플레이어 물리 시뮬레이션 활성");
        movement.enabled = false;
        // 기존 주방과 같은 즉시 속도 적용: 한 물리 틱 안에서 출발/반전/정지한다.
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var movementType = movement.GetType();
        foreach (var request in new[] { new Vector2(1, 5), new Vector2(-1, 10), Vector2.zero })
        {
            movementType.GetField("moveX", flags).SetValue(movement, request.x);
            movementType.GetField("currentSpeed", flags).SetValue(movement, request.y);
            movementType.GetMethod("FixedUpdate", flags).Invoke(movement, null);
            Assert.AreEqual(request.x * request.y, body.linearVelocity.x, .001f, "입력 방향/정지에 가감속 지연이 없다.");
        }
        // 실제 트레이 이미지 영역에 안내와 패티가 모두 놓이는지 검증한다.
        var tray = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .First(c => c.GetType().Name == "PattyTrayStation");
        var inventory = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c => c.GetType().Name == "KitchenPattyInventory");
        Assert.IsTrue((bool)inventory.GetType().GetMethod("TryAddCookedPatty").Invoke(inventory, null));
        Assert.IsTrue((bool)inventory.GetType().GetMethod("TryAddCookedPatty").Invoke(inventory, null));
        var target = (Vector3)tray.GetType().GetProperty("TutorialTargetPosition").GetValue(tray);
        body.position = new Vector2(target.x, body.position.y); body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms(); yield return null;
        float promptDeadline = Time.realtimeSinceStartup + 2;
        while (!((SpriteRenderer)tray.GetType().GetProperty("TutorialPrompt").GetValue(tray)).enabled && Time.realtimeSinceStartup < promptDeadline)
            yield return null;
        Assert.IsTrue(((SpriteRenderer)tray.GetType().GetProperty("TutorialPrompt").GetValue(tray)).enabled,
            $"실제 트레이 앞 안내: 거리={tray.GetType().GetProperty("InteractionDistanceSquared").GetValue(tray)}, 위치={body.position}, 목표={target}, 패티={inventory.GetType().GetProperty("CookedPattyCount").GetValue(inventory)}");
        Capture("TrayPromptV4");
        Assert.AreEqual(2, tray.GetType().GetMethod("TryDeposit").Invoke(tray, null), "실제 F 처리 경로로 두 패티를 옮긴다.");
        yield return null;
        var prompt = (SpriteRenderer)tray.GetType().GetProperty("TutorialPrompt").GetValue(tray);
        Assert.AreEqual(target.x, prompt.transform.position.x, .001f, "안내는 트레이 중앙 위에 표시한다.");
        foreach (string pattyName in new[] { "StoredPatty0", "StoredPatty1" })
        {
            var patty = GameObject.Find(pattyName).GetComponent<SpriteRenderer>();
            float minX = left.bounds.min.x + left.bounds.size.x * 630f / 2048;
            float maxX = left.bounds.min.x + left.bounds.size.x * 757f / 2048;
            Assert.GreaterOrEqual(patty.bounds.min.x, minX);
            Assert.LessOrEqual(patty.bounds.max.x, maxX);
            float pixelY = (patty.transform.position.y - left.bounds.min.y) / left.bounds.size.y * 682;
            Assert.That(pixelY, Is.InRange(266f, 310f), "패티는 재료대가 아닌 금속 트레이 위에 놓인다.");
        }
        body.position = new Vector2(target.x + 2, body.position.y); Physics2D.SyncTransforms();
        yield return null; yield return null;
        Capture("TrayV4");
        Assert.AreEqual(6, motion.GetType().GetProperty("WalkFrameCount").GetValue(motion));
        body.linearVelocity = new Vector2(5, 0); yield return null; yield return null;
        Assert.IsFalse((bool)motion.GetType().GetProperty("IsUsingRunFrames").GetValue(motion));
        Assert.AreEqual("ProtagonistKitchenIdleWalk", costume.sprite.texture.name, "주방 걷기는 새 코스튬 시트 사용");
        Assert.AreEqual(costume.sprite.texture.height / 3, costume.sprite.rect.y, "오른쪽 걷기는 3행 시트의 가운데 행을 사용한다.");
        Assert.IsFalse(costume.flipX, "좌우 이동은 각 방향 원화를 사용한다.");
        Capture("WalkingV4");
        body.position = oldPosition; Physics2D.SyncTransforms(); body.WakeUp();
        body.linearVelocity = new Vector2(-10, 0);
        float oldCaptureDelta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 60;
        try
        {
            // 배치 실행의 한 렌더 프레임 안에서 여러 물리 스텝이 처리되는 경우를 피한다.
            for (int i = 0; i < 48; i++)
            {
                // PlayerMovement를 끈 검사에서는 실제 입력 코드처럼 속도를 계속 공급한다.
                body.linearVelocity = new Vector2(-10, body.linearVelocity.y);
                yield return null; runPoses.Add(costume.sprite);
            }
        }
        finally { Time.captureDeltaTime = oldCaptureDelta; }
        Assert.GreaterOrEqual(runPoses.Count, 6, "기존 달리기와 같은 순서의 6컷을 재생한다.");
        Assert.IsTrue((bool)motion.GetType().GetProperty("IsUsingRunFrames").GetValue(motion), $"달리기 상태: 속도={body.linearVelocity}, 위치={body.position}, 시작={oldPosition}, 프레임={costume.sprite.name}");
        Assert.IsFalse(costume.forceRenderingOff, "이동 중에는 원화를 늘리는 메시 대신 실제 달리기 스프라이트를 표시한다.");
        Assert.AreEqual("ProtagonistKitchenRun", costume.sprite.texture.name);
        Assert.AreEqual(0, costume.sprite.rect.y, "왼쪽 달리기는 2행 시트의 아래 행을 사용한다.");
        Assert.IsFalse(costume.flipX, "왼쪽 원화를 다시 뒤집지 않는다.");
        Assert.AreEqual(scaleBefore, costume.transform.localScale, "달리기 전환에 캐릭터 루트 배율을 바꾸지 않는다.");
        Capture("Running");
        var pausedFrame = costume.sprite;
        flow.SetPaused(true); yield return new WaitForSecondsRealtime(.1f);
        Assert.AreSame(pausedFrame, costume.sprite, "일시정지 중 달리기 포즈를 고정한다."); flow.SetPaused(false);
        body.linearVelocity = Vector2.zero;
        flow.SetPaused(true); double p = session.RivalProgress01;
        yield return new WaitForSecondsRealtime(.15f); Assert.AreEqual(p, session.RivalProgress01);
        flow.SetPaused(false);
        Assert.IsTrue(flow.SetSystemMenuOpen(true)); p = session.RivalProgress01;
        yield return new WaitForSecondsRealtime(.15f); Assert.AreEqual(p, session.RivalProgress01);
        Assert.IsTrue(flow.SetSystemMenuOpen(false));
        float stopDeadline = Time.realtimeSinceStartup + 2;
        while ((bool)motion.GetType().GetProperty("IsUsingRunFrames").GetValue(motion) && Time.realtimeSinceStartup < stopDeadline)
        { body.linearVelocity = Vector2.zero; yield return null; }
        Assert.IsFalse((bool)motion.GetType().GetProperty("IsUsingRunFrames").GetValue(motion), $"정지 원화 복귀: 속도={body.linearVelocity.x}, 조작={flow.CanAcceptActions}, 보류={flow.IsClockSuspended}, 배율={Time.timeScale}");
        movement.enabled = true;
        body.position = oldPosition; Physics2D.SyncTransforms();
        int token = flow.BeginLoading(); p = session.RivalProgress01;
        yield return new WaitForSecondsRealtime(.15f); Assert.AreEqual(p, session.RivalProgress01); flow.EndLoading(token);
        Assert.IsFalse(run.Travel(run.DeliveryScene), "실제 포장 봉투 없이 출발하지 않는다.");
        var departureOrder = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id = "stage5-departure", contents = departureOrder.expected }, run.AttemptToken));
        Assert.IsTrue(run.Travel(run.DeliveryScene), "공통 포장 인계 후 배달 출발");
        yield return Until(() => SceneManager.GetActiveScene().name == run.DeliveryScene && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        Assert.AreSame(session, flow.Session); Assert.AreSame(run, Stage1Run.Instance);
        Assert.GreaterOrEqual(session.RivalProgress01, p); Assert.IsNotNull(GameObject.Find("사장 진행도"));
        yield return null; Assert.IsNotNull(GameObject.Find("Stage5 Costume"));
        yield return Until(() => flow.CanAcceptActions && !flow.IsClockSuspended && !GameplayLoadingBridge.IsTransitionActive);
        Capture("Delivery"); Capture("DeliverySmall", 960, 540);
        Assert.IsTrue(run.Travel("Kitchen"), "이전 복귀 콜백도 전용 주방으로 연결");
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Kitchen" && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        Assert.AreSame(session, flow.Session); Assert.AreEqual(0, session.CompletedOrders, "사장 연출은 플레이어 주문을 정산하지 않는다.");
        Assert.IsFalse(flow.IsStage5OpeningPending, "배달 복귀에 최초 대결 장면 반복 금지");
        Assert.IsNull(GameObject.Find("Stage3TitleCanvas"));
        p = session.RivalProgress01; yield return new WaitForSecondsRealtime(.15f);
        Assert.Greater(session.RivalProgress01, p);
        Assert.IsFalse(flow.TrySettleStudioOrder(1, new OrderOutcome(session.RunId, 5, "early", 10000)),
            "비서 방해 전에는 주방에서 배달 완료할 수 없다.");
        int previousAttempt = session.RunId;
        session.AdvanceTime(session.RivalCookingSeconds + session.RivalDeliverySeconds - session.ElapsedSeconds - .1);
        yield return Until(() => run.Ended);
        run.Retry();
        yield return Until(() => run.AttemptToken != previousAttempt && GameObject.Find("Stage3TitleCanvas") != null);
        Assert.AreEqual(0, flow.Session.RivalProgress01, .00001);
        Assert.IsTrue(flow.IsStage5OpeningPending);
        yield return Until(() => flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        Assert.AreEqual("Stage5_Kitchen", SceneManager.GetActiveScene().name);
    }
}
