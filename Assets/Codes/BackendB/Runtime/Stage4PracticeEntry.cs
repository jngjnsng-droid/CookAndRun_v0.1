using System.Collections;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Delivery
{
    /// <summary>Practice 씬을 에디터에서 바로 Play할 때도 Stage 4 배달 연습을 시작한다.</summary>
    [DisallowMultipleComponent]
    public sealed class Stage4PracticeEntry : MonoBehaviour
    {
        IEnumerator Start()
        {
            var flow = GameFlowController.EnsureExists();
            while (flow.IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || flow.Session.LoadingDepth > 0)
                yield return null;

            if (gameObject.scene != SceneManager.GetActiveScene()) yield break;
            if (!flow.TryStartStage4DeliveryPractice())
                Debug.LogError("Stage 4 배달 연습을 시작하지 못했습니다.", this);
        }
    }
}
