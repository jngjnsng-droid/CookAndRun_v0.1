using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>원본 에셋의 빈 칸(원본 PNG 좌상단 픽셀)을 실제 Sprite 표시 영역에 대응한다. 원본/비율은 수정하지 않는다.</summary>
    public static class DeliveryAssetLayout
    {
        /// <summary>표시 담당: PNG 좌상단 기준 영역을 Image 로컬 사각형으로 변환한다. Sprite 잘림/투명 여백/종횡비를 반영한다.</summary>
        public static Rect Area(Image image,Rect pixels)
        {
            var sprite=image.sprite;var source=sprite.rect;var box=image.rectTransform.rect;
            float scale=Mathf.Min(box.width/source.width,box.height/source.height);
            var min=box.center-source.size*scale*.5f;
            float sourceTop=sprite.texture.height-source.yMax;
            return new Rect(min.x+(pixels.x-source.x)*scale,min.y+(source.height-(pixels.y-sourceTop)-pixels.height)*scale,pixels.width*scale,pixels.height*scale);
        }
        /// <summary>표시 담당: 기존 텍스트/버튼/뷰포트를 지정된 원본 빈 칸에 놓는다. 인자는 PNG 픽셀 단위이며 부모/클릭 연결을 보존한다.</summary>
        public static void Place(RectTransform target,Image image,Rect pixels)
        {
            var area=Area(image,pixels);target.anchorMin=target.anchorMax=target.pivot=Vector2.one*.5f;
            var parent=target.parent as RectTransform;
            target.anchoredPosition=(Vector2)target.parent.InverseTransformPoint(image.rectTransform.TransformPoint(area.center))-(parent!=null?parent.rect.center:Vector2.zero);
            target.sizeDelta=area.size;
            if (target.TryGetComponent<Text>(out var label))
            {
                target.sizeDelta -= new Vector2(Mathf.Min(10, area.width * .08f), Mathf.Min(4, area.height * .12f));
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = label.fontSize;
                label.resizeTextMinSize = Mathf.Max(8, Mathf.FloorToInt(label.fontSize * .65f));
            }
        }
        /// <summary>표시 담당: 기존 영역에 세로 스크롤과 마스크를 준비한다. 음식/주문 상태는 변경하지 않는다.</summary>
        public static ScrollRect Scroll(RectTransform viewport,RectTransform content)
        {
            if(viewport.GetComponent<RectMask2D>()==null)viewport.gameObject.AddComponent<RectMask2D>();
            var hit=viewport.GetComponent<Image>();if(hit==null){hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;}hit.raycastTarget=true;
            var scroll=viewport.GetComponent<ScrollRect>();if(scroll==null)scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
            return scroll;
        }
        /// <summary>표시 담당: 기존 패널 내부의 본문 컨테이너를 한 번만 준비한다. 같은 이름의 기존 컨테이너가 있으면 재사용한다.</summary>
        public static RectTransform Container(Transform parent,string name)
        {
            var found=parent.Find(name) as RectTransform;if(found!=null)return found;
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);return rect;
        }
    }
}
