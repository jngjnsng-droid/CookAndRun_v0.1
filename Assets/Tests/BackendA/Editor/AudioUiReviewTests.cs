using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CookAndRun.Audio;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class AudioUiReviewTests
{
    [SetUp] public void SaveClearProgress()=>StageClearTestState.Save(nameof(AudioUiReviewTests));
    [TearDown] public void RestoreClearProgress()=>StageClearTestState.Restore(nameof(AudioUiReviewTests));
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static object Get(object obj,string name)=>obj.GetType().GetField(name,Flags).GetValue(obj);
    static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,Flags).SetValue(obj,value);
    static object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,Flags).Invoke(obj,args);
    static Type Runtime(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Cooking."+name)).First(t=>t!=null);
    static Component Find(string name)=>Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c=>c.GetType().Name==name);
    static int Played(SoundCue cue)=>((int[])Get(Object.FindFirstObjectByType<GameAudio>(),"playedFrames"))[(int)cue];
    static IEnumerator Load(string scene) {var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;yield return null;yield return null;}
    static IEnumerator Kitchen()
    {
        yield return Load("MainPlay");yield return Load("Stage1_Start");
        float end=Time.realtimeSinceStartup+40;
        while((SceneManager.GetActiveScene().name!="Kitchen"||!Flow.Instance.CanAcceptActions)&&Time.realtimeSinceStartup<end) {
            Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l=>l.isActiveAndEnabled),"one listener throughout the starting/loading scene");
            yield return null;
        }
        Assert.IsTrue(Flow.Instance.CanAcceptActions);
        Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l=>l.isActiveAndEnabled));
        if(Stage1HUD.OpeningOrderPending)Call(Find("KitchenOpening"),"CheckOrder");
        Stage1Run.Instance.hud.CloseOrders();yield return null;
    }

    [Test] public void MergedScenesUseExactlyOneMainBranchBgm()
    {
        var previous=UnityEditor.SceneManagement.EditorSceneManager.GetSceneManagerSetup();
        string[] scenes={"MainPlay","Kitchen","Stage1_Delivery","Tutorial_delivery","Stage_Select"};
        string[] clips={"MainBGM","KitchenBGM","DeliveryBGM","DeliveryBGM","StageSelectBGM"};
        try {
            for(int i=0;i<scenes.Length;i++) {
                var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/"+scenes[i]+".unity");
                var sources=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<AudioSource>(true))
                    .Where(s=>s.gameObject.name=="BGMPlayer").ToArray();
                Assert.AreEqual(1,sources.Length,scenes[i]+" must not double the BGM");
                var source=sources.Single();Assert.IsNotNull(source.clip);
                Assert.AreEqual("Assets/Sprites/Audio/BGM/"+clips[i]+".mp3",UnityEditor.AssetDatabase.GetAssetPath(source.clip));
                Assert.IsTrue(source.enabled && source.gameObject.activeInHierarchy && source.loop && source.playOnAwake);
                Assert.AreEqual(.2f,source.volume,.001f);
            }
        } finally {
            if(previous.Any(s=>s.isLoaded && s.isActive))UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(previous);
            else UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        }
    }

    [UnityTest] public IEnumerator ClickSurvivesBackgroundCuesSelfClosingButtonsAndSubmit()
    {yield return new EnterPlayMode();yield return AudioJourney();yield return new ExitPlayMode();}
    static IEnumerator AudioJourney()
    {
        yield return Load("MainPlay");
        var audio=Object.FindFirstObjectByType<GameAudio>();
        Assert.IsFalse(((AudioListener)Get(audio,"fallbackListener")).enabled,"the menu keeps its own listener");
        var go=new GameObject("Input dispatch verification",typeof(RectTransform),typeof(Button));
        var button=go.GetComponent<Button>();
        var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
        foreach(var cue in new[]{SoundCue.OrderArrived,SoundCue.CookingReady,SoundCue.TimeWarning,SoundCue.TutorialStep,SoundCue.Ingredient,SoundCue.Departure}) {
            yield return null;
            GameAudio.Play(cue);
            ExecuteEvents.Execute(go,pointer,ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go,pointer,ExecuteEvents.pointerClickHandler);
            Call(audio,"LateUpdate");Assert.AreEqual(Time.frameCount,Played(SoundCue.Click),cue.ToString());
        }
        yield return null;
        button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>go.SetActive(false));
        Call(audio,"Update");
        ExecuteEvents.Execute(go,pointer,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go,pointer,ExecuteEvents.pointerClickHandler);
        Assert.IsFalse(go.activeSelf);Call(audio,"LateUpdate");Assert.AreEqual(Time.frameCount,Played(SoundCue.Click));
        yield return null;
        go.SetActive(true);Call(audio,"Update");
        ExecuteEvents.Execute(go,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
        Assert.IsFalse(go.activeSelf);Call(audio,"LateUpdate");Assert.AreEqual(Time.frameCount,Played(SoundCue.Click),"Submit callback disables its button");
        yield return null;
        go.SetActive(true);button.interactable=false;Call(audio,"Update");
        ExecuteEvents.Execute(go,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(go,pointer,ExecuteEvents.pointerClickHandler);
        ExecuteEvents.Execute(go,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
        Call(audio,"LateUpdate");Assert.AreNotEqual(Time.frameCount,Played(SoundCue.Click));
        yield return null;
        GameAudio.QueueClick();GameAudio.Play(SoundCue.BagOpen);Call(audio,"LateUpdate");
        Assert.AreNotEqual(Time.frameCount,Played(SoundCue.Click),"a direct bag-open action replaces its generic click");
        yield return null;
        GameAudio.Play(SoundCue.CookingReady);Assert.Greater(GameAudio.Play(SoundCue.Cancel),0,"background completion cannot silence cancel");
        Assert.AreNotSame(Get(audio,"effects"),Get(audio,"ui"));
        Assert.IsTrue(((AudioSource)Get(audio,"ui")).ignoreListenerPause);
        Object.Destroy(go);
        Call(audio,"OnApplicationQuit");Object.DestroyImmediate(audio.gameObject);
        Assert.AreEqual(0,GameAudio.Play(SoundCue.Cancel));
        Assert.IsNull(Object.FindFirstObjectByType<GameAudio>(),"cleanup callbacks must not recreate audio during shutdown");
    }

    [UnityTest] public IEnumerator AllAssemblyControlsStaySeparateAtSixSizesAndEveryIngredient()
    {yield return new EnterPlayMode();yield return AssemblyJourney();yield return new ExitPlayMode();}
    static IEnumerator AssemblyJourney()
    {
        yield return Kitchen();
        Assert.IsTrue((bool)Runtime("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));yield return null;
        var hud=Object.FindFirstObjectByType<BurgerAssemblyHud>();
        var finish=(RectTransform)Get(hud,"finishButtonRect");var back=(RectTransform)Get(hud,"backButtonRect");
        var assembly=Find("BurgerAssemblyController");
        var prompt=(Image)Get(hud,"ingredientPrompt");
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(523,807),new Vector2Int(1488,371),new Vector2Int(1488,837)})
        for(int ingredient=0;ingredient<10;ingredient++) {
            Set(assembly,"selectedIngredientIndex",ingredient);Call(assembly,"RefreshHighlight");
            AtSize("Assembly-"+size.x+"x"+size.y,size.x,size.y,()=>{
                var root=(RectTransform)hud.transform;
                Rect order=DeliveryUiLayout.Bounds((RectTransform)Stage1Run.Instance.hud.orders.transform,root);
                Rect complete=DeliveryUiLayout.Bounds(finish,root);
                Assert.IsFalse(order.Overlaps(complete),size+" order overlaps finish");
                Assert.IsFalse(order.Overlaps(DeliveryUiLayout.Bounds(back,root)),size+" order overlaps back");
                Assert.GreaterOrEqual(complete.yMin,root.rect.yMin);Assert.LessOrEqual(complete.yMax,root.rect.yMax);
                var controls=new List<RectTransform>{finish,back,prompt.rectTransform,(RectTransform)Stage1Run.Instance.hud.orders.transform};
                var drafts=(RectTransform)Get(hud,"draftControls");
                controls.AddRange(drafts.GetComponentsInChildren<Button>().Select(b=>(RectTransform)b.transform));
                Assert.IsTrue(prompt.enabled,"input hint remains visible");
                for(int i=0;i<controls.Count;i++) {
                    Rect a=DeliveryUiLayout.Bounds(controls[i],root);
                    Assert.GreaterOrEqual(a.xMin,root.rect.xMin-.1f,controls[i].name);
                    Assert.LessOrEqual(a.xMax,root.rect.xMax+.1f,controls[i].name);
                    for(int j=i+1;j<controls.Count;j++)Assert.IsFalse(a.Overlaps(DeliveryUiLayout.Bounds(controls[j],root)),
                        size+" ingredient="+ingredient+" overlap: "+controls[i].name+" / "+controls[j].name);
                }
                var canvas=finish.GetComponentInParent<Canvas>();
                var point=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,finish.TransformPoint(finish.rect.center));
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                Assert.IsNotEmpty(hits);Assert.AreSame(finish.gameObject,hits[0].gameObject.GetComponentInParent<Button>().gameObject,size+" first raycast must reach finish");
            },ingredient==9);
        }
    }

    [UnityTest] public IEnumerator Stage1ClearMarksItsMapNumberAndSurvivesReplay()
    {yield return new EnterPlayMode();yield return ClearJourney();yield return new ExitPlayMode();}
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+40;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"scene/result transition timed out");yield return null;
    }
    static void EarnTarget()
    {
        var flow=Flow.Instance;
        for(int i=0;i<3;i++)Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(flow.Session.RunId,1,"clear-check-"+i,8000)));
        flow.PublishStage1Settlement();
    }
    static IEnumerator ClearJourney()
    {
        yield return Kitchen();var flow=Flow.Instance;
        Assert.IsFalse(flow.IsStageCleared(1));Assert.IsFalse(flow.TryClearStage1());Assert.IsFalse(flow.IsStageCleared(1));
        EarnTarget();
        Assert.IsTrue(flow.TryClearStage1());Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsTrue(flow.IsStageCleared(1));
        Assert.IsFalse(flow.TryClearStage1());Assert.IsFalse(flow.TutorialCleared);
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        var screen=Object.FindFirstObjectByType<StageSelectionScreen>();
        var map=screen.tutorialClearBadge.transform.parent;
        Assert.IsNull(map.Find("Stage1ClearBadge"),"Stage1의 번호/이름표 색상 방식만 사용한다.");
        for(int i=0;i<=5;i++)Assert.AreEqual(i==1,flow.IsStageCleared(i));
        Assert.IsFalse(screen.tutorialClearBadge.activeSelf);
        var button=map.Find("Stage1Button").GetComponent<Button>();
        Assert.IsTrue(button.interactable);Assert.AreEqual(.56f,button.colors.normalColor.r,.001f);
        Assert.AreEqual(2,PlayerPrefs.GetInt("CookAndRun.ClearedStages"),"1번의 성공만 저장한다.");
        AtSize("Stage1Cleared",1280,720,()=>{});
        Assert.IsTrue(flow.TrySelectStage(1));yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        Assert.IsTrue(flow.IsStageCleared(1));
        Assert.IsTrue(flow.ReturnToStageSelection());yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
        yield return null;Assert.AreEqual(.56f,GameObject.Find("Stage1Button").GetComponent<Button>().colors.normalColor.r,.001f);
    }

    [UnityTest] public IEnumerator TimeoutMarksPassingStageAndDoesNotMarkFailure()
    {yield return new EnterPlayMode();yield return TimeoutJourney();yield return new ExitPlayMode();}
    static IEnumerator TimeoutJourney()
    {
        yield return Kitchen();var flow=Flow.Instance;
        flow.Session.AdvanceTime(flow.Session.RemainingSeconds-.001);
        yield return Until(()=>flow.Session.State==SessionState.Result);
        Assert.IsFalse(flow.Session.LastResult.Passed);Assert.IsFalse(flow.IsStageCleared(1));
        Stage1Run.Instance.Retry();yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        EarnTarget();flow.Session.AdvanceTime(flow.Session.RemainingSeconds-.001);
        yield return Until(()=>flow.Session.State==SessionState.Result);
        Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsTrue(flow.IsStageCleared(1));
        Assert.IsFalse(flow.IsStageCleared(-1));Assert.IsFalse(flow.IsStageCleared(6));
    }

    static void Press(Component target,Key key)
    {
        var keyboard=Keyboard.current??InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));InputSystem.Update();
        Assert.IsTrue(keyboard[key].wasPressedThisFrame,"test key was not delivered: "+key);
        Call(target,"Update");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
    }
    [UnityTest] public IEnumerator KeyboardAndWindowActionsPlayOnlyForAcceptedChanges()
    {yield return new EnterPlayMode();yield return ActionsJourney();yield return new ExitPlayMode();}
    static IEnumerator ActionsJourney()
    {
        var settings=InputSystem.settings;var background=settings.backgroundBehavior;var editor=settings.editorInputBehaviorInPlayMode;
        var previous=Keyboard.current;var keyboard=InputSystem.AddDevice<Keyboard>();
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.EnableDevice(keyboard);keyboard.MakeCurrent();
        try {yield return ExerciseActions();}
        finally {
            settings.backgroundBehavior=background;settings.editorInputBehaviorInPlayMode=editor;
            if(keyboard.added)InputSystem.RemoveDevice(keyboard);if(previous!=null && previous.added)previous.MakeCurrent();
        }
    }
    static IEnumerator ExerciseActions()
    {
        yield return Kitchen();
        Assert.IsTrue((bool)Runtime("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));
        Assert.AreEqual(Time.frameCount,Played(SoundCue.MenuOpen));yield return null;yield return null;
        int opened=Played(SoundCue.MenuOpen);
        Assert.IsFalse((bool)Runtime("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));Assert.AreEqual(opened,Played(SoundCue.MenuOpen));
        var assembly=Find("BurgerAssemblyController");Press(assembly,Key.D);Assert.AreEqual(Time.frameCount,Played(SoundCue.Click));yield return null;
        Set(assembly,"selectedIngredientIndex",9);Call(assembly,"RefreshHighlight");
        int ingredient=Played(SoundCue.Ingredient);Press(assembly,Key.F);Assert.AreEqual(ingredient,Played(SoundCue.Ingredient));
        yield return new WaitForSecondsRealtime(.4f);Assert.Greater(Played(SoundCue.Ingredient),ingredient);
        Press(assembly,Key.Backspace);Assert.AreEqual(Time.frameCount,Played(SoundCue.Cancel));yield return null;
        Set(assembly,"selectedIngredientIndex",0);Press(assembly,Key.F);Assert.AreEqual(Time.frameCount,Played(SoundCue.Rejected));yield return null;
        Call(assembly,"OnBackClicked");Assert.AreEqual(Time.frameCount,Played(SoundCue.Cancel));yield return null;
        var recipe=new BurgerRecipe(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.TopBun});
        Assert.IsTrue((bool)Runtime("KitchenPattyInventory").GetMethod("TryStoreBurger").Invoke(null,new object[]{recipe,new Func<int,bool>(_=>true)}));
        var inventory=Find("KitchenInventoryView");Call(inventory,"SelectSlot",0);
        Assert.AreEqual(Time.frameCount,Played(SoundCue.OrderPaper));yield return null;
        var details=Find("BurgerDetailsPanel");int detailOpened=Played(SoundCue.OrderPaper);
        Call(inventory,"SelectSlot",0);Assert.AreEqual(detailOpened,Played(SoundCue.OrderPaper));
        Call(details,"Close");Assert.AreEqual(Time.frameCount,Played(SoundCue.Cancel));yield return null;
        int detailClosed=Played(SoundCue.Cancel);Call(details,"Close");Assert.AreEqual(detailClosed,Played(SoundCue.Cancel));
        var pause=Find("GlobalPauseMenu");Call(pause,"OpenMenu");yield return null;yield return null;
        Call(pause,"OpenSettings");Assert.AreEqual(Time.frameCount,Played(SoundCue.MenuOpen));yield return null;
        Call(pause,"CloseSettings");Assert.AreEqual(Time.frameCount,Played(SoundCue.Cancel));yield return null;Call(pause,"ResumeGame");
        var flow=Flow.Instance;flow.ReturnToMenu();
        yield return Until(()=>!flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && !flow.HasRun);
        // 설명창은 주방이 아니라 실제 MainPlay 메뉴에 연결되어 있다.
        yield return Load("MainPlay");
        var rule=Find("GameRuleUI");Call(rule,"OpenGameRule");Assert.AreEqual(Time.frameCount,Played(SoundCue.OrderPaper));yield return null;
        int paper=Played(SoundCue.OrderPaper);Call(rule,"OpenGameRule");Assert.AreEqual(paper,Played(SoundCue.OrderPaper));
        Press(rule,Key.Escape);Assert.AreEqual(Time.frameCount,Played(SoundCue.Cancel));Assert.IsFalse(GameplayLoadingBridge.IsSystemMenuOpen);
        Assert.IsFalse((bool)rule.GetType().GetProperty("IsOpen").GetValue(rule));yield return null;
        int cancel=Played(SoundCue.Cancel);Call(rule,"CloseGameRule");Assert.AreEqual(cancel,Played(SoundCue.Cancel));
    }

    [UnityTest] public IEnumerator StartupMenusPlayClickImmediatelyAndEngineAfterLoading()
    {yield return new EnterPlayMode();yield return StartupJourney();yield return new ExitPlayMode();}
    static IEnumerator StartupJourney()
    {
        foreach(string menu in new[]{"MainPlay","MainMenuScene"}) {
            // 실제 SceneTransition을 유지한다. 빠른 테스트용 DirectLoad로 전환 연출을 대체하지 않는다.
            Assert.IsNotNull(GameplayLoadingBridge.SceneLoader);
            var operation=SceneManager.LoadSceneAsync(menu);while(!operation.isDone)yield return null;
            var flow=Flow.Instance;var audio=Object.FindFirstObjectByType<GameAudio>();
            var button=GameObject.Find("StartButton").GetComponent<Button>();
            var canvas=button.GetComponentInParent<Canvas>();var rect=(RectTransform)button.transform;
            Canvas.ForceUpdateCanvases();
            var point=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,rect.TransformPoint(rect.rect.center));
            var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
            Assert.IsNotEmpty(hits);Assert.AreSame(button,hits[0].gameObject.GetComponentInParent<Button>());
            int beforeEngine=Played(SoundCue.Departure);
            ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(Time.frameCount,Played(SoundCue.Click),menu+" first available click must sound synchronously");
            Assert.Greater(((AudioSource)Get(audio,"ui")).volume,0);
            float end=Time.realtimeSinceStartup+45,engineStarted=-1,actorEnded=-1;bool heard=false;
            while(Time.realtimeSinceStartup<end) {
                if(Played(SoundCue.Departure)>beforeEngine && !heard) {
                    heard=true;engineStarted=Time.realtimeSinceStartup;
                    Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name,"engine starts after the blocking scene work");
                    var transition=Find("SceneTransition");
                    Assert.Greater(((Image)Get(transition,"character")).color.a,0);
                    Assert.Greater(((CanvasGroup)Get(transition,"group")).alpha,0);
                }
                if(heard && actorEnded<0) {
                    var transition=Find("SceneTransition");
                    if(((Image)Get(transition,"character")).color.a<=0)actorEnded=Time.realtimeSinceStartup;
                }
                if(!heard && GameplayLoadingBridge.IsTransitionActive) {
                    var transition=Find("SceneTransition");
                    Assert.AreEqual(0,((Image)Get(transition,"character")).color.a,"the motorcycle must not start silently during loading");
                }
                Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l=>l.isActiveAndEnabled));
                if(SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive)break;
                yield return null;
            }
            Assert.IsTrue(heard,menu+" engine cue was not played");
            Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.IsTrue(flow.CanAcceptActions);
            Assert.AreSame(audio,Object.FindFirstObjectByType<GameAudio>(),"playing sources survive the scene load");
            Assert.GreaterOrEqual(actorEnded-engineStarted,Resources.Load<AudioClip>("Audio/CookAndRun/33-departure").length-.1f);
            flow.ReturnToMenu();yield return Until(()=>!flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && !flow.HasRun);
        }
    }

    [UnityTest] public IEnumerator Room105WithoutLettuceUsesItsDisplayedRecipeAndSettlesWithoutDiscount()
    {yield return new EnterPlayMode();yield return OrderJourney();yield return new ExitPlayMode();}
    static IEnumerator OrderJourney()
    {
        yield return Kitchen();var run=Stage1Run.Instance;Stage1Batch batch=null;int index=-1;
        for(int seed=0;seed<2000;seed++) {
            var candidate=new Stage1Batch(seed,"105-regression");candidate.Next(run.recipeSource.order.expected,8000);
            int i=Array.IndexOf(candidate.Rooms,105);if(i<=0)continue;
            var ingredients=candidate.Delivery.ReadOrder(candidate.OrderIds[i]).expected.burgers.Single().ingredients;
            if(ingredients.Count==4 && ingredients.All(a=>a.count==(a.id=="bun"?2:1)) &&
                new[]{"bun","patty","cheese","tomato"}.All(id=>ingredients.Any(a=>a.id==id))) {batch=candidate;index=i;break;}
        }
        Assert.IsNotNull(batch,"seed that generates the user's exact recipe");
        typeof(Stage1Run).GetProperty("Batch").SetValue(run,batch);
        run.hud.OpenOrders();yield return null;
        var board=Object.FindFirstObjectByType<Stage1OrderBoard>();
        var tabs=(RectTransform)Get(board,"tabs");tabs.Find("Order"+index).GetComponent<Button>().onClick.Invoke();yield return null;
        var content=(RectTransform)Get(board,"content");
        Assert.IsNotNull(content.Find("Item_patty"));Assert.IsNotNull(content.Find("Item_cheese"));Assert.IsNotNull(content.Find("Item_tomato"));
        Assert.IsNull(content.Find("Item_lettuce"));Assert.AreEqual(0,run.SelectedOrder,"query tabs do not silently select a delivery");
        AtSize("Order105",1280,720,()=>{
            ((ScrollRect)Get(board,"scroll")).verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();
            var viewport=content.parent as RectTransform;
            foreach(var id in new[]{"bun","patty","cheese","tomato"}) {
                Rect r=DeliveryUiLayout.Bounds((RectTransform)content.Find("Item_"+id),viewport);
                Assert.GreaterOrEqual(r.yMin,viewport.rect.yMin);Assert.LessOrEqual(r.yMax,viewport.rect.yMax);
            }
        });
        // Stage1의 작은 주문서는 스크롤 아래쪽에서 실제 버거 재료 전체를 확인할 수 있어야 한다.
        tabs.Find("Order0").GetComponent<Button>().onClick.Invoke();yield return null;
        AtSize("OrderAllIngredients",960,540,()=>{
            ((ScrollRect)Get(board,"scroll")).verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();
            var viewport=content.parent as RectTransform;
            foreach(var id in new[]{"bun","patty","cheese","lettuce","tomato"}) {
                var item=content.Find("Item_"+id);Assert.IsNotNull(item);
                Rect r=DeliveryUiLayout.Bounds((RectTransform)item,viewport);
                Assert.GreaterOrEqual(r.yMin,viewport.rect.yMin,id+" is hidden below the viewport");
            }
        });
        run.hud.CloseOrders();
        var kitchen=new KitchenInventoryState(8);
        Assert.IsTrue(kitchen.TryAddBurger(new BurgerRecipe(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Cheese,BurgerIngredient.Tomato,BurgerIngredient.TopBun}),_=>true));
        kitchen.TryAdd(FoodItem.ColaCan);kitchen.TryAdd(FoodItem.FrenchFries);
        var packing=new PackingState();packing.Deposit(kitchen);Assert.IsTrue(packing.TryPack(new[]{0,1,2},out var packed));
        var bag=PackedBagAdapter.Convert(packed);Assert.IsTrue(batch.Delivery.AddBag(bag));
        var wanted=batch.Delivery.ReadOrder(batch.OrderIds[index]);
        Assert.IsEmpty(DeliveryJudge.Compare(wanted,bag.contents,wanted.required));
        Assert.IsTrue(DeliveryJudge.Compare(batch.Delivery.ReadOrder(batch.OrderIds[0]),bag.contents,wanted.required).Any(s=>s.Contains("양상추")),"another selected receipt can reproduce the reported symptom");
        yield return Load("Stage1_Delivery");var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();
        controller.player.position=controller.doors[4].position;yield return null;
        controller.OpenInteraction();yield return null;
        Assert.GreaterOrEqual(Played(SoundCue.MenuOpen),0);
        Assert.IsTrue(controller.selectedReceiptLabel.gameObject.activeInHierarchy);
        StringAssert.Contains("현재 105호",controller.selectedReceiptLabel.text);StringAssert.Contains("호수가 다릅니다",controller.selectedReceiptLabel.text);
        AtSize("WrongReceiptWarning",1280,720,()=>{
            var root=(RectTransform)controller.view.transform;
            Assert.IsFalse(DeliveryUiLayout.Bounds((RectTransform)controller.view.receiptButton.transform,root)
                .Overlaps(DeliveryUiLayout.Bounds(run.hud.TimerRect,root)),"receipt selection must remain reachable below the clock");
        });
        AtSize("WrongReceiptWarningNarrow",523,807,()=>{
            var root=(RectTransform)controller.view.transform;
            var warning=DeliveryUiLayout.Bounds(controller.selectedReceiptLabel.rectTransform,root);
            Assert.IsFalse(warning.Overlaps(DeliveryUiLayout.Bounds((RectTransform)controller.view.receiptButton.transform,root)));
            Assert.IsFalse(warning.Overlaps(DeliveryUiLayout.Bounds((RectTransform)run.hud.orders.transform,root)));
        });
        controller.Close();controller.OpenTravelReceipt();controller.SelectReceipt(index);controller.view.CloseReceipts();
        controller.player.position=controller.doors[4].position+Vector3.right*.4f;yield return null;
        controller.OpenInteraction();yield return null;
        // 현관은 항상 세 행동부터 시작한다. 이미 나온 상태를 주입하지 않고 실제 노크/벨로 응대한다.
        if((wanted.required&DeliveryAction.Hand)!=0) {
            Assert.IsTrue(controller.ActivateInteractionSlot((wanted.required&DeliveryAction.Bell)!=0?2:1));
            yield return Until(()=>controller.CustomerState==DeliveryCustomerState.Available);
        }
        controller.ChooseDelivery((wanted.required&DeliveryAction.Hand)!=0?DeliveryAction.Hand:DeliveryAction.Door);
        controller.SelectBag(bag.id);controller.OpenConfirmation();
        StringAssert.Contains("주문 105호 / 현재 105호",controller.view.confirmationDestination.text);
        controller.Confirm();Assert.IsNotNull(controller.LastResult);Assert.IsTrue(controller.LastResult.Success);
        Assert.AreEqual(0,Flow.Instance.Session.SettledOrders.Last().AppliedPenaltyPercent);Assert.AreEqual(8000,Flow.Instance.Session.SettledOrders.Last().NetReward);
    }

    static void AtSize(string name,int width,int height,Action inspect,bool capture=true)
    {
        var camera=Camera.main;var target=new RenderTexture(width,height,24);var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
        var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();
        var scalers=canvases.Select(c=>c.GetComponent<CanvasScaler>()).ToArray();var scales=canvases.Select(c=>c.scaleFactor).ToArray();var enabled=scalers.Select(s=>s!=null&&s.enabled).ToArray();
        try {
            camera.targetTexture=target;
            for(int i=0;i<canvases.Length;i++) {
                canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=1;
                if(scalers[i]!=null){scalers[i].enabled=false;canvases[i].scaleFactor=Mathf.Sqrt(width/scalers[i].referenceResolution.x*height/scalers[i].referenceResolution.y);}
            }
            Canvas.ForceUpdateCanvases();
            foreach(var hud in Object.FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None))hud.RefreshResponsiveLayout();
            foreach(var hud in Object.FindObjectsByType<BurgerAssemblyHud>(FindObjectsSortMode.None))Call(hud,"LateUpdate");
            foreach(var view in Object.FindObjectsByType<TutorialDeliveryView>(FindObjectsSortMode.None))Call(view,"LateUpdate");
            foreach(var delivery in Object.FindObjectsByType<Stage1DeliveryController>(FindObjectsSortMode.None))Call(delivery,"LateUpdate");
            Canvas.ForceUpdateCanvases();inspect();
            if(!capture)return;
            camera.Render();RenderTexture.active=target;var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();Directory.CreateDirectory("UserSettings/StageClearLayoutCaptures");
            File.WriteAllBytes("UserSettings/StageClearLayoutCaptures/"+name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);
        } finally {
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];canvases[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=enabled[i];}
            camera.targetTexture=oldTarget;RenderTexture.active=oldActive;Object.DestroyImmediate(target);
        }
    }
    [UnityTearDown] public IEnumerator Cleanup(){if(Application.isPlaying)yield return new ExitPlayMode();}
}

// Play Mode 도메인 재로드를 넘어서 테스트 전 저장값을 복구한다. 실제 저장 기능을 끄지 않는다.
static class StageClearTestState
{
    const string Key="CookAndRun.ClearedStages";
    public static void Save(string owner)
    {
        UnityEditor.SessionState.SetBool(owner+".HadClear",PlayerPrefs.HasKey(Key));
        UnityEditor.SessionState.SetInt(owner+".Clear",PlayerPrefs.GetInt(Key,0));
        PlayerPrefs.SetInt(Key,0);
    }
    public static void Restore(string owner)
    {
        if(UnityEditor.SessionState.GetBool(owner+".HadClear",false))PlayerPrefs.SetInt(Key,UnityEditor.SessionState.GetInt(owner+".Clear",0));
        else PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
