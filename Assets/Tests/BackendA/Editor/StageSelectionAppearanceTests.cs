using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class StageSelectionAppearanceTests
{
    const string Key = "CookAndRun.ClearedStages";
    [SetUp] public void SaveProgress()
    {
        UnityEditor.SessionState.SetBool("SelectionTestHadProgress",PlayerPrefs.HasKey(Key));
        UnityEditor.SessionState.SetInt("SelectionTestProgress",PlayerPrefs.GetInt(Key,0));
        PlayerPrefs.SetInt(Key,0);
    }
    [TearDown] public void RestoreProgress()
    {
        if(UnityEditor.SessionState.GetBool("SelectionTestHadProgress",false))PlayerPrefs.SetInt(Key,UnityEditor.SessionState.GetInt("SelectionTestProgress",0));
        else PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
    [Test] public void ButtonsHaveUniformVisibleSizeAndAlignedCaptionsWithoutChangingClicks()
    {
        var previous=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Stage_Select.unity");
            float[] xs={.078f,.25115f,.419f,.585f,.757f,.9215f};
            float[] labelWidths={270,256,256,256,257,257};
            for(int i=0;i<6;i++)
            {
                var button=GameObject.Find("Stage"+i+"Button").GetComponent<Button>();
                var rect=(RectTransform)button.transform;
                Assert.AreEqual(new Vector2(154,154),rect.sizeDelta);
                Assert.AreEqual(new Vector2(xs[i],i==1||i==5?.4088f:.41f),rect.anchorMin);
                var art=button.transform.Find("Artwork").GetComponent<Image>();
                Assert.AreEqual(154,art.rectTransform.sizeDelta.y*243/art.sprite.rect.height,.01f);
                Assert.IsTrue(art.preserveAspect);Assert.IsFalse(art.raycastTarget);
                Assert.AreSame(art,button.targetGraphic);Assert.IsTrue(button.interactable);
                Assert.AreEqual(1,button.onClick.GetPersistentEventCount());
                Assert.AreEqual("SelectStage",button.onClick.GetPersistentMethodName(0));
                var label=GameObject.Find("Stage"+i+"Label").GetComponent<Image>();
                Assert.AreEqual(244,label.rectTransform.sizeDelta.x*labelWidths[i]/label.sprite.rect.width,.01f);
                Assert.AreEqual(new Vector2(xs[i],.265f),label.rectTransform.anchorMin);
            }
            Assert.IsFalse(scene.GetRootGameObjects().Any(g=>g.name.Contains("GameFlow")),"편집 도구는 런타임 관리자를 씬에 저장하지 않는다.");
        }
        finally
        {
            if(previous.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
    }
    [UnityTest] public IEnumerator ClearDimsButAllowsReplayAndHoverDarkensBothStates()
    {
        yield return new EnterPlayMode();yield return Journey();yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;
        var op=SceneManager.LoadSceneAsync("Stage_Select");while(!op.isDone)yield return null;yield return null;
        var flow=GameFlowController.EnsureExists();
        Assert.IsFalse(flow.IsStageCleared(1));Assert.IsFalse(flow.IsStageCleared(-1));Assert.IsFalse(flow.IsStageCleared(6));
        var button=GameObject.Find("Stage1Button").GetComponent<Button>();
        var art=(Image)button.targetGraphic;
        Assert.AreEqual(1,button.colors.normalColor.r,.001f);
        Capture("Normal");
        var pointer=new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerEnterHandler);
        yield return new WaitForSecondsRealtime(.16f);
        Assert.Less(art.canvasRenderer.GetColor().r,.85f);Capture("Hover");
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerExitHandler);
        yield return new WaitForSecondsRealtime(.16f);
        Assert.AreEqual(1,art.canvasRenderer.GetColor().r,.01f);
        Assert.IsTrue(flow.StartStage1Session(8000));
        Assert.IsFalse(flow.TryClearStage1());Assert.IsFalse(flow.IsStageCleared(1));
        Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(flow.Session.RunId,1,"selection-clear-style",8000)));
        Assert.IsTrue(flow.TryClearStage1());
        Assert.IsTrue(flow.IsStageCleared(1));Assert.IsFalse(flow.IsStageCleared(2));
        Assert.AreEqual(2,PlayerPrefs.GetInt(Key)&2);
        yield return new WaitForSecondsRealtime(.16f);
        Assert.IsTrue(button.interactable);Assert.AreEqual(.56f,button.colors.normalColor.r,.001f);
        Assert.AreEqual(.56f,art.canvasRenderer.GetColor().r,.01f);Capture("Cleared");
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerEnterHandler);
        yield return new WaitForSecondsRealtime(.16f);
        Assert.Less(art.canvasRenderer.GetColor().r,.5f);Capture("ClearedHover");
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>!flow.IsSwitchingScene&&!GameplayLoadingBridge.IsTransitionActive);
        button=GameObject.Find("Stage1Button").GetComponent<Button>();
        Assert.AreEqual(.56f,button.colors.normalColor.r,.001f);
        Assert.IsTrue(button.interactable);
        button.onClick.Invoke();Assert.IsTrue(flow.IsSwitchingScene);
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen"&&!flow.IsSwitchingScene&&flow.Stage1Mode);
        Assert.IsTrue(flow.Stage1Mode);Assert.IsTrue(flow.IsStageCleared(1));
    }
    static void Capture(string name)
    {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"/tmp/CookAndRun-Selection-"+name+".png",1920,640});
    }
    static IEnumerator Until(Func<bool> condition)
    {
        double end=Time.realtimeSinceStartupAsDouble+35;
        while(!condition()){Assert.Less(Time.realtimeSinceStartupAsDouble,end);yield return null;}
    }
    [UnityTearDown] public IEnumerator Cleanup(){if(Application.isPlaying)yield return new ExitPlayMode();}
}
