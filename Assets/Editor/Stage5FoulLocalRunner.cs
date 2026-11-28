using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

// 실행 중인 에디터를 종료하거나 씬을 저장하지 않는다. 명시적인 로컬 마커가 있을 때만 기존 자동화 테스트를 실행한다.
[InitializeOnLoad]
public static class Stage5FoulLocalRunner
{
    static TestRunnerApi runner;
    const string ActiveKey = "CookAndRun.Stage5FoulTest.Active";
    static Stage5FoulLocalRunner()
    {
        runner = ScriptableObject.CreateInstance<TestRunnerApi>(); runner.RegisterCallbacks(new Results());
        EditorApplication.update += Poll;
    }
    static void Poll()
    {
        if (SessionState.GetBool(ActiveKey, false) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            !File.Exists("Temp/Stage5Foul.run")) return;
        File.Delete("Temp/Stage5Foul.run"); SessionState.SetBool(ActiveKey, true);
        foreach (var path in new[] { "Assets/Resources/Stage5/Fouls/Employee.png", "Assets/Resources/Stage5/Fouls/Referee.png" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null && !importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
        }
        runner.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode,
            testNames = new[] { "Stage5KitchenFoulTests.ScreenHintRequiresDirectWitnessAndReportFollowsPlayerWithVoiceAndCard", "Stage5DuelTests.Stage5KeepsKitchenAndDeliveryInOneAttempt" } }));
    }
    sealed class Results : ICallbacks
    {
        public void RunStarted(ITestAdaptor tests) { Debug.Log("STAGE5_FOUL_TESTS_STARTED"); }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { Debug.Log("STAGE5_FOUL_TEST: " + result.Name + " " + result.TestStatus + " " + result.Message); }
        public void RunFinished(ITestResultAdaptor result)
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            Directory.CreateDirectory("Documentation/Stage5FoulValidation");
            TestRunnerApi.SaveResultToFile(result, "Documentation/Stage5FoulValidation/Results.xml");
            Debug.Log("STAGE5_FOUL_TESTS: " + result.TestStatus + " " + result.PassCount + "/" + result.FailCount);
            SessionState.SetBool(ActiveKey, false);
        }
    }
}
