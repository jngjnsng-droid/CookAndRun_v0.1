using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>공통 배달 UI 연결 계약. View는 이 창구를 호출하고 시간/정산/봉투를 직접 변경하지 않는다.</summary>
    public interface IDeliveryViewContext
    {
        TutorialDeliveryData PresentationData {get;}
        Transform Player {get;}
        Transform Customer {get;}
        Transform Doorstep {get;}
        /// <summary>프론트 읽기 전용: 각 Controller의 기존 F 진입 기준점. 안내는 이 위치를 사용하며 거리·고객 상태를 바꾸지 않는다.</summary>
        Transform InteractionTarget {get;}
        /// <summary>확정된 A 정산만 표시한다. 튜토리얼은 재화 정산 없음으로 구분하며 UI에서 돈을 변경하지 않는다.</summary>
        string SettlementSummary {get;}
        DeliveryCustomerState CustomerState {get;}
        DeliveryResult LastResult {get;}
        int RemainingBags {get;}
        int PendingOrderCount {get;}
        bool ReactionFinished {get;}
        /// <summary>표시/입력 담당 읽기: 같은 현재 대상 거리·창·등장·진행 조건을 통과했을 때만 true. F 안내와 실제 메뉴 진입이 함께 사용한다.</summary>
        bool CanStartInteraction {get;}
        void Close();
        /// <summary>이전 씬 콜백 호환용. 영수증은 열지 않으며 배달지 요청사항은 HUD가 자동 표시한다.</summary>
        void OpenTravelReceipt();
        bool ActivateInteractionSlot(int slot);
        void OpenConfirmation();
        void OpenBag();
        void SelectBag(string id);
        void Confirm();
        void AcknowledgeResult();
        void ReturnToShop();
    }
}
