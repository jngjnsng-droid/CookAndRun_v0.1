using UnityEngine;

namespace CookAndRun.Stage5
{
    // 5번 전용 설정 복제본의 수명만 관리한다. 공용 Resources 원본은 파괴하지 않는다.
    public sealed class Stage5OwnedConfig : MonoBehaviour
    {
        internal Object asset;
        void OnDestroy() { if (asset != null) Destroy(asset); }
    }
}
