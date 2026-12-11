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
using Object=UnityEngine.Object;

public sealed class DeliveryUiRefinementTests
{
    static object Field(object o,string name)=>o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(o,args);
    static Component Find(string name)=>Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c=>c.GetType().Name==name);
    static Meal Meal(int count=1)=>new Meal {foods={new Amount("zero-cola","제로 콜라",count)}};
    static DeliveryResult Result(bool food,bool requests)
    {
        var s=new DeliverySession();s.AddOrder(new DeliveryOrder {orderId="o",customerId="c",destinationId="d",expected=Meal(),required=DeliveryAction.Door,forbidden=DeliveryAction.Bell});
        s.AddBag(new Bag{id="actual",contents=Meal(food?1:2)});
        Assert.IsTrue(s.TryDeliver("o","actual",requests?DeliveryAction.Door:DeliveryAction.Bell|DeliveryAction.Hand,s.Revision,true,out var result,out _));return result;
    }
    static DeliveryResult ManyReasons()
    {
        var expected=new Meal {foods={new Amount("burger","햄버거"),new Amount("zero-cola","제로 콜라"),new Amount("fries","감자튀김")},burgers={new Burger {ingredients={
            new Amount("bun","빵",2),new Amount("patty","패티"),new Amount("cheese","치즈"),new Amount("lettuce","양상추"),new Amount("tomato","토마토"),new Amount("onion","양파"),
            new Amount("olive","올리브"),new Amount("ketchup","케첩"),new Amount("mustard","머스터드"),new Amount("mayonnaise","마요네즈")}}}};
        var s=new DeliverySession();s.AddOrder(new DeliveryOrder {orderId="many",customerId="c",destinationId="d",expected=expected,required=DeliveryAction.Door});
        s.AddBag(new Bag{id="actual",contents=new Meal {foods={new Amount("burger","햄버거")},burgers={new Burger {ingredients={new Amount("bun","빵",2)}}}}});
        Assert.IsTrue(s.TryDeliver("many","actual",DeliveryAction.Door,s.Revision,true,out var result,out _));return result;
    }
    [TestCase(true,true)] [TestCase(true,false)] [TestCase(false,true)] [TestCase(false,false)]
    public void ResultSectionsKeepFoodAndConditionsIndependent(bool food,bool requests)
    {
        var result=Result(food,requests);string text=DeliveryResultDisplay.Sections(result);
        Assert.AreEqual(food,result.FoodMatches);Assert.AreEqual(food && requests,result.Success);
        StringAssert.Contains("음식 — "+(food?"성공":"실패"),text);
        StringAssert.Contains("배달 조건 — "+(requests?"성공":"실패"),text);
        StringAssert.DoesNotContain("음식 ·",text);
        Assert.AreEqual(!requests,result.DeliveryReasons.Count>0);Assert.AreEqual(!food,result.FoodReasons.Count>0);
    }
    [Test] public void MissingResultIsNotReportedAsSuccess()
    {
        string text=DeliveryResultDisplay.Sections(null);StringAssert.DoesNotContain("성공",text);
        StringAssert.Contains("음식 — 확인하지 않음",text);StringAssert.Contains("배달 조건 — 확인하지 않음",text);
    }
    static IEnumerator Load(string scene){var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;yield return null;}
    static IEnumerator Until(Func<bool> ready)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while(!ready() && timer.Elapsed.TotalSeconds < 35)yield return null;
        Assert.IsTrue(ready(),"씬/표시 준비 시간 초과");
    }
    static IEnumerator StartTutorial()
    {
        GameplayLoadingBridge.SceneLoader = Load;
        Assert.IsTrue(GameFlowController.EnsureExists().StartTutorialGame());
        yield return Until(() => GameObject.Find("TutorialHint") != null);
        Call(Find("KitchenOpening"), "Skip");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(() => Stage1HUD.OpeningOrderReady && GameFlowController.Instance.CanAcceptActions);
        Stage1Run.Instance.hud.CloseOrders();
    }

    static void PrepareTutorialAssembly(GameFlowController flow)
    {
        var prepared = new TutorialGuideObservation
        {
            orderChecked = true, atGrill = true, walkedDistance = 1, ranDistance = 1,
            cookedPatties = 1, trayPatties = 1, friesStarted = true,
            drinks = 1, atFryer = true, friesBurnt = true, fries = 1
        };
        // 감자튀김 재시도 단계는 enum 끝에 추가되어 순서 비교 대신 실제 목표 단계까지 진행한다.
        for (int guard = 0; flow.TutorialGuide.Step != TutorialGuideStep.AssembleBurger; guard++)
        {
            Assert.Less(guard, 20, flow.TutorialGuide.Step.ToString());
            Assert.IsTrue(flow.ObserveTutorialGuide(prepared), flow.TutorialGuide.Step.ToString());
        }
    }
    sealed class LayoutSize:IDisposable
    {
        readonly Camera camera;readonly RenderTexture oldTarget,target;
        readonly Canvas[] canvases;readonly RenderMode[] modes;readonly Camera[] cameras;readonly float[] planes,scales;
        readonly CanvasScaler[] scalers;readonly bool[] enabled;
        public LayoutSize(int width,int height)
        {
            camera=Camera.main;oldTarget=camera.targetTexture;target=new RenderTexture(width,height,24);camera.targetTexture=target;
            canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas).ToArray();
            modes=canvases.Select(c=>c.renderMode).ToArray();cameras=canvases.Select(c=>c.worldCamera).ToArray();planes=canvases.Select(c=>c.planeDistance).ToArray();scales=canvases.Select(c=>c.scaleFactor).ToArray();
            scalers=canvases.Select(c=>c.GetComponent<CanvasScaler>()).ToArray();enabled=scalers.Select(s=>s!=null && s.enabled).ToArray();
            for(int i=0;i<canvases.Length;i++) {
                canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=1;
                if(scalers[i]!=null){scalers[i].enabled=false;canvases[i].scaleFactor=width/scalers[i].referenceResolution.x;}
            }
            Canvas.ForceUpdateCanvases();
        }
        public void Dispose()
        {
            for(int i=0;i<canvases.Length;i++)if(canvases[i]!=null){canvases[i].renderMode=modes[i];canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=planes[i];canvases[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=enabled[i];}
            camera.targetTexture=oldTarget;Object.Destroy(target);Canvas.ForceUpdateCanvases();
        }
    }
    static void Inside(Rect bounds,Rect area)
    {
        Assert.GreaterOrEqual(bounds.xMin,area.xMin-.5f);Assert.LessOrEqual(bounds.xMax,area.xMax+.5f);
        Assert.GreaterOrEqual(bounds.yMin,area.yMin-.5f);Assert.LessOrEqual(bounds.yMax,area.yMax+.5f);
    }
    static void InArt(RectTransform target,Image background,Rect blank)
    {
        Inside(DeliveryUiLayout.Bounds(target,background.rectTransform),DeliveryAssetLayout.Area(background,blank));
    }
    static void MarkerPointsAt(Component guide,Rect focus,bool outline=true)
    {
        var root=guide.transform as RectTransform;var arrow=(Image)Field(guide,"targetArrow");
        Assert.IsTrue(arrow.gameObject.activeSelf);Assert.IsFalse(arrow.raycastTarget);Assert.IsFalse(arrow.maskable);
        var bounds=DeliveryUiLayout.Bounds(arrow.rectTransform,root);Inside(bounds,root.rect);
        Assert.IsFalse(bounds.Overlaps(focus),"화살표는 대상 바깥에서 가리킨다");
        var direction=(focus.center-arrow.rectTransform.anchoredPosition).normalized;
        Assert.Greater(Vector2.Dot(arrow.rectTransform.right,direction),.97f,"오른쪽 원본 화살촉의 실제 대상 방향: 대상="+focus.center+", 화살표="+arrow.rectTransform.anchoredPosition);
        var highlight=(RectTransform)Field(guide,"finishOutline");
        Assert.AreEqual(outline,highlight.gameObject.activeSelf);
        if(outline) {
            var frame=DeliveryUiLayout.Bounds(highlight,root);
            Assert.That(frame.xMin,Is.EqualTo(focus.xMin-6).Within(.5));Assert.That(frame.xMax,Is.EqualTo(focus.xMax+6).Within(.5));
            Assert.That(frame.yMin,Is.EqualTo(focus.yMin-6).Within(.5));Assert.That(frame.yMax,Is.EqualTo(focus.yMax+6).Within(.5));
        }
    }
    [UnityTest] public IEnumerator AssemblyGuideStaysBelowRightToolbarWithoutExtraDraftTabs()
    {
        yield return new EnterPlayMode();yield return AssemblyJourney();yield return new ExitPlayMode();
    }
    static IEnumerator AssemblyJourney()
    {
        yield return StartTutorial();
        PrepareTutorialAssembly(GameFlowController.Instance);
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Cooking.BurgerAssemblyOverlay")).First(t=>t!=null);
        Assert.IsTrue((bool)type.GetMethod("TryOpen").Invoke(null,null));yield return null;yield return null;
        var assembly=Find("BurgerAssemblyController");var guide=Find("GuidedKitchenTutorial");
        Assert.IsNull(GameObject.Find("UndoShortcutHint"));
        Assert.IsNull(GameObject.Find("UndoIngredient"));
        var card=((GameObject)Field(guide,"panel")).transform as RectTransform;var root=guide.transform as RectTransform;
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            yield return null;yield return null;Canvas.ForceUpdateCanvases();
            Rect cardBounds=DeliveryUiLayout.Bounds(card,root);
            var toolbarButton = (Button)assembly.GetType().GetProperty("TutorialFinishButton").GetValue(assembly);
            Assert.Less(cardBounds.xMax, DeliveryUiLayout.Bounds((RectTransform)toolbarButton.transform, root).xMin);
            foreach(var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if(DeliveryUiLayout.Visible(button.transform as RectTransform))
                    Assert.IsFalse(cardBounds.Overlaps(DeliveryUiLayout.Bounds(button.transform as RectTransform,root)),"조립 설명이 버튼을 가리지 않는다: "+button.name);
            Inside(cardBounds,root.rect);
            foreach(var text in new[]{(Text)Field(guide,"progress"),(Text)Field(guide,"instruction")}) {
                Inside(DeliveryUiLayout.Bounds(text.rectTransform,root),cardBounds);
                Assert.LessOrEqual(text.preferredHeight,text.rectTransform.rect.height+1);
            }
        }
        // 원격의 연속 조리 변경을 병합해도 튜토리얼 완성은 기존 포장 안내로 돌아간다.
        // 단계만 앞당겼으므로 실제 플레이처럼 첫 주문 확인(오프닝 영수증 클릭)을 마쳐야 HUD가 주문서를 강제로 닫지 않는다.
        var hud = Stage1Run.Instance.hud;
        if (Stage1HUD.OpeningOrderPending) hud.orders.onClick.Invoke();
        yield return null;
        if (!hud.ordersPanel.activeSelf) hud.OpenOrders();
        yield return null;
        Assert.IsTrue(hud.ordersPanel.activeSelf, "조립 중 주문서를 펼친 상태로 재료 안내를 검사한다.");
        var inventory=Find("KitchenPattyInventory");
        Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));
        Call(inventory,"MoveAllCookedPattiesTo",Field(assembly,"stock"));
        var needsOnionUndo=assembly.GetType().GetProperty("NeedsOnionUndo",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        for(int i=0;i<30 && !(bool)assembly.GetType().GetProperty("TutorialRecipeReady").GetValue(assembly);i++) {
            if((bool)needsOnionUndo.GetValue(assembly)) {
                // 양파 빼기 연습은 Backspace 안내 카드만 보여 주므로 재료 화살표 없이 실제 취소 경로로 진행한다.
                // 양파 실수 대사는 몇 프레임 뒤에 열리고 읽는 동안 입력을 막으므로, 취소가 가능해질 때까지 대사를 넘긴다.
                var canUndo=assembly.GetType().GetProperty("CanUndoIngredient");
                for(int wait=0;wait<4 || Stage1HUD.ReadingChefDialogue || !(bool)canUndo.GetValue(assembly);wait++) {
                    Assert.Less(wait,120,"양파 실수 대사 뒤 취소 입력이 열리지 않습니다.");
                    if(Stage1HUD.ReadingChefDialogue)Stage1HUD.ChefDialogue.GetComponentInChildren<Button>().onClick.Invoke();
                    yield return null;
                }
                Assert.IsFalse(((Image)Field(guide,"targetArrow")).gameObject.activeSelf,"양파 빼기 연습 중에는 재료 화살표를 띄우지 않는다.");
                Assert.IsTrue((bool)Call(assembly,"TryUndoLastIngredient"),"Backspace와 같은 취소 경로로 양파를 뺀다.");
                yield return null;
                continue;
            }
            int next=(int)assembly.GetType().GetProperty("NextTutorialIngredientIndex").GetValue(assembly);
            Call(assembly,"SelectIngredient",next-(int)Field(assembly,"selectedIngredientIndex"));
            foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
                yield return null;yield return null;
                if (Stage1HUD.ReadingChefDialogue)
                {
                    Stage1HUD.ChefDialogue.GetComponentInChildren<Button>().onClick.Invoke();
                    yield return null;yield return null;
                }
                var orderPanel = (RectTransform)Stage1Run.Instance.hud.ordersPanel.transform;
                Assert.GreaterOrEqual(orderPanel.localScale.x, .6f, "조립 주문서는 읽을 수 있는 배율을 유지한다.");
                Assert.AreEqual(SchoolOrderBoard.TutorialStudioWidth, orderPanel.GetComponent<SchoolOrderBoard>().PanelSize.x, "튜토리얼도 Stage형 주방 주문창을 쓴다.");
                Assert.IsNotNull(orderPanel.Find("OrderViewport/Details/CookingHeading"));
                var board = orderPanel.GetComponent<SchoolOrderBoard>();
                Assert.That(board.TutorialChangesRow.GetComponent<Text>().text, Does.Contain("양파 빼기").And.Contain("치즈 1개 추가"));
                var orderBounds=DeliveryUiLayout.Bounds(orderPanel,root);
                var cardBounds=DeliveryUiLayout.Bounds(card,root);
                Assert.Greater(cardBounds.xMin,orderBounds.xMax);
                Assert.That(cardBounds.yMax,Is.EqualTo(orderBounds.yMax).Within(.5f));
                Assert.That(cardBounds.yMin,Is.EqualTo(orderBounds.yMin).Within(.5f));
                var arrow=((Image)Field(guide,"targetArrow")).rectTransform;
                var camera=Find("BurgerAssemblyOverlay").GetComponentInChildren<Camera>();
                var guideCanvas=guide.GetComponent<Canvas>();
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root,camera.WorldToScreenPoint((Vector3)assembly.GetType().GetProperty("TutorialTargetPosition").GetValue(assembly)),guideCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:guideCanvas.worldCamera,out var target);
                Assert.IsFalse(DeliveryUiLayout.Bounds(card, root).Contains(target), "안내 창이 다음 재료를 가리지 않는다.");
                MarkerPointsAt(guide,new Rect(target,Vector2.zero),false);
                Assert.That(Mathf.DeltaAngle(arrow.localEulerAngles.z,-90),Is.EqualTo(0).Within(.01),"모든 실제 다음 재료는 위에서 아래로 안내");
                // 재료 이름은 안내 카드 제목에 있으므로 화살표만 표시하고 주문창을 가리지 않는다.
                Assert.IsFalse(((RectTransform)Field(guide,"targetLabelPanel")).gameObject.activeSelf);
                Assert.IsFalse(DeliveryUiLayout.Bounds(arrow,root).Overlaps(DeliveryUiLayout.Bounds(orderPanel,root)),"다음 재료 화살표가 주문창을 가리지 않는다.");
                Assert.IsFalse(DeliveryUiLayout.Bounds(arrow,root).Overlaps(DeliveryUiLayout.Bounds(card,root)),"다음 재료 화살표와 조립 안내 사이에 여백을 둔다.");
            }
            Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        }
        Assert.IsTrue((bool)assembly.GetType().GetProperty("TutorialRecipeReady").GetValue(assembly));
        var finish=(Button)assembly.GetType().GetProperty("TutorialFinishButton").GetValue(assembly);
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            yield return null;yield return null;MarkerPointsAt(guide,DeliveryUiLayout.ImageBounds(finish.image,root));
            var hint=(Text)Field(guide,"shortcutHint");
            var arrow=(Image)Field(guide,"targetArrow");
            var hintBounds=DeliveryUiLayout.Bounds(hint.rectTransform,root);
            Assert.Greater(hintBounds.xMin,DeliveryUiLayout.Bounds((RectTransform)hud.ordersPanel.transform,root).xMax);
            Assert.Less(hintBounds.xMax,DeliveryUiLayout.Bounds((RectTransform)finish.transform,root).xMin);
            Assert.IsFalse(hintBounds.Overlaps(DeliveryUiLayout.Bounds(arrow.rectTransform,root)));
            Inside(hintBounds,DeliveryUiLayout.Bounds(card,root));
            Assert.Greater(guide.GetComponent<Canvas>().sortingOrder,finish.GetComponentInParent<Canvas>().sortingOrder);
            Assert.IsFalse(guide.GetComponent<GraphicRaycaster>().enabled);

        }
        finish.onClick.Invoke();yield return null;
        Assert.IsTrue((bool)assembly.GetType().GetProperty("TutorialExitReady").GetValue(assembly));
        var back=(Button)assembly.GetType().GetProperty("TutorialBackButton").GetValue(assembly);
        Assert.IsTrue(back.interactable);MarkerPointsAt(guide,DeliveryUiLayout.ImageBounds(back.image,root));
        back.onClick.Invoke();yield return null;
        Assert.IsFalse(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(c=>c.GetType().Name=="BurgerAssemblyOverlay"));
        Assert.IsNotNull(Call(inventory,"GetBurger",0));
    }
    [UnityTest] public IEnumerator PackingIconsUseActualRecipesInTheFixedDetailsArea()
    {
        yield return new EnterPlayMode();yield return PackingJourney();yield return new ExitPlayMode();
    }
    static IEnumerator PackingJourney()
    {
        yield return StartTutorial();
        // 이 검사는 포장 화면의 배치를 검증하므로 실제 포장 허용 단계까지 관측값을 공급한다.
        var flow = GameFlowController.Instance;
        PrepareTutorialAssembly(flow);
        var prepared = new TutorialGuideObservation { burgers=1, packingFoods=3 };
        for (int guard = 0; flow.TutorialGuide.Step != TutorialGuideStep.PackBag; guard++)
        {
            Assert.Less(guard, 10, flow.TutorialGuide.Step.ToString());
            Assert.IsTrue(flow.ObserveTutorialGuide(prepared));
        }
        var packing=Find("PackingController");var state=(PackingState)packing.GetType().GetProperty("State").GetValue(packing);
        var source=new KitchenInventoryState(20);
        var layers=new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Cheese,BurgerIngredient.Cheese,BurgerIngredient.TopBun};
        for(int i=0;i<11;i++)Assert.IsTrue(source.TryAddBurger(new BurgerRecipe(layers),n=>true));
        source.TryAdd(FoodItem.FrenchFries);source.TryAdd(FoodItem.ZeroColaCan);state.Deposit(source);
        var player=Find("PlayerMovement");var table=(Vector3)Field(packing,"table");
        player.GetComponent<Rigidbody2D>().simulated=false;
        player.transform.position=new Vector3(table.x,player.transform.position.y,0);
        Assert.AreEqual(TutorialGuideStep.PackBag, flow.TutorialGuide.Step);
        Assert.IsTrue((bool)Call(packing,"SetOpen",true), $"포장대 입력 준비: loading={GameplayLoadingBridge.IsLoading}, timeScale={Time.timeScale}");
        yield return null;
        var view=Find("PackingView");var guide=Find("GuidedKitchenTutorial");var info=(RectTransform)Field(view,"foodDetailsPanel");var root=(RectTransform)info.parent;
        var slots=(Button[])Field(view,"foodSlots");var names=(Text[])Field(view,"detailNames");var counts=(Text[])Field(view,"detailCounts");var icons=(Image[])Field(view,"detailIcons");
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            GameObject.Find("PreviousPage").GetComponent<Button>().onClick.Invoke();
            var topEdges=new System.Collections.Generic.List<float>();
            foreach(int slot in new[]{0,10,20}) {
                Call(view,"ShowFoodDetails",slot);yield return null;yield return null;Canvas.ForceUpdateCanvases();
                var bounds=DeliveryUiLayout.Bounds(info,root);Inside(bounds,root.rect);topEdges.Add(bounds.yMax);
                var inventory=((GameObject)Field(view,"panel")).transform as RectTransform;
                Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(inventory,root)),"상세 창이 음식/포장 버튼을 가리지 않음");
                if(DeliveryUiLayout.Visible(DeliveryUiLayout.GuideCard))Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(DeliveryUiLayout.GuideCard,root)),"튜토리얼 카드 영역 확보");
                if(slot==0) {
                    int cheese=Array.FindIndex(names,t=>t.gameObject.activeSelf && t.text=="치즈");Assert.GreaterOrEqual(cheese,0);Assert.AreEqual("× 2",counts[cheese].text);
                    Assert.IsFalse(names.Any(t=>t.gameObject.activeSelf && t.text=="양파"));
                    foreach(var icon in icons.Where(i=>i.gameObject.activeInHierarchy)){Assert.IsNotNull(icon.sprite);Assert.IsTrue(icon.preserveAspect);}
                }
            }
            Assert.AreEqual(topEdges[0],topEdges[1],.25f);
            Assert.AreEqual(topEdges[1],topEdges[2],.25f);
            slots[0].onClick.Invoke();Assert.IsTrue(info.gameObject.activeSelf);
            GameObject.Find("NextPage").GetComponent<Button>().onClick.Invoke();Assert.IsFalse(info.gameObject.activeSelf);
            Call(view,"ShowFoodDetails",0);Assert.IsTrue(info.gameObject.activeSelf);
        }
        Assert.IsTrue((bool)Call(packing,"SetOpen",false));Assert.IsFalse(info.gameObject.activeSelf);Assert.AreEqual(13,state.Count);
    }
    [UnityTest] public IEnumerator DeliveryGuideReceiptMinimapAndResultsUseAvailableSpace()
    {
        yield return new EnterPlayMode();yield return DeliveryJourney();yield return new ExitPlayMode();
    }
    static IEnumerator DeliveryJourney()
    {
        yield return StartTutorial();var flow=GameFlowController.Instance;var run=Stage1Run.Instance;
        Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && flow.CanAcceptActions);yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var guide=Find("GuidedKitchenTutorial");
        yield return TutorialTestActions.AcceptChefLine("어디로 가야 했더라?");
        Assert.IsTrue(run.hud.ToggleOrders());
        yield return null;
        Assert.IsTrue(run.hud.ToggleOrders());
        yield return TutorialTestActions.AcceptChefLine("튜토리얼 주택이구나?");
        var arrow=(Image)Field(guide,"targetArrow");var card=(GameObject)Field(guide,"panel");var canvas=(RectTransform)guide.transform;
        var camera=Camera.main;var originalCamera=camera.transform.position;
        var followers=camera.GetComponents<MonoBehaviour>();var followerStates=followers.Select(c=>c.enabled).ToArray();
        foreach(var follower in followers)follower.enabled=false;
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            camera.transform.position=new Vector3(c.doorstep.position.x,originalCamera.y,originalCamera.z);yield return null;yield return null;
            Assert.IsTrue((bool)Field(guide,"doorVisible"));Assert.That(Mathf.DeltaAngle(arrow.rectTransform.localEulerAngles.z,-90),Is.EqualTo(0).Within(.01));
            Assert.Greater(Vector2.Distance(c.player.position,c.doorstep.position),c.doorRadius,"상호작용 거리와 무관한 문 가시성");
            var fixedCard=DeliveryUiLayout.Bounds(card.transform as RectTransform,canvas);
            Assert.That(canvas.rect.yMax-fixedCard.yMax,Is.EqualTo(24).Within(.5f));
            Assert.That(fixedCard.center.x, Is.EqualTo(canvas.rect.center.x).Within(.5f));
            Inside(DeliveryUiLayout.Bounds(arrow.rectTransform,canvas),canvas.rect);
            camera.transform.position=new Vector3(c.doorstep.position.x-camera.orthographicSize*camera.aspect-.15f,originalCamera.y,originalCamera.z);yield return null;yield return null;
            Assert.IsTrue((bool)Field(guide,"doorVisible"),"일부가 보이는 현관은 방향 표시로 바뀌지 않음");
            Assert.That(Mathf.DeltaAngle(arrow.rectTransform.localEulerAngles.z,-90),Is.EqualTo(0).Within(.01));
            camera.transform.position=new Vector3(c.doorstep.position.x-camera.orthographicSize*camera.aspect-2,originalCamera.y,originalCamera.z);yield return null;yield return null;
            Assert.IsFalse((bool)Field(guide,"doorVisible"));Assert.Less(Mathf.Abs(Mathf.DeltaAngle(arrow.rectTransform.localEulerAngles.z,0)),45);
            Assert.That(DeliveryUiLayout.Bounds(card.transform as RectTransform,canvas).center.x,Is.EqualTo(fixedCard.center.x).Within(.5f),"안내 대상/카메라 이동은 상단 고정 카드를 움직이지 않음");
        }
        camera.transform.position=originalCamera;for(int i=0;i<followers.Length;i++)followers[i].enabled=followerStates[i];
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;yield return null;
        c.SendMessage("OpenOrder");yield return null;yield return null;
        Assert.IsTrue(Stage1Run.Instance.hud.ordersPanel.activeInHierarchy);
        Assert.IsTrue(c.RequestsRead);Assert.IsFalse(c.NeedsReceiptCloseGuide);
        Assert.IsFalse(c.view.receiptButton.gameObject.activeSelf);
        StringAssert.DoesNotContain("영수증",((Text)Field(guide,"instruction")).text);
        c.Close();yield return null;
        c.OpenTravelReceipt();c.view.receiptEntry.onClick.Invoke();yield return null;
        Assert.IsFalse(c.ReceiptOpen,"구버전 연결도 영수증 창을 열지 않는다");
        Assert.IsFalse(Stage1Run.Instance.hud.ordersPanel.activeSelf);
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;yield return null;yield return null;
        Assert.IsFalse(DeliveryUiLayout.Bounds(arrow.rectTransform,canvas).Overlaps(DeliveryUiLayout.Bounds(c.view.prompt.transform as RectTransform,canvas)),"현관 F 안내와 지붕 화살표 간격");
        c.SendMessage("OpenOrder");yield return null;
        Assert.IsTrue(c.firstPerson.IsOpen);Assert.IsNull(Object.FindFirstObjectByType<DeliveryMinimap>());
        c.Close();
        Assert.IsNull(Object.FindFirstObjectByType<DeliveryMinimap>());Assert.IsTrue(c.RequestsRead);
        var meal=new Meal();meal.foods.Add(new Amount("burger","햄버거"));meal.foods.Add(new Amount("zero-cola","제로 콜라"));meal.foods.Add(new Amount("fries","감자튀김"));
        meal.burgers.Add(new Burger {ingredients={new Amount("bun","빵",2),new Amount("cheese","치즈",2),new Amount("patty","패티"),new Amount("ketchup","케첩"),new Amount("mustard","머스터드"),new Amount("mayonnaise","마요네즈"),new Amount("toycar","장난감 자동차"),new Amount("kimchi","김치"),new Amount("doenjang","된장"),new Amount("tofu","두부"),new Amount("seaweed","김")}});
        var bag=new Bag {id="actual-layout",contents=meal};
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            c.view.ShowTooltip(bag);yield return null;yield return null;Canvas.ForceUpdateCanvases();
            var background=c.view.tooltip.GetComponent<Image>();
            InArt(c.view.contentsTitle.rectTransform,background,new Rect(128,278,805,72));
            InArt(c.view.contents.foodContent.parent as RectTransform,background,new Rect(125,503,810,235));
            InArt(c.view.contents.burgerLabel.rectTransform,background,new Rect(230,920,600,64));
            InArt(c.view.contents.scroll.viewport,background,new Rect(125,993,810,308));
            Assert.IsFalse(DeliveryUiLayout.Bounds(card.transform as RectTransform,canvas).Overlaps(DeliveryUiLayout.Bounds(background.rectTransform,canvas)));
            foreach(var row in c.view.contents.rows.Where(r=>r.root.activeInHierarchy)) {
                var label=DeliveryUiLayout.Bounds(row.label.rectTransform,canvas);
                Assert.IsFalse(label.Overlaps(DeliveryUiLayout.Bounds(row.quantity.rectTransform,canvas)));
                Assert.IsFalse(label.Overlaps(DeliveryUiLayout.Bounds(row.icon.rectTransform,canvas)));
                Assert.IsTrue(row.icon.enabled, row.label.text);
                Assert.IsNotNull(row.icon.sprite, row.label.text);
                Assert.IsFalse(row.status != null && row.status.gameObject.activeSelf, row.label.text);
                Assert.IsNotEmpty(row.label.text,"실제 재료 이름을 텍스트로 표시한다");
            }
        }
        var oversized = new Meal();
        for (int i = 0; i < 6; i++) oversized.burgers.Add(meal.burgers[0]);
        c.view.contents.Show(oversized);
        c.view.contents.LayoutArtwork(c.view.tooltip.GetComponent<Image>());
        Assert.IsTrue(c.view.contents.next.gameObject.activeSelf);
        Assert.IsTrue(c.view.contents.next.interactable);
        c.view.contents.next.onClick.Invoke();
        Assert.Greater(c.view.contents.content.anchoredPosition.y, 0);
        Assert.IsTrue(c.view.contents.previous.interactable);
        c.view.HideTooltip();
        Assert.IsTrue(run.TryReceiveCookedBag(bag,run.AttemptToken));
        c.SendMessage("OpenOrder");yield return null;c.ChooseDelivery(DeliveryAction.Door);c.SelectBag(bag.id);
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            yield return null;yield return null;
            var focus=c.view.contents.IngredientsGuideBounds(canvas);MarkerPointsAt(guide,focus);
            Assert.IsFalse(focus.Overlaps(DeliveryUiLayout.Bounds(c.view.contents.foodContent.parent as RectTransform,canvas)));
            Inside(DeliveryUiLayout.Bounds(c.view.contents.scroll.viewport,canvas),focus);
            Inside(DeliveryUiLayout.Bounds(c.view.contents.burgerLabel.rectTransform,canvas),focus);
            string ingredientsBeforeHover=string.Join("|",c.view.contents.rows.Where(r=>r.root.activeInHierarchy).Select(r=>r.label.text+r.quantity.text));
            c.view.contents.InspectFood("zero-cola");c.view.contents.ClearFoodHover("zero-cola");yield return null;
            Assert.AreEqual(ingredientsBeforeHover,string.Join("|",c.view.contents.rows.Where(r=>r.root.activeInHierarchy).Select(r=>r.label.text+r.quantity.text)));
        }
        c.OpenConfirmation();yield return null;yield return null;
        MarkerPointsAt(guide,DeliveryUiLayout.ImageBounds(c.view.primary.image,canvas), outline: false);
        c.Close();
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            c.view.ShowReaction(ManyReasons(),"확인해 주세요.",false);c.view.ShowDeliveryOutcome(ManyReasons(),"주문에 맞게 음식을 다시 준비해 주세요.");
            yield return null;yield return null;Canvas.ForceUpdateCanvases();
            StringAssert.Contains("음식 — 실패",c.view.body.text);StringAssert.Contains("배달 조건 — 성공",c.view.body.text);
            // 튜토리얼 결과도 1~5스테이지와 같은 두꺼운 결과 원화를 회색으로 표시한다. 제목은 원화에 포함되어 있다.
            Assert.IsFalse(c.view.title.gameObject.activeSelf);
            var artwork=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            var muted=(Material)typeof(DeliveryArtAssets).GetProperty("TutorialPanelMaterial",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(artwork);
            Assert.AreSame(c.view.assetPack.resultPanel,c.view.window.GetComponent<Image>().sprite);
            Assert.AreSame(muted,c.view.window.GetComponent<Image>().material);
            var window = (RectTransform)c.view.window.transform;
            Inside(DeliveryUiLayout.Bounds((RectTransform)c.view.resultScroll.transform, window), window.rect);
            c.view.primaryLabel.text="주방에서 다시 준비하기";
            Assert.LessOrEqual(c.view.primaryLabel.preferredHeight,c.view.primaryLabel.rectTransform.rect.height+1);
            var root=(RectTransform)c.view.transform;Inside(DeliveryUiLayout.Bounds(c.view.window.transform as RectTransform,root),root.rect);
            var button=DeliveryUiLayout.Bounds(c.view.primary.transform as RectTransform,root);Inside(button,root.rect);
            Assert.Greater(c.view.body.rectTransform.rect.height,c.view.resultScroll.viewport.rect.height,"사유가 많으면 상세 영역만 스크롤");
            Assert.IsFalse(button.Overlaps(DeliveryUiLayout.Bounds(c.view.resultScroll.transform as RectTransform,root)));
            Assert.IsFalse(button.Overlaps(DeliveryUiLayout.Bounds(c.view.message.rectTransform,root)));
        }
        c.view.Hide();
    }
    [UnityTearDown] public IEnumerator Cleanup(){GameplayLoadingBridge.SceneLoader=null;if(Application.isPlaying)yield return new ExitPlayMode();}
}
