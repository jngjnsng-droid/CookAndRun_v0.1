using UnityEngine;
namespace CookAndRun.Delivery
{
    /// <summary>아파트 전용 카메라. 기존 주인공 물리를 변경하지 않고 맵 경계 안에서 좌우 추적한다.</summary>
    public sealed class Stage1CameraFollow : MonoBehaviour
    {
        public Transform target;
        public SpriteRenderer map;
        void LateUpdate()
        {
            if(target==null||map==null)return;
            float half=GetComponent<Camera>().orthographicSize*GetComponent<Camera>().aspect;
            var b=map.bounds;
            float x=b.size.x<half*2?b.center.x:Mathf.Clamp(target.position.x,b.min.x+half,b.max.x-half);
            transform.position=new Vector3(x,0,-10);
        }
    }
}
