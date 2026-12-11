using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    // StudioDoorsV4의 3행 × 4열 원화 재생기. 두께·래치·손잡이까지
    // 각도별로 그려진 그림을 사용하며 문짝을 회전시키거나 납작하게 만들지 않는다.
    sealed class StudioDoorFrames
    {
        readonly RawImage image;
        readonly int row;
        readonly Vector2 scale, hingePosition;
        static readonly int[] Left = { 0, 313, 627, 940 };
        static readonly int[] Width = { 313, 314, 313, 314 };
        static readonly float[,] HingeX = {
            { 69, 77, 81, 81 }, { 69, 77, 81, 81 }, { 69, 76, 80, 81 }
        };
        const float AtlasSize = 1254, CellHeight = 418, HingeY = 209.5f;

        internal StudioDoorFrames(RawImage image, int room, Vector2 closedSize)
        {
            this.image = image;
            row = Mathf.Clamp(room - 1, 0, 2);
            image.texture = Resources.Load<Texture2D>(room == 2 ? "Stage5/ChoiDoorHinge" : "Stage5/StudioDoorsV4");
            image.maskable = false;
            // 생성 직후 이미 출입구 RectMask2D에 등록되어 있다. maskable의 setter는
            // 기존 클리핑 등록을 해제하지 않으므로 명시적으로 재계산해야 한다.
            // 문 앞쪽 아랫모서리가 문턱 아래로 나와도 바닥선에서 잘리지 않게 한다.
            image.RecalculateClipping();
            // 현재 원화는 닫힌 경첩 중심 x=69에서 오른쪽 끝 x=284까지가 실제 개구부 폭이다.
            // 경첩 왼쪽 8px는 문틀 위에 겹치는 부분이므로 폭에서 제외한다.
            // 닫았을 때 반대쪽 틈도 생기지 않도록 이 비율을 모든 컷에 적용한다.
            scale = new Vector2(closedSize.x / 215f, closedSize.y / 342f);
            // 투명 여백이 아니라 실제 경첩 중심을 문틀 안쪽 가장자리에 고정한다.
            // 닫힌 컷의 왼쪽 여백(8px)을 더하면 열린 문과 문틀 사이에 틈이 생긴다.
            // 세 대기실 모두 자기 출입구의 왼쪽 가장자리를 같은 기준으로 사용한다.
            hingePosition = new Vector2(-closedSize.x / 2, 0);
            if (room == 2)
            {
                // 검토본의 224×392 개구부와 왼쪽 경첩 여백 10px은 모든 컷에서 같다.
                var leaf = image.rectTransform;
                leaf.pivot = new Vector2(10f / 234, .5f);
                leaf.sizeDelta = new Vector2(closedSize.x * 234 / 224, closedSize.y);
                leaf.anchoredPosition = hingePosition;
            }
            SetOpen(0);
        }

        internal void SetOpen(float progress)
        {
            float eased = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress));
            if (row == 1)
            {
                int angle = Mathf.RoundToInt(eased * 31);
                image.uvRect = new Rect((angle % 8) / 8f, (3 - angle / 8) / 4f, 1f / 8, 1f / 4);
                return;
            }
            int frame = Mathf.Clamp(Mathf.RoundToInt(eased * 3), 0, 3);
            var rect = image.rectTransform;
            // 각 셀의 실제 경첩 중심을 피벗으로 등록한다. 투명 여백/셀 폭 차이로
            // 컷이 바뀔 때 문이 옆으로 미끄러지지 않으며 닫기는 같은 컷을 역재생한다.
            rect.pivot = new Vector2(HingeX[row, frame] / Width[frame], (CellHeight - HingeY) / CellHeight);
            rect.anchoredPosition = hingePosition;
            rect.sizeDelta = new Vector2(Width[frame] * scale.x, CellHeight * scale.y);
            rect.localScale = Vector3.one;
            image.uvRect = new Rect(Left[frame] / AtlasSize, 1 - (row + 1) * CellHeight / AtlasSize,
                Width[frame] / AtlasSize, CellHeight / AtlasSize);
        }
    }
}
