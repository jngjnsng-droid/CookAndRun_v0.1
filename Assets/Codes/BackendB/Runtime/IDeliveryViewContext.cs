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
        DeliveryCustomerState CustomerState {get;}
        DeliveryResult LastResult {get;}
        int RemainingBags {get;}
        int PendingOrderCount {get;}
        bool ReactionFinished {get;}
        /// <summary>표시/입력 담당 읽기: 같은 문 거리·창·등장·진행 조건을 통과했을 때만 true. F 안내와 실제 메뉴 진입이 함께 사용한다.</summary>
        bool CanStartInteraction {get;}
        void Close();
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
