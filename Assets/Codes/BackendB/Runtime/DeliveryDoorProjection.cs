using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
namespace CookAndRun.Delivery
{
    /// <summary>기존 닫힌 문 한 장을 고정 경첩의 수직 평면으로 연속 투영한다. 출입구의 NPC 마스크와 독립적이며 주문/시간을 변경하지 않는다.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class DeliveryDoorProjection : BaseMeshEffect
    {
        public Rect closedPixels=new Rect(50,65,292,382);
        public Vector2 hingeBottom,size;
        public float perspective=1100;
        public bool opensOutward;
        public bool hingeOnRight;
        float angle;
        /// <summary>표시/검증 읽기: 도 단위 실제 회전각. 0이 닫힘이다.</summary>
        public float Angle=>angle;
        /// <summary>표시 담당: 같은 원화와 높이를 유지한 채 도 단위 회전각만 갱신한다.</summary>
        public void SetAngle(float degrees){angle=degrees;graphic.SetVerticesDirty();}
        /// <summary>표시/검증 담당: 문 평면의 좌하 원점 좌표를 방 좌표로 투영한다. 가림/안쪽 가장자리 판정에도 같은 실제 면을 읽는다.</summary>
        public Vector2 Project(Vector2 point)
        {
            if(hingeOnRight) {
                float radians=angle*Mathf.Deg2Rad,dx=point.x-size.x;
                float depthRight=-dx*Mathf.Sin(radians)*(opensOutward?-1:1);
                float factor=perspective/(perspective+depthRight);
                return hingeBottom+new Vector2(dx*Mathf.Cos(radians),point.y)*factor;
            }
            float a=angle*Mathf.Deg2Rad,depth=point.x*Mathf.Sin(a)*(opensOutward?-1:1),scale=perspective/(perspective+depth);
            return new Vector2(hingeBottom.x+point.x*Mathf.Cos(a),hingeBottom.y+point.y)*scale;
        }
        /// <summary>표시/검증 읽기: 실제 그려지는 문의 불투명 사각형. NPC나 손이 앞면으로 새는지 판정할 때 사용한다.</summary>
        public Vector2[] Face=>new[]{Project(Vector2.zero),Project(new Vector2(0,size.y)),Project(size),Project(new Vector2(size.x,0))};
        /// <summary>표시/검증 담당: 실제 투영된 면 안에 들어간 점인지 읽는다. 좌표는 방의 픽셀 단위다.</summary>
        public bool Covers(Vector2 point)
        {
            var quad=Face;float sign=0;
            for(int i=0;i<4;i++){Vector2 a=quad[i],b=quad[(i+1)%4];float c=(b.x-a.x)*(point.y-a.y)-(b.y-a.y)*(point.x-a.x);if(Mathf.Abs(c)<.1f)continue;if(sign==0)sign=Mathf.Sign(c);else if(sign*c<0)return false;}return true;
        }
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive())return;var image=(Image)graphic;var s=image.sprite;if(s==null)return;vh.Clear();var uv=DataUtility.GetOuterUV(s);var r=s.rect;var color=graphic.color;
            // 한 개의 고정 원화와 등록 Rect를 사용한다. 각도별 bbox 재확대나 Y 피벗 보정은 없다.
            const int columns=18,rows=12;
            for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++){
                var pixel=new Vector2(r.width*x/columns,r.height*y/rows);var physical=(pixel-closedPixels.position)*size/closedPixels.size;
                Vector2 pos=Project(physical)-(Vector2)graphic.rectTransform.anchoredPosition;
                vh.AddVert(pos,color,new Vector2(Mathf.Lerp(uv.x,uv.z,x/(float)columns),Mathf.Lerp(uv.y,uv.w,y/(float)rows)));
            }
            for(int y=0;y<rows;y++)for(int x=0;x<columns;x++){int a=y*(columns+1)+x,b=a+columns+1;vh.AddTriangle(a,b,b+1);vh.AddTriangle(a,b+1,a+1);}
        }
    }
}
