using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Audio;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Flow = CookAndRun.Progression.GameFlowController;

public sealed class Stage0JourneyTests
{
    [SetUp] public void PrepareSavedProfile()=>TutorialTestActions.BeginSavedProfile(nameof(Stage0JourneyTests),0);
    [TearDown] public void RestoreSavedProfile()=>TutorialTestActions.EndSavedProfile(nameof(Stage0JourneyTests));
    static Component Find(string name) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c => c.GetType().Name == name);
    static object Get(object target, string field) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(target);
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);
    static void Capture(string name)
    {
        var audit = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t => t != null);
        audit.GetMethod("CaptureScene").Invoke(null, new object[] { "Documentation/Stage0Validation/" + name + ".png", 1920, 1080 });
    }
    static Rect ScreenBounds(RectTransform rect)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);
        var canvas=rect.GetComponentInParent<Canvas>();
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var min=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);
        var max=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    static IEnumerator Until(Func<bool> ready)
    {
        float end = Time.realtimeSinceStartup + 90;
        while (!ready() && Time.realtimeSinceStartup < end) {TutorialTestActions.ClickBriefingIfVisible();yield return null;}
        Assert.IsTrue(ready(), "씬/조리 준비 제한 시간");
    }
    static IEnumerator Load(string scene)
    {
        var loading = SceneManager.LoadSceneAsync(scene);
        while (!loading.isDone) yield return null;
        yield return null;
    }
    static IEnumerator ReadyKitchen() => Until(() => SceneManager.GetActiveScene().name == "Kitchen" && Flow.Instance.CanAcceptActions);
    static void StartMenu()
    {
        var menu = Find("MainPlayMenuManager");
        menu.GetType().GetField("fadeDuration").SetValue(menu, 0f);
        Call(menu, "GameStart");
            TutorialTestActions.ChooseStart();
    }
    static IEnumerator Travel(string destination)
    {
        var flow = Flow.Instance;var session = flow.Session;
        Assert.IsTrue(Stage1Run.Instance.Travel(destination));
        double elapsed = session.ElapsedSeconds, remaining = session.RemainingSeconds;
        float deadline = Time.realtimeSinceStartup + 40;
        while (flow.IsSwitchingScene || session.LoadingDepth > 0)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            Assert.AreSame(session, flow.Session);
            Assert.AreEqual(elapsed, session.ElapsedSeconds, "로딩 동안 동일 A 시계 정지");
            Assert.AreEqual(remaining, session.RemainingSeconds);
            yield return null;
        }
        Assert.AreEqual(destination, SceneManager.GetActiveScene().name);
        yield return null;
    }

    // 실제 그릴 Update로 굽고, 튀김기 상호작용·조립·냉장고·포장 API를 사용한다.
    // 완성 음식/정답 봉투를 직접 주입하거나 조리 완료를 가정하지 않는다.
    static IEnumerator CookAndPack()
    {
        Stage1Run.Instance.hud.CloseOrders();
        var player = Find("PlayerMovement");var inventory = Find("KitchenPattyInventory");
        var grill = Find("GrillSystem");var fryer = Find("FryerSystem");
        var slot = ((Array)Get(grill, "slots")).GetValue(0);
        var model = (GrillSlotState)Get(slot, "model");
        Func<bool> collect = () => (bool)Call(grill, "TryStoreCookedPatty");
        Assert.IsTrue(model.TryInteract(collect));
        var frySlot = ((Array)Get(fryer, "slots")).GetValue(0);
        player.transform.position = ((Transform)Get(frySlot, "point")).position;
        yield return null;
        Assert.IsTrue((bool)Call(fryer, "TryInteract"));
        yield return Until(() => model.State == PattyState.Cooked);
        Assert.IsTrue(model.TryInteract(collect));
        yield return Until(() => (PattyState)Call(fryer, "GetSlotState", 0) == PattyState.Cooked);
        Assert.IsTrue((bool)Call(fryer, "TryInteract"));
        Assert.AreEqual(1, Call(inventory, "CountOf", FoodItem.FrenchFries));
        var fridge = Find("RefrigeratorStation");player.transform.position = fridge.transform.position;
        yield return null;Assert.IsTrue((bool)Call(fridge, "TryTakeDrink", 3)); // 기존 제로 콜라 캔
        var trayType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CookAndRun.Cooking.PattyTrayStock")).First(t => t != null);
        var tray = trayType.GetProperty("Instance").GetValue(null);
        Assert.AreEqual(1, Call(inventory, "MoveAllCookedPattiesTo", tray));
        var station = Find("BurgerCookingStation");
        player.transform.position = (Vector2)Get(station, "interactionPoint");yield return null;
        Assert.IsTrue((bool)Call(station, "TryEnterBurger"));
        yield return null;
        Assert.AreEqual("Kitchen", SceneManager.GetActiveScene().name);
        var assembly = Find("BurgerAssemblyController");
        foreach (int ingredient in new[] { 9, 0, 3, 3, 1, 2, 5, 6, 7, 8, 9 })
        {
            // Cooking의 순환 선택은 실제 오른쪽 입력(+1)을 반복해 원하는 재료에 도달한다.
            // 메인의 이전 클램프 방식(-20으로 처음 이동)은 사용하지 않는다.
            for(int step=0; step<10 && (int)Get(assembly,"selectedIngredientIndex")!=ingredient; step++)
                Call(assembly,"SelectIngredient",1);
            Assert.AreEqual(ingredient,Get(assembly,"selectedIngredientIndex"));
            Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"));
        }
        ((UnityEngine.UI.Button)Get(assembly, "finishButton")).onClick.Invoke();
        ((UnityEngine.UI.Button)Get(assembly, "backButton")).onClick.Invoke();
        yield return ReadyKitchen();yield return null;
        var packing = Find("PackingController");player = Find("PlayerMovement");
        var table = (Vector3)Get(packing, "table");
        player.transform.position = new Vector3(table.x, player.transform.position.y, 0);yield return null;
        Assert.AreEqual(3, Call(packing, "TryDeposit"));
        Assert.IsTrue((bool)Call(packing, "SetOpen", true));
        for (int i = 0; i < 3; i++)Assert.IsTrue((bool)Call(packing, "ToggleSelection", i));
        Assert.IsFalse((bool)Call(packing, "TryPackSelected"),"튜토리얼 첫 봉투는 주택 메모를 선택한 뒤 포장한다.");
        Assert.IsTrue((bool)Call(packing, "SelectBagNote", 101));
        Assert.IsTrue((bool)Call(packing, "TryPackSelected"));
        Assert.IsTrue((bool)Call(packing, "SetOpen", false));
    }

    [UnityTest] public IEnumerator StartupHidesGameplayHudUntilOpeningRestoresControl()
    {
        yield return new EnterPlayMode();
        yield return VerifyStartupPresentation();
        yield return new ExitPlayMode();
    }
    static IEnumerator VerifyStartupPresentation()
    {
        yield return Load("MainPlay");
        bool entryLoaded=false, entryHudHidden=false;
        Camera startupCamera=null;
        UnityEngine.Events.UnityAction<Scene,LoadSceneMode> onLoaded=(scene,mode)=> {
            if(scene.name!="Stage1_Start")return;
            entryLoaded=true;
            entryHudHidden=!Stage1Run.Instance.hud.GetComponent<Canvas>().enabled;
            startupCamera=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Camera>()).SingleOrDefault();
        };
        SceneManager.sceneLoaded+=onLoaded;
        try {
            StartMenu();
            yield return Until(()=>entryLoaded);
            Assert.IsTrue(entryHudHidden,"시작 중간 씬의 첫 프레임부터 HUD를 숨긴다.");
            Assert.IsNotNull(startupCamera,"Display 1 / No cameras rendering 안내가 표시되지 않게 한다.");
            Assert.IsTrue(startupCamera.isActiveAndEnabled);
            Assert.AreEqual(CameraClearFlags.SolidColor,startupCamera.clearFlags);
            Assert.AreEqual(Color.black,startupCamera.backgroundColor);
            Assert.AreEqual(0,startupCamera.cullingMask);
            Assert.AreEqual(0,startupCamera.targetDisplay);
            Assert.IsNull(startupCamera.targetTexture);
            int openingFrames=0, loadingScreens=0;
            bool wasLoadingVisible=false;
            double? openingElapsed=null;
            float deadline=Time.realtimeSinceStartup+40;
            while(SceneManager.GetActiveScene().name!="Kitchen" || !Flow.Instance.CanAcceptActions) {
                TutorialTestActions.ClickBriefingIfVisible();
                Assert.Less(Time.realtimeSinceStartup,deadline);
                var loading=GameObject.Find("LoadingCanvas")?.GetComponent<CanvasGroup>();
                var character=loading==null?null:loading.transform.Find("LoadingCharacter").GetComponent<UnityEngine.UI.Image>();
                bool loadingVisible=loading!=null && loading.alpha>0 && character.enabled && character.color.a>0;
                if(loadingVisible && !wasLoadingVisible)loadingScreens++;
                wasLoadingVisible=loadingVisible;
                var hud=Stage1Run.Instance.hud;
                Assert.IsFalse(hud.GetComponent<Canvas>().enabled,"전환/오프닝 중 타이머·재화·스테이지·이동 UI를 숨긴다.");
                if(SceneManager.GetActiveScene().name=="Kitchen") {
                    openingFrames++;
                    var inventory=Find("KitchenInventoryView").GetComponent<Canvas>();
                    Assert.IsFalse(inventory.enabled,"오프닝 중 인벤토리도 숨긴다.");
                    double elapsed=Flow.Instance.Session.ElapsedSeconds;
                    if(openingElapsed.HasValue)Assert.AreEqual(openingElapsed.Value,elapsed,"오프닝 동안 기존 시계 정지를 유지한다.");
                    openingElapsed=elapsed;
                }
                yield return null;
            }
            Assert.AreEqual(1,loadingScreens,"새 게임 시작부터 주방 오프닝까지 로딩 애니메이션은 한 번만 표시한다.");
            Assert.Greater(openingFrames,1,"실제 주방 오프닝을 거친다.");
            yield return null;
            Assert.IsTrue(startupCamera==null,"시작 카메라는 중간 씬과 함께 제거한다.");
            Assert.AreEqual("Kitchen",Camera.main.gameObject.scene.name);
            Assert.IsTrue(Stage1Run.Instance.hud.GetComponent<Canvas>().enabled);
            Assert.IsTrue(Find("KitchenInventoryView").GetComponent<Canvas>().enabled);
            Assert.IsTrue(((UnityEngine.UI.Button)Get(Find("KitchenOpening"),"receipt")).interactable);
            var session=Flow.Instance.Session;
            double before=session.ElapsedSeconds;
            yield return new WaitForSecondsRealtime(.15f);
            Assert.Greater(session.ElapsedSeconds,before,"오프닝 종료 후 시계와 입력을 정상 복구한다.");
            yield return Load("MainPlay");StartMenu();yield return ReadyKitchen();yield return null;
            Assert.AreSame(session,Flow.Instance.Session,"메뉴 복귀 후 재개할 때도 진행 상태를 보존한다.");
            Assert.IsTrue(Stage1Run.Instance.hud.GetComponent<Canvas>().enabled);
            Assert.IsTrue(Find("KitchenInventoryView").GetComponent<Canvas>().enabled);
        } finally {SceneManager.sceneLoaded-=onLoaded;}
    }

    [UnityTest] public IEnumerator OrderBoardUsesActualRecipesAndKeepsBusinessClockRunning()
    {
        yield return new EnterPlayMode();
        yield return Load("MainPlay");StartMenu();yield return ReadyKitchen();yield return null;
        var opening=Find("KitchenOpening");
        var first=(UnityEngine.UI.Button)Get(opening,"receipt");
        Assert.IsNotNull(first.GetComponent<UnityEngine.UI.Image>().sprite,"주문 요청사항 제목은 현재 이미지 안에 표시됨");
        Capture("FirstOrderPrompt");
        first.onClick.Invoke();yield return null;
        var run=Stage1Run.Instance;var hud=run.hud;
        // 폰트의 실제 줄 높이 때문에 시간·금액·스테이지 문자가 통째로 잘리지 않아야 한다.
        foreach(var value in new[]{hud.status,(UnityEngine.UI.Text)Get(hud,"walletValue"),(UnityEngine.UI.Text)Get(hud,"stageSummary")}) {
            Assert.IsNotEmpty(value.text);
            var generator=new TextGenerator();
            Assert.IsTrue(generator.Populate(value.text,value.GetGenerationSettings(value.rectTransform.rect.size)));
            Assert.Greater(generator.verts.Count,4,value.name+" 숫자와 스테이지 정보가 실제로 렌더링되어야 한다.");
        }
        Assert.IsTrue(hud.ordersPanel.activeSelf);
        var board=hud.ordersPanel.GetComponent<Stage1OrderBoard>();Assert.IsNotNull(board);
        Assert.IsFalse(hud.ordersText.gameObject.activeSelf);
        Assert.IsNotNull(board.transform.Find("OrderViewport"));
        var tutorialFoods=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]).expected.foods;
        var art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
        for(int i=0;i<tutorialFoods.Count;i++)
            Assert.AreSame(art.Food(tutorialFoods[i].id),board.transform.Find("OrderViewport/Details/Food_"+i+"/Icon").GetComponent<UnityEngine.UI.Image>().sprite);
        Assert.IsNull(board.transform.Find("OrderViewport/Details/DeliveryHeading"));
        double before=Flow.Instance.Session.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.Greater(Flow.Instance.Session.ElapsedSeconds,before);
        var title=board.transform.Find("Title").GetComponent<UnityEngine.UI.Text>();
        Assert.LessOrEqual(title.preferredHeight,title.rectTransform.rect.height,"주문서 제목 전체가 표시될 높이를 확보한다");
        Capture("IllustratedTutorialOrders");
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage0Validation/IllustratedTutorialOrdersSmall.png",960,540});
        // 튜토리얼 회차를 본편 전용 씬에 직접 넣지 않고 별도 회차로 검증한다.
        hud.CloseOrders();yield return new ExitPlayMode();yield return new EnterPlayMode();
        yield return Load("Stage1_Delivery");yield return null;
        run=Stage1Run.Instance;hud=run.hud;hud.OpenOrders();yield return null;
        board=hud.ordersPanel.GetComponent<Stage1OrderBoard>();
        Assert.AreEqual(3,run.Batch.OrderIds.Length);
        Assert.IsNotNull(board.transform.Find("OrderViewport/Details/Item_bun/Icon").GetComponent<UnityEngine.UI.Image>().sprite);
        StringAssert.EndsWith(" ×2",board.transform.Find("OrderViewport/Details/Item_bun/NameQuantity").GetComponent<UnityEngine.UI.Text>().text);
        if(run.Batch.OrderIds.Length>1) {
            int revision=run.Batch.Delivery.Revision;
            board.transform.Find("Orders/Order1").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return null;
            Assert.AreEqual(revision,run.Batch.Delivery.Revision,"조회 탭은 실제 주문을 변경하지 않는다");
            StringAssert.Contains(run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[1]).destinationId,board.transform.Find("OrderViewport/Details/Destination").GetComponent<UnityEngine.UI.Text>().text);
        }
        Capture("IllustratedStage1Orders");
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator RealCookingTutorialRetryThenStage1KeepsStagesAndClocksSeparate()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return Journey();
        yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        yield return Load("MainPlay");StartMenu();yield return ReadyKitchen();yield return null;
        var flow = Flow.Instance;var run = Stage1Run.Instance;var session = flow.Session;var hud = run.hud;
        int token = run.AttemptToken;
        Assert.AreEqual(0, session.ChapterNumber);Assert.IsTrue(run.IsTutorial);
        Assert.IsFalse(session.CurrentRules.HasTimeLimit);Assert.AreEqual(1, run.Batch.OrderIds.Length);
        Assert.AreEqual("Kitchen", Camera.main.gameObject.scene.name);Capture("Stage0Kitchen");
        Assert.AreEqual("Tutorial_delivery", run.DeliveryScene);Assert.AreEqual(0, run.Batch.Delivery.BagCount);
        Assert.IsFalse(run.Travel("Stage1_Delivery"));Assert.IsFalse(run.Travel(run.DeliveryScene));
        Assert.IsFalse(run.CompleteTutorial(), "맵/주문 생성만으로 완료하지 않는다");
        hud.CloseOrders();double before = session.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.Greater(session.ElapsedSeconds, before);
        flow.SetPaused(true);before = session.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(before, session.ElapsedSeconds);flow.SetPaused(false);
        int loading = flow.BeginLoading();before = session.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(before, session.ElapsedSeconds);flow.EndLoading(loading);

        // MainPlay 재호출은 기존 0번 회차를 보존하고 메뉴 동안 정지한다.
        yield return Load("MainPlay");Assert.AreSame(session, flow.Session);Assert.IsTrue(session.IsPaused);
        StartMenu();yield return ReadyKitchen();Assert.AreEqual(token, run.AttemptToken);
        yield return CookAndPack();yield return Travel(run.DeliveryScene);
        Canvas.ForceUpdateCanvases();hud.RefreshResponsiveLayout();Canvas.ForceUpdateCanvases();
        var timerBounds=ScreenBounds((RectTransform)Get(hud,"timerRoot"));
        Assert.IsFalse(timerBounds.Overlaps(ScreenBounds(Object.FindFirstObjectByType<TutorialDeliveryController>().view.receiptButton.GetComponent<RectTransform>())));
        Assert.IsNull(Object.FindFirstObjectByType<DeliveryMinimap>());
        Capture("Stage0Delivery");
        Assert.AreEqual(1, run.Batch.Delivery.BagCount);Assert.IsFalse(run.CompleteTutorial());
        // 미전달 상태의 왕복도 같은 음식과 시계를 보존한다.
        yield return Travel("Kitchen");Assert.AreSame(session, flow.Session);
        Assert.AreEqual(token, run.AttemptToken);Assert.AreEqual(1, run.Batch.Delivery.BagCount);
        yield return Travel(run.DeliveryScene);
        var tutorial = Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.IsFalse(tutorial.data.usePracticeBags);Assert.AreEqual(1, tutorial.RemainingBags);
        tutorial.player.position = tutorial.doorstep.position;yield return null;
        tutorial.SendMessage("OpenOrder");Assert.IsTrue(tutorial.ExecuteCall(DeliveryAction.Bell));
        yield return Until(() => tutorial.CustomerState == DeliveryCustomerState.Available);
        tutorial.player.position = tutorial.doorstep.position;yield return null;
        tutorial.SendMessage("OpenOrder");tutorial.ChooseDelivery(DeliveryAction.Hand);
        tutorial.SelectBag(run.Batch.Delivery.BagIds[0]);tutorial.OpenConfirmation();tutorial.Confirm();
        Assert.IsFalse(tutorial.LastResult.Success, "요청 위반은 튜토리얼 통과가 아니다");
        yield return Until(() => tutorial.ReactionFinished);
        StringAssert.Contains("지금 장난해요?!",tutorial.firstPerson.notice.text);
        Assert.IsNull(((AudioSource)Get(Object.FindFirstObjectByType<GameAudio>(),"speech")).clip,"1인칭 연출 종료 시 음성 중단");
        Assert.AreEqual(0,GameAudio.PlayDelivery(tutorial.LastResult,false,NpcVoice.Female,tutorial),"실제 실패 반응은 이미 한 번 재생됨");
        tutorial.AcknowledgeResult();Assert.IsFalse(flow.ReportTutorialDelivery(token,true), "확인 뒤에도 늦은 중복 결과를 거부한다");
        tutorial.ReturnToShop();yield return Until(() => SceneManager.GetActiveScene().name == run.DeliveryScene && flow.CanAcceptActions);yield return null;
        Assert.AreSame(session, flow.Session);Assert.AreEqual(0, session.ChapterNumber);
        Assert.AreEqual(token, run.AttemptToken);Assert.AreEqual(1, run.Batch.Delivery.BagCount);
        Assert.AreEqual(0, session.CompletedOrders);Assert.AreEqual(0, session.ChapterRevenue);

        tutorial = Object.FindFirstObjectByType<TutorialDeliveryController>();
        tutorial.player.position = tutorial.doorstep.position;yield return null;
        tutorial.SendMessage("OpenOrder");tutorial.ChooseDelivery(DeliveryAction.Door);
        tutorial.SelectBag(run.Batch.Delivery.BagIds[0]);tutorial.OpenConfirmation();tutorial.Confirm();tutorial.Confirm();
        Assert.IsTrue(tutorial.LastResult.Success);Assert.IsFalse(run.CompleteTutorial(), "반응/확인 전에는 진행 불가");
        before = session.ElapsedSeconds;yield return new WaitForSecondsRealtime(.2f);
        Assert.Greater(session.ElapsedSeconds, before, "NPC 반응에도 같은 A 시간 진행");
        yield return Until(() => tutorial.ReactionFinished);
        StringAssert.Contains("배달 완료",tutorial.firstPerson.notice.text);
        Assert.IsNull(((AudioSource)Get(Object.FindFirstObjectByType<GameAudio>(),"speech")).clip,"1인칭 연출 종료 시 음성 중단");
        Assert.AreEqual(0,GameAudio.PlayDelivery(tutorial.LastResult,true,NpcVoice.Female,tutorial),"실제 성공 반응은 이미 한 번 재생됨");
        tutorial.AcknowledgeResult();
        Assert.AreEqual(0, session.ChapterNumber, "확인만으로 맵 전환하지 않는다");
        tutorial.ReturnToShop();tutorial.ReturnToShop();
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return null;
        Assert.IsFalse(flow.HasRun); Assert.IsNull(Stage1Run.Instance);
        yield return TutorialTestActions.AcceptStageIntroduction();
        Assert.IsTrue(flow.TrySelectStage(1)); yield return ReadyKitchen(); yield return null;
        run = Stage1Run.Instance; hud = run.hud;
        Assert.IsFalse(run.CompleteTutorial());
        Assert.AreNotSame(session, flow.Session);Assert.AreEqual(1, flow.Session.ChapterNumber);
        Assert.IsTrue(flow.Stage1Mode);Assert.IsFalse(run.IsTutorial);
        Assert.AreEqual(180, flow.Session.CurrentRules.DurationSeconds);
        Assert.That(flow.Session.RemainingSeconds, Is.InRange(175d, 180d));
        Assert.AreEqual(0, flow.Session.CompletedOrders);Assert.AreEqual(0, flow.Session.ChapterRevenue);
        Assert.AreEqual(0, flow.Session.Wallet);Assert.AreEqual(3, run.Batch.OrderIds.Length);
        Assert.AreEqual(0, run.Batch.Delivery.BagCount);Assert.AreEqual("Stage1_Delivery", run.DeliveryScene);
        Capture("Stage1Kitchen");
        Assert.AreEqual(1, Object.FindObjectsByType<Stage1Run>(FindObjectsSortMode.None).Length);
        var mainSession = flow.Session;int mainToken = run.AttemptToken;
        yield return Load("MainPlay");StartMenu();yield return ReadyKitchen();
        Assert.AreSame(mainSession, flow.Session);Assert.AreEqual(mainToken, run.AttemptToken);
        Assert.AreEqual(1, mainSession.ChapterNumber, "본편 회차에서 MainPlay 재호출로 0번 재시작 금지");
        flow.ReturnToMenu();
        yield return Until(()=>SceneManager.GetActiveScene().name=="MainPlay" && !flow.IsSwitchingScene);
        yield return null;Assert.IsNull(Stage1Run.Instance);
        StartMenu();yield return ReadyKitchen();
        Assert.AreEqual(0,flow.Session.ChapterNumber,"명시적으로 회차를 끝낸 새 게임은 다시 0번 주방에서 시작");
        Assert.AreNotEqual(mainToken,Stage1Run.Instance.AttemptToken);
        Assert.AreEqual(0,Stage1Run.Instance.Batch.Delivery.BagCount);
    }

    [Test] public void UntimedStageZeroHasOneClockWithoutInventedTimeoutOrSettlement()
    {
        var session = new GameSession(0, true, new[] { new ChapterRules(0, 0, 0) });
        Assert.AreEqual(0, session.ChapterNumber);Assert.IsTrue(session.StartChapter());
        session.AdvanceTime(10000);Assert.AreEqual(10000, session.ElapsedSeconds);
        Assert.AreEqual(SessionState.Playing, session.State);Assert.IsTrue(session.CanAcceptActions);
        session.SetPaused(true);session.AdvanceTime(10);Assert.AreEqual(10000, session.ElapsedSeconds);
        session.SetPaused(false);session.BeginLoading();session.AdvanceTime(10);Assert.AreEqual(10000, session.ElapsedSeconds);
        session.EndLoading();session.AdvanceTime(10);Assert.AreEqual(10010, session.ElapsedSeconds);
        Assert.IsFalse(session.TryFinishEarly());Assert.IsNull(session.LastResult);
        Assert.IsFalse(session.TrySettleOrder(new OrderOutcome(session.RunId, 1, "tutorial", 8000)));
        Assert.AreEqual(0, session.Wallet);Assert.AreEqual(0, session.CompletedOrders);
    }
}
