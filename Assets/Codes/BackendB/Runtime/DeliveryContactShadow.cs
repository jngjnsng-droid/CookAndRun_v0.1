using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>표시 전용 접지 그림자. 같은 바닥 기준점 아래에 그리며 봉투/주문 상태는 변경하지 않는다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeliveryContactShadow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            for(int ring=0;ring<3;ring++){
                int start=vh.currentVertCount;float radius=1-ring*.17f;var c=color;c.a*=.18f;
                vh.AddVert(r.center,c,Vector2.zero);
                for(int i=0;i<=32;i++){float a=i*Mathf.PI/16;vh.AddVert(r.center+new Vector2(Mathf.Cos(a)*r.width*.5f*radius,Mathf.Sin(a)*r.height*.5f*radius),c,Vector2.zero);}
                for(int i=0;i<32;i++)vh.AddTriangle(start,start+i+1,start+i+2);
            }
        }
    }
}
