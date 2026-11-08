namespace CookAndRun.Delivery
{
    /// <summary>튜토리얼 안내 전용. 실제 주문 요청 비트에서 다음 행동을 읽으며 주문/판정을 바꾸지 않는다.</summary>
    public static class TutorialDeliveryGuidePlan
    {
        /// <summary>표시 담당: 현재 주문, 실제 호출 기록, 등장 완료 여부로 안내할 행동을 반환한다.
        /// 요구 호출이 없으면 금지되지 않은 호출을 고르고, 문 앞 요청은 등장 단계를 생략한다. null 주문은 None.</summary>
        public static DeliveryAction NextAction(DeliveryOrder order, DeliveryAction performed, bool available)
        {
            if(order==null)return DeliveryAction.None;
            if(available)return (order.required&DeliveryAction.Door)!=0?DeliveryAction.Door:DeliveryAction.Hand;
            foreach(var call in new[]{DeliveryAction.Bell,DeliveryAction.Knock})
                if((order.required&call)!=0 && (performed&call)==0)return call;
            if((order.required&DeliveryAction.Door)!=0)return DeliveryAction.Door;
            if((order.forbidden&DeliveryAction.Bell)==0)return DeliveryAction.Bell;
            if((order.forbidden&DeliveryAction.Knock)==0)return DeliveryAction.Knock;
            return (order.forbidden&DeliveryAction.Door)==0?DeliveryAction.Door:DeliveryAction.None;
        }
    }
}
