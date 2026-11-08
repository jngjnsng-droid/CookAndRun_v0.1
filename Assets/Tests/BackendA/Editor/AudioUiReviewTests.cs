using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CookAndRun.Audio;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class AudioUiReviewTests
{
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

    [UnityTest] public IEnumerator AssemblyFinishIsClickableBesideOrderButtonAtFourSizes()
    {yield return new EnterPlayMode();yield return AssemblyJourney();yield return new ExitPlayMode();}
    static IEnumerator AssemblyJourney()
    {
        yield return Kitchen();
        Assert.IsTrue((bool)Runtime("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));yield return null;
        var hud=Object.FindFirstObjectByType<BurgerAssemblyHud>();
        var finish=(RectTransform)Get(hud,"finishButtonRect");var back=(RectTransform)Get(hud,"backButtonRect");
        foreach(var size in new[]{new Vector2Int(960,540),new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(523,807)}) {
            AtSize("Assembly-"+size.x,size.x,size.y,()=>{
                var root=(RectTransform)hud.transform;
                Rect order=DeliveryUiLayout.Bounds((RectTransform)Stage1Run.Instance.hud.orders.transform,root);
                Rect complete=DeliveryUiLayout.Bounds(finish,root);
                Assert.IsFalse(order.Overlaps(complete),size+" order overlaps finish");
                Assert.IsFalse(order.Overlaps(DeliveryUiLayout.Bounds(back,root)),size+" order overlaps back");
                Assert.GreaterOrEqual(complete.yMin,root.rect.yMin);Assert.LessOrEqual(complete.yMax,root.rect.yMax);
                var canvas=finish.GetComponentInParent<Canvas>();
                var point=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,finish.TransformPoint(finish.rect.center));
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                Assert.IsNotEmpty(hits);Assert.AreSame(finish.gameObject,hits[0].gameObject.GetComponentInParent<Button>().gameObject,size+" first raycast must reach finish");
            });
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
            var viewport=content.parent as RectTransform;
            foreach(var id in new[]{"bun","patty","cheese","tomato"}) {
                Rect r=DeliveryUiLayout.Bounds((RectTransform)content.Find("Item_"+id),viewport);
                Assert.GreaterOrEqual(r.yMin,viewport.rect.yMin);Assert.LessOrEqual(r.yMax,viewport.rect.yMax);
            }
        });
        // Also check the base order's lettuce and tomato are visible together without scrolling.
        tabs.Find("Order0").GetComponent<Button>().onClick.Invoke();yield return null;
        AtSize("OrderAllIngredients",960,540,()=>{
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
        if((wanted.required&DeliveryAction.Hand)!=0) {
            Assert.IsTrue(batch.Call(index,105,wanted.required&~DeliveryAction.Hand));batch.Outside[4]=true;
        }
        controller.player.position=controller.doors[4].position+Vector3.right*.4f;yield return null;
        controller.OpenInteraction();controller.ChooseDelivery((wanted.required&DeliveryAction.Hand)!=0?DeliveryAction.Hand:DeliveryAction.Door);
        controller.SelectBag(bag.id);controller.OpenConfirmation();
        StringAssert.Contains("주문 105호 / 현재 105호",controller.view.confirmationDestination.text);
        controller.Confirm();Assert.IsNotNull(controller.LastResult);Assert.IsTrue(controller.LastResult.Success);
        Assert.AreEqual(0,Flow.Instance.Session.SettledOrders.Last().AppliedPenaltyPercent);Assert.AreEqual(8000,Flow.Instance.Session.SettledOrders.Last().NetReward);
    }

    static void AtSize(string name,int width,int height,Action inspect)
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
            camera.Render();RenderTexture.active=target;var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();Directory.CreateDirectory("UserSettings/AudioUiReviewCaptures");
            File.WriteAllBytes("UserSettings/AudioUiReviewCaptures/"+name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);
        } finally {
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];canvases[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=enabled[i];}
            camera.targetTexture=oldTarget;RenderTexture.active=oldActive;Object.DestroyImmediate(target);
        }
    }
    [UnityTearDown] public IEnumerator Cleanup(){if(Application.isPlaying)yield return new ExitPlayMode();}
}
