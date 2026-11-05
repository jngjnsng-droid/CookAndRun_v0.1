using UnityEngine;
using UnityEngine.EventSystems;
namespace CookAndRun.Delivery
{
    /// <summary>봉투 내용물의 음식 행에 연결. 마우스 진입/클릭 모두 같은 상세 재료 표시를 사용한다.</summary>
    public sealed class DeliveryFoodHover : MonoBehaviour,IPointerEnterHandler,IPointerClickHandler
    {
        DeliveryItemList list;string foodId;
        public void Bind(DeliveryItemList owner,string id){list=owner;foodId=id;}
        public void OnPointerEnter(PointerEventData e){list.InspectFood(foodId);}
        public void OnPointerClick(PointerEventData e){list.InspectFood(foodId);}
    }
}
