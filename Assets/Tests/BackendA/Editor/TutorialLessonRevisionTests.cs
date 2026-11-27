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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;

public sealed class TutorialLessonRevisionTests
{
    static Type Runtime(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static Component Find(string name)=>(Component)Object.FindFirstObjectByType(Runtime(name));
    static object Field(object target,string name)=>target.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(target);
    static object Property(object target,string name)=>target.GetType().GetProperty(name).GetValue(target);
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name).Invoke(target,args);
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready,[System.Runtime.CompilerServices.CallerLineNumber]int line=0){float end=Time.realtimeSinceStartup+60;while(!ready() && Time.realtimeSinceStartup<end)yield return null;var flow=GameFlowController.Instance;Assert.IsTrue(ready(),"튜토리얼 단계 준비 시간 초과, 줄="+line+", 씬="+SceneManager.GetActiveScene().name+", 단계="+flow?.TutorialGuide.Step+", 로딩="+flow?.Session.LoadingDepth+", 소개="+flow?.TutorialBriefingConfirmed); }
    static void Capture(string name,int width=1280,int height=720) {
        Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/TutorialPolishValidation/"+name+".png",width,height});
    }
    [Test] public void RulesConfirmedBeforeControlsDoNotRepeatAfterRunning()
    {
        var state=new TutorialGuideState();state.Reset();Assert.IsTrue(state.ConfirmRules());Assert.IsFalse(state.ConfirmRules());
        Assert.IsTrue(state.Observe(new TutorialGuideObservation {orderChecked=true}));
        Assert.IsTrue(state.Observe(new TutorialGuideObservation {walkedDistance=1}));
        Assert.IsTrue(state.Observe(new TutorialGuideObservation {ranDistance=1}));
        Assert.AreEqual(TutorialGuideStep.CookPatty,state.Step);state.Reset();Assert.IsFalse(state.RulesExplained);
        var normal=new GrillSlotState();normal.TryInteract(null);normal.Tick(7.99,8,5);Assert.AreEqual(PattyState.Cooking,normal.State);
        normal.Tick(.01,8,5);Assert.AreEqual(PattyState.Cooked,normal.State);normal.Tick(4.99,8,5);Assert.AreEqual(PattyState.Cooked,normal.State);
        normal.Tick(.02,8,5);Assert.AreEqual(PattyState.Burnt,normal.State);
    }
    [UnityTest] public IEnumerator StoryRulesControlsAndInstantCookingLessonsKeepButtonsAndStationsVisible()
    {
        yield return new EnterPlayMode();
        var original=InputSystem.settings;var settings=Object.Instantiate(original);
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=settings;
        var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        var mouse=InputSystem.AddDevice<Mouse>();mouse.MakeCurrent();
        try {yield return Journey();}
        finally {InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);InputSystem.settings=original;Object.DestroyImmediate(settings);}
        yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(()=>GameObject.Find("TutorialHint")!=null);
        Call(Find("CookAndRun.Opening.KitchenOpening"),"Skip");
        yield return Until(()=>flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
        var opening=Find("CookAndRun.Opening.KitchenOpening");((Button)Property(opening,"OrderReceiptButton")).onClick.Invoke();
        yield return null;yield return null;
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");var panel=(GameObject)Field(guide,"panel");
        Assert.IsNull(GameObject.Find("BeginPractice"));
        Assert.AreEqual(1, panel.GetComponent<CanvasGroup>().alpha);
        var hud = Stage1Run.Instance.hud;
        Capture("OrderIngredients");
        Assert.IsFalse(hud.ToggleOrders(), "재료 설명 도중 E로 닫을 수 없다.");
        yield return PressSpace();
        Assert.AreEqual(1, hud.OrderLessonPage);
        yield return PressSpace();
        Assert.AreEqual(2, hud.OrderLessonPage);
        Assert.IsTrue(hud.ToggleOrders());
        yield return Until(()=>flow.TutorialGuide.Step==TutorialGuideStep.Move);
        yield return null;
        CaptureKeys(guide,TutorialGuideStep.Move,"MovementKeys",true,false,true,false,false);
        CaptureKeys(guide,TutorialGuideStep.Move,"MovementRightKeys",false,true,false,true,false);
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {walkedDistance=1}));yield return null;
        guide.GetType().GetMethod("UpdatePressedKeys",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(guide,new object[]{TutorialGuideStep.Run,false,false,true,false,true});
        var card=(Image)Field(guide,"card");var tint=(Material)Field(guide,"keyTint");
        Assert.AreSame(tint,card.material);Assert.AreEqual(1,tint.GetFloat("_Shift"));
        Assert.AreEqual(1,tint.GetVector("_Pressed").z);
        Assert.AreEqual(0,card.transform.childCount,"원본 키와 다른 비율의 겹침 이미지는 만들지 않는다.");
        Capture("RunningKeys");Capture("RunningKeysSmall",960,540);
        CaptureKeys(guide,TutorialGuideStep.Run,"RunningRightKeys",false,false,false,true,true);
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {ranDistance=1}));
        Assert.AreEqual(TutorialGuideStep.CookPatty,flow.TutorialGuide.Step);yield return null;
        CheckOffscreenArrows(guide);
        var player=Find("PlayerMovement");player.GetComponent<Rigidbody2D>().simulated=false;
        var grill=Find("CookAndRun.Cooking.GrillSystem");var slots=(Array)Field(grill,"slots");var slot=slots.GetValue(0);
        player.transform.position=((Transform)Field(slot,"interactionPoint")).position;yield return null;
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        var model=(GrillSlotState)Field(slot,"model");
        yield return Until(()=>model.State==PattyState.Burnt);
        Assert.That(model.ElapsedSeconds, Is.InRange(1d, 1d+Time.maximumDeltaTime));
        Assert.IsFalse((bool)Call(grill,"TryInteract"), "대사가 끝날 때까지 탄 패티를 치울 수 없다.");
        Assert.IsNull(GameObject.Find("PattyCookingLesson"));
        yield return null; Capture("FirstBurnDialogue");
        yield return PressSpace();
        yield return Until(()=>GameObject.Find("PattyCookingLesson")!=null);
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        Assert.AreEqual(PattyState.Empty,model.State);
        yield return null;
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        double elapsed=model.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.25f);Assert.Greater(model.ElapsedSeconds,elapsed);Assert.AreEqual(PattyState.Cooking,model.State);
        CheckMovementDuringCooking(player,flow);
        flow.SetPaused(true);elapsed=model.ElapsedSeconds;yield return new WaitForSecondsRealtime(.15f);
        Assert.AreEqual(elapsed,model.ElapsedSeconds);Assert.IsFalse(flow.ConfirmTutorialCookingLesson(false));flow.SetPaused(false);yield return null;
        CheckLesson(grill,false);Capture("PattyLesson");Capture("PattyLessonSmall",960,540);
        yield return PressSpace();
        yield return Until(()=>model.State==PattyState.Cooked && flow.CanAcceptActions);
        Assert.IsTrue(flow.TutorialPattyLessonRead);Assert.LessOrEqual(model.ElapsedSeconds,(double)Property(grill,"CookSeconds")+.5);
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        var inventory=Find("CookAndRun.Cooking.KitchenPattyInventory");Assert.AreEqual(1,Property(inventory,"CookedPattyCount"));
        if(flow.TutorialGuide.Step==TutorialGuideStep.CookPatty)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {cookedPatties=1}));
        var tray=Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);Call(inventory,"MoveAllCookedPattiesTo",tray);
        if(flow.TutorialGuide.Step==TutorialGuideStep.StorePatty)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {trayPatties=1}));
        Assert.AreEqual(TutorialGuideStep.FryFries,flow.TutorialGuide.Step);
        var fryer=Find("CookAndRun.Cooking.FryerSystem");var frySlot=((Array)Field(fryer,"slots")).GetValue(0);
        player.transform.position=((Transform)Field(frySlot,"point")).position;yield return null;
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));yield return Until(()=>GameObject.Find("FriesCookingLesson")!=null);
        var fryState=(FryerSlotState)Field(frySlot,"state");elapsed=fryState.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.25f);Assert.Greater(fryState.ElapsedSeconds,elapsed);CheckMovementDuringCooking(player,flow);
        CheckLesson(fryer,true);Capture("FriesLesson");Capture("FriesLessonSmall",960,540);
        yield return PressSpace();yield return Until(()=>fryState.State==PattyState.Cooked && flow.CanAcceptActions);
        Assert.IsTrue(flow.TutorialFriesLessonRead);Assert.AreEqual(0,Call(inventory,"CountOf",FoodItem.FrenchFries),"설명/시간 생략은 음식 지급이 아니다.");
        flow.SetPaused(true);
        double remaining=fryState.CookSeconds+fryState.BurnAfterSeconds-fryState.ElapsedSeconds;
        fryState.Tick(remaining-.01);Assert.AreEqual(PattyState.Cooked,fryState.State);fryState.Tick(.02);Assert.AreEqual(PattyState.Burnt,fryState.State);
        flow.SetPaused(false);yield return null;
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));Assert.AreEqual(0,Call(inventory,"CountOf",FoodItem.FrenchFries));
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));
        yield return new WaitForSecondsRealtime(.3f);Assert.AreEqual(PattyState.Cooking,fryState.State,"이전 Space 입력으로 새 조리가 자동 완성되면 안 된다.");
        yield return Until(()=>fryState.State==PattyState.Cooked);
        Assert.IsNull(GameObject.Find("FriesCookingLesson"));Assert.IsTrue((bool)Call(fryer,"TryInteract"));
        Assert.AreEqual(1,Call(inventory,"CountOf",FoodItem.FrenchFries));
        if(flow.TutorialGuide.Step==TutorialGuideStep.FryFries)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {fries=1}));
        var fridge=Find("CookAndRun.Cooking.RefrigeratorStation");player.transform.position=fridge.transform.position;yield return null;
        Assert.IsTrue((bool)Call(fridge,"TryTakeDrink",3));
        if(flow.TutorialGuide.Step==TutorialGuideStep.TakeDrink)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {drinks=1}));
        Assert.IsTrue((bool)Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));yield return null;yield return null;
        var assembly=Find("CookAndRun.Cooking.BurgerAssemblyController");CheckBalloons();Capture("AssemblyAboveButtons");Capture("AssemblyAboveButtonsSmall",960,540);
        for(int i=0;i<20 && !(bool)Property(assembly,"TutorialRecipeReady");i++) {
            int next=(int)Property(assembly,"NextTutorialIngredientIndex"),selected=(int)Property(assembly,"SelectedIngredientIndex");
            Call(assembly,"SelectIngredient",next-selected);Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        }
        ((Button)Property(assembly,"TutorialFinishButton")).onClick.Invoke();yield return null;
        Assert.IsTrue((bool)Property(assembly,"TutorialExitReady"));
        ((Button)Property(assembly,"TutorialBackButton")).onClick.Invoke();yield return null;
        if(flow.TutorialGuide.Step==TutorialGuideStep.AssembleBurger)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {burgers=1}));
        var packing=Find("CookAndRun.Cooking.PackingController");var table=(Vector3)Field(packing,"table");player.transform.position=new Vector3(table.x,player.transform.position.y,0);yield return null;
        yield return null;
        Assert.IsTrue(((SpriteRenderer)Property(packing,"TutorialDepositPrompt")).forceRenderingOff);
        Assert.IsTrue(((SpriteRenderer)Property(packing,"TutorialOpenPrompt")).forceRenderingOff);
        Capture("PackingStationPrompts",960,540);
        Assert.AreEqual(3,Call(packing,"TryDeposit"));
        if(flow.TutorialGuide.Step==TutorialGuideStep.DepositFoods)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {packingFoods=3}));
        Assert.IsTrue((bool)Call(packing,"SetOpen",true));yield return null;yield return null;
        CheckBalloons();Capture("PackingAboveButtons");Capture("PackingAboveButtonsSmall",960,540);
        var mouse=Mouse.current??InputSystem.AddDevice<Mouse>();
        foreach(var name in new[]{"PackingFood0","PackingFood10","PackingFood20"}) {
            var button=GameObject.Find(name).GetComponent<Button>();
            int index=int.Parse(name.Substring("PackingFood".Length));
            var view=Find("CookAndRun.Cooking.PackingView");
            int source=((int[])Field(view,"slotIndices"))[index];
            Assert.IsFalse((bool)Call(packing,"IsSelected",source));
            yield return Click(mouse,button);
            Assert.IsTrue((bool)Call(packing,"IsSelected",source),"첫 클릭으로 즉시 선택되어야 한다.");
        }
        var packButton=GameObject.Find("PackSelected").GetComponent<Button>();
        Assert.IsNull(((Image)packButton.targetGraphic).sprite);Assert.AreEqual(0,packButton.targetGraphic.color.a);
        Assert.IsTrue(packButton.interactable);Assert.AreEqual(1,packButton.targetGraphic.canvasRenderer.GetColor().a);
        Capture("PackingSelected");
        var packingView=Find("CookAndRun.Cooking.PackingView");
        var layout=packingView.GetType().GetMethod("LayoutFoodDetails",BindingFlags.Instance|BindingFlags.NonPublic);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<200;i++){layout.Invoke(packingView,null);guide.SendMessage("LateUpdate");}
        watch.Stop();Debug.Log("Packing UI stable layout average ms: "+watch.Elapsed.TotalMilliseconds/200);
        Assert.Less(watch.Elapsed.TotalMilliseconds/200,20,"정지 상태 UI 배치가 프레임 예산을 소비하지 않아야 한다.");
        Assert.IsTrue((bool)Call(packing,"TryPackSelected"));Assert.IsTrue((bool)Call(packing,"SetOpen",false));yield return null;
        if(flow.TutorialGuide.Step==TutorialGuideStep.PackBag)Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {packedBags=1}));
        yield return null;CheckBalloons();Capture("DepartureAboveButtons");
    }
    static void CheckMovementDuringCooking(Component player,GameFlowController flow)
    {
        Assert.IsTrue(flow.CanAcceptActions);Assert.AreEqual(0,flow.Session.LoadingDepth);
        var body=player.GetComponent<Rigidbody2D>();
        var field=player.GetType().GetField("moveX",BindingFlags.Instance|BindingFlags.NonPublic);
        field.SetValue(player,1f);player.SendMessage("FixedUpdate");Assert.Greater(body.linearVelocity.x,0,"조리 설명 중 이동 물리를 막지 않는다.");
        field.SetValue(player,0f);player.SendMessage("FixedUpdate");
    }
    [UnityTest] public IEnumerator PattyCooksNaturallyWithoutSpaceAndLessonCloses()
    {
        yield return new EnterPlayMode();yield return NaturalCookingJourney();yield return new ExitPlayMode();
    }
    static IEnumerator NaturalCookingJourney()
    {
        Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(()=>GameObject.Find("TutorialHint")!=null);
        Call(Find("CookAndRun.Opening.KitchenOpening"),"Skip");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
        var opening=Find("CookAndRun.Opening.KitchenOpening");((Button)Property(opening,"OrderReceiptButton")).onClick.Invoke();
        Stage1Run.Instance.hud.CloseOrders();
        yield return Until(()=>flow.TutorialGuide.Step==TutorialGuideStep.Move);
        flow.ObserveTutorialGuide(new TutorialGuideObservation {walkedDistance=1});
        flow.ObserveTutorialGuide(new TutorialGuideObservation {ranDistance=1});yield return null;
        var player=Find("PlayerMovement");player.GetComponent<Rigidbody2D>().simulated=false;
        var grill=Find("CookAndRun.Cooking.GrillSystem");var slot=((Array)Field(grill,"slots")).GetValue(0);
        player.transform.position=((Transform)Field(slot,"interactionPoint")).position;yield return null;
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        yield return Until(()=>((GrillSlotState)Field(slot,"model")).State==PattyState.Burnt);
        Assert.IsTrue(flow.ConfirmTutorialBurn());
        yield return Until(()=>GameObject.Find("PattyCookingLesson")!=null);
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        CheckMovementDuringCooking(player,flow);
        var model=(GrillSlotState)Field(slot,"model");
        yield return Until(()=>model.State==PattyState.Cooked);yield return null;
        Assert.IsFalse(flow.TutorialPattyLessonRead,"Space를 누르지 않았으므로 스킵 요청을 기록하지 않는다.");
        Assert.IsNull(GameObject.Find("PattyCookingLesson"));Assert.IsTrue((bool)Call(grill,"TryInteract"));
    }
    static void CaptureKeys(Component guide,TutorialGuideStep step,string name,bool left,bool right,bool a,bool d,bool shift)
    {
        var card=(Image)Field(guide,"card");var size=card.rectTransform.rect.size;var sprite=card.sprite;
        guide.GetType().GetMethod("UpdatePressedKeys",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(guide,new object[]{step,left,right,a,d,shift});
        Assert.IsTrue(card.preserveAspect);Assert.AreSame(sprite,card.sprite);
        Assert.AreEqual(size,card.rectTransform.rect.size);Assert.AreEqual(0,card.transform.childCount);
        Capture(name);Capture(name+"Small",960,540);
    }
    static void CheckOffscreenArrows(Component guide)
    {
        var camera=Camera.main;var original=camera.transform.position;
        var root=(RectTransform)guide.transform;var arrow=((Image)Field(guide,"targetArrow")).rectTransform;
        try {
            foreach(float offset in new[]{-100f,100f}) {
                camera.transform.position=original+Vector3.right*offset;guide.SendMessage("LateUpdate");
                Assert.IsTrue(arrow.gameObject.activeSelf);
                Assert.AreEqual(root.rect.center.y,arrow.anchoredPosition.y,.1f);
                Assert.AreEqual(-Mathf.Sign(offset),Mathf.Sign(arrow.anchoredPosition.x));
                Assert.IsFalse(((RectTransform)Field(guide,"targetLabelPanel")).gameObject.activeSelf);
                Capture(offset<0?"OffscreenRight":"OffscreenLeft",960,540);
            }
        } finally {camera.transform.position=original;guide.SendMessage("LateUpdate");}
    }
    static IEnumerator PressSpace() {
        var keyboard=Keyboard.current??InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));InputSystem.Update();yield return null;yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return null;
    }
    static IEnumerator Click(Mouse mouse,Button button) {
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;
        var position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        var hits=new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=position},hits);
        Assert.AreSame(button,hits[0].gameObject.GetComponentInParent<Button>(),"음식 첫 클릭을 다른 UI가 가로채지 않아야 한다.");
        foreach(ushort state in new ushort[]{0,1,0}) {
            InputSystem.QueueStateEvent(mouse,new MouseState{position=position,buttons=state});InputSystem.Update();
            EventSystem.current.currentInputModule.Process();yield return null;
        }
    }
    static void CheckBalloons()
    {
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");var root=(RectTransform)guide.transform;
        var panel=((GameObject)Field(guide,"panel")).transform as RectTransform;
        Assert.IsTrue(DeliveryUiLayout.Visible(panel));Assert.Greater(DeliveryUiLayout.Bounds(panel,root).center.y,0,"설명은 UI 위쪽에 둔다.");
        var packing=Find("CookAndRun.Cooking.PackingView");
        if(packing!=null)foreach(var text in packing.GetComponentsInChildren<Text>()) {
            if((text.name!="PackingMessage" && text.name!="PackingCounts") || string.IsNullOrEmpty(text.text) || !DeliveryUiLayout.Visible(text.rectTransform))continue;
            var size=new Vector2(Mathf.Min(text.rectTransform.rect.width,text.preferredWidth),Mathf.Min(text.rectTransform.rect.height,text.preferredHeight));
            var glyph=DeliveryUiLayout.Bounds(text.rectTransform,new Rect(text.rectTransform.rect.center-size*.5f,size),root);
            Assert.IsFalse(DeliveryUiLayout.Bounds(panel,root).Overlaps(glyph),"포장 상태 문구를 가리지 않는다: "+text.name);
            if(text.name=="PackingCounts")Assert.GreaterOrEqual(DeliveryUiLayout.Bounds(panel,root).yMin,glyph.yMax,"포장 안내는 기존 가방 UI 위에 둔다.");
        }
        foreach(var rect in new[]{panel,(RectTransform)Field(guide,"targetLabelPanel")}) {
            if(!DeliveryUiLayout.Visible(rect))continue;
            var bounds=DeliveryUiLayout.Bounds(rect,root);
            foreach(var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if(!button.transform.IsChildOf(rect) && DeliveryUiLayout.Visible(button.transform as RectTransform))
                    Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(button.transform as RectTransform,root)),"안내가 기존 버튼을 가리지 않는다: "+button.name);
        }
    }
    static void CheckLesson(Component station,bool fries)
    {
        var lesson=Find("CookAndRun.Presentation.TutorialCookingLesson");var card=(RectTransform)Property(lesson,"Panel");var root=(RectTransform)lesson.transform;
        var timing=string.Join(" ",card.GetComponentsInChildren<Text>().Select(t=>t.text));
        Assert.IsEmpty(card.GetComponentsInChildren<Button>());StringAssert.Contains("Space · 스킵하기",timing);
        Assert.IsFalse(card.GetComponentsInChildren<Graphic>().Any(g=>g.raycastTarget),"조리 설명이 클릭을 가로채지 않아야 한다.");
        StringAssert.Contains(((double)Property(station,"CookSeconds")).ToString("0.#")+"초",timing);StringAssert.Contains("5초",timing);
        Assert.AreEqual(3,card.GetComponentsInChildren<Image>().Count(i=>i.name.StartsWith("StateImage")));
        Assert.AreEqual(3,card.GetComponentsInChildren<Image>().Count(i=>i.name.StartsWith("Gauge")));
        var bounds=DeliveryUiLayout.Bounds(card,root);Assert.Greater(bounds.center.y,0);
        foreach(var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            if(!button.transform.IsChildOf(card) && DeliveryUiLayout.Visible(button.transform as RectTransform))
                Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(button.transform as RectTransform,root)),"조리 설명이 버튼을 가리지 않는다: "+button.name);
        var camera=Camera.main;var target=(Vector3)Property(station,"TutorialTargetPosition");
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,camera.WorldToScreenPoint(target),null,out var point);
        Assert.IsFalse(bounds.Contains(point),"상단 설명이 실제 조리 기구를 가리지 않는다.");
    }
}
