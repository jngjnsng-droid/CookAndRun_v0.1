using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>프론트/B가 연결하는 스테이지 주문 원본. 집 프로필과 주문 대상은 독립적이다. 런 시작 때 복사하며 조회 중 변경하지 않는다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Delivery Stage Data")]
    public sealed class DeliveryStageData : ScriptableObject
    {
        public int stageNumber=3;
        public string deliveryScene="Stage3_Delivery";
        public string[] addresses={"10","12","12-2","14","16"};
        public string[] residents={"할머니","졸린 주민","새싹 머리핀 주민","아저씨","할아버지"};
        [SerializeField] internal string[] residentIds = Array.Empty<string>();
        [SerializeField] string[] residentAppearances = Array.Empty<string>();
        public DeliveryOrder[] orders;

        // 주문서는 회차에 확정된 NPC ID에 해당하는 단서를 읽는다.
        internal string ResidentAppearance(string customerId)
        {
            int index = Array.IndexOf(residentIds, customerId);
            return index >= 0 && index < residentAppearances.Length ? residentAppearances[index] : null;
        }
        /// <summary>B 회차 시작 담당: 집별 경쟁사 방해 주문/요청의 복사본을 반환한다. 원본 에셋은 변경하지 않는다.
        /// 매 회차 추첨 전에만 호출하며 이후 주방·포장·배달은 Batch의 같은 주문/층 순서를 읽는다.</summary>
        public DeliveryOrder[] NeighborhoodProfiles()
        {
            var result=new DeliveryOrder[5];
            for(int i=0;i<5;i++) {
                var source=System.Array.Find(orders,o=>o.destinationId==addresses[i]);
                result[i]=JsonUtility.FromJson<DeliveryOrder>(JsonUtility.ToJson(source ?? orders[2]));
                result[i].destinationId=addresses[i]; result[i].customerId="stage3-"+addresses[i]; result[i].orderId="stage3-profile-"+i;
                if(source==null) {
                    bool knock=i==2;
                    result[i].required=DeliveryAction.Hand | (knock?DeliveryAction.Knock:DeliveryAction.Bell);
                    result[i].forbidden=knock?DeliveryAction.Bell:DeliveryAction.None;
                    result[i].requestText=knock?"벨 대신 노크한 뒤 직접 전달해주세요.":"벨을 누르고 직접 전달해주세요.";
                }
                if(stageNumber==3)ApplySabotage(result[i],i);
            }
            return result;
        }
        static void ApplySabotage(DeliveryOrder order,int house)
        {
            string[][] recipes={
                new[]{"lettuce","lettuce","lettuce","lettuce","lettuce","lettuce"},
                new[]{"lettuce","top-bun","cheese","top-bun","tomato"},
                new[]{"patty","cheese","patty","lettuce"},
                new[]{"bottom-bun","onion","onion","onion","onion","top-bun"},
                new[]{"cheese","patty","top-bun","lettuce","cheese"}
            };
            string[] names={"비건이라더니 풀 여섯 장","빵은 가운데로 출근","빵은 결근, 패티는 두 명","양파 네 겹 눈물버거","치즈 이불 속 외딴 빵"};
            string[] clues={
                "파란 문까지 갔다면 한 집 지나쳤어요. 그 왼쪽, 꽃이 많은 빨간 지붕 집! 벨은 쉬게 두고 노크 후 손에 주세요.",
                "빨간 우체통이 있지만 빨간 문은 아니에요. 광장 바로 왼쪽 파란 문! 벨도 노크도 말고 문 앞에 살짝 놓아주세요.",
                "12번지에서 끝내면 반쪽 배달! 광장 건너 초록 문, 12 뒤에 -2가 붙은 집이에요. 벨 말고 노크 후 직접 주세요.",
                "흰 의자가 손님은 아니에요. 의자 옆 갈색 문이 목적지! 의자에 놓지 말고 벨을 누른 뒤 제 손에 주세요.",
                "빨강과 파랑 우체통이 나란히 있어도 주문은 하나예요. 노란 양문 집! 우체통에 넣지 말고 벨을 누른 뒤 직접 주세요."
            };
            order.expected.burgers=new List<Burger>{SpecialBurger(recipes[house])};
            order.requestText="["+names[house]+"] 아래→위 쌓는 순서까지 그대로 부탁해요.\n"+clues[house];
        }
        static Burger SpecialBurger(string[] layers)
        {
            var labels=TutorialBurgerConvention.BasicIngredients().ToDictionary(a=>a.id,a=>a.label);
            return new Burger{layers=new List<string>(layers),ingredients=layers.Select(id=>id=="top-bun" || id=="bottom-bun"?"bun":id)
                .GroupBy(id=>id).Select(g=>new Amount(g.Key,labels[g.Key],g.Count())).ToList()};
        }
        [Tooltip("기본 연결 검증용 기존 목표/보상. 최종 밸런스 수치가 아니다.")]
        public int revenueTarget=20000;
    }
}
