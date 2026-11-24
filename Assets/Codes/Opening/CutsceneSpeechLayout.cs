using System;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Opening
{
    // 컷신 표현 전용. 기존 말풍선/텍스트를 공통 화면 크기로 배치하고 꼬리 끝을 화자 머리 위에 맞춘다.
    // 각 연출이 가진 actor/view를 조회하므로 씬 검색이나 게임 진행 상태 변경은 하지 않는다.
    [DefaultExecutionOrder(10000)]
    internal sealed class CutsceneSpeechLayout : MonoBehaviour
    {
        RectTransform bubble, parent;
        Text label;
        Func<SpriteRenderer> speaker;
        Func<Camera> cameraSource;
        Func<bool> screenDialogue;

        internal static void Attach(Image image,Text text,Func<SpriteRenderer> actor,Func<Camera> camera,Func<bool> screenOnly=null)
        {
            var layout=image.gameObject.AddComponent<CutsceneSpeechLayout>();
            layout.bubble=image.rectTransform;layout.parent=image.transform.parent as RectTransform;
            layout.label=text;layout.speaker=actor;layout.cameraSource=camera;layout.screenDialogue=screenOnly;
            image.raycastTarget=false;
            layout.Apply();
        }
        void OnEnable()=>Canvas.preWillRenderCanvases+=Apply;
        void OnDisable()=>Canvas.preWillRenderCanvases-=Apply;
        void LateUpdate()=>Apply();
        void Apply()
        {
            if(parent==null || label==null)return;
            float unit=parent.rect.height/720f;
            if(unit<=0)return;
            // 글꼴 크기는 유지하고 대사의 실제 줄바꿈 크기 + 내부 여백만 확보한다.
            int fontSize=Mathf.Max(1,Mathf.RoundToInt(24*unit));
            float maxWidth=Mathf.Max(1,Mathf.Min(460*unit,parent.rect.width-32*unit));
            var measurement=label.GetGenerationSettings(Vector2.zero);
            measurement.resizeTextForBestFit=false;measurement.fontSize=fontSize;
            measurement.horizontalOverflow=HorizontalWrapMode.Overflow;
            float pixels=Mathf.Max(.001f,label.pixelsPerUnit);
            float naturalWidth=label.cachedTextGeneratorForLayout.GetPreferredWidth(label.text,measurement)/pixels;
            float width=Mathf.Min(maxWidth,Mathf.Max(200*unit,(naturalWidth+24*unit)/.82f));
            measurement.generationExtents=new Vector2(width*.82f,0);
            measurement.horizontalOverflow=HorizontalWrapMode.Wrap;
            float textHeight=label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text,measurement)/pixels;
            float aspect=bubble.GetComponent<Image>().sprite!=null?
                bubble.GetComponent<Image>().sprite.rect.width/bubble.GetComponent<Image>().sprite.rect.height:2.65f;
            float height=Mathf.Max(width/aspect,(textHeight+16*unit)/.62f);
            height=Mathf.Min(height,parent.rect.height-32*unit);
            bubble.anchorMin=bubble.anchorMax=Vector2.one*.5f;
            bubble.pivot=new Vector2(.5f,0);bubble.sizeDelta=new Vector2(width,height);
            var textRect=label.rectTransform;
            textRect.anchorMin=new Vector2(.09f,.25f);textRect.anchorMax=new Vector2(.91f,.87f);
            textRect.offsetMin=textRect.offsetMax=Vector2.zero;
            label.alignment=TextAnchor.MiddleCenter;label.horizontalOverflow=HorizontalWrapMode.Wrap;
            label.verticalOverflow=VerticalWrapMode.Truncate;label.resizeTextForBestFit=true;
            label.resizeTextMaxSize=fontSize;label.resizeTextMinSize=Mathf.Max(1,Mathf.RoundToInt(18*unit));
            Vector2 point=new Vector2(parent.rect.center.x,parent.rect.yMax-height-24*unit);
            var actor=speaker?.Invoke();var view=cameraSource?.Invoke();
            if(actor!=null && actor.sprite!=null && view!=null && !(screenDialogue?.Invoke()??false))
            {
                // 발 피벗의 X는 프레임의 팔/모자 경계 변화에도 흔들리지 않는다.
                var head=new Vector3(actor.transform.position.x,actor.bounds.max.y,actor.transform.position.z);
                var canvas=parent.GetComponentInParent<Canvas>();
                var uiCamera=canvas!=null && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,view.WorldToScreenPoint(head),uiCamera,out point);
                point.y+=8*unit;
            }
            point.x=Mathf.Clamp(point.x,parent.rect.xMin+width*.5f+16*unit,parent.rect.xMax-width*.5f-16*unit);
            point.y=Mathf.Clamp(point.y,parent.rect.yMin+16*unit,parent.rect.yMax-height-16*unit);
            bubble.localPosition=new Vector3(point.x,point.y,0);
        }
    }
}
