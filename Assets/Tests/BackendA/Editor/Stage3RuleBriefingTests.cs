using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class Stage3RuleBriefingTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3RuleBriefingTests),63);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage3RuleBriefingTests));
    [UnityTearDown] public IEnumerator Cleanup(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator KitchenDeliveryCardsHoldClockAndOnlyShowOncePerAttempt()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;
        GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();
        yield return Load("Stage_Select");
        yield return TutorialTestActions.AcceptStageIntroduction();
        Assert.IsTrue(flow.TrySelectStage(3));
        yield return Until(()=>Guide()!=null && Guide().IsShowingTitle && Stage1Run.Instance.hud.Stage3IntroductionVisible);
        var run=Stage1Run.Instance;
        float titleStarted=Time.unscaledTime;
        double titleSeconds=flow.Session.RemainingSeconds;
        Assert.IsFalse(Guide().IsVisible,"스테이지 이름을 안내보다 먼저 표시한다.");
        Assert.IsFalse(run.hud.GetComponent<Canvas>().enabled,"주문 버튼/타이머/이동 버튼 HUD는 이름 표시 중 숨긴다.");
        var visibleCanvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isActiveAndEnabled).ToArray();
        Assert.AreEqual(1,visibleCanvases.Length,"이름 전용 Canvas만 표시한다.");
        Assert.AreEqual("Stage3TitleCanvas",visibleCanvases[0].name);
        var title = visibleCanvases[0].transform.Find("Stage3TitleBanner");
        var rect = (RectTransform)title;
        Assert.AreEqual(new Vector2(.5f, 1), rect.anchorMin);
        Assert.AreEqual(new Vector2(0, -56), rect.anchoredPosition);
        Assert.AreEqual(new Vector2(760, 190), rect.sizeDelta);
        Assert.IsNotEmpty(title.GetComponentsInChildren<RawImage>());
        var labels = title.GetComponentsInChildren<Text>();
        CollectionAssert.AreEqual(new[] { "STAGE 3", "드리우는 그림자" }, labels.Select(label => label.text));
        foreach (var label in labels)
        {
            Assert.AreSame(DeliveryReadableStyle.GameFont, label.font);
            Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width);
            Assert.LessOrEqual(label.preferredHeight, label.rectTransform.rect.height);
        }
        var inventory=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c=>c.GetComponentsInChildren<RectTransform>(true).Any(t=>t.name=="CookInven"));
        Assert.IsFalse(inventory.enabled,"인벤토리도 이름 표시 중 숨긴다.");
        Assert.IsFalse(flow.CanAcceptActions);Assert.IsFalse(run.hud.ordersPanel.activeSelf);
        Capture("Title");
        yield return Until(()=>Guide()!=null && Guide().IsVisible);
        var kitchen=Guide();
        Assert.That(Time.unscaledTime-titleStarted,Is.InRange(3.8f,4.6f),"이름을 3초 표시하고 1초 페이드한다.");
        Assert.IsTrue(inventory.enabled,"이름 표시 후 기존 인벤토리 Canvas 상태를 복구한다.");
        Assert.IsFalse(run.hud.Stage3IntroductionVisible,"이름 배너가 끝난 뒤 주방 안내를 표시한다.");
        Assert.AreEqual(titleSeconds,flow.Session.RemainingSeconds,"이름 표시부터 안내까지 시간을 보류한다.");
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.IsTrue(kitchen.IsKitchen);
        AssertCards(kitchen);Capture("Kitchen");
        double seconds=flow.Session.RemainingSeconds;int bags=run.Batch.Delivery.BagCount;
        var batch=run.Batch;
        float end=Time.realtimeSinceStartup+.3f;
        while(Time.realtimeSinceStartup<end)yield return null;
        Assert.AreEqual(seconds,flow.Session.RemainingSeconds);Assert.IsFalse(flow.CanAcceptActions);
        Assert.AreSame(batch,run.Batch);Assert.AreEqual(bags,run.Batch.Delivery.BagCount);
        kitchen.BeginButton.onClick.Invoke();yield return null;
        Assert.IsTrue(kitchen.IsVisible,"주방 안내 다음에 배달 안내를 바로 이어서 표시한다.");
        Assert.IsFalse(flow.CanAcceptActions,"두 페이지 사이에도 잠금을 유지한다.");
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name,"배달 안내도 스테이지 첫 진입에서 표시한다.");
        var delivery=Guide();Assert.AreSame(kitchen,delivery);Assert.IsFalse(delivery.IsKitchen);AssertCards(delivery);
        var blur=delivery.GetComponentInChildren<DeliveryConditionBlur>();
        Assert.IsNotNull(blur);Assert.IsNotNull(blur.GetComponent<RawImage>().texture);
        Capture("Delivery");
        seconds=flow.Session.RemainingSeconds;
        end=Time.realtimeSinceStartup+.2f;
        while(Time.realtimeSinceStartup<end)yield return null;
        Assert.AreEqual(seconds,flow.Session.RemainingSeconds);
        delivery.BeginButton.onClick.Invoke();yield return null;
        Assert.IsFalse(delivery.IsVisible);
        Assert.IsTrue(flow.CanAcceptActions,"모든 안내 확인 후 조작 복구");
        Assert.IsFalse(run.hud.ordersPanel.activeSelf,"안내 완료 뒤 주문 요청사항을 자동으로 열지 않는다.");
        run.hud.orders.onClick.Invoke();yield return null;
        Assert.IsTrue(run.hud.ordersPanel.activeSelf,"사용자가 주문 버튼으로 직접 확인한다.");
        run.hud.CloseOrders();
        foreach(var scene in new[]{run.DeliveryScene,"Kitchen",run.DeliveryScene}) {
            Assert.IsTrue(flow.LoadGameplayScene(scene));
            yield return Until(()=>SceneManager.GetActiveScene().name==scene && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
            yield return null;yield return null;
            Assert.IsTrue(Guide()==null || !Guide().IsVisible,"첫 배달 진입과 같은 회차 왕복에는 안내를 반복하지 않는다.");
        }
        int attempt=run.AttemptToken;
        Assert.IsTrue(flow.TryFailStage3(attempt));run.Retry();
        yield return Until(()=>Guide()!=null && Guide().IsVisible);
        Assert.AreNotEqual(attempt,run.AttemptToken);Assert.IsTrue(Guide().IsKitchen);
        int depth=flow.Session.LoadingDepth;
        Object.Destroy(Guide().gameObject);yield return null;
        Assert.AreEqual(depth-1,flow.Session.LoadingDepth,"취소/파괴는 자신의 잠금을 한 번 해제한다.");
    }
    static Stage3RuleBriefing Guide()=>Object.FindFirstObjectByType<Stage3RuleBriefing>();
    static void AssertCards(Stage3RuleBriefing guide)
    {
        var cards=guide.GetComponentsInChildren<RectTransform>().Where(t=>t.name.StartsWith("GuideCard")).ToArray();
        Assert.AreEqual(3,cards.Length);
        foreach(var text in guide.GetComponentsInChildren<Text>()) {
            StringAssert.DoesNotContain("도둑",text.text);
            Assert.LessOrEqual(text.preferredHeight,text.rectTransform.rect.height+2,text.name+" 글자 잘림");
        }
    }
    static IEnumerator Load(string scene){var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+40;
        while(!ready() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(ready(),"3번 규칙 안내 진입 대기 초과");
    }
    static void Capture(string name)
    {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/Stage3RuleBriefing/"+name+".png",1280,720});
    }
}
