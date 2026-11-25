using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace CookAndRun.Delivery
{
    /// <summary>저장된 미니맵 UI의 좌표/완료 표시만 갱신. 카메라·이동·주문 상태를 변경하지 않는다.</summary>
    [DefaultExecutionOrder(20000)]
    public sealed class DeliveryMinimap : MonoBehaviour
    {
        [Header("명시적 월드 참조")]
        public SpriteRenderer mapSource;
        public Transform player;
        public Transform destination;
        public TutorialDeliveryController delivery;
        /// <summary>프론트: 본편 공통 배달 컨트롤러. 3번 씬에서만 연결하며 현재 주문 주소를 읽어 마커를 갱신한다. 주문/재화 변경 없음.</summary>
        public Stage1DeliveryController stageDelivery;
        /// <summary>1번 최신 배달 씬의 지도 연결. 주택가 stageDelivery 연결과 공존하며 읽기만 한다.</summary>
        public Stage1DeliveryController apartment;
        [Tooltip("Sprite 사각형 내부의 표시 범위(0~1). 원본의 투명 여백을 제외할 때 수정. 원본 PNG/Importer는 변경하지 않습니다.")]
        public Rect normalizedRegion = new Rect(0, 0, 1, 1);
        [Tooltip("표시할 위치의 로컬 오프셋. 기본은 실제 Transform 원점이며 크기/애니메이션에 흔들리지 않습니다.")]
        public Vector3 playerOffset, destinationOffset;
        [Header("편집 시점에 저장한 UI")]
        public RectTransform panel;
        public RawImage mapImage;
        [Tooltip("맵 이미지가 들어갈 최대 크기(Canvas 기준 단위). 다른 맵 비율도 이 안에 맞춰 여백을 둡니다.")]
        public Vector2 mapDisplaySize = new Vector2(300, 100);
        public RectTransform playerMarker, destinationMarker;
        public Image destinationColor;
        public Text destinationSymbol, destinationLegend;
        public Color pendingColor = new Color(.8f, .2f, .08f);
        public Color completedColor = new Color(.12f, .48f, .22f);
        [Min(0)] public float edgePadding = 2;
        [Tooltip("연결 시 기존 배달창을 미니맵 아래 영역에 맞춤. 다른 맵에서 배달창이 없으면 비워둡니다.")]
        public RectTransform deliveryWindow;
        public Canvas canvas;
        TutorialDeliveryController subscribed;
        bool completed;
        bool warned;
        struct Visibility {public float alpha;public bool raycasts,interactable;}
        readonly Dictionary<CanvasGroup,Visibility> hiddenGroups=new Dictionary<CanvasGroup,Visibility>();
        /// <summary>표시/검증 담당 읽기: 1인칭 동안 전체 미니맵을 숨겼는지 나타낸다. 목적지·판정 갱신은 계속된다.</summary>
        public bool HiddenForFirstPerson { get; private set; }

        /// <summary>프론트/테스트: 현재 목적지 완료 표시. 판정 성공·실패와 무관하게 유효 전달 완료면 true.</summary>
        public bool DestinationCompleted => completed;
        void OnEnable()
        {
            // 이미 완료된 후 화면을 열어도 LastResult로 즉시 동기화한다.
            subscribed = delivery;
            if (subscribed != null) subscribed.DeliveryCompleted += OnDeliveryCompleted;
            Refresh();
        }
        void OnDisable()
        {
            if (subscribed != null) subscribed.DeliveryCompleted -= OnDeliveryCompleted;
            subscribed = null;
            RestoreVisibility();
        }
        void OnDeliveryCompleted(DeliveryResult result) { Refresh(); }
        void LateUpdate() { Refresh(); }

        /// <summary>프론트/테스트: 현재 Transform/LastResult를 읽어 표시를 동기화. 수량·시간·돈 변경 없음.</summary>
        public void Refresh()
        {
            RefreshVisibility();
            if (mapSource == null || mapSource.sprite == null || mapImage == null || playerMarker == null || destinationMarker == null ||
                normalizedRegion.width <= 0 || normalizedRegion.height <= 0 || normalizedRegion.xMin < 0 || normalizedRegion.yMin < 0 ||
                normalizedRegion.xMax > 1 || normalizedRegion.yMax > 1 || mapDisplaySize.x <= 0 || mapDisplaySize.y <= 0)
            {
                if (!warned) { Debug.LogError("미니맵의 맵 이미지·표시 범위·UI 참조를 확인하세요.", this); warned = true; }
                if (playerMarker != null) playerMarker.gameObject.SetActive(false);
                if (destinationMarker != null) destinationMarker.gameObject.SetActive(false);
                return;
            }
            var sprite = mapSource.sprite;
            var textureRect = sprite.rect;
            var regionX = mapSource.flipX ? 1 - normalizedRegion.xMax : normalizedRegion.x;
            var regionY = mapSource.flipY ? 1 - normalizedRegion.yMax : normalizedRegion.y;
            var uv = new Rect((textureRect.x + textureRect.width * regionX) / sprite.texture.width,
                (textureRect.y + textureRect.height * regionY) / sprite.texture.height,
                textureRect.width * normalizedRegion.width / sprite.texture.width,
                textureRect.height * normalizedRegion.height / sprite.texture.height);
            if (mapSource.flipX) { uv.x += uv.width; uv.width = -uv.width; }
            if (mapSource.flipY) { uv.y += uv.height; uv.height = -uv.height; }
            mapImage.texture = sprite.texture; mapImage.uvRect = uv;
            // 표시 범위와 이미지의 비율을 일치시켜 여백으로 좌표가 어긋나지 않게 한다.
            float ratio = textureRect.width * normalizedRegion.width / (textureRect.height * normalizedRegion.height);
            var mapRect = mapImage.rectTransform;
            float width = Mathf.Min(mapDisplaySize.x, mapDisplaySize.y * ratio);
            mapRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            mapRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, width / ratio);
            if(stageDelivery!=null && Stage1Run.Instance?.stageData!=null && Stage1Run.Instance.Batch!=null) {
                var run=Stage1Run.Instance;
                string address=stageDelivery.ActiveDestinationId ?? run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]).destinationId;
                int slot=System.Array.IndexOf(run.stageData.addresses,address);
                if(slot>=0)destination=stageDelivery.doors[slot];
            }
            UpdateMarker(playerMarker, player, playerOffset);
            bool identifyByAppearance = stageDelivery != null && stageDelivery.UsesParkInteraction;
            UpdateMarker(destinationMarker, identifyByAppearance ? null : destination, destinationOffset);
            if (destinationLegend != null) destinationLegend.gameObject.SetActive(!identifyByAppearance);
            if(apartment!=null && Stage1Run.Instance?.Batch!=null) {
                var run=Stage1Run.Instance;
                var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]);
                if(int.TryParse(order.destinationId,out int room) && room>=101 && room<=105)destination=apartment.doors[room-101];
                UpdateMarker(destinationMarker,destination,destinationOffset);
                completed=run.Batch.Delivery.IsCompleted(order.orderId);
            } else completed = delivery != null && delivery.LastResult != null || stageDelivery!=null && stageDelivery.LastResult!=null;
            if (destinationColor != null) destinationColor.color = completed ? completedColor : pendingColor;
            if (destinationSymbol != null) destinationSymbol.text = completed ? "✓" : "!";
            if (destinationLegend != null) destinationLegend.text = completed ? "◆ 배달 완료" : "◆ 배달 대상";
            FitDeliveryWindow();
        }
        /// <summary>시점 표시 담당이 Open/Close 직후 또는 LateUpdate에 호출. 활성 1인칭이 하나라도 있으면
        /// 지도 배경·마커·설명 전체의 표시만 숨기며 이 컴포넌트와 데이터 갱신은 중지하지 않는다.</summary>
        public void RefreshVisibility()
        {
            bool hide=stageDelivery != null && stageDelivery.ParkDeliveryUiFocused;
            foreach(var presentation in Object.FindObjectsByType<DeliveryFirstPersonPresentation>(FindObjectsSortMode.None))
                if(presentation.isActiveAndEnabled && presentation.IsOpen){hide=true;break;}
            HiddenForFirstPerson=hide;
            if(!hide){RestoreVisibility();return;}
            foreach(var target in new Transform[]{panel,mapImage==null?null:mapImage.transform,playerMarker,destinationMarker,
                destinationColor==null?null:destinationColor.transform,destinationSymbol==null?null:destinationSymbol.transform,destinationLegend==null?null:destinationLegend.transform}) {
                if(target==null || (target!=panel && panel!=null && target.IsChildOf(panel)))continue;
                var group=target.GetComponent<CanvasGroup>();if(group==null)group=target.gameObject.AddComponent<CanvasGroup>();
                if(!hiddenGroups.ContainsKey(group))hiddenGroups.Add(group,new Visibility {alpha=group.alpha,raycasts=group.blocksRaycasts,interactable=group.interactable});
                group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
            }
        }
        void RestoreVisibility()
        {
            foreach(var entry in hiddenGroups)if(entry.Key!=null){entry.Key.alpha=entry.Value.alpha;entry.Key.blocksRaycasts=entry.Value.raycasts;entry.Key.interactable=entry.Value.interactable;}
            hiddenGroups.Clear();HiddenForFirstPerson=false;
        }
        void UpdateMarker(RectTransform marker, Transform target, Vector3 offset)
        {
            marker.gameObject.SetActive(target != null);
            if (target == null) return;
            var uv = WorldToNormalized(target.TransformPoint(offset));
            var rect = mapImage.rectTransform.rect;
            // 회전된 마름모까지 포함한 바깥 반경을 사용하여 모서리 잘림을 막는다.
            float angle = marker.localEulerAngles.z * Mathf.Deg2Rad;
            var size = Vector2.Scale(marker.rect.size, marker.localScale);
            var half = new Vector2(Mathf.Abs(Mathf.Cos(angle)) * size.x + Mathf.Abs(Mathf.Sin(angle)) * size.y,
                Mathf.Abs(Mathf.Sin(angle)) * size.x + Mathf.Abs(Mathf.Cos(angle)) * size.y) * .5f + Vector2.one * edgePadding;
            half = Vector2.Min(half, rect.size * .5f);
            marker.anchoredPosition = new Vector2(Mathf.Clamp(Mathf.Lerp(rect.xMin, rect.xMax, uv.x), rect.xMin + half.x, rect.xMax - half.x),
                Mathf.Clamp(Mathf.Lerp(rect.yMin, rect.yMax, uv.y), rect.yMin + half.y, rect.yMax - half.y));
        }
        /// <summary>프론트/테스트: 월드 위치(Unity 단위)를 이미지 내 0~1로 변환. 범위 밖은 가장자리로 제한.
        /// Sprite의 실제 rect/피벗/PPU 및 Transform 역변환을 사용하므로 카메라 이동과 무관하다.</summary>
        public Vector2 WorldToNormalized(Vector3 worldPosition)
        {
            if (mapSource == null || mapSource.sprite == null || normalizedRegion.width <= 0 || normalizedRegion.height <= 0) return Vector2.zero;
            var sprite = mapSource.sprite;
            var size = sprite.rect.size / sprite.pixelsPerUnit;
            var min = -sprite.pivot / sprite.pixelsPerUnit;
            if (mapSource.flipX) min.x = -(size.x + min.x);
            if (mapSource.flipY) min.y = -(size.y + min.y);
            var local = mapSource.transform.InverseTransformPoint(worldPosition);
            return new Vector2(Mathf.Clamp01(((local.x - min.x) / size.x - normalizedRegion.x) / normalizedRegion.width),
                Mathf.Clamp01(((local.y - min.y) / size.y - normalizedRegion.y) / normalizedRegion.height));
        }
        void FitDeliveryWindow()
        {
            // 공용 View가 실제 타이머/영수증/미니맵 사각형을 모아 한 번만 배치한다.
            // 미니맵이 별도로 창 위치를 덮어쓰면 서로 다른 Canvas에서 배치가 왕복하므로 여기서는 이동하지 않는다.
        }
    }
}
