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
            while(flow.IsSwitchingScene || CookAndRun.Progression.GameplayLoadingBridge.IsTransitionActive) yield return null;
            var run=Stage1Run.Instance;run.EnsureStarted();run.Travel("Kitchen");
        }
    }
}
