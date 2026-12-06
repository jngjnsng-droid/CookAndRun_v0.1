using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>그림에 포함된 제목은 유지하고 실제 데이터 본문만 읽기 좋은 한글로 표시한다. 폰트 라이선스는 Resources/Fonts/License-Ssurround.pdf.</summary>
    public static class DeliveryReadableStyle
    {
        static Font sharedFont;
        public static readonly Color Ink = new Color(.20f,.09f,.035f);
        /// <summary>게임 본문/버튼 공용 글꼴. Resources 에셋이므로 각 화면의 OnDestroy에서 파괴하지 않는다.</summary>
        public static Font GameFont {
            get {
                if(sharedFont==null)sharedFont=Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0");
                return sharedFont;
            }
        }
        /// <summary>표시 담당: 제공 글꼴에 맞춰 말줄임표만 마침표 3개로 표시한다. 요청 원문/판정 데이터는 변경하지 않는다.</summary>
        public static string DisplayText(string value) => (value??"").Replace("…","...");
        public static void TextStyle(Text text,int size=0,bool strong=false) {
            if(text==null)return;
            var font=GameFont;if(font!=null){text.font=font;text.fontStyle=FontStyle.Normal;}
            text.color=Ink;
            if(size>0){text.fontSize=size;text.resizeTextForBestFit=false;}
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
        }
        public static void ApplyTree(Transform root) {
            foreach(var t in root.GetComponentsInChildren<Text>(true))TextStyle(t);
        }
        /// <summary>기존 onClick과 이동 목적지는 보존하고 테두리/색상/본문만 교체한다.</summary>
        public static void SkinButton(Button button) {
            if(button==null)return;
            var image=button.GetComponent<Image>();if(image==null)image=button.gameObject.AddComponent<Image>();
            image.enabled=false;
            var frameObject=button.transform.Find("PixelFrame");
            if(frameObject==null) {
                var go=new GameObject("PixelFrame",typeof(RectTransform),typeof(DeliveryPixelButton));go.transform.SetParent(button.transform,false);
                var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                frameObject=go.transform;frameObject.SetAsFirstSibling();
            }
            frameObject.gameObject.SetActive(true);
            button.targetGraphic=frameObject.GetComponent<DeliveryPixelButton>();button.transition=Selectable.Transition.ColorTint;
            var colors=button.colors;
            colors.normalColor=DeliveryPixelButton.StudioTheme?Color.white:new Color(1,.95f,.79f);
            colors.highlightedColor=DeliveryPixelButton.StudioTheme?new Color(1,.94f,.80f):new Color(1,.99f,.89f);
            colors.pressedColor=new Color(.91f,.73f,.39f);colors.selectedColor=colors.highlightedColor;
            colors.disabledColor=new Color(.65f,.61f,.51f);colors.colorMultiplier=1;button.colors=colors;
            var label=button.GetComponentInChildren<Text>(true);
            TextStyle(label,20,true);
            if(label!=null){label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
                label.resizeTextForBestFit=true;label.resizeTextMinSize=14;label.resizeTextMaxSize=20;}
        }
        /// <summary>화면 담당: 기존 패널의 단색 배경에 공용 크림색 픽셀 프레임을 붙인다. 텍스트와 입력 연결은 보존한다.</summary>
        public static void FramePanel(GameObject panel) {
            // 투명한 원래 Image는 모달 배경의 클릭 차단을 유지한다.
            var old=panel.GetComponent<Image>();if(old!=null){old.enabled=true;old.color=Color.clear;}
            var frame=panel.transform.Find("CasualFrame");
            if(frame==null) {
                var go=new GameObject("CasualFrame",typeof(RectTransform),typeof(DeliveryPixelButton));go.transform.SetParent(panel.transform,false);
                var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                var graphic=go.GetComponent<DeliveryPixelButton>();graphic.color=DeliveryPixelButton.StudioTheme?Color.white:new Color(1,.96f,.84f);graphic.raycastTarget=false;
                go.transform.SetAsFirstSibling();
            }
        }
        public static void AddDeliveryIcon(Button button) {
            var art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");if(art==null || art.Food("bag")==null)return;
            var go=new GameObject("DeliveryIcon",typeof(RectTransform),typeof(Image));go.transform.SetParent(button.transform,false);
            var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=new Vector2(1,.5f);rect.anchoredPosition=new Vector2(-29,0);rect.sizeDelta=new Vector2(34,34);
            var image=go.GetComponent<Image>();image.sprite=art.Food("bag");image.preserveAspect=true;image.raycastTarget=false;
            var label=button.GetComponentInChildren<Text>();
            if(label!=null) {
                label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
                label.rectTransform.offsetMin=new Vector2(12,4);label.rectTransform.offsetMax=new Vector2(-49,-4);
            }
        }
        public static Button CreateButton(Transform parent,string name,string caption) {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            var textObject=new GameObject("Label",typeof(RectTransform),typeof(Text));textObject.transform.SetParent(go.transform,false);
            var rect=(RectTransform)textObject.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(10,4);rect.offsetMax=new Vector2(-10,-4);
            var text=textObject.GetComponent<Text>();text.text=caption;
            var button=go.GetComponent<Button>();SkinButton(button);return button;
        }
    }
}
