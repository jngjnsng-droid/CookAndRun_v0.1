using System.Collections;
using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>기존 시작 씬 연결. MainPlay가 준비한 실제 0번은 유지하고 직접 본편 진입일 때만 1번 세션을 만든다.
    /// 기존 Kitchen으로 이동하며 같은 단계 왕복에는 새 세션을 만들지 않는다.</summary>
    public sealed class Stage1Entry : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            var flow=CookAndRun.Progression.GameFlowController.EnsureExists();
            // 공통 전환이 끝난 뒤 초기화한다. 실제 튜토리얼 세션은 그대로 유지한다.
            while(flow.IsSwitchingScene || CookAndRun.Progression.GameplayLoadingBridge.IsTransitionActive) yield return null;
            // 공통 로딩이 이미 주방까지 이어 처리했으면 영속 Run에 붙은 Entry는 재이동하지 않는다.
            string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene != "Stage1_Start" && scene != "Stage2_Start") yield break;
            var run=Stage1Run.Instance;
            if(run==null)yield break;
            // Stage2_Start 직접 Play도 선택 화면과 같은 학교 오프닝으로 준비한다.
            if(scene=="Stage2_Start" && !flow.IsStage2OpeningPending)
            { flow.StartStage2Opening();yield break; }
            run.EnsureStarted();
            while(flow.IsSwitchingScene || flow.Session.LoadingDepth>0) yield return null;
            if(flow.IsStage1OpeningPending || flow.IsStage2OpeningPending || flow.IsStage3OpeningPending)flow.ContinueStage1OpeningToKitchen();
            else if(flow.CanAcceptActions)run.Travel("Kitchen");
        }
    }
}
