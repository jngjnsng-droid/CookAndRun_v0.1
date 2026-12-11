using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>전체 화면 배경과 고정 상호작용 구도를 분리한다. 원본 벽을 대칭 타일로 연장하고 문틀 모서리 두께는 유지한다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeliveryPorchBackdrop : MaskableGraphic
    {
        const float FrameLeft = 392, FrameRight = 1277;
        public Texture texture;
        public Vector2 sourceSize=new Vector2(1672,941),position=new Vector2(-10,30);
        public Rect openingPixels=new Rect(473,13,704,862);
        public float pixelScale=.7f,openingWidth=.90f;
        public bool frameOnly;
        public bool replacePaintedBell;
        public Rect paintedBellPixels=new Rect(1320,345,190,250);
        float pan;
        public override Texture mainTexture=>texture!=null?texture:Texture2D.whiteTexture;
        /// <summary>장면 설정/표시 담당: 원본 X를 새 출입구 폭으로 매핑한다. NPC/팔에는 이 변형을 적용하지 않는다.</summary>
        public float MapPixelX(float x)
        {
            float delta=openingPixels.width*(1-openingWidth)*.5f;
            if(x<openingPixels.xMin)return x+delta;if(x>openingPixels.xMax)return x-delta;return openingPixels.center.x+(x-openingPixels.center.x)*openingWidth;
        }
        /// <summary>표시/검증 담당: 원본 배경 좌표를 실제 방 좌표로 읽는다.</summary>
        public Vector2 Point(Vector2 p)=>position+(new Vector2(MapPixelX(p.x),p.y)-sourceSize*.5f)*pixelScale;
        internal Rect FrameBounds
        {
            get
            {
                Vector2 min = Point(new Vector2(FrameLeft, 0));
                Vector2 max = Point(new Vector2(FrameRight, sourceSize.y));
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }
        /// <summary>표시 담당: 같은 시선 리그의 수직 이동량(현관 픽셀)을 적용한다. 전경 프레임은 roomRoot가 이미 이동한다.</summary>
        public void SetPan(float value){if(Mathf.Abs(value-pan)<.001f)return;pan=value;SetVerticesDirty();}
        void Quad(VertexHelper vh,Rect pixels,Rect source,bool remap=true)
        {
            int i=vh.currentVertCount;
            Vector2 p0=remap?Point(pixels.min):pixels.min,p1=remap?Point(pixels.max):pixels.max;
            float offset=frameOnly?0:pan;p0.y+=offset;p1.y+=offset;
            var uv0=source.min/sourceSize;var uv1=source.max/sourceSize;
            vh.AddVert(p0,color,uv0);vh.AddVert(new Vector2(p0.x,p1.y),color,new Vector2(uv0.x,uv1.y));vh.AddVert(p1,color,uv1);vh.AddVert(new Vector2(p1.x,p0.y),color,new Vector2(uv1.x,uv0.y));vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(texture==null)return;
            if(frameOnly){
                Quad(vh,new Rect(FrameLeft,0,81,941),new Rect(FrameLeft,0,81,941));Quad(vh,new Rect(FrameRight-100,0,100,941),new Rect(FrameRight-100,0,100,941));
                Quad(vh,new Rect(473,875,704,66),new Rect(473,875,704,66));Quad(vh,new Rect(473,0,704,13),new Rect(473,0,704,13));return;
            }
            Rect view=rectTransform.rect;float wallBottom=Point(Vector2.zero).y;
            // 장식 없는 원래 벽 부분만 반복한다. UV를 번갈아 반전해 타일 경계의 색을 이어 붙인다.
            float tile=80*pixelScale;int start=Mathf.FloorToInt((view.xMin-position.x)/tile)-1,end=Mathf.CeilToInt((view.xMax-position.x)/tile)+1;
            for(int x=start;x<=end;x++){
                float left=position.x+x*tile;int sy=0;int ey=Mathf.Max(1,Mathf.CeilToInt((view.yMax-pan-wallBottom)/(sourceSize.y*pixelScale)));
                for(int y=sy;y<=ey;y++){float bottom=wallBottom+y*sourceSize.y*pixelScale;var dest=new Rect(left,bottom,tile,sourceSize.y*pixelScale);var source=new Rect(x%2==0?1460:1540,y%2==0?0:941,x%2==0?80:-80,y%2==0?941:-941);Quad(vh,dest,source,false);}
            }
            // 원본 왼쪽 창의 잘린 테두리는 오른쪽 테두리 한 조각을 반전해 한 번만 완성한다. 창 전체를 반복하지 않는다.
            Quad(vh,new Rect(-130,0,130,941),new Rect(280,0,-130,941));
            float[] xs={0,473,1177,1540};for(int i=0;i<3;i++){var r=new Rect(xs[i],0,xs[i+1]-xs[i],941);Quad(vh,r,r);}
            if(replacePaintedBell){
                for(float x=paintedBellPixels.xMin;x<paintedBellPixels.xMax;x+=80){float w=Mathf.Min(80,paintedBellPixels.xMax-x);var dest=new Rect(x,paintedBellPixels.yMin,w,paintedBellPixels.height);Quad(vh,dest,new Rect(1460,paintedBellPixels.yMin,w,paintedBellPixels.height));}
            }
        }
    }
}
