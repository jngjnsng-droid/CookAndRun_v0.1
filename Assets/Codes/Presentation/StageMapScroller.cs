using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Presentation
{
    /// <summary>지도는 화면 높이에 맞춰 채우고, 고정된 제목/상점/화살표 아래에서만 수평 이동한다.</summary>
    public sealed class StageMapScroller : MonoBehaviour
    {
        public RectTransform viewport, map;
        public Button left, right;
        float target, velocity;
        Vector2 lastSize;
        bool touring;
        /// <summary>소개 프론트가 지도 연출 시작/종료 때 호출. true 동안 기존 좌우 버튼 입력을 잠근다.
        /// false는 현재 위치에서 수동 스크롤을 복구한다. 스테이지 상태나 재화는 변경하지 않는다.</summary>
        public void SetTouring(bool value) { touring=value;target=Offset;velocity=0; }
        /// <summary>소개 프론트가 연출 중 매 프레임 전달하는 지도 위치(0=왼쪽, 1=오른쪽).
        /// 범위 밖은 0~1로 제한하며 연출 중이 아니면 무시한다. 해상도 변경도 현재 지도 폭을 따른다.</summary>
        public void SetTourPosition(float fraction)
        {
            if(!touring)return;CheckSize();target=Mathf.Clamp01(fraction)*MaximumOffset;velocity=0;
            map.anchoredPosition=new Vector2(-target,0);
        }
        /// <summary>표시/테스트 담당이 읽는 왼쪽 끝 기준 이동 거리(UI 단위). 값은 화면 폭에 따라 제한된다.</summary>
        public float Offset => -map.anchoredPosition.x;
        /// <summary>표시/테스트 담당이 읽는 현재 화면에서 이동 가능한 최대 거리(UI 단위).</summary>
        public float MaximumOffset => Mathf.Max(0, map.rect.width - viewport.rect.width);
        void OnEnable() { Resize(); Canvas.willRenderCanvases += CheckSize; }
        void OnDisable() { Canvas.willRenderCanvases -= CheckSize; }
        void CheckSize() { if (viewport != null && map != null && lastSize != viewport.rect.size) Resize(); }
        void Update()
        {
            CheckSize();
            float x = Mathf.SmoothDamp(Offset, target, ref velocity, .18f, Mathf.Infinity, Time.unscaledDeltaTime);
            map.anchoredPosition = new Vector2(-Mathf.Clamp(x, 0, MaximumOffset), 0);
            left.gameObject.SetActive(!touring && target > .5f); right.gameObject.SetActive(!touring && target < MaximumOffset - .5f);
        }
        /// <summary>프론트 오른쪽 화살표 OnClick. 화면 폭의 75%만큼 이동하며 오른쪽 끝에서 멈춘다.</summary>
        public void MoveRight() { if(touring)return;target = Mathf.Min(MaximumOffset, target + viewport.rect.width * .75f); }
        /// <summary>프론트 왼쪽 화살표 OnClick. 화면 폭의 75%만큼 이동하며 왼쪽 끝에서 멈춘다.</summary>
        public void MoveLeft() { if(touring)return;target = Mathf.Max(0, target - viewport.rect.width * .75f); }
        void Resize()
        {
            float previousMax = Mathf.Max(0, map.rect.width - lastSize.x);
            float fraction = previousMax > 0 ? target / previousMax : 0;
            lastSize = viewport.rect.size;
            velocity = 0;
            map.sizeDelta = new Vector2(Mathf.Max(lastSize.x, lastSize.y * 3), lastSize.y);
            target = Mathf.Clamp01(fraction) * MaximumOffset;
            map.anchoredPosition = new Vector2(-target, 0);
            // 지도 위 표시는 지도 높이와 같은 비율로 커진다.
            foreach (RectTransform child in map) if (child.name != "StageMap")
                child.localScale = Vector3.one * (lastSize.y / 1080f);
        }
    }
}
