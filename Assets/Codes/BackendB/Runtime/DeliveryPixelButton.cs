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

        static Sprite paper;
        static Sprite Paper
        {
            get
            {
                if (!paper) paper = Resources.Load<Sprite>("DeliveryFramePaper");
                return paper;
            }
        }
        internal static bool StudioTheme => Stage1Run.Instance?.IsStudio==true;
        public override Texture mainTexture => StudioTheme && Paper!=null ? Paper.texture : base.mainTexture;
        void DrawStudioFrame(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            float unit = Mathf.Min(1f, Mathf.Min(rect.width, rect.height) / (44f));
            if (unit <= 0) return;

            Layer(mesh, rect, BorderGrain, 0, 13 * unit, new Color32(61, 24, 8, 255));
            Layer(mesh, rect, BorderGrain, 2.5f * unit, 10.5f * unit, new Color32(255, 209, 78, 255));
            Layer(mesh, rect, BorderGrain, 4.5f * unit, 8.5f * unit, new Color32(234, 149, 25, 255));
            Color32 tint = color;
            bool cream = IsCreamFace(tint);
            Layer(mesh, rect, cream ? ReferenceCream : BorderGrain, 6 * unit, 7 * unit,
                  cream ? new Color32(255, 255, 255, tint.a) : tint);
        }
        // 같은 텍스처에서 기존 테두리 결, 재료 올려두기 안내의 빈 크림색 면을 각각 읽는다.
        static readonly Rect BorderGrain = Rect.MinMaxRect(1.994171f / 1117, 1.050568f / 140, 1115.7915f / 1117, 104.25055f / 140);
        static readonly Rect ReferenceCream = Rect.MinMaxRect(1f / 1117, 107f / 140, 129f / 1117, 139f / 140);

        static bool IsCreamFace(Color32 tint)
        {
            // 기본 버튼, 기존 씬의 크림색 패널, 선택된 주문 탭에 같은 종이색을 사용한다.
            return tint.r == 255 && ((tint.g == 255 && tint.b == 255) ||
                                     (tint.g == 245 && tint.b == 214) ||
                                     (tint.g == 230 && tint.b == 178));
        }

        static readonly float[] CornerInsets = { 1f, .55f, .28f, .12f };

        static void Layer(VertexHelper mesh, Rect rect, Rect uv, float inset, float radius, Color32 shade)
        {
            var face = Rect.MinMaxRect(rect.xMin + inset, rect.yMin + inset, rect.xMax - inset, rect.yMax - inset);
            // 1/4 원을 네 계단으로 나누고 위아래를 대칭으로 그린다.
            float step = radius / 4;
            for (int i = 0; i < 4; i++)
            {
                float cut = radius * CornerInsets[i];
                Strip(mesh, rect, uv, face.xMin + cut, face.xMax - cut, face.yMin + i * step, face.yMin + (i + 1) * step, shade);
                Strip(mesh, rect, uv, face.xMin + cut, face.xMax - cut, face.yMax - (i + 1) * step, face.yMax - i * step, shade);
            }
            Strip(mesh, rect, uv, face.xMin, face.xMax, face.yMin + radius, face.yMax - radius, shade);
        }

        static void Strip(VertexHelper mesh, Rect rect, Rect uv, float left, float right, float bottom, float top, Color32 shade)
        {
            int start = mesh.currentVertCount;
            float u0 = uv.xMin + (left - rect.xMin) / rect.width * uv.width;
            float u1 = uv.xMin + (right - rect.xMin) / rect.width * uv.width;
            float v0 = uv.yMin + (bottom - rect.yMin) / rect.height * uv.height;
            float v1 = uv.yMin + (top - rect.yMin) / rect.height * uv.height;
            mesh.AddVert(new Vector2(left, bottom), shade, new Vector2(u0, v0));
            mesh.AddVert(new Vector2(left, top), shade, new Vector2(u0, v1));
            mesh.AddVert(new Vector2(right, top), shade, new Vector2(u1, v1));
            mesh.AddVert(new Vector2(right, bottom), shade, new Vector2(u1, v0));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            if(StudioTheme && Paper!=null){DrawStudioFrame(mesh);return;}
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
