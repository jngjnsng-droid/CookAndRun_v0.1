using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>기존 UI 위에 겹치는 글자 없는 픽셀풍 테두리. 버튼 상태 색상은 내부 면에만 적용한다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeliveryPixelButton : MaskableGraphic
    {
        bool compactBorder;
        /// <summary>조립 화면이 낮은 도구막대를 만들 때 호출한다. 버튼 크기에 맞춰 테두리 두께만 조절한다.</summary>
        public void FitBorderToHeight() { compactBorder = true; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();var rect=GetPixelAdjustedRect();
            float unit = compactBorder ? Mathf.Min(1, rect.height / 48) : 1;
            Layer(mesh,rect,0,9*unit,new Color(.23f,.10f,.025f));
            Layer(mesh,rect,3*unit,7*unit,new Color(.93f,.58f,.035f));
            Layer(mesh,rect,6*unit,5*unit,new Color(1,.84f,.26f));
            Layer(mesh,rect,9*unit,3*unit,color);
        }
        static void Layer(VertexHelper mesh,Rect rect,float inset,float step,Color shade) {
            float l=rect.xMin+inset,r=rect.xMax-inset,b=rect.yMin+inset,t=rect.yMax-inset;
            if(r<=l || t<=b)return;
            Vector2[] p={new Vector2(l+step,b),new Vector2(r-step,b),new Vector2(r-step,b+step),new Vector2(r,b+step),
                new Vector2(r,t-step),new Vector2(r-step,t-step),new Vector2(r-step,t),new Vector2(l+step,t),
                new Vector2(l+step,t-step),new Vector2(l,t-step),new Vector2(l,b+step),new Vector2(l+step,b+step)};
            int start=mesh.currentVertCount;mesh.AddVert(rect.center,shade,Vector2.zero);
            foreach(var point in p)mesh.AddVert(point,shade,Vector2.zero);
            for(int i=0;i<p.Length;i++)mesh.AddTriangle(start,start+i+1,start+(i+1)%p.Length+1);
        }
    }
}
