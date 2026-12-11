using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>주문 탭, 안내 카드, 버튼이 공유하는 픽셀 테두리. 글자와 아이콘은 별도 자식으로 유지한다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeliveryPixelButton : Image
    {
        static Sprite paper;
        static Sprite Paper
        {
            get
            {
                if (!paper) paper = Resources.Load<Sprite>("DeliveryFramePaper");
                return paper;
            }
        }
        protected override void OnEnable()
        {
            if (sprite == null) sprite = Paper;
            base.OnEnable();
        }

        bool compactBorder;
        bool resultPalette;
        /// <summary>결과 화면 표시 담당: 기존 버튼을 결과 원화의 짙은 갈색 테두리·양피지색·작은 계단 모서리로 맞춘다. 클릭 연결과 판정은 변경하지 않는다.</summary>
        public void UseResultPalette() { resultPalette = true; SetVerticesDirty(); }
        /// <summary>조립 도구막대의 낮은 버튼에 맞춰 테두리 두께를 줄인다.</summary>
        public void FitBorderToHeight() { compactBorder = true; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            float unit = Mathf.Min(1f, Mathf.Min(rect.width, rect.height) / (compactBorder ? 56f : 44f));
            if (unit <= 0) return;

            if (resultPalette)
            {
                // 결과 표의 테두리처럼 좁은 계단 모서리와 차분한 종이색을 사용한다.
                Layer(mesh, rect, BorderGrain, 0, 5 * unit, new Color32(70, 48, 32, 255));
                Layer(mesh, rect, BorderGrain, 2 * unit, 3 * unit, new Color32(199, 174, 132, 255));
                Layer(mesh, rect, BorderGrain, 4 * unit, 2 * unit, new Color32(142, 113, 79, 255));
                Layer(mesh, rect, ReferenceCream, 6 * unit, unit, color);
                return;
            }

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
    }
}
