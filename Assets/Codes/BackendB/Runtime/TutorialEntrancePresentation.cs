using System.Collections;
using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>표시 담당: 편집 시점에 저장한 문 Renderer와 기존 고객 1명의 등장만 제어한다.
    /// Controller가 호출 기록을 승인한 뒤 PlayExit를 호출하며, 반환 후에만 전달 상호작용을 허용한다.</summary>
    public sealed class TutorialEntrancePresentation : MonoBehaviour
    {
        public SpriteRenderer door;
        public Sprite[] doorFrames, walkFrames;
        public Transform insidePoint;
        public float doorHeight=1.8f, openSeconds=.45f, walkSeconds=.65f;
        public int insideOrder, outsideOrder;
        float opening, walking;
        bool started, finished, previousAnimator;
        Sprite idle;
        Vector3 destination;
        /// <summary>Controller 전용: scaled 시간으로 재생해 일시정지 시 멈춘다. 중단 후 재호출은 진행률을 이어가며 NPC/주문을 새로 만들지 않는다.</summary>
        public IEnumerator PlayExit(TutorialDeliveryController owner)
        {
            if(finished) yield break;
            if(!started) {
                started=true; idle=owner.npcRenderer.sprite;
                previousAnimator=owner.npcAnimator!=null && owner.npcAnimator.enabled;
                destination=owner.customerArrival.position;
                owner.customer.position=insidePoint.position;
            }
            if(owner.npcAnimator!=null) owner.npcAnimator.enabled=false;
            owner.npcRenderer.enabled=true; owner.npcRenderer.color=Color.white;
            owner.npcRenderer.sortingOrder=insideOrder;
            while(opening<openSeconds) {
                SetDoor(Mathf.Min(doorFrames.Length-1,Mathf.FloorToInt(opening/Mathf.Max(.01f,openSeconds)*doorFrames.Length)));
                opening+=Time.deltaTime; yield return null;
            }
            SetDoor(doorFrames.Length-1);
            while(walking<walkSeconds) {
                float t=Mathf.Clamp01(walking/Mathf.Max(.01f,walkSeconds));
                owner.customer.position=Vector3.Lerp(insidePoint.position,destination,t);
                owner.npcRenderer.sprite=walkFrames[Mathf.FloorToInt(walking*8)%walkFrames.Length];
                owner.npcRenderer.flipX=destination.x<insidePoint.position.x;
                owner.npcRenderer.sortingOrder=t>.4f?outsideOrder:insideOrder;
                walking+=Time.deltaTime; yield return null;
            }
            owner.customer.position=destination; owner.npcRenderer.sortingOrder=outsideOrder;
            owner.npcRenderer.sprite=idle; owner.npcRenderer.flipX=false;
            if(owner.npcAnimator!=null) owner.npcAnimator.enabled=previousAnimator;
            finished=true;
        }
        void SetDoor(int index)
        {
            door.sprite=doorFrames[index];
            // 프레임마다 실제 그림 높이가 다르므로 균일 배율로 높이/경첩 접지점만 맞춘다.
            float scale=doorHeight/Mathf.Max(.001f,door.sprite.bounds.size.y);
            door.transform.localScale=Vector3.one*scale;
        }
        void Awake() { if(door!=null && doorFrames!=null && doorFrames.Length>0) SetDoor(0); }
    }
}
