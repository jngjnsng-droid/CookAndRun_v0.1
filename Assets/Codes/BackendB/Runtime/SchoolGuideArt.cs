using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>학교 안내/응대 표시 담당이 재사용하는 원화 참조. 주문·시간·판정 데이터는 담지 않는다.</summary>
    public sealed class SchoolGuideArt : ScriptableObject
    {
        public Stage1DeliveryArt classroom;
        public Sprite teacher,door,cash;
        public static SchoolGuideArt Load()=>Resources.Load<SchoolGuideArt>("SchoolGuideArt");
    }
}
