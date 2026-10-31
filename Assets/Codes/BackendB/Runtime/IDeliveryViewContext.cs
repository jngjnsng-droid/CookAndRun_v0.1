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
