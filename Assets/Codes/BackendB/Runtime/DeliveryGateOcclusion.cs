using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
namespace CookAndRun.Delivery
{
    /// <summary>프론트 표시 전용: 원본 배경에서 담장/고정 대문의 실제 윗윤곽 아래만 다시 그린다.
    /// NPC 머리 위를 직사각형 배경으로 덮지 않으며 오른쪽 움직이는 문은 별도 형제 레이어다.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class DeliveryGateOcclusion : BaseMeshEffect
    {
        public Vector2[] topOutline;
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive() || topOutline==null || topOutline.Length<2)return;
            var sprite=((Image)graphic).sprite;if(sprite==null)return;
            vh.Clear();var uv=DataUtility.GetOuterUV(sprite);
            for(int i=0;i<topOutline.Length-1;i++) {
                var a=topOutline[i];var b=topOutline[i+1];int first=vh.currentVertCount;
                foreach(var p in new[]{new Vector2(a.x,-360),a,b,new Vector2(b.x,-360)})
                    vh.AddVert(p,graphic.color,new Vector2(Mathf.Lerp(uv.x,uv.z,(p.x+640)/1280),Mathf.Lerp(uv.y,uv.w,(p.y+360)/720)));
                vh.AddTriangle(first,first+1,first+2);vh.AddTriangle(first,first+2,first+3);
            }
        }
    }
}
