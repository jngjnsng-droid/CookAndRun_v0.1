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
        float deadline=Time.realtimeSinceStartup+35;
        while(!ready() && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsTrue(ready(),"씬/표시 준비 시간 초과");
    }
    static IEnumerator StartTutorial()
    {
        GameplayLoadingBridge.SceneLoader=Load;Assert.IsTrue(GameFlowController.EnsureExists().StartTutorialGame());yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && GameFlowController.Instance.CanAcceptActions);yield return null;
        Stage1Run.Instance.hud?.CloseOrders();
    }
    sealed class LayoutSize:IDisposable
    {
        readonly Camera camera;readonly RenderTexture oldTarget,target;
        readonly Canvas[] canvases;readonly RenderMode[] modes;readonly Camera[] cameras;readonly float[] planes,scales;
        readonly CanvasScaler[] scalers;readonly bool[] enabled;
        public LayoutSize(int width,int height)
        {
            camera=Camera.main;oldTarget=camera.targetTexture;target=new RenderTexture(width,height,0);camera.targetTexture=target;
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
            Assert.That(frame.xMin,Is.EqualTo(focus.xMin-6).Within(.1));Assert.That(frame.xMax,Is.EqualTo(focus.xMax+6).Within(.1));
            Assert.That(frame.yMin,Is.EqualTo(focus.yMin-6).Within(.1));Assert.That(frame.yMax,Is.EqualTo(focus.yMax+6).Within(.1));
        }
    }
    [UnityTest] public IEnumerator AssemblyGuideStaysAboveButtonsWithoutExtraDraftTabs()
    {
        yield return new EnterPlayMode();yield return AssemblyJourney();yield return new ExitPlayMode();
    }
    static IEnumerator AssemblyJourney()
    {
        yield return StartTutorial();
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Cooking.BurgerAssemblyOverlay")).First(t=>t!=null);
        Assert.IsTrue((bool)type.GetMethod("TryOpen").Invoke(null,null));yield return null;yield return null;
        var assembly=Find("BurgerAssemblyController");var guide=Find("GuidedKitchenTutorial");
        var tabs=(RectTransform)assembly.GetType().GetProperty("DraftControls").GetValue(assembly);
        var card=((GameObject)Field(guide,"panel")).transform as RectTransform;var root=guide.transform as RectTransform;
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            yield return null;yield return null;Canvas.ForceUpdateCanvases();
            Rect cardBounds=DeliveryUiLayout.Bounds(card,root);
            Assert.IsNull(tabs,"튜토리얼은 한 버거만 연습하므로 본편 초안 탭을 숨긴다.");
            Assert.Greater(cardBounds.center.y,0);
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
        var inventory=Find("KitchenPattyInventory");
        Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));
        Call(inventory,"MoveAllCookedPattiesTo",Field(assembly,"stock"));
        for(int i=0;i<30 && !(bool)assembly.GetType().GetProperty("TutorialRecipeReady").GetValue(assembly);i++) {
            int next=(int)assembly.GetType().GetProperty("NextTutorialIngredientIndex").GetValue(assembly);
            Call(assembly,"SelectIngredient",next-(int)Field(assembly,"selectedIngredientIndex"));
            foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
                yield return null;yield return null;
                var arrow=((Image)Field(guide,"targetArrow")).rectTransform;
                var camera=Find("BurgerAssemblyOverlay").GetComponentInChildren<Camera>();
                var guideCanvas=guide.GetComponent<Canvas>();
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root,camera.WorldToScreenPoint((Vector3)assembly.GetType().GetProperty("TutorialTargetPosition").GetValue(assembly)),guideCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:guideCanvas.worldCamera,out var target);
                MarkerPointsAt(guide,new Rect(target,Vector2.zero),false);
                Assert.That(Mathf.DeltaAngle(arrow.localEulerAngles.z,-90),Is.EqualTo(0).Within(.01),"모든 실제 다음 재료는 위에서 아래로 안내");
                var label=DeliveryUiLayout.Bounds((RectTransform)Field(guide,"targetLabelPanel"),root);
                Assert.Greater(label.yMin,DeliveryUiLayout.Bounds(arrow,root).yMax);Inside(label,root.rect);
                Assert.IsFalse(label.Overlaps(DeliveryUiLayout.Bounds(tabs,root)));
            }
            Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        }
        Assert.IsTrue((bool)assembly.GetType().GetProperty("TutorialRecipeReady").GetValue(assembly));
        var finish=(Button)assembly.GetType().GetProperty("TutorialFinishButton").GetValue(assembly);
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            yield return null;yield return null;MarkerPointsAt(guide,DeliveryUiLayout.ImageBounds(finish.image,root));
            Assert.Greater(guide.GetComponent<Canvas>().sortingOrder,finish.GetComponentInParent<Canvas>().sortingOrder);
            Assert.IsFalse(guide.GetComponent<GraphicRaycaster>().enabled);
            Assert.IsFalse(DeliveryUiLayout.Bounds(((Image)Field(guide,"targetArrow")).rectTransform,root).Overlaps(DeliveryUiLayout.Bounds(tabs,root)));
        }
        finish.onClick.Invoke();
        yield return null;
        Assert.IsFalse(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(c=>c.GetType().Name=="BurgerAssemblyOverlay"));
        Assert.IsNotNull(Call(inventory,"GetBurger",0));
    }
    [UnityTest] public IEnumerator PackingIconsUseActualRecipesAndFollowEachSlot()
    {
        yield return new EnterPlayMode();yield return PackingJourney();yield return new ExitPlayMode();
    }
    static IEnumerator PackingJourney()
    {
        yield return StartTutorial();
        var packing=Find("PackingController");var state=(PackingState)packing.GetType().GetProperty("State").GetValue(packing);
        var source=new KitchenInventoryState(20);
        var layers=new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Cheese,BurgerIngredient.Cheese,BurgerIngredient.TopBun};
        for(int i=0;i<11;i++)Assert.IsTrue(source.TryAddBurger(new BurgerRecipe(layers),n=>true));
        source.TryAdd(FoodItem.FrenchFries);source.TryAdd(FoodItem.ZeroColaCan);state.Deposit(source);
        var player=Find("PlayerMovement");var table=(Vector3)Field(packing,"table");player.transform.position=new Vector3(table.x,player.transform.position.y,0);
        yield return null;Assert.IsTrue((bool)Call(packing,"SetOpen",true));yield return null;
        var view=Find("PackingView");var guide=Find("GuidedKitchenTutorial");var info=(RectTransform)Field(view,"foodDetailsPanel");var root=(RectTransform)info.parent;
        var slots=(Button[])Field(view,"foodSlots");var names=(Text[])Field(view,"detailNames");var counts=(Text[])Field(view,"detailCounts");var icons=(Image[])Field(view,"detailIcons");
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            GameObject.Find("PreviousPage").GetComponent<Button>().onClick.Invoke();
            var centers=new System.Collections.Generic.List<float>();
            foreach(int slot in new[]{0,10,20}) {
                Call(view,"ShowFoodDetails",slot);yield return null;yield return null;Canvas.ForceUpdateCanvases();
                var bounds=DeliveryUiLayout.Bounds(info,root);Inside(bounds,root.rect);centers.Add(bounds.center.y);
                var inventory=((GameObject)Field(view,"panel")).transform as RectTransform;
                Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(inventory,root)),"상세 창이 음식/포장 버튼을 가리지 않음");
                if(DeliveryUiLayout.Visible(DeliveryUiLayout.GuideCard))Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(DeliveryUiLayout.GuideCard,root)),"튜토리얼 카드 영역 확보");
                if(slot==0) {
                    int cheese=Array.FindIndex(names,t=>t.gameObject.activeSelf && t.text=="치즈");Assert.GreaterOrEqual(cheese,0);Assert.AreEqual("× 2",counts[cheese].text);
                    Assert.IsFalse(names.Any(t=>t.gameObject.activeSelf && t.text=="양파"));
                    foreach(var icon in icons.Where(i=>i.gameObject.activeInHierarchy)){Assert.IsNotNull(icon.sprite);Assert.IsTrue(icon.preserveAspect);}
                }
            }
            Assert.Greater(Mathf.Abs(centers[0]-centers[1]),16);Assert.Greater(Mathf.Abs(centers[1]-centers[2]),16);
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
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var guide=Find("GuidedKitchenTutorial");var map=Object.FindFirstObjectByType<DeliveryMinimap>();
        var arrow=(Image)Field(guide,"targetArrow");var card=(GameObject)Field(guide,"panel");var canvas=(RectTransform)guide.transform;
        var camera=Camera.main;var originalCamera=camera.transform.position;
        var followers=camera.GetComponents<MonoBehaviour>();var followerStates=followers.Select(c=>c.enabled).ToArray();
        foreach(var follower in followers)follower.enabled=false;
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            camera.transform.position=new Vector3(c.doorstep.position.x,originalCamera.y,originalCamera.z);yield return null;yield return null;
            Assert.IsTrue((bool)Field(guide,"doorVisible"));Assert.That(Mathf.DeltaAngle(arrow.rectTransform.localEulerAngles.z,-90),Is.EqualTo(0).Within(.01));
            Assert.Greater(Vector2.Distance(c.player.position,c.doorstep.position),c.doorRadius,"상호작용 거리와 무관한 문 가시성");
            Assert.IsFalse(DeliveryUiLayout.Bounds(card.transform as RectTransform,canvas).Overlaps(DeliveryUiLayout.Bounds(map.panel,canvas)));
            var fixedCard=DeliveryUiLayout.Bounds(card.transform as RectTransform,canvas);
            Assert.That(canvas.rect.xMax-fixedCard.xMax,Is.EqualTo(20).Within(.5f));
            Inside(DeliveryUiLayout.Bounds(arrow.rectTransform,canvas),canvas.rect);
            camera.transform.position=new Vector3(c.doorstep.position.x-camera.orthographicSize*camera.aspect-.15f,originalCamera.y,originalCamera.z);yield return null;yield return null;
            Assert.IsTrue((bool)Field(guide,"doorVisible"),"일부가 보이는 현관은 방향 표시로 바뀌지 않음");
            Assert.That(Mathf.DeltaAngle(arrow.rectTransform.localEulerAngles.z,-90),Is.EqualTo(0).Within(.01));
            camera.transform.position=new Vector3(c.doorstep.position.x-camera.orthographicSize*camera.aspect-2,originalCamera.y,originalCamera.z);yield return null;yield return null;
            Assert.IsFalse((bool)Field(guide,"doorVisible"));Assert.Less(Mathf.Abs(Mathf.DeltaAngle(arrow.rectTransform.localEulerAngles.z,0)),45);
            Assert.That(DeliveryUiLayout.Bounds(card.transform as RectTransform,canvas).center.x,Is.EqualTo(fixedCard.center.x).Within(.5f),"안내 대상/카메라 이동은 우측 고정 카드를 움직이지 않음");
        }
        camera.transform.position=originalCamera;for(int i=0;i<followers.Length;i++)followers[i].enabled=followerStates[i];
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;yield return null;
        c.SendMessage("OpenOrder");yield return null;yield return null;
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            yield return null;yield return null;
            var focus=DeliveryUiLayout.ImageBounds(c.view.receiptButton.image,canvas);
            var badge=DeliveryUiLayout.Bounds(c.view.receiptOrderBadge.rectTransform,canvas);
            focus=Rect.MinMaxRect(Mathf.Min(focus.xMin,badge.xMin),Mathf.Min(focus.yMin,badge.yMin),Mathf.Max(focus.xMax,badge.xMax),Mathf.Max(focus.yMax,badge.yMax));
            MarkerPointsAt(guide,focus);
            Assert.Less(arrow.rectTransform.anchoredPosition.y,focus.yMin);
            Assert.That(Mathf.DeltaAngle(arrow.rectTransform.localEulerAngles.z,90),Is.EqualTo(0).Within(.01));
            Assert.Less(focus.yMin-DeliveryUiLayout.Bounds(arrow.rectTransform,canvas).yMax,15,"버튼 바로 아래의 짧은 화살촉 간격");
        }
        c.Close();yield return null;
        c.OpenTravelReceipt();yield return null;
        Assert.IsFalse(c.RequestsRead,"목록만 열면 미확인");
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            yield return null;yield return null;Canvas.ForceUpdateCanvases();
            var background=c.view.receiptPanel.GetComponent<Image>();
            InArt(c.view.receiptCount.rectTransform,background,new Rect(145,300,770,70));
            InArt(c.view.receiptList.transform as RectTransform,background,new Rect(145,415,770,855));
            Assert.IsFalse(DeliveryUiLayout.Bounds(card.transform as RectTransform,canvas).Overlaps(DeliveryUiLayout.Bounds(background.rectTransform,canvas)));
            Assert.IsFalse(DeliveryUiLayout.Bounds(c.view.receiptCount.rectTransform,canvas).Overlaps(DeliveryUiLayout.Bounds(c.view.receiptEntry.transform as RectTransform,canvas)));
            c.view.receiptEntry.onClick.Invoke();yield return null;yield return null;
            InArt(c.view.receipt.orderNumber.rectTransform,c.view.receiptImage,new Rect(355,268,550,48));
            InArt(c.view.receipt.destination.rectTransform,c.view.receiptImage,new Rect(355,350,550,48));
            InArt(c.view.receipt.requestScroll.transform as RectTransform,c.view.receiptImage,new Rect(105,1320,810,124));
            c.OpenTravelReceipt();yield return null;
        }
        c.view.receiptEntry.onClick.Invoke();yield return null;yield return null;
        Assert.IsTrue(c.RequestsRead);Assert.IsTrue(c.NeedsReceiptCloseGuide);
        Assert.AreEqual("X를 눌러 영수증 창을 닫아 주세요.",((Text)Field(guide,"instruction")).text);
        MarkerPointsAt(guide,DeliveryUiLayout.ImageBounds(c.view.receiptClose.image,canvas));
        c.view.receiptBack.onClick.Invoke();yield return null;yield return null;
        Assert.IsTrue(c.view.receiptList.activeInHierarchy);Assert.IsTrue(c.NeedsReceiptCloseGuide);
        Assert.AreEqual("X를 눌러 영수증 창을 닫아 주세요.",((Text)Field(guide,"instruction")).text);
        MarkerPointsAt(guide,DeliveryUiLayout.ImageBounds(c.view.receiptClose.image,canvas));
        c.view.CloseReceipts();c.OpenTravelReceipt();yield return null;c.view.receiptEntry.onClick.Invoke();yield return null;
        Assert.IsFalse(c.NeedsReceiptCloseGuide);Assert.IsFalse(arrow.gameObject.activeSelf,"읽은 영수증 재열기에서 재안내 없음");c.view.CloseReceipts();
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;yield return null;yield return null;
        Assert.IsFalse(DeliveryUiLayout.Bounds(arrow.rectTransform,canvas).Overlaps(DeliveryUiLayout.Bounds(c.view.prompt.transform as RectTransform,canvas)),"현관 F 안내와 지붕 화살표 간격");
        c.SendMessage("OpenOrder");yield return null;
        Assert.IsTrue(c.firstPerson.IsOpen);Assert.IsTrue(map.HiddenForFirstPerson);Assert.AreEqual(0,map.panel.GetComponent<CanvasGroup>().alpha);
        var before=map.WorldToNormalized(c.player.position);c.player.position+=Vector3.right*.1f;map.Refresh();
        Assert.AreNotEqual(before,map.WorldToNormalized(c.player.position),"숨김 중 좌표 갱신 유지");c.player.position=c.doorstep.position;c.Close();map.Refresh();
        Assert.IsFalse(map.HiddenForFirstPerson);Assert.IsTrue(DeliveryUiLayout.Visible(map.panel));Assert.IsTrue(c.RequestsRead);
        var meal=new Meal();meal.foods.Add(new Amount("burger","햄버거"));meal.foods.Add(new Amount("zero-cola","제로 콜라"));meal.foods.Add(new Amount("fries","감자튀김"));
        meal.burgers.Add(new Burger {ingredients={new Amount("bun","빵",2),new Amount("cheese","치즈",2),new Amount("patty","패티")}});
        var bag=new Bag {id="actual-layout",contents=meal};
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            c.view.ShowTooltip(bag);yield return null;yield return null;Canvas.ForceUpdateCanvases();
            var background=c.view.tooltip.GetComponent<Image>();
            InArt(c.view.contentsTitle.rectTransform,background,new Rect(128,278,805,72));
            InArt(c.view.contents.foodContent.parent as RectTransform,background,new Rect(125,510,810,210));
            InArt(c.view.contents.burgerLabel.rectTransform,background,new Rect(230,920,600,64));
            InArt(c.view.contents.scroll.viewport,background,new Rect(125,1015,810,272));
            Assert.IsFalse(DeliveryUiLayout.Bounds(card.transform as RectTransform,canvas).Overlaps(DeliveryUiLayout.Bounds(background.rectTransform,canvas)));
            foreach(var row in c.view.contents.rows.Where(r=>r.root.activeInHierarchy)) {
                var label=DeliveryUiLayout.Bounds(row.label.rectTransform,canvas);
                Assert.IsFalse(label.Overlaps(DeliveryUiLayout.Bounds(row.quantity.rectTransform,canvas)));
                Assert.IsFalse(label.Overlaps(DeliveryUiLayout.Bounds(row.icon.rectTransform,canvas)));
                Assert.IsNotNull(row.icon.sprite);
            }
        }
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
        MarkerPointsAt(guide,DeliveryUiLayout.ImageBounds(c.view.primary.image,canvas));
        c.Close();
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720)})using(new LayoutSize(size.x,size.y)) {
            c.view.ShowReaction(ManyReasons(),"확인해 주세요.",false);c.view.ShowDeliveryOutcome(ManyReasons(),"주문에 맞게 음식을 다시 준비해 주세요.");
            yield return null;yield return null;Canvas.ForceUpdateCanvases();
            StringAssert.Contains("음식 — 실패",c.view.body.text);StringAssert.Contains("배달 조건 — 성공",c.view.body.text);Assert.AreEqual("배달 결과",c.view.title.text);
            Assert.IsFalse(c.view.title.gameObject.activeSelf,"에셋의 결과 제목과 중복하지 않음");
            Assert.AreSame(c.view.assetPack.resultPanel,c.view.window.GetComponent<Image>().sprite);Assert.AreSame(c.view.art.button,c.view.primary.image.sprite);
            InArt(c.view.resultScroll.transform as RectTransform,c.view.window.GetComponent<Image>(),new Rect(164,310,826,625));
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
