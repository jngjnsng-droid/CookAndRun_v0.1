using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>실제 인벤토리 구현 시 상속한 컴포넌트를 GrillSystem의 Patty Receiver에 연결한다.</summary>
    public abstract class CookedPattyReceiver : MonoBehaviour
    {
        /// <summary>
        /// 그릴이 완성 패티 회수 시 한 번 호출한다(항상 1개). 성공하면 true,
        /// 가득 참/수신 불가면 아무것도 변경하지 않고 false. false이면 그릴에 패티가 남는다.
        /// 탄 패티에는 호출되지 않는다. 화면에서 별도로 패티 개수를 증가시키지 않는다.
        /// </summary>
        public abstract bool TryAddCookedPatty();
    }
}
