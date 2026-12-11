using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>표시 전용 배치 도우미. 서로 다른 Canvas의 실제 사각형을 같은 좌표로 바꾸며 게임 상태는 변경하지 않는다.</summary>
    public static class DeliveryUiLayout
    {
        internal static readonly Vector2 BagWindowSize = new Vector2(380, 450);
        const float BagMargin = 16;

        // 주문서는 왼쪽 위에서 문과 인물의 외곽까지 맞추고, 가방은 그 아래 실제 여백을 사용한다.
        internal static void PlaceBagStack(RectTransform bag, RectTransform orders, RectTransform root, List<Rect> obstacles)
        {
            Rect viewport = root.rect;
            float fit = Mathf.Min(viewport.width / 1280f, viewport.height / 720f);
            float margin = BagMargin * fit;
            var corner = viewport.min + Vector2.one * margin;
            float top = viewport.yMax - margin;
            if (Visible(orders))
            {
                Rect orderBounds = Bounds(orders, root);
                float room = orderBounds.yMax - corner.y - 228 * fit;
                float scaleLimit = Mathf.Min(1, room / orderBounds.height);
                scaleLimit = FitFromLeft(new Vector2(orderBounds.xMin,orderBounds.yMax), orderBounds.size,
                    scaleLimit, obstacles, growsUp:false, sideClearance:24*fit);
                orders.localScale *= Mathf.Max(.1f,scaleLimit);
                top = Bounds(orders,root).yMin - 12 * fit;
            }
            float scale = Mathf.Min(fit, (top - corner.y) / BagWindowSize.y);
            scale = Mathf.Max(.1f * fit, FitFromLeft(corner, BagWindowSize, scale, obstacles, growsUp:true));
            bag.localScale = Vector3.one * scale;
            DeliverySharedArtwork.Place(bag, corner - viewport.center + BagWindowSize * (scale * .5f), BagWindowSize);
        }

        static float FitFromLeft(Vector2 corner, Vector2 size, float scale, List<Rect> obstacles, bool growsUp, float sideClearance = 0)
        {
            foreach (Rect obstacle in obstacles)
            {
                if (obstacle.xMax <= corner.x || (growsUp ? obstacle.yMax <= corner.y : obstacle.yMin >= corner.y)) continue;
                float horizontal = (obstacle.xMin - corner.x - sideClearance) / size.x;
                float vertical = (growsUp ? obstacle.yMin - corner.y : corner.y - obstacle.yMax) / size.y;
                scale = Mathf.Min(scale, Mathf.Max(horizontal,vertical));
            }
            return scale;
        }

        // 가방 오른쪽에서 문·인물과 HUD를 피하는 가장 큰 영역에 원화 비율로 배치한다.
        internal static bool PlaceBagContents(Image panel, RectTransform bag, RectTransform root, List<Rect> reserved)
        {
            Rect area = root.rect;
            float gap = BagMargin * Mathf.Min(area.width / 1280f, area.height / 720f);
            area.xMin = Bounds(bag, root).xMax + gap;
            area.xMax -= gap;
            area.yMin += gap;
            area.yMax -= gap;
            float aspect = panel.sprite != null ? panel.sprite.rect.width / panel.sprite.rect.height : 245f / 390f;
            float maxWidth = 480 * gap / BagMargin;
            var edges = new List<float> { area.xMin, area.xMax };
            reserved.Sort((a, b) => a.yMin.CompareTo(b.yMin));
            foreach (var obstacle in reserved)
            {
                if (!area.Overlaps(obstacle)) continue;
                edges.Add(Mathf.Max(area.xMin, obstacle.xMin));
                edges.Add(Mathf.Min(area.xMax, obstacle.xMax));
            }

            Rect best = default;
            foreach (float left in edges)
            foreach (float right in edges)
            {
                if (right - left < best.width || right <= left) continue;
                float bottom = area.yMin;
                foreach (var obstacle in reserved)
                {
                    if (obstacle.xMin >= right || obstacle.xMax <= left || obstacle.yMax <= bottom) continue;
                    float top = Mathf.Min(area.yMax, obstacle.yMin);
                    ConsiderContents(ref best, left, right, bottom, top, aspect, maxWidth);
                    bottom = Mathf.Max(bottom, obstacle.yMax);
                    if (bottom >= area.yMax) break;
                }
                ConsiderContents(ref best, left, right, bottom, area.yMax, aspect, maxWidth);
            }
            var rect = panel.rectTransform;
            rect.localScale = Vector3.one;
            DeliverySharedArtwork.Place(rect, best.center - root.rect.center, best.size);
            return best.width > 0;
        }

        static void ConsiderContents(ref Rect best, float left, float right, float bottom, float top, float aspect, float maxWidth)
        {
            float width = Mathf.Min(maxWidth, right - left, (top - bottom) * aspect);
            if (width <= 0 || width < best.width) return;
            float height = width / aspect;
            var candidate = new Rect(right - width, bottom, width, height);
            if (width > best.width || candidate.yMin < best.yMin || (candidate.yMin == best.yMin && right > best.xMax))
                best = candidate;
        }

        internal static void ReserveBounds(List<Rect> obstacles, Rect bounds, float gap = 12)
        {
            bounds.min -= Vector2.one * gap;
            bounds.max += Vector2.one * gap;
            obstacles.Add(bounds);
        }

        /// <summary>공통 배치 담당 읽기: 현재 주택가 1인칭. 없으면 null. 주문·시간·정산에는 관여하지 않는다.</summary>
        public static DeliveryFirstPersonPresentation ResidentialFirstPerson {
            get {foreach(var p in Object.FindObjectsByType<DeliveryFirstPersonPresentation>(FindObjectsSortMode.None))if((p.stage3Art!=null || p.IsParkView) && p.IsOpen)return p;return null;}
        }
        struct SavedVisibility {public float alpha;public bool interactable,raycasts;}
        static readonly Dictionary<CanvasGroup,SavedVisibility> residentialHidden=new Dictionary<CanvasGroup,SavedVisibility>();
        /// <summary>1인칭 Open/Close 및 공통 LateUpdate 마지막 경로에서 호출. 원래 CanvasGroup 값을 보존/복원하며 활성 상태와 시계는 변경하지 않는다.</summary>
        public static void SyncResidentialHud()
        {
            var p=ResidentialFirstPerson;
            if(p==null) {
                foreach(var pair in residentialHidden)if(pair.Key!=null){pair.Key.alpha=pair.Value.alpha;pair.Key.interactable=pair.Value.interactable;pair.Key.blocksRaycasts=pair.Value.raycasts;}
                residentialHidden.Clear();return;
            }
            foreach(var hud in Object.FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None)) {
                HideResidential(hud.HeaderRect);HideResidential(hud.orders.transform);
            }
            var view=p.GetComponentInParent<TutorialDeliveryView>();if(view!=null)HideResidential(view.receiptButton.transform);
        }
        static void HideResidential(Transform target)
        {
            if(target==null)return;var g=target.GetComponent<CanvasGroup>();if(g==null)g=target.gameObject.AddComponent<CanvasGroup>();
            if(!residentialHidden.ContainsKey(g))residentialHidden[g]=new SavedVisibility{alpha=g.alpha,interactable=g.interactable,raycasts=g.blocksRaycasts};
            g.alpha=0;g.interactable=g.blocksRaycasts=false;
        }
        /// <summary>기존 View의 공통 배치가 끝난 뒤 HUD 표시만 동기화한다. 메뉴/가방/내용/확인의 위치는 덮어쓰지 않는다.</summary>
        public static void LayoutResidentialFirstPerson(TutorialDeliveryView view) { SyncResidentialHud(); }
        /// <summary>안내 표시 담당이 Awake에 등록하고 파괴 시 해제하는 기존 카드 참조. 다른 패널은 이 영역을 피한다.</summary>
        public static RectTransform GuideCard { get; set; }
        /// <summary>튜토리얼 안내와 배달 View가 배치 전에 호출한다. avoidHud=true는 상단에서 주문창을 피한 영역을 사용한다.
        /// 반환값은 없으며 창이 없거나 숨겨져 있으면 아무 처리도 하지 않는다.</summary>
        public static void PositionDeliveryGuide(bool avoidHud = false)
        {
            if (!Visible(GuideCard)) return;
            AlignTutorialCard(GuideCard);
            if (!avoidHud || GuideCard.parent is not RectTransform root) return;
            var area = root.rect;
            var size = GuideCard.rect.size;
            var defaultCenter = new Vector2(0, area.yMax - size.y * .5f);
            var center = Place(area,size,defaultCenter + Vector2.down * 24,HudObstacles(root,GuideCard));
            GuideCard.anchoredPosition = center - defaultCenter;
        }

        /// <summary>튜토리얼 연출·조리 안내 담당이 생성 시 호출한다. card를 부모 Canvas의 상단 중앙에서
        /// 24 UI 단위 아래에 둔다. 반환값은 없으며 null이면 건너뛴다.</summary>
        public static void AlignTutorialCard(RectTransform card)
        {
            if (card == null) return;
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, 1);
            card.anchoredPosition = new Vector2(0, -24);
        }
        /// <summary>표시 담당: 활성 UI인지 검사한다. 숨긴 Canvas/CanvasGroup도 제외하며 데이터 갱신에는 사용하지 않는다.</summary>
        public static bool Visible(RectTransform rect)
        {
            if(rect==null || !rect.gameObject.activeInHierarchy)return false;
            foreach(var canvas in rect.GetComponentsInParent<Canvas>())if(!canvas.enabled)return false;
            foreach(var group in rect.GetComponentsInParent<CanvasGroup>())if(group.alpha<=0)return false;
            return true;
        }
        /// <summary>표시 담당: target의 실제 화면 사각형을 root Canvas 로컬 단위로 반환한다. null은 빈 사각형.</summary>
        public static Rect Bounds(RectTransform target,RectTransform root)
        {
            if(target==null || root==null)return new Rect();
            return Bounds(target,target.rect,root);
        }
        /// <summary>안내 표시 담당: target 로컬 영역을 root Canvas 단위로 변환한다. 서로 다른 부모·배율·회전을 반영하며 데이터는 변경하지 않는다.</summary>
        public static Rect Bounds(RectTransform target,Rect localArea,RectTransform root)
        {
            if(target==null || root==null)return new Rect();
            var source=target.GetComponentInParent<Canvas>();var destination=root.GetComponentInParent<Canvas>();
            Camera from=source!=null && source.renderMode!=RenderMode.ScreenSpaceOverlay?source.worldCamera:null;
            Camera to=destination!=null && destination.renderMode!=RenderMode.ScreenSpaceOverlay?destination.worldCamera:null;
            var corners=new[]{target.TransformPoint(localArea.min),target.TransformPoint(new Vector2(localArea.xMin,localArea.yMax)),
                target.TransformPoint(localArea.max),target.TransformPoint(new Vector2(localArea.xMax,localArea.yMin))};
            Vector2 min=Vector2.positiveInfinity,max=Vector2.negativeInfinity;
            foreach(var corner in corners){RectTransformUtility.ScreenPointToLocalPointInRectangle(root,RectTransformUtility.WorldToScreenPoint(from,corner),to,out var p);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        /// <summary>안내 표시 담당: Image의 실제 Sprite 메시 외곽을 root Canvas 단위로 읽는다.
        /// PreserveAspect의 빈 여백과 잘린 Sprite 메시를 제외한다. Sprite가 없으면 해당 Image의 사각형을 반환한다.</summary>
        public static Rect ImageBounds(UnityEngine.UI.Image image,RectTransform root)
        {
            var rect=image.rectTransform;var area=rect.rect;var sprite=image.overrideSprite;
            if(sprite==null)sprite=image.sprite;
            if(sprite!=null && image.type==UnityEngine.UI.Image.Type.Simple) {
                if(image.preserveAspect) {
                    float scale=Mathf.Min(area.width/sprite.rect.width,area.height/sprite.rect.height);
                    area=new Rect(area.center-sprite.rect.size*scale*.5f,sprite.rect.size*scale);
                }
                var min=Vector2.positiveInfinity;var max=Vector2.negativeInfinity;
                foreach(var vertex in sprite.vertices) {var p=vertex*sprite.pixelsPerUnit+sprite.pivot;min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
                if(min.x<=max.x) {
                    var start=area.min;var scale=new Vector2(area.width/sprite.rect.width,area.height/sprite.rect.height);
                    area=Rect.MinMaxRect(start.x+min.x*scale.x,start.y+min.y*scale.y,start.x+max.x*scale.x,start.y+max.y*scale.y);
                }
            }
            return Bounds(rect,area,root);
        }
        /// <summary>표시 담당: 활성 대상만 여유 gap(Canvas 단위)를 포함해 장애물 목록에 추가한다. target 자체는 이동하지 않는다.</summary>
        public static void Reserve(List<Rect> obstacles,RectTransform target,RectTransform root,float gap=12)
        {
            if(Visible(target)) ReserveBounds(obstacles, Bounds(target,root), gap);
        }
        /// <summary>표시 담당: 현재 타이머·주문창·배달 모달의 실제 영역을 수집한다. exclude는 배치 중인 자신의 패널이다.</summary>
        public static List<Rect> HudObstacles(RectTransform root,RectTransform exclude=null,bool includeGuide=false)
        {
            var result=new List<Rect>();
            foreach(var hud in Object.FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None)) {
                Reserve(result,hud.TimerRect,root);
                var orderPanel=hud.ordersPanel.transform as RectTransform;
                if(Stage1Run.Instance!=null && (Stage1Run.Instance.IsTutorial || Stage1Run.Instance.IsSchool || Stage1Run.Instance.StageNumber==1 || ResidentialFirstPerson!=null || hud.UsesParkDeliveryLayout) && orderPanel!=exclude)Reserve(result,orderPanel,root);
            }
            foreach(var delivery in Object.FindObjectsByType<Stage1DeliveryController>(FindObjectsSortMode.None))
                if(delivery.selectedReceiptLabel!=null && delivery.selectedReceiptLabel.rectTransform!=exclude)
                    Reserve(result,delivery.selectedReceiptLabel.rectTransform,root);
            foreach(var view in Object.FindObjectsByType<TutorialDeliveryView>(FindObjectsSortMode.None)) {
                foreach(var rect in new[]{view.receiptButton.transform as RectTransform,view.receiptPanel.transform as RectTransform,
                    view.window.transform as RectTransform,view.actionArea.transform as RectTransform,view.prompt.transform as RectTransform,
                    view.tooltip.transform as RectTransform,view.speech})
                    // 봉투 상세가 가방을 피한다. 반대로 가방이 상세를 피하면 hover한 슬롯이 마우스 밑에서 이동한다.
                    if(rect!=exclude && !(exclude==view.window.transform && rect==view.tooltip.transform && view.bagArea.activeInHierarchy))
                        Reserve(result,rect,root);
            }
            if(includeGuide && GuideCard!=exclude)Reserve(result,GuideCard,root);
            return result;
        }
        /// <summary>표시/검증 담당: 크기와 화면 여백을 보존하며 선호 위치에서 가장 가까운 빈 영역을 선택한다.
        /// 모든 후보가 막히면 겹침이 가장 작은 위치를 반환한다. 단위는 root Canvas 단위, 패널 비율은 바꾸지 않는다.</summary>
        public static Vector2 Place(Rect area,Vector2 size,Vector2 preferred,IList<Rect> obstacles,bool keepX=false)
        {
            Vector2 half=size*.5f;area.min+=Vector2.one*16;area.max-=Vector2.one*16;
            float minX=area.xMin+half.x,maxX=Mathf.Max(minX,area.xMax-half.x),minY=area.yMin+half.y,maxY=Mathf.Max(minY,area.yMax-half.y);
            // 선호 위치가 비어 있으면 거리/겹침 점수가 이미 0이다. 후보 조합 탐색을 생략한다.
            var nearest=new Vector2(Mathf.Clamp(preferred.x,minX,maxX),Mathf.Clamp(preferred.y,minY,maxY));
            var nearestBounds=new Rect(nearest-half,size);bool clear=true;
            foreach(var obstacle in obstacles)if(nearestBounds.Overlaps(obstacle)){clear=false;break;}
            if(clear)return nearest;
            var xs=new List<float>{Mathf.Clamp(preferred.x,minX,maxX),minX,maxX};
            var ys=new List<float>{Mathf.Clamp(preferred.y,minY,maxY),minY,maxY};
            foreach(var r in obstacles){xs.Add(Mathf.Clamp(r.xMin-half.x,minX,maxX));xs.Add(Mathf.Clamp(r.xMax+half.x,minX,maxX));ys.Add(Mathf.Clamp(r.yMin-half.y,minY,maxY));ys.Add(Mathf.Clamp(r.yMax+half.y,minY,maxY));}
            Vector2 best=preferred;float bestScore=float.PositiveInfinity;
            for(int x=0;x<(keepX?1:xs.Count);x++)foreach(float y in ys) {
                var p=new Vector2(xs[x],y);var candidate=new Rect(p-half,size);float overlap=0;
                foreach(var r in obstacles){float w=Mathf.Max(0,Mathf.Min(r.xMax,candidate.xMax)-Mathf.Max(r.xMin,candidate.xMin));float h=Mathf.Max(0,Mathf.Min(r.yMax,candidate.yMax)-Mathf.Max(r.yMin,candidate.yMin));overlap+=w*h;}
                float score=overlap*1000000+Vector2.SqrMagnitude(p-preferred);
                if(score<bestScore){bestScore=score;best=p;}
            }
            return best;
        }
    }
}
