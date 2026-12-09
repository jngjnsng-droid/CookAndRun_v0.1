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
using Object = UnityEngine.Object;

public sealed class Stage5OpeningHandoffTests
{
    [SetUp] public void SaveProfile() => TutorialTestActions.BeginSavedProfile(nameof(Stage5OpeningHandoffTests));
    [TearDown] public void RestoreProfile() => TutorialTestActions.EndSavedProfile(nameof(Stage5OpeningHandoffTests));
    [UnityTearDown] public IEnumerator LeavePlayMode() { if(Application.isPlaying) yield return new ExitPlayMode(); }

    [UnityTest] public IEnumerator DialogueWalkAndTitleLeadStraightIntoGameplay()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach(var frame in StudioTestSteps.Frames(Handoff(false)))yield return frame;
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator SkipUsesTheSameSingleTitleAndStartingPositions()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach(var frame in StudioTestSteps.Frames(Handoff(true)))yield return frame;
        yield return new ExitPlayMode();
    }
    static IEnumerator Handoff(bool skip)
    {
        Application.runInBackground = true;
        yield return SceneManager.LoadSceneAsync("Stage5_Start");
        yield return Until(() => GameObject.Find("Stage5Host") != null);
        var opening = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c => c.GetType().Name == "Stage5Opening");
        var flow = GameFlowController.Instance;
        Assert.IsFalse(flow.IsEditorCutscenePreview);
        int completed = 0;
        flow.Stage5OpeningCompleted += () => completed++;
        if(skip) opening.GetType().GetMethod("Skip").Invoke(opening, null);
        bool walked = false;
        float deadline = Time.realtimeSinceStartup + 70;
        while(GameObject.Find("Stage3TitleCanvas") == null)
        {
            if(opening != null && (string)opening.GetType().GetProperty("Phase").GetValue(opening) == "Walk") walked = true;
            Assert.IsNull(GameObject.Find("Stage5Banner"), "본편 오프닝에 중복 제목을 표시하지 않는다.");
            if(completed > 0)
            {
                var transition = GameObject.Find("SceneTransition");
                if(transition != null)
                {
                    foreach(var label in transition.GetComponentsInChildren<Text>())
                        Assert.IsFalse(label.gameObject.activeInHierarchy, "대화 뒤 오토바이 로딩 문구가 나타나지 않는다.");
                    foreach(var image in transition.GetComponentsInChildren<Image>())
                        if(image.mainTexture != Texture2D.whiteTexture && image.sprite != null)
                            Assert.AreEqual(0, image.color.a, "대화 뒤 오토바이 캐릭터가 나타나지 않는다.");
                }
            }
            Assert.Less(Time.realtimeSinceStartup, deadline, "게임 시작 제목 대기 시간 초과");
            yield return null;
        }
        Assert.AreEqual("Stage5_Kitchen", SceneManager.GetActiveScene().name);
        Assert.AreEqual(1, completed);
        if(!skip)Assert.IsTrue(walked, "전체 재생은 대화 뒤 각자 주방으로 걷기를 거친다.");
        var title = GameObject.Find("Stage3TitleCanvas");
        var labels = title.GetComponentsInChildren<Text>();
        Assert.IsTrue(labels.Any(t => t.text == "STAGE 5"));
        Assert.IsTrue(labels.Any(t => t.text == "정면 승부"));
        var player = GameObject.Find("Stage5 Costume").transform;
        var boss = GameObject.Find("Boss Chef").transform;
        var playerPosition = player.position;
        var bossPosition = boss.position;
        var cameraPosition = Camera.main.transform.position;
        Capture(skip ? "SkippedTitle" : "DialogueTitle");
        var banner = title.transform.Find("Stage5Banner").GetComponent<CanvasGroup>();
        Assert.AreEqual(new Vector2(570, 142.5f), ((RectTransform)banner.transform).sizeDelta);
        bool faded = false;
        float previousAlpha = 1;
        while(title != null && title.activeInHierarchy)
        {
            Assert.LessOrEqual(banner.alpha, previousAlpha + .001f);
            faded |= banner.alpha > 0 && banner.alpha < .98f;
            previousAlpha = banner.alpha;
            Assert.AreEqual(0, flow.Session.ElapsedSeconds, .001);
            Assert.Less(Vector3.Distance(playerPosition, player.position), .001f);
            Assert.Less(Vector3.Distance(bossPosition, boss.position), .001f);
            Assert.Less(Vector3.Distance(cameraPosition, Camera.main.transform.position), .001f);
            yield return null;
        }
        Assert.IsTrue(faded, "결승 팻말도 중간 투명도를 거쳐 사라진다.");
        // 중첩 코루틴 종료를 러너가 관찰하는 프레임 차이만 허용한다. 1.2초 카메라 연출은 허용하지 않는다.
        int releaseFrame=Time.frameCount;
        while(!flow.CanAcceptActions && Time.frameCount-releaseFrame<3)yield return null;
        Assert.IsTrue(flow.CanAcceptActions, $"제목 종료 후 즉시 조작: 로딩={flow.Session.LoadingDepth}, 소개={flow.IsStage5OpeningPending}, 전환={flow.IsSwitchingScene}/{GameplayLoadingBridge.IsTransitionActive}");
        Assert.AreEqual(0, flow.Session.LoadingDepth);
        Assert.IsFalse(GameplayLoadingBridge.IsTransitionActive);
        Assert.Less(Vector3.Distance(cameraPosition, Camera.main.transform.position), .001f);
        Assert.IsNotNull(Stage1Run.Instance.Batch);
        int renderFrame=Time.frameCount;
        while(Time.frameCount-renderFrame<2)yield return null;
        Capture(skip ? "SkippedGameplay" : "DialogueGameplay");
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float deadline = Time.realtimeSinceStartup + 30;
        while(!condition()) { Assert.Less(Time.realtimeSinceStartup, deadline); yield return null; }
    }
    static void Capture(string name)
    {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        System.IO.Directory.CreateDirectory("Documentation/Stage5HandoffValidation");
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage5HandoffValidation/"+name+".png",1280,720});
    }
}
