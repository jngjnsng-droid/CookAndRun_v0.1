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
using Object=UnityEngine.Object;

public sealed class TutorialOpeningStoryTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(TutorialOpeningStoryTests));
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(TutorialOpeningStoryTests));
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);
    static ScriptableObject Settings=>Resources.Load<ScriptableObject>("TutorialOpeningSettings");
    [Test] public void TutorialAssetsMovedWithoutBreakingSharedSpeechAndFramesAreGrounded()
    {
        var settings=Settings;Assert.IsNotNull(settings);
        foreach(var key in new[]{"sighSheet","resolveSheet","speechBubble","walletPhone","newsPhone"})
            StringAssert.StartsWith("Assets/Sprites/Tutorial/Opening/",AssetDatabase.GetAssetPath(Field<Object>(settings,key)));
        foreach(var name in new[]{"Stage1OpeningSettings","Stage2OpeningSettings","Stage3OpeningSettings"})
            Assert.AreSame(Field<Texture2D>(settings,"speechBubble"),Field<Texture2D>(Resources.Load<ScriptableObject>(name),"tutorialBubble"));
        var frames=Field<Sprite[]>(settings,"phoneFrames");Assert.AreEqual(8,frames.Length);
        var sheet=new Texture2D(2,2);
        try
        {
            ImageConversion.LoadImage(sheet,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(frames[0])));
            var pixels=sheet.GetPixels32();Assert.AreEqual(1774,sheet.width);Assert.AreEqual(887,sheet.height);
            foreach(var f in frames)
            {
                Assert.AreEqual(100,f.pixelsPerUnit);
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(f));
                Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
                Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
                int bottom=999,min=999,max=-1;
                for(int y=0;y<f.rect.height;y++)for(int x=0;x<f.rect.width;x++)
                    if(pixels[((int)f.rect.y+y)*sheet.width+(int)f.rect.x+x].a>128)bottom=Math.Min(bottom,y);
                for(int y=bottom;y<bottom+12;y++)for(int x=0;x<f.rect.width;x++)
                    if(pixels[((int)f.rect.y+y)*sheet.width+(int)f.rect.x+x].a>128){min=Math.Min(min,x);max=Math.Max(max,x);}
                Assert.AreEqual(bottom,f.pivot.y,.01f);Assert.AreEqual((min+max+1)*.5f,f.pivot.x,.01f);
            }
        }
        finally{Object.DestroyImmediate(sheet);}
    }
    [UnityTest] public IEnumerator PhoneBalanceSighNewsDreamAndFirstOrderKeepGameplayState()
    {yield return new EnterPlayMode();yield return Journey(false);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator DisablingDuringPhoneRestoresPlayerCameraAndLoading()
    {yield return new EnterPlayMode();yield return Journey(true);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator SkippingPhonePreservesBriefingAndFirstOrder()
    {yield return new EnterPlayMode();yield return Journey(false,true);yield return new ExitPlayMode();}
    static IEnumerator Journey(bool cancel, bool skip = false)
    {
        Application.runInBackground=true;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());
        yield return Until(()=>GameObject.Find("OpeningActor")!=null && GameObject.Find("Dialogue")!=null);
        var dialogue = GameObject.Find("Dialogue").GetComponent<Text>();
        var card = (RectTransform)dialogue.transform.parent;
        Assert.AreEqual("OpeningDialogueCard", card.name);
        Assert.AreEqual(0, card.anchorMax.y);
        Assert.IsNotNull(card.Find("ChefPortrait").GetComponent<RawImage>().texture);
        Assert.Greater(card.rect.width, card.rect.height * 3);
        var opening=GameObject.Find("KitchenOpening").GetComponent<MonoBehaviour>();
        var actor=GameObject.Find("OpeningActor").GetComponent<SpriteRenderer>();
        var frames=Field<Sprite[]>(Settings,"phoneFrames");
        long wallet=flow.Session.Wallet;double elapsed=flow.Session.ElapsedSeconds;
        yield return Until(()=>actor.sprite==frames[2]);Capture("CheckingPhone");
        float scale=actor.transform.lossyScale.x;
        Assert.AreEqual(scale,actor.transform.lossyScale.y,.001);
        yield return PhoneVisible("walletPhone");
        Assert.IsFalse(flow.CanAcceptActions);Assert.AreEqual(0,Time.timeScale);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(elapsed,flow.Session.ElapsedSeconds);
        Assert.IsFalse(GameObject.Find("Player").GetComponent<SpriteRenderer>().enabled);
        Capture("Wallet");Capture("WalletPortrait",720,1280);
        if(cancel)
        {
            opening.gameObject.SetActive(false);yield return null;
            Assert.IsNull(GameObject.Find("TutorialPhoneCut"));Assert.IsFalse(GameplayLoadingBridge.IsLoading);
            Assert.IsTrue(GameObject.Find("Player").GetComponent<SpriteRenderer>().enabled);
            Assert.IsTrue(Camera.main.GetComponents<Behaviour>().Single(b=>b.GetType().Name=="CinemachineBrain").enabled);
            Assert.AreEqual(wallet,flow.Session.Wallet);yield break;
        }
        if(skip)
        {
            opening.GetType().GetMethod("Skip").Invoke(opening,null);
            opening.GetType().GetMethod("Skip").Invoke(opening,null);
            var fade = opening.GetComponentsInChildren<Image>(true).Single(image => image.name == "InputBlocker");
            var cameraBefore = Camera.main.transform.position;
            var sizeBefore = Camera.main.orthographicSize;
            Assert.IsTrue(GameplayLoadingBridge.IsLoading);
            Assert.IsFalse(Stage1HUD.OpeningOrderReady);
            yield return Until(() => fade.color.a > .05f);
            Assert.Less(fade.color.a, 1f, "검정 화면으로 즉시 바뀌지 않는다.");
            Assert.AreEqual(cameraBefore, Camera.main.transform.position);
            Assert.AreEqual(sizeBefore, Camera.main.orthographicSize);
            flow.SetSystemMenuOpen(true);
            float pausedAlpha = fade.color.a;
            yield return new WaitForSecondsRealtime(.15f);
            Assert.AreEqual(pausedAlpha, fade.color.a, "시스템 메뉴 중에는 전환을 멈춘다.");
            flow.SetSystemMenuOpen(false);
            Capture("SkipFadeOut");
            yield return Until(() => fade.color.a >= .99f);
            Assert.IsFalse(flow.CanAcceptActions);
            yield return Until(() => fade.color.a < .8f);
            Assert.Greater(fade.color.a, 0f, "주방을 서서히 다시 밝힌다.");
            Assert.IsFalse(flow.CanAcceptActions);
            Assert.IsNull(GameObject.Find("TutorialPhoneCut"));
            Capture("SkipFadeIn");
        }
        else
        {
        yield return Line("balanceLine");Capture("Sigh");
        yield return PhoneVisible("newsPhone");Capture("News");Capture("NewsSmall",960,540);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(elapsed,flow.Session.ElapsedSeconds);
        yield return Line("dreamLine");Assert.AreSame(frames[5],actor.sprite);
        Assert.AreEqual(scale,actor.transform.lossyScale.x,.001);Capture("Dream");
        yield return Line("resolveLine");Capture("Resolve");
        yield return Line("orderLine");
        var exclamation=GameObject.Find("FirstOrderExclamation").GetComponent<SpriteRenderer>();
        Assert.IsTrue(exclamation.enabled);Assert.AreSame(Field<Sprite>(Settings,"orderExclamation"),exclamation.sprite);
        Assert.Greater(exclamation.transform.position.x,actor.transform.position.x);Capture("FirstOrder");
        yield return Line("startLine");Assert.IsFalse(exclamation.enabled);Capture("LetsBegin");
        }
        yield return Until(() => GameObject.Find("Stage0Banner") != null);
        var banner = GameObject.Find("Stage0Banner");
        Assert.AreEqual("새로운 출발", banner.transform.Find("StageBannerTitle").GetComponent<Text>().text);
        Assert.AreEqual(new Vector2(570, 142.5f), ((RectTransform)banner.transform).sizeDelta);
        Assert.IsFalse(flow.CanAcceptActions);
        Capture(skip ? "SkippedStageZeroTitle" : "StageZeroTitle");
        yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(0,flow.Session.CompletedOrders);
        Assert.AreEqual(1,Stage1Run.Instance.Batch.OrderIds.Length);Assert.IsNull(GameObject.Find("TutorialPhoneCut"));
        Assert.IsTrue(GameObject.Find("Player").GetComponent<SpriteRenderer>().enabled);
        Assert.IsTrue(Camera.main.GetComponents<Behaviour>().Single(b=>b.GetType().Name=="CinemachineBrain").enabled);
        var receipt=opening.GetType().GetProperty("OrderReceiptButton").GetValue(opening) as Button;
        Assert.IsNotNull(receipt);receipt.onClick.Invoke();yield return null;
        Assert.IsTrue(Stage1Run.Instance.hud.ordersPanel.activeInHierarchy);Assert.IsFalse(Stage1HUD.OpeningOrderPending);
    }
    static IEnumerator Line(string key)
    {
        string line=Field<string>(Settings,key);
        yield return Until(()=>GameObject.Find("Dialogue")!=null && GameObject.Find("Dialogue").GetComponent<Text>().text==line);
        yield return null;
    }
    static IEnumerator PhoneVisible(string key)
    {
        yield return Until(()=>GameObject.Find("TutorialPhoneScreen")!=null &&
            GameObject.Find("TutorialPhoneScreen").GetComponent<Image>().sprite==Field<Sprite>(Settings,key) &&
            GameObject.Find("TutorialPhoneCut").GetComponent<CanvasGroup>().alpha>=.99f);
        var phone = GameObject.Find("TutorialPhoneScreen").GetComponent<Image>();
        Assert.IsTrue(phone.preserveAspect);
        var group = GameObject.Find("TutorialPhoneCut");
        Assert.IsNull(group.GetComponent<Image>(), "휴대폰 바깥의 주방이 그대로 보여야 한다.");
        Assert.IsFalse(group.GetComponent<CanvasGroup>().blocksRaycasts);
        var speech = GameObject.Find("OpeningDialogueCard").GetComponent<RectTransform>();
        var root = (RectTransform)speech.parent;
        var bounds = DeliveryUiLayout.Bounds(phone.rectTransform, root);
        Assert.Greater(bounds.xMin, root.rect.center.x);
        Assert.Greater(bounds.yMin, DeliveryUiLayout.Bounds(speech, root).yMax);
        Assert.AreEqual(Field<string>(Settings, key == "walletPhone" ? "balanceLine" : "newsLine"),
            speech.Find("Dialogue").GetComponent<Text>().text);
    }
    static void Capture(string name,int width=1280,int height=720)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/TutorialOpeningStoryValidation/"+name+".png",width,height});
    }
    static IEnumerator Until(Func<bool> condition, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while(!condition() && timer.Elapsed.TotalSeconds < 70) yield return null;
        Assert.IsTrue(condition(),"튜토리얼 스토리 대기 시간 초과, 줄=" + line);
    }
}
