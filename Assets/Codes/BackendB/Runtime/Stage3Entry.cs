using System.Collections;
using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>3번 선택의 준비 씬 연결. 실제 공통 Run을 준비한 후 기존 주방으로 이어간다. 주문/정산은 별도 구현하지 않는다.</summary>
    public sealed class Stage3Entry : MonoBehaviour
    {
        IEnumerator Start()
        {
            var flow=CookAndRun.Progression.GameFlowController.EnsureExists();
            while(flow.IsSwitchingScene || CookAndRun.Progression.GameplayLoadingBridge.IsTransitionActive)yield return null;
            if(!flow.IsStage3OpeningPending && !flow.Stage1Mode) {flow.StartStage3Opening();yield break;}
            var run=Stage1Run.Instance;
            if(run==null)yield break;
            run.EnsureStarted();
            if(flow.IsStage3OpeningPending)flow.ContinueStage1OpeningToKitchen();
            else if(flow.CanAcceptActions)run.Travel("Kitchen");
        }
    }
}
