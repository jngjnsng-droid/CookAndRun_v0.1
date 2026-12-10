using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    sealed class StudioRoomFloor : BaseMeshEffect
    {
        internal static readonly Vector2 Foot = new Vector2(.47f, .22f);
        // 근접 촬영에서도 추적할 수 있는 원화의 줄눈 옆 지점.
        static readonly Vector2 TileMark = new Vector2(.448f, .214f);
        const float BlendStart = .232f, BlendEnd = .275f, GroundHorizon = .30f;
        const int DepthRows = 24, Columns = 8;
        float depthRatio = 1f, backdropUvScale = 1f;

        internal void SetProjection(float floorRatio, float backdropScale)
        {
            if (depthRatio == floorRatio && backdropUvScale == backdropScale) return;
            depthRatio = floorRatio;
            backdropUvScale = backdropScale;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            Rect rect = graphic.GetPixelAdjustedRect();
            Color32 tint = graphic.color;
            mesh.Clear();

            // 원경만 발을 중심으로 확대해, 가까운 타일의 줄눈은 계속 인물에 맞춰 움직인다.
            float backY = rect.yMin + rect.height * BlendStart;
            Vector2 uvMin = Vector2.LerpUnclamped(Foot, new Vector2(0, BlendStart), backdropUvScale);
            Vector2 uvMax = Vector2.LerpUnclamped(Foot, Vector2.one, backdropUvScale);
            mesh.AddVert(new Vector2(rect.xMin, backY), tint, uvMin);
            mesh.AddVert(new Vector2(rect.xMax, backY), tint, new Vector2(uvMax.x, uvMin.y));
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), tint, new Vector2(uvMin.x, uvMax.y));
            mesh.AddVert(rect.max, tint, uvMax);
            mesh.AddTriangle(0, 2, 1);
            mesh.AddTriangle(1, 2, 3);

            int firstFloorVertex = mesh.currentVertCount;
            for (int row = 0; row <= DepthRows + 1; row++)
            {
                float y = row == 0 ? 0f : Mathf.Lerp(Foot.y, BlendEnd, (row - 1f) / DepthRows);
                float depth = Mathf.InverseLerp(Foot.y, GroundHorizon, y);
                float sampleScale = depthRatio / Mathf.Lerp(1f, depthRatio, depth);
                float fade = Mathf.InverseLerp(BlendStart, BlendEnd, y);
                var floorTint = tint;
                floorTint.a = (byte)Mathf.RoundToInt(tint.a * (1f - Mathf.SmoothStep(0, 1, fade)));
                for (int col = 0; col <= Columns; col++)
                {
                    var point = new Vector2((float)col / Columns, y);
                    Vector2 position = rect.min + Vector2.Scale(rect.size, point);
                    mesh.AddVert(position, floorTint, TileMark + (point - Foot) * sampleScale);
                    if (row == 0 || col == 0) continue;
                    int topRight = firstFloorVertex + row * (Columns + 1) + col;
                    int bottomRight = topRight - Columns - 1;
                    mesh.AddTriangle(bottomRight - 1, topRight - 1, bottomRight);
                    mesh.AddTriangle(bottomRight, topRight - 1, topRight);
                }
            }
        }
    }
}
