using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>본편 시작 씬 연결. STAGE1 세션을 만든 뒤 기존 Kitchen으로 이동하여 조리 때부터 같은 5분을 사용한다.</summary>
    public sealed class Stage1Entry : MonoBehaviour
    {
        void Start() {var run=Stage1Run.Instance;run.EnsureStarted();run.Travel("Kitchen");}
    }
}
