using System.Collections.Generic;
using UnityEngine;

namespace CookAndRun.Delivery
{
    [CreateAssetMenu(menuName = "CookAndRun/Tutorial Delivery Data")]
    public sealed class TutorialDeliveryData : ScriptableObject
    {
        [Tooltip("연습용 주문/봉투. 본편 기획 확정값이나 조리 완료 데이터가 아닙니다.")]
        public DeliveryOrder order = new DeliveryOrder();
        [Tooltip("표시용 고객/배달지 이름. 주문 식별자와 판정은 변경하지 않습니다.")]
        public string customerDisplayName, destinationDisplayName;
        public string DestinationLabel => string.IsNullOrWhiteSpace(destinationDisplayName) ? order.destinationId : destinationDisplayName;
        public bool usePracticeBags = true;
        public List<Bag> practiceBags = new List<Bag>();
        [Tooltip("표시용 재료 목록. 없는 재료도 X로 표시하며 판정에는 사용하지 않습니다.")]
        public List<Amount> ingredientCatalog = new List<Amount> {
            new Amount("bun", "빵"), new Amount("patty", "패티"), new Amount("cheese", "치즈"),
            new Amount("lettuce", "양상추"), new Amount("tomato", "토마토"), new Amount("onion", "양파") };
        public string successResponse = "감사해요! 잘 먹을게요.";
        public string failureResponse = "주문과 달라요. 확인해 주세요.";
        [System.Serializable] public sealed class ResponseRule
        {
            [Tooltip("실제 판정 이유에 이 문자열이 있을 때만 사용. 위에서부터 검사합니다.")]
            public string reasonContains;
            public string response;
        }
        public List<ResponseRule> responses = new List<ResponseRule>();
        public string GetResponse(DeliveryResult result)
        {
            if (result.Success) return successResponse;
            foreach (var rule in responses)
                if (!string.IsNullOrEmpty(rule.reasonContains))
                    foreach (var reason in result.Reasons)
                        if (reason.Contains(rule.reasonContains)) return rule.response;
            return failureResponse;
        }
    }
}
