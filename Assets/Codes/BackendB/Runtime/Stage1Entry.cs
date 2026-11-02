using System.Collections;
using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>기존 시작 씬 연결. MainPlay가 준비한 실제 0번은 유지하고 직접 본편 진입일 때만 1번 세션을 만든다.
    /// 기존 Kitchen으로 이동하며 같은 단계 왕복에는 새 세션을 만들지 않는다.</summary>
    public sealed class Stage1Entry : MonoBehaviour
    {
        IEnumerator Start()
        {
            var run=Stage1Run.Instance;run.EnsureStarted();
            var flow=CookAndRun.Progression.GameFlowController.Instance;
            // MainPlay→이 시작 씬의 A 로딩 토큰을 먼저 해제한다. 직접 씬 실행도 같은 경로다.
            while(flow.IsSwitchingScene || flow.Session.LoadingDepth>0)yield return null;
            if(run!=null && flow.CanAcceptActions)run.Travel("Kitchen");
        }
    }
}
