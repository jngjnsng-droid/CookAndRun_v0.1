using System;
namespace CookAndRun.Delivery
{
    /// <summary>튜토리얼에서만 보관하는 전달 직전 실제 주문/봉투 사본. 외부 원본 변경 및 반복 복원을 차단한다.</summary>
    public sealed class TutorialDeliveryCheckpoint
    {
        readonly DeliveryOrder order;
        readonly Bag bag;
        bool restored;
        /// <summary>B 전달 확정 담당: 소비 전 ReadOrder/ReadBag 사본을 전달한다. null은 예외. expected로 봉투를 만들지 않는다.</summary>
        public TutorialDeliveryCheckpoint(DeliveryOrder order, Bag bag)
        {
            this.order=DeliverySession.Copy(order ?? throw new ArgumentNullException(nameof(order)));
            this.bag=DeliverySession.Copy(bag ?? throw new ArgumentNullException(nameof(bag)));
        }
        /// <summary>B 재시도 담당 읽기: 실제 음식이 맞는 해당 실패이며 원래 봉투가 없을 때만 true. 상태 변경 없음.</summary>
        public bool CanRestore(DeliverySession session)
        {
            var result=session?.GetResult(order.orderId);
            return !restored && result!=null && !result.Success && result.FoodMatches && result.BagId==bag.id && session.ReadBag(bag.id)==null;
        }
        /// <summary>B의 명시적 배달 재시도에서만 호출. A 수락 콜백이 true일 때 실제 봉투 ID/내용과 주문을 한 번 복구한다.
        /// 실패/중복/음식 불일치는 false, 무변경. 재화와 시간은 복구하지 않는다.</summary>
        public bool TryRestore(DeliverySession session, Func<bool> accept)
        {
            if(!CanRestore(session) || !session.RestoreTutorial(order,bag,accept))return false;
            restored=true;return true;
        }
    }
}
