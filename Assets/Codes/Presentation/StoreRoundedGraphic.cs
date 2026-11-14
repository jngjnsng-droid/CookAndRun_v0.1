using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>Store 전용 둥근 프레임/마스크. 반경과 테두리는 Canvas 단위이며 자식 글자·상품 이미지를 자르지 않는다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StoreRoundedGraphic : MaskableGraphic
    {
        [Min(0)] public float cornerRadius = 24;
        [Min(0)] public float borderWidth = 9;
        public bool drawFrame = true;
        const int ArcSegments = 8;
        float Radius(Rect rect) => Mathf.Min(cornerRadius, Mathf.Min(rect.width, rect.height) * .22f);
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); var rect = GetPixelAdjustedRect(); float radius = Radius(rect);
            if (!drawFrame) { Layer(mesh, rect, radius, color); return; }
            float border = Mathf.Min(borderWidth, Mathf.Min(rect.width, rect.height) * .12f);
            Layer(mesh, rect, radius, new Color(.23f, .10f, .025f));
            Inset(mesh, rect, radius, border / 3, new Color(.93f, .58f, .035f));
            Inset(mesh, rect, radius, border * 2 / 3, new Color(1, .84f, .26f));
            Inset(mesh, rect, radius, border, color);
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
