using System.Collections.Generic;
using UnityEngine;

namespace CookAndRun.Delivery
{
    [CreateAssetMenu(menuName = "CookAndRun/Tutorial Delivery Data")]
    public sealed class TutorialDeliveryData : ScriptableObject
    {
        [Tooltip("연습용 주문/봉투. 본편 기획 확정값이나 조리 완료 데이터가 아닙니다.")]
        public DeliveryOrder order = new DeliveryOrder();
        public bool usePracticeBags = true;
        public List<Bag> practiceBags = new List<Bag>();
    }
}
