using System;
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
        public DeliveryOrder[] orders;
        [Tooltip("기본 연결 검증용 기존 목표/보상. 최종 밸런스 수치가 아니다.")]
        public int revenueTarget=20000;
    }
}
