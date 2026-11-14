using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Opening
{
    // 기존 2번 엔딩의 말풍선/폰트/배치 구현을 공유한다. 추가 UI 에셋은 만들지 않는다.
    internal static class EndingDialogueView
    {
        internal static void Build(Transform parent,string prefix,out Image speech,out Text dialogue,out Sprite speechSprite)
        {
            speechSprite=null;
            speech=CreateImage(prefix+"Speech",parent);
            var texture=Resources.Load<TutorialOpeningSettings>("TutorialOpeningSettings")?.speechBubble;
            if(texture!=null){speechSprite=Sprite.Create(texture,new Rect(35,110,texture.width-70,texture.height-250),Vector2.one*.5f,100);speech.sprite=speechSprite;}
            speech.raycastTarget=false;speech.rectTransform.anchorMin=new Vector2(.06f,.73f);speech.rectTransform.anchorMax=new Vector2(.94f,.97f);
            var textRoot=new GameObject(prefix+"Dialogue",typeof(RectTransform),typeof(Text));textRoot.transform.SetParent(speech.transform,false);
            dialogue=textRoot.GetComponent<Text>();dialogue.rectTransform.anchorMin=new Vector2(.07f,.24f);dialogue.rectTransform.anchorMax=new Vector2(.93f,.88f);
            dialogue.rectTransform.offsetMin=dialogue.rectTransform.offsetMax=Vector2.zero;
            dialogue.font=CookAndRun.Delivery.DeliveryReadableStyle.GameFont;dialogue.color=new Color(.22f,.1f,.04f);
            dialogue.alignment=TextAnchor.MiddleCenter;dialogue.raycastTarget=false;dialogue.resizeTextForBestFit=true;
            dialogue.resizeTextMinSize=14;dialogue.resizeTextMaxSize=30;dialogue.horizontalOverflow=HorizontalWrapMode.Wrap;speech.gameObject.SetActive(false);
        }
        internal static Image CreateImage(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var image=go.GetComponent<Image>();image.rectTransform.anchorMin=Vector2.zero;
            image.rectTransform.anchorMax=Vector2.one;image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;
            return image;
        }
    }
}
