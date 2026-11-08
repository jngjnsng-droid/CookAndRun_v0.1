using UnityEngine;
using UnityEngine.EventSystems;
namespace CookAndRun.Delivery
{
    /// <summary>음식 행의 호버 이력만 전달한다. 선택 봉투의 햄버거 재료를 갱신하거나 숨기지 않는다.</summary>
    public sealed class DeliveryFoodHover : MonoBehaviour,IPointerEnterHandler,IPointerClickHandler,IPointerExitHandler
    {
        DeliveryItemList list;string foodId;
        public void Bind(DeliveryItemList owner,string id){list=owner;foodId=id;}
        public void OnPointerEnter(PointerEventData e){list.InspectFood(foodId);}
        public void OnPointerClick(PointerEventData e){list.InspectFood(foodId);}
        public void OnPointerExit(PointerEventData e){list.ClearFoodHover(foodId);}
    }
}
