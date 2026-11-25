using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class EditorStagePlayTests
{
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(EditorStagePlayTests), 0);
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(EditorStagePlayTests));
    [UnityTearDown] public IEnumerator Leave() { if(Application.isPlaying)yield return new ExitPlayMode(); }

    [Test] public void MenusHaveSixPlayableStagesAndTwelveSeparatePreviewsWithoutDuplicates()
    {
        var entries = TypeCache.GetMethodsWithAttribute<MenuItem>()
            .SelectMany(m => m.GetCustomAttributes<MenuItem>()).Where(a => !a.validate && a.menuItem.StartsWith("CookAndRun/")).ToArray();
        Assert.IsEmpty(entries.GroupBy(e => e.menuItem).Where(g => g.Count() > 1));
        Assert.AreEqual(6, entries.Count(e => e.menuItem.StartsWith("CookAndRun/플레이/") && e.menuItem.Count(c => c == '/') == 2));
        Assert.AreEqual(12, entries.Count(e => e.menuItem.StartsWith("CookAndRun/연출 미리보기/")));
        Assert.IsTrue(entries.All(e => e.menuItem.StartsWith("CookAndRun/플레이/") || e.menuItem.StartsWith("CookAndRun/연출 미리보기/") || e.menuItem.StartsWith("CookAndRun/개발 도구/") || e.menuItem == "CookAndRun/메뉴 사용 안내"));
    }

    [Test] public void LeavingMenuPlayRestoresOriginalStartScene()
    {
        var previousStart = EditorSceneManager.playModeStartScene;
        string previous = UnityEditor.SessionState.GetString("CookAndRun.CutscenePreview.Previous", "");
        bool pending = UnityEditor.SessionState.GetBool("CookAndRun.CutscenePreview.Pending", false);
        string activePath = SceneManager.GetActiveScene().path;
        try
        {
            var expected = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Kitchen.unity");
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Stage_Select.unity");
            UnityEditor.SessionState.SetString("CookAndRun.CutscenePreview.Previous", AssetDatabase.GetAssetPath(expected));
            UnityEditor.SessionState.SetBool("CookAndRun.CutscenePreview.Pending", true);
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("StageCutscenePreview")).First(t => t != null);
            type.GetMethod("Changed", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { PlayModeStateChange.EnteredEditMode });
            Assert.AreEqual(expected, EditorSceneManager.playModeStartScene);
            Assert.IsFalse(UnityEditor.SessionState.GetBool("CookAndRun.CutscenePreview.Pending", true));
            Assert.AreEqual(activePath, SceneManager.GetActiveScene().path);
        }
        finally
        {
            EditorSceneManager.playModeStartScene = previousStart;
            UnityEditor.SessionState.SetString("CookAndRun.CutscenePreview.Previous", previous);
            UnityEditor.SessionState.SetBool("CookAndRun.CutscenePreview.Pending", pending);
        }
    }

    [UnityTest] public IEnumerator AllStagesStartNormalGameplayWithoutChangingSavedProgress()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        string saved = PlayerPrefs.GetString(PlayerProgressStore.DefaultKey, "");
        int clears = PlayerPrefs.GetInt("CookAndRun.ClearedStages", 0);
        yield return SceneManager.LoadSceneAsync("Stage_Select");
        for(int stage=0; stage<=5; stage++)
        {
            yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && GameFlowController.Instance != null && !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsTransitionActive);
            var flow = GameFlowController.Instance;
            Assert.IsTrue(flow.BeginEditorStagePlay(stage));
            int selected = stage;
            yield return Until(() => flow.HasRun && flow.Session.ChapterNumber == selected &&
                SceneManager.GetActiveScene().name == (selected == 5 ? "Stage5_Start" : "Kitchen") &&
                !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            Assert.IsFalse(flow.IsEditorCutscenePreview, "본편 플레이가 연출 프리뷰 모드로 진입하면 안 된다.");
            // 실제 저장 경계를 호출해도 기존 프로필/클리어 비트가 유지되는지 검사한다.
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(GameFlowController).GetMethod("SaveProgress", flags).Invoke(flow, null);
            typeof(GameFlowController).GetMethod("RecordStageClear", flags).Invoke(flow, new object[] { stage });
            Assert.AreEqual(saved, PlayerPrefs.GetString(PlayerProgressStore.DefaultKey, ""));
            Assert.AreEqual(clears, PlayerPrefs.GetInt("CookAndRun.ClearedStages", 0));
            Assert.IsTrue(flow.ReturnToStageSelection());
        }
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && !GameplayLoadingBridge.IsTransitionActive);
        yield return new ExitPlayMode();
    }
    static IEnumerator Until(Func<bool> ready)
    {
        float deadline = Time.realtimeSinceStartup + 45;
        while(!ready() && Time.realtimeSinceStartup < deadline)yield return null;
        Assert.IsTrue(ready(), "개별 스테이지 실행 대기 초과: " + SceneManager.GetActiveScene().name);
    }
}
