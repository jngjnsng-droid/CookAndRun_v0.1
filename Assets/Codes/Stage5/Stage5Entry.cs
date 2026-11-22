using CookAndRun.Progression;
using UnityEngine;
namespace CookAndRun.Stage5
{
    /// <summary>두 5번 씬에 저장되는 초기화 연결. 직접 Play해도 조리 설치 전에 실제 5번을 준비한다.</summary>
    [DefaultExecutionOrder(-20000)]
    public sealed class Stage5Entry : MonoBehaviour
    {
        void Awake()
        {
            if (!GameplayLoadingBridge.IsStage5KitchenScene(gameObject.scene.name)) return;
            var flow = GameplayLoadingBridge.BusinessFlow;
            if (!flow.Stage5Mode && !flow.StartStage5Session(true))
                Debug.LogError("Stage5: 진행 중인 다른 회차를 종료한 뒤 시작하세요.", this);
        }
    }
}
