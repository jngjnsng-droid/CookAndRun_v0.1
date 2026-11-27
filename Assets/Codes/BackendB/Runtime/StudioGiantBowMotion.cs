using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    // 화면 왼손과 두 발은 문틀과 바닥에 붙여 두고 상체만 한 장의 연속된 그림으로 숙인다.
    [DisallowMultipleComponent]
    internal sealed class StudioGiantBowMotion : BaseMeshEffect
    {
        const int Columns = 24, Rows = 40;
        float lift;

        internal void SetLift(float amount)
        {
            if (Mathf.Approximately(lift, amount)) return;
            lift = amount;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || lift <= 0 || mesh.currentVertCount != 4) return;
            UIVertex lowerLeft = default, upperRight = default;
            mesh.PopulateUIVertex(ref lowerLeft, 0);
            mesh.PopulateUIVertex(ref upperRight, 2);
            var size = upperRight.position - lowerLeft.position;
            mesh.Clear();
            for (int row = 0; row <= Rows; row++)
            {
                float y = row / (float)Rows;
                for (int column = 0; column <= Columns; column++)
                {
                    float x = column / (float)Columns;
                    // 얼굴, 받는 손, 몸통은 발바닥을 기준으로 같은 비율로 움직인다.
                    // 윗문틀에 닿는 손목만 고정하고 그 사이의 소매가 따라 접힌다.
                    // 같은 세로줄의 배율은 일정해야 팔꿈치에서 메시가 뒤집히지 않는다.
                    float awayFromGrip = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .49f, x));
                    float zoom = 1.30f * lift * awayFromGrip;
                    var vertex = lowerLeft;
                    vertex.position += new Vector3((x + (x - .35f) * zoom) * size.x,
                        (y + (y - .025f) * zoom) * size.y, 0);
                    vertex.uv0 = new Vector4(Mathf.Lerp(lowerLeft.uv0.x, upperRight.uv0.x, x),
                        Mathf.Lerp(lowerLeft.uv0.y, upperRight.uv0.y, y), lowerLeft.uv0.z, lowerLeft.uv0.w);
                    mesh.AddVert(vertex);
                    if (row == 0 || column == 0) continue;
                    int topRight = row * (Columns + 1) + column;
                    int bottomRight = topRight - Columns - 1;
                    mesh.AddTriangle(bottomRight - 1, topRight - 1, topRight);
                    mesh.AddTriangle(topRight, bottomRight, bottomRight - 1);
                }
            }
        }
    }
}
