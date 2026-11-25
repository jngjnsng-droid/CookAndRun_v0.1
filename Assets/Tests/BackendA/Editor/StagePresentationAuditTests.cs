using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class StagePresentationAuditTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(StagePresentationAuditTests),0);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(StagePresentationAuditTests));
    [UnityTearDown] public IEnumerator Leave(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator EveryOpeningReleasesItsVisualsBeforeGameplay()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Stage_Select");
        for(int stage=0;stage<=5;stage++)
        {
            yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsTransitionActive);
            var flow=GameFlowController.Instance;
            Assert.IsTrue(flow.BeginEditorStagePlay(stage));
            yield return Until(()=>SceneManager.GetActiveScene().name==(stage==5?"Stage5_Start":"Kitchen") && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            yield return new WaitForSecondsRealtime(2);
            Stage3TugPlayTests.Capture("Stage"+stage+"_Opening",Screen.width,Screen.height);
            if(stage==5)
            {
                var visible=Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled && !r.forceRenderingOff && r.gameObject.scene.name=="Stage5_Start" && !r.transform.root.name.Contains("Stage5Opening")).Select(r=>r.name).ToArray();
                Assert.IsEmpty(visible,"오프닝에 실제 주방 표시가 겹침: "+string.Join(",",visible));
            }
            yield return Until(()=>flow.CanAcceptActions && !flow.IsClockSuspended && !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsTransitionActive,true);
            yield return null;
            Stage3TugPlayTests.Capture("Stage"+stage+"_Gameplay",Screen.width,Screen.height);
            if(stage==5)
            {
                yield return null;yield return null;
                Debug.Log("Native screen: "+Screen.width+"x"+Screen.height+", HUD: "+((RectTransform)Stage1Run.Instance.hud.transform).rect);
                Stage3TugPlayTests.Capture("Stage5_GameplayNative",Screen.width,Screen.height);
                Stage1Run.Instance.hud.CloseOrders();yield return null;
                Stage3TugPlayTests.Capture("Stage5_GameplayClosed",Screen.width,Screen.height);
            }
            Assert.AreEqual(1,Object.FindObjectsByType<Stage1Run>(FindObjectsSortMode.None).Length,"Run duplication: "+stage);
            Assert.IsNull(GameObject.Find("Stage5World"),"Opening world leaked into gameplay: "+stage);
            foreach(var name in new[]{"Stage1OpeningCanvas","Stage2OpeningCanvas","Stage3OpeningCanvas","Stage5CutsceneCanvas"})Assert.IsNull(GameObject.Find(name),name+" remains after stage "+stage);
            Assert.IsTrue(flow.ReturnToStageSelection());
        }
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !GameplayLoadingBridge.IsTransitionActive);
        yield return new ExitPlayMode();
    }
    static IEnumerator Until(Func<bool> ready,bool skip=false)
    {
        float deadline=Time.realtimeSinceStartup+60;
        while(!ready() && Time.realtimeSinceStartup<deadline)
        {
            if(skip)
            {
                foreach(var component in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(c=>new[]{"KitchenOpening","Stage1Opening","Stage2Opening","Stage3Opening","Stage5Opening"}.Contains(c.GetType().Name)))component.GetType().GetMethod("Skip")?.Invoke(component,null);
                TutorialTestActions.ClickBriefingIfVisible();
                GameObject.Find("StudioRulesUnderstood")?.GetComponent<Button>().onClick.Invoke();
            }
            yield return null;
        }
        Assert.IsTrue(ready(),"Presentation transition timeout: "+SceneManager.GetActiveScene().name);
    }
}
