using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>Store 전용 둥근 프레임/마스크. 반경과 테두리는 Canvas 단위이며 자식 글자·상품 이미지를 자르지 않는다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StoreRoundedGraphic : MaskableGraphic
    {
        public enum CatalogBand { None, CookingTime, BurnGuard, Automation }
        public CatalogBand catalogBand;
        [Min(0)] public float cornerRadius = 24;
        [Min(0)] public float borderWidth = 9;
        public bool drawFrame = true;
        const int ArcSegments = 8;
        float Radius(Rect rect) => Mathf.Min(cornerRadius, Mathf.Min(rect.width, rect.height) * .22f);
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); var rect = GetPixelAdjustedRect(); float radius = Radius(rect);
            if (!drawFrame) { Layer(mesh, rect, radius, color); return; }
            if (catalogBand != CatalogBand.None) { CatalogCard(mesh, rect, radius); return; }
            float border = Mathf.Min(borderWidth, Mathf.Min(rect.width, rect.height) * .12f);
            Layer(mesh, rect, radius, new Color(.23f, .10f, .025f));
            Inset(mesh, rect, radius, border / 3, new Color(.93f, .58f, .035f));
            Inset(mesh, rect, radius, border * 2 / 3, new Color(1, .84f, .26f));
            Inset(mesh, rect, radius, border, color);
        }

        // 매대의 기계 명판. 가격과 적용 단계가 놓이는 아랫줄은 같은 종이색으로 비워 둔다.
        void CatalogCard(VertexHelper mesh, Rect rect, float radius)
        {
            Color ink = new Color32(76, 43, 29, 255), brass = new Color32(204, 148, 76, 255);
            Color paper = new Color32(255, 245, 219, 255), foil = new Color32(255, 222, 152, 255);
            Color enamel = catalogBand switch {
                CatalogBand.CookingTime => new Color32(143, 57, 39, 255),
                CatalogBand.BurnGuard => new Color32(41, 95, 80, 255),
                _ => new Color32(57, 74, 100, 255)
            };
            Layer(mesh, rect, radius, ink);
            Inset(mesh, rect, radius, 4, brass);
            Inset(mesh, rect, radius, 8, paper);

            bool tall = rect.height > rect.width;
            float left = rect.xMin + 9, right = rect.xMax - 9, top = rect.yMax - 9;
            float bandBottom = CatalogBandBottom(rect);
            var band = Rect.MinMaxRect(left, bandBottom, right, top);
            Layer(mesh, band, 12, enamel);
            Strip(mesh, left, bandBottom, right, bandBottom + 14, enamel);
            Strip(mesh, left, bandBottom - 3, right, bandBottom, brass);
            // 두 개의 작은 황동 핀으로 법랑 명판을 고정한다.
            Pin(mesh, right - 15, top - 13, ink, foil);
            Pin(mesh, left + 15, top - 13, ink, foil);

            float seam = tall ? rect.yMin + 245 : rect.yMin + 64;
            for (float x = left + 10; x < right - 10; x += 18)
                Strip(mesh, x, seam, Mathf.Min(x + 10, right - 10), seam + 2, brass);

            var tile = ArtworkSlot(rect);
            Layer(mesh, tile, 14, ink);
            Inset(mesh, tile, 14, 4, brass);
            Inset(mesh, tile, 14, 8, new Color32(246, 225, 185, 255));
            Strip(mesh, tile.xMin + 22, tile.yMin + 12, tile.xMax - 22, tile.yMin + 15, brass);
        }
        static float CatalogBandBottom(Rect card) => card.yMax - 9 - (card.height > card.width ? 136 : 57);
        internal static Rect ArtworkSlot(Rect card)
        {
            bool tall = card.height > card.width;
            float size = tall ? 132 : 100;
            float left = tall ? card.center.x - size * .5f : card.xMin + 22;
            return new Rect(left, CatalogBandBottom(card) - 6 - size, size, size);
        }
        static void Pin(VertexHelper mesh, float x, float y, Color ink, Color foil)
        {
            Strip(mesh, x - 4, y - 5, x + 4, y + 3, ink);
            Strip(mesh, x - 3, y - 2, x + 3, y + 3, foil);
        }
        static void Strip(VertexHelper mesh, float left, float bottom, float right, float top, Color shade)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(left, bottom), shade, Vector2.zero);
            mesh.AddVert(new Vector2(right, bottom), shade, Vector2.zero);
            mesh.AddVert(new Vector2(right, top), shade, Vector2.zero);
            mesh.AddVert(new Vector2(left, top), shade, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
        static void Inset(VertexHelper mesh, Rect rect, float radius, float inset, Color shade)
        {
            rect.xMin += inset; rect.yMin += inset; rect.xMax -= inset; rect.yMax -= inset;
            if (rect.width > 0 && rect.height > 0) Layer(mesh, rect, Mathf.Max(0, radius - inset), shade);
        }
        static void Layer(VertexHelper mesh, Rect rect, float radius, Color shade)
        {
            int start = mesh.currentVertCount; mesh.AddVert(rect.center, shade, Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                var center = new Vector2(corner < 2 ? rect.xMax - radius : rect.xMin + radius,
                    corner == 0 || corner == 3 ? rect.yMin + radius : rect.yMax - radius);
                for (int i = 0; i <= ArcSegments; i++)
                {
                    float angle = (corner * 90 - 90 + i * 90f / ArcSegments) * Mathf.Deg2Rad;
                    mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, shade, Vector2.zero);
                }
            }
            int count = 4 * (ArcSegments + 1);
            for (int i = 0; i < count; i++) mesh.AddTriangle(start, start + i + 1, start + (i + 1) % count + 1);
        }
        public override bool Raycast(Vector2 screenPoint, Camera eventCamera)
        {
            if (!base.Raycast(screenPoint, eventCamera) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var point)) return false;
            var rect = GetPixelAdjustedRect(); if (!rect.Contains(point)) return false;
            float radius = Radius(rect);
            var nearest = new Vector2(Mathf.Clamp(point.x, rect.xMin + radius, rect.xMax - radius), Mathf.Clamp(point.y, rect.yMin + radius, rect.yMax - radius));
            return (point - nearest).sqrMagnitude <= radius * radius;
        }
    }
}
