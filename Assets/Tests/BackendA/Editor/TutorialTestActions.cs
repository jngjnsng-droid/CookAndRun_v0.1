using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// 기존 회귀 테스트도 실제 사용자의 새 설명 확인 버튼을 거친다. 프로덕션에 자동 넘김을 넣지 않는다.
internal static class TutorialTestActions
{
    internal static IEnumerator AcceptChefLine(string line)
    {
        float deadline = Time.realtimeSinceStartup + 25;
        while (Time.realtimeSinceStartup < deadline)
        {
            var dialogue = GameObject.Find("KitchenDialogueCard");
            if (dialogue != null && dialogue.transform.Find("Dialogue").GetComponent<Text>().text == line)
            {
                var button = dialogue.GetComponentInChildren<Button>();
                Assert.IsNotNull(button, line);
                button.onClick.Invoke();
                yield return null;
                yield break;
            }
            yield return null;
        }
        Assert.Fail("셰프 대사를 찾지 못했습니다. " + line);
    }
    // 결과/음향/선택 화면 회귀 테스트용: 주문 세 건을 채우고 연출 완료 콜백만 대신한다.
    internal static void FinishStage1Ending()
    {
        var flow=CookAndRun.Progression.GameFlowController.Instance;
        while(flow.Session.CompletedOrders<3)
            Assert.IsTrue(flow.TrySettleStage1Order(new CookAndRun.Progression.OrderOutcome(
                flow.Session.RunId,1,"ending-regression-"+flow.Session.CompletedOrders,0)));
        flow.PublishStage1Settlement();
        Assert.IsTrue(flow.IsStage1EndingPending);
        Assert.IsTrue(flow.CompleteStage1Ending(flow.Session.RunId));
    }

    // 영구 저장 도입 후 테스트 간 재화/클리어가 누적되지 않도록 원래 프로필을 보존한다.
    internal static void BeginSavedProfile(string scope,int clears=0)
    {
        foreach(var key in new[]{CookAndRun.Progression.PlayerProgressStore.DefaultKey,"CookAndRun.ClearedStages"}) {
            UnityEditor.SessionState.SetBool(scope+".Had."+key,PlayerPrefs.HasKey(key));
            UnityEditor.SessionState.SetString(scope+".Value."+key,key=="CookAndRun.ClearedStages"?PlayerPrefs.GetInt(key).ToString():PlayerPrefs.GetString(key));
            PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.SetInt("CookAndRun.ClearedStages",clears);
        new CookAndRun.Progression.PlayerProgressStore().Save(0,clears,new System.Collections.Generic.Dictionary<string,int>());
    }
    internal static void EndSavedProfile(string scope)
    {
        foreach(var key in new[]{CookAndRun.Progression.PlayerProgressStore.DefaultKey,"CookAndRun.ClearedStages"}) {
            if(!UnityEditor.SessionState.GetBool(scope+".Had."+key,false))PlayerPrefs.DeleteKey(key);
            else if(key=="CookAndRun.ClearedStages")PlayerPrefs.SetInt(key,int.Parse(UnityEditor.SessionState.GetString(scope+".Value."+key,"0")));
            else PlayerPrefs.SetString(key,UnityEditor.SessionState.GetString(scope+".Value."+key,""));
        }
        PlayerPrefs.Save();
    }
    // 시작 선택 화면에서도 실제 버튼을 통해 새 게임/현재 회차 재개를 확정한다.
    internal static void ChooseStart()
    {
        if (CookAndRun.Progression.GameplayLoadingBridge.HasBusinessRun)
        {
            GameObject.Find("StartGameChoices/Choices/Continue").GetComponent<Button>().onClick.Invoke();
            return;
        }
        var fresh = GameObject.Find("StartGameChoices/Choices/Fresh").GetComponent<Button>();
        fresh.onClick.Invoke();
        if (fresh.GetComponentInChildren<Text>().text == "초기화하고 시작") fresh.onClick.Invoke();
    }
    internal static IEnumerator AcceptStageIntroduction()
    {
        float end=Time.realtimeSinceStartup+30;
        while(CookAndRun.Progression.GameplayLoadingBridge.StageIntroductionPending && Time.realtimeSinceStartup<end) {
            var next=GameObject.Find("IntroductionNext")?.GetComponent<Button>();
            if(next!=null && next.gameObject.activeInHierarchy)next.onClick.Invoke();
            yield return null;
        }
        Assert.IsFalse(CookAndRun.Progression.GameplayLoadingBridge.StageIntroductionPending,"지도 둘러보기와 마지막 계속하기까지 확인한다.");
    }
    internal static void ClickBriefingIfVisible()
    {
        var button=(GameObject.Find("ConfirmStageRules")??GameObject.Find("BeginPractice")??GameObject.Find("SchoolCookingUnderstood")??GameObject.Find("Stage3RulesUnderstood"))?.GetComponent<Button>();
        if(button!=null && button.isActiveAndEnabled)button.onClick.Invoke();
    }
    // 현관 전용 검사는 추격 자체를 재검증하지 않지만 승리 뒤 정체 공개/가방 회수까지 기다린다.
    // 실제 추격/패배/재도전은 Stage3TugPlayTests가 별도로 검증한다.
    internal static IEnumerator FinishStage3Encounter()
    {
        var run=CookAndRun.Delivery.Stage1Run.Instance;
        var flow=CookAndRun.Progression.GameFlowController.Instance;
        Assert.IsTrue(flow.TryBeginStage3Tug(run.AttemptToken,false));
        for(int i=0;i<10;i++){flow.TickStage3Tug(run.AttemptToken,0,false);flow.TickStage3Tug(run.AttemptToken,0,true);}
        yield return null;yield return null;
        var view=UnityEngine.Object.FindFirstObjectByType<CookAndRun.Delivery.Stage3TugView>();
        float end=Time.realtimeSinceStartup+45;
        while((!run.Tug.Won || view.IsShowing || !flow.CanAcceptActions) && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(run.Tug.Won && !view.IsShowing && flow.CanAcceptActions,"승리 연출 완료 후 현관 입력 허용");
    }
    internal static IEnumerator AcceptStageRules()
    {
        if(CookAndRun.Progression.GameFlowController.EnsureExists().TutorialGuide.RulesExplained)yield break;
        float deadline=Time.realtimeSinceStartup+10;
        while(GameObject.Find("ConfirmStageRules")==null && Time.realtimeSinceStartup<deadline)yield return null;
        var button=GameObject.Find("ConfirmStageRules");Assert.IsNotNull(button);
        button.GetComponent<Button>().onClick.Invoke();
        while(CookAndRun.Progression.GameplayLoadingBridge.IsLoading && Time.realtimeSinceStartup<deadline)yield return null;
    }
    internal static IEnumerator AcceptBriefing()
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Presentation.TutorialBriefing")).First(t=>t!=null);
        float deadline=Time.realtimeSinceStartup+60;
        while(!CookAndRun.Progression.GameFlowController.EnsureExists().TutorialBriefingConfirmed && Time.realtimeSinceStartup<deadline) {
            ClickBriefingIfVisible();yield return null;
        }
        Assert.IsTrue(CookAndRun.Progression.GameFlowController.EnsureExists().TutorialBriefingConfirmed,"규칙 → 조리/포장 예고 → 조작법 순서의 소개를 확인한다.");
        yield return null;
    }
}
