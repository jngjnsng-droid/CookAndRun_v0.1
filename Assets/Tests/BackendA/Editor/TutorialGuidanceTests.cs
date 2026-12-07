using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class TutorialGuidanceTests
{
    static Type Runtime(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static Component Find(string name)=>(Component)Object.FindFirstObjectByType(Runtime(name));
    static object Field(object target,string name)=>target.GetType().GetField(name).GetValue(target);
    static object Property(object target,string name)=>target.GetType().GetProperty(name).GetValue(target);
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name).Invoke(target,args);
    [UnityTest] public IEnumerator MovementKeyHighlightsAndHoldsGuideForOneSecond()
    {
        yield return new EnterPlayMode();Application.runInBackground=true;
        yield return MovementKeyJourney();yield return new ExitPlayMode();
    }
    static IEnumerator MovementKeyJourney()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());yield return Until(() => GameObject.Find("TutorialHint") != null);
        Find("CookAndRun.Opening.KitchenOpening").SendMessage("Skip");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen"&&flow.CanAcceptActions);
        var opening=Find("CookAndRun.Opening.KitchenOpening");
        ((Button)Property(opening,"OrderReceiptButton")).onClick.Invoke();
        Stage1Run.Instance.hud.ordersClose.onClick.Invoke();
        yield return Until(()=>flow.TutorialGuide.Step==TutorialGuideStep.Move);
        yield return Until(() => GameObject.Find("DialogueNext") != null);
        GameObject.Find("DialogueNext").GetComponent<Button>().onClick.Invoke();
        yield return null;
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");
        var backing=guide.transform.Find("TutorialGuideCard/CardBacking");
        Assert.IsNotNull(backing);Assert.IsFalse(backing.gameObject.activeSelf);
        Assert.IsNotNull(guide.transform.Find("TutorialGuideCard/InstructionPanel/CasualFrame"));
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        guide.GetType().GetMethod("UpdatePressedKeys",flags).Invoke(guide,new object[]{TutorialGuideStep.Move,false,false,false,true,false});
        var tint=(Material)guide.GetType().GetField("keyTint",flags).GetValue(guide);
        Assert.AreEqual(1,tint.GetVector("_Pressed").w);
        Assert.AreSame(tint,((Image)Field(guide,"card")).material);
        guide.GetType().GetField("walked",flags).SetValue(guide,1d);
        guide.GetType().GetField("moveKeySeen",flags).SetValue(guide,true);
        guide.GetType().GetField("moveKeyHeldFor",flags).SetValue(guide,0f);
        yield return null;
        Assert.AreEqual(TutorialGuideStep.Move,flow.TutorialGuide.Step);
        yield return new WaitForSecondsRealtime(.5f);
        Assert.AreEqual(TutorialGuideStep.Move,flow.TutorialGuide.Step);
        guide.GetType().GetField("moveKeyHeldFor",flags).SetValue(guide,1.1f);
        yield return Until(()=>flow.TutorialGuide.Step==TutorialGuideStep.Run);
    }
    [Test] public void ActualOrderDrivesNoOnionRecipeAndQuantityChanges()
    {
        var data=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialZeroCola.asset");
        var plan=TutorialBurgerPlan.FromOrder(data.order.expected.burgers[0]);Assert.IsNotNull(plan);
        CollectionAssert.AreEqual(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Lettuce,BurgerIngredient.Tomato,BurgerIngredient.Cheese,BurgerIngredient.Cheese,BurgerIngredient.Olives,BurgerIngredient.Ketchup,BurgerIngredient.Mustard,BurgerIngredient.Mayonnaise,BurgerIngredient.TopBun},plan.Layers);
        Assert.IsFalse(plan.Layers.Contains(BurgerIngredient.Onion));
        Assert.IsFalse(plan.IsComplete(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty}));
        Assert.IsFalse(plan.MatchesPrefix(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Onion}));
        var copy=new Burger {ingredients=data.order.expected.burgers[0].ingredients.Select(a=>new Amount(a.id,a.label,a.count)).ToList()};
        copy.ingredients.Single(a=>a.id=="patty").count=2;copy.ingredients.Add(new Amount("onion","양파",1));
        var changed=TutorialBurgerPlan.FromOrder(copy);
        Assert.AreEqual(2,changed.Layers.Count(i=>i==BurgerIngredient.Patty));Assert.IsTrue(changed.Layers.Contains(BurgerIngredient.Onion));
        Assert.AreEqual("패티를",TutorialBurgerPlan.IngredientObjectName(BurgerIngredient.Patty));
        Assert.AreEqual("밑번을",TutorialBurgerPlan.IngredientObjectName(BurgerIngredient.BottomBun));
    }
    [Test] public void ProvidedArtUsesGameFontAndMovementAtlas()
    {
        var prefab=Resources.Load<GameObject>("GuidedKitchenTutorial");var guide=prefab.GetComponent(Runtime("CookAndRun.Presentation.GuidedKitchenTutorial"));
        var gameFont=Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0");
        Assert.IsNotNull(gameFont);
        foreach(var text in prefab.GetComponentsInChildren<Text>(true))
            Assert.AreSame(gameFont,text.font,"튜토리얼 본문은 메인의 카페24 글꼴을 유지한다.");
        var panel=(GameObject)Field(guide,"panel");var background=panel.transform.Find("CardBacking").GetComponent<Image>();
        Assert.AreEqual(0,background.color.r);Assert.AreEqual(0,background.color.g);Assert.AreEqual(0,background.color.b);Assert.That(background.color.a,Is.InRange(.3f,.5f));
        Assert.IsFalse(((Image)Field(guide,"card")).raycastTarget);Assert.AreEqual(Color.white,((Image)Field(guide,"card")).color);
        var art=(ScriptableObject)Field(guide,"art");var arrow=(Sprite)Field(art,"directionArrow");Assert.IsNotNull(arrow);
        Assert.IsNotNull(Field(art,"movementAtlas"));
        StringAssert.Contains("Tutorial",AssetDatabase.GetAssetPath(arrow));Assert.AreSame(arrow,((Image)Field(guide,"targetArrow")).sprite);
    }
    [UnityTest] public IEnumerator StationsPointToRealTargetsAndAssemblyHighlightsActualOrder()
    {
        yield return new EnterPlayMode();Application.runInBackground=true;
        yield return Journey();yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());yield return Until(() => GameObject.Find("TutorialHint") != null);
        Find("CookAndRun.Opening.KitchenOpening").SendMessage("Skip");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen"&&flow.CanAcceptActions);
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");Assert.IsNotNull(guide);yield return null;
        var opening=Find("CookAndRun.Opening.KitchenOpening");
        var receipt=(Button)Property(opening,"OrderReceiptButton");Assert.IsNotNull(receipt);receipt.onClick.Invoke();
        var run=Stage1Run.Instance;Assert.IsTrue(run.hud.ordersPanel.activeSelf);run.hud.ordersClose.onClick.Invoke();
        yield return Until(()=>flow.TutorialGuide.Step==TutorialGuideStep.Move);yield return Until(() => GameObject.Find("DialogueNext") != null);
        GameObject.Find("DialogueNext").GetComponent<Button>().onClick.Invoke();yield return null;Capture("Movement");
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {walkedDistance=1}));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {ranDistance=1}));
        Assert.AreEqual(TutorialGuideStep.CookPatty, flow.TutorialGuide.Step);
        var player=Find("PlayerMovement");player.GetComponent<Rigidbody2D>().simulated=false;
        var grill=Find("CookAndRun.Cooking.GrillSystem");var grillPoint=(Vector3)Property(grill,"TutorialTargetPosition");
        player.transform.position=new Vector3(grillPoint.x+4,player.transform.position.y,0);yield return null;
        StringAssert.Contains("화살표를 따라 그릴로 이동",((Text)Field(guide,"instruction")).text);Assert.IsTrue(((Image)Field(guide,"targetArrow")).gameObject.activeSelf);Capture("GrillTarget");
        player.transform.position=new Vector3(grillPoint.x,player.transform.position.y,0);yield return null;
        StringAssert.Contains("F 키를 눌러",((Text)Field(guide,"instruction")).text);Capture("GrillInteraction");
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {cookedPatties=1}));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {trayPatties=1}));
        var fryer=Find("CookAndRun.Cooking.FryerSystem");var fryerPoint=(Vector3)Property(fryer,"TutorialTargetPosition");
        player.transform.position=new Vector3(fryerPoint.x+4,player.transform.position.y,0);yield return null;
        yield return Until(() => GameObject.Find("DialogueNext") != null);
        GameObject.Find("DialogueNext").GetComponent<Button>().onClick.Invoke();yield return null;
        StringAssert.Contains("화살표를 따라 튀김기로 이동",((Text)Field(guide,"instruction")).text);Capture("FryerTarget");
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {friesStarted=true}));
        var fridge=Find("CookAndRun.Cooking.RefrigeratorStation");var fridgePoint=(Vector3)Property(fridge,"TutorialTargetPosition");
        player.transform.position=new Vector3(fridgePoint.x,player.transform.position.y,0);yield return null;
        yield return Until(() => GameObject.Find("DialogueNext") != null);
        GameObject.Find("DialogueNext").GetComponent<Button>().onClick.Invoke();yield return null;
        StringAssert.Contains("3번 키",((Text)Field(guide,"instruction")).text);
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {drinks=1}));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {atFryer=true,friesBurnt=true}));
        Assert.IsTrue(flow.ObserveTutorialGuide(new TutorialGuideObservation {fries=1}));
        var inventory=Find("CookAndRun.Cooking.KitchenPattyInventory");Assert.IsTrue((bool)Call(inventory,"TryAddCookedPatty"));
        var trayType=Runtime("CookAndRun.Cooking.PattyTrayStock");var tray=trayType.GetProperty("Instance").GetValue(null);
        Assert.AreEqual(1,Call(inventory,"MoveAllCookedPattiesTo",tray));
        Assert.IsTrue((bool)Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));yield return null;
        var assembly=Find("CookAndRun.Cooking.BurgerAssemblyController");Assert.IsTrue((bool)Property(assembly,"HasTutorialPlan"));
        Assert.AreEqual(9,Property(assembly,"NextTutorialIngredientIndex"));Assert.IsFalse((bool)Call(assembly,"TryCompleteBurger"));
        Call(assembly,"SelectIngredient",1);Assert.IsFalse((bool)Call(assembly,"TryPlaceSelectedIngredient"));Assert.AreEqual(0,Property(assembly,"LayerCount"));
        yield return null;Capture("AssemblyBottomBun");
        if (!run.hud.ordersPanel.activeSelf) run.hud.OpenOrders();
        yield return null;
        var lines=assembly.GetComponentsInChildren<LineRenderer>();Assert.IsNotEmpty(lines);Assert.IsFalse(lines[0].useWorldSpace);Assert.Greater(lines[0].bounds.center.x,9000);
        Call(assembly,"SelectIngredient",-1);
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));Assert.AreEqual(0,Property(assembly,"NextTutorialIngredientIndex"));
        Call(assembly,"SelectIngredient",1);
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));Assert.AreEqual((int)BurgerIngredient.Lettuce,Property(assembly,"NextTutorialIngredientIndex"));
        Call(assembly,"SelectIngredient",2);Assert.IsFalse((bool)Call(assembly,"TryPlaceSelectedIngredient"));Assert.AreEqual(2,Property(assembly,"LayerCount"));
        yield return null;Capture("AssemblyNextIngredient");
        TutorialLessonRevisionTests.PlaceRemainingIngredients(assembly);
        Assert.IsTrue((bool)Property(assembly,"TutorialRecipeReady"));yield return null;
        Assert.IsTrue(((RectTransform)Field(guide,"finishOutline")).gameObject.activeSelf);
        var arrowRect=((Image)Field(guide,"targetArrow")).rectTransform;
        var finish=(Button)Property(assembly,"TutorialFinishButton");
        var target=DeliveryUiLayout.ImageBounds(finish.image,(RectTransform)guide.transform).center;
        Assert.Greater(Vector2.Dot(arrowRect.right,(target-arrowRect.anchoredPosition).normalized),.97f);
        Assert.LessOrEqual(DeliveryUiLayout.Bounds(arrowRect,(RectTransform)guide.transform).yMax,((RectTransform)guide.transform).rect.yMax+.5f);
        Capture("AssemblyFinish");
        Assert.IsTrue((bool)Call(assembly,"TryCompleteBurger"));Assert.IsFalse((bool)Call(assembly,"TryCompleteBurger"));
        Assert.AreEqual(0,trayType.GetProperty("Count").GetValue(tray));
        var burger=(BurgerRecipe)Call(inventory,"GetBurger",0);Assert.AreEqual(0,burger.CountOf(BurgerIngredient.Onion));Assert.AreEqual(1,burger.PattyCount);
        Call(assembly.GetComponentsInParent<MonoBehaviour>().Single(m=>m.GetType().Name=="BurgerAssemblyOverlay"),"Close");
    }
    static IEnumerator Load(string scene){var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> condition){float end=Time.realtimeSinceStartup+40;while(!condition()&&Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(condition(),"안내/씬 준비 시간 초과");}
    static void Capture(string name)
    {
        var guide=Find("CookAndRun.Presentation.GuidedKitchenTutorial");var camera=Camera.main;
        if(camera==null||!camera.enabled)camera=Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c=>c.enabled&&c.targetTexture==null);
        const int width=1920,height=1080;var target=new RenderTexture(width,height,24);var old=camera.targetTexture;var active=RenderTexture.active;
        var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var scales=canvases.Select(c=>c.scaleFactor).ToArray();
        var scalers=canvases.Select(c=>c.GetComponent<CanvasScaler>()).ToArray();var enabled=scalers.Select(s=>s!=null&&s.enabled).ToArray();
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=target;
            for(int i=0;i<canvases.Length;i++){if(scalers[i]!=null)scalers[i].enabled=false;canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=1;canvases[i].scaleFactor=1;}
            Canvas.ForceUpdateCanvases();guide.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();string path=Path.Combine(Path.GetTempPath(),"CookAndRun-TutorialGuidance",name+".png");Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,image.EncodeToPNG());
        }
        finally
        {
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];canvases[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=enabled[i];}
            camera.targetTexture=old;RenderTexture.active=active;Object.DestroyImmediate(image);Object.DestroyImmediate(target);Canvas.ForceUpdateCanvases();guide.SendMessage("LateUpdate");
        }
    }
}
