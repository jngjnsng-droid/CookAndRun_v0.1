using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
[InitializeOnLoad]
public static class Stage5HandoffLocalRunner
{
    static TestRunnerApi runner;
    static Stage5HandoffLocalRunner()
    {
        runner=ScriptableObject.CreateInstance<TestRunnerApi>();
        runner.RegisterCallbacks(new Results());
        EditorApplication.delayCall+=Start;
    }
    static void Start()
    {
        if(!File.Exists("Temp/Stage5Handoff.run") || EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete("Temp/Stage5Handoff.run");
        runner.Execute(new ExecutionSettings(new Filter {testMode=TestMode.EditMode,testNames=new[]{"Stage5OpeningHandoffTests","Stage5DuelTests.DirectKitchenAndSelectionStartUseTheSameSavedDuel"}}));
    }
    sealed class Results:ICallbacks
    {
        public void RunStarted(ITestAdaptor tests){}
        public void TestStarted(ITestAdaptor test){}
        public void TestFinished(ITestResultAdaptor result){}
        public void RunFinished(ITestResultAdaptor result)
        {
            Directory.CreateDirectory("Documentation/Stage5HandoffValidation");
            TestRunnerApi.SaveResultToFile(result,"Documentation/Stage5HandoffValidation/Results.xml");
            Debug.Log("STAGE5_HANDOFF_TESTS: "+result.TestStatus+" "+result.PassCount+"/"+result.FailCount);
        }
    }
}