using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>공용 주문 패널을 주방과 배달 HUD 및 포장 화면에 연결한다.</summary>
    public sealed class Stage1OrderBoard : MonoBehaviour
    {
        private SchoolOrderBoard board;

        /// <summary>HUD/포장이 생성한 패널에 현재 회차와 닫기 버튼을 한 번 연결한다.</summary>
        public void Initialize(Stage1Run run, Text legacyLabel, Button close)
        {
            board = gameObject.AddComponent<SchoolOrderBoard>();
            board.Initialize(run, legacyLabel, close);
        }

        /// <summary>배치 담당이 현재 주문과 화면 상태에 맞는 패널 너비와 높이(UI 단위)를 읽는다.</summary>
        public Vector2 PanelSize => board.PanelSize;
        internal void SetTutorialKitchenSize(Vector2 size) => board.SetTutorialKitchenSize(size);
        internal void SetStudioAssemblyHeight(int height) => board.SetStudioAssemblyHeight(height);
        internal void SetCooking(bool cooking) => board.SetCooking(cooking);
        /// <summary>포장 담당이 연결 후 사용할 주문서 너비(UI 단위)를 지정한다.</summary>
        public void SetReadingWidth(float width) => board.SetReadingWidth(width);
        /// <summary>주문창을 소유한 HUD·포장이 활성 입력 프레임마다 호출한다.
        /// 숫자 1~3은 주문 목록 순서이며 비활성 창/없는 주문/문자 입력 중에는 변경하지 않는다. 반환값 없음.</summary>
        public void ReadNumberShortcut() => board.ReadNumberShortcut();
        internal void SetAssemblyMode(bool assembly) => board.SetAssemblyMode(assembly);
        internal bool SetDestinationMode(bool automatic, string id) => board.SetDestinationMode(automatic, id);
        /// <summary>포장/배달 HUD가 새 화면이나 주문 갱신 때 호출한다. 현재 주문을 다시 읽는다.</summary>
        public void Refresh() => board.Refresh();
        /// <summary>기본 레시피 버튼이나 검사 담당이 현재 주문과 기본 레시피 표시를 전환한다.</summary>
        public void ToggleRecipeHelp() => board.ToggleRecipeHelp();
    }
}
