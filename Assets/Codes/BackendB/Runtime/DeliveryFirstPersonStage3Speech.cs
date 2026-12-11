using UnityEngine;
using UnityEngine.UI;
using CookAndRun.Audio;
namespace CookAndRun.Delivery
{
    public sealed partial class DeliveryFirstPersonPresentation
    {
        static Font residentFallbackFont;
        /// <summary>프론트/검증 읽기: 실제 현관 주민과 최종 판정으로 선택한 이번 반응 원문. 새 F 진입 때 비우며 정산을 변경하지 않는다.</summary>
        public string Stage3SpokenLine {get;private set;}="";
        /// <summary>프론트/검증 읽기: 대사 표시 후 문 닫기까지 최소 3.5 게임 초. 긴 대사는 글자 수에 맞춰 늘어난다. 시간/정산 규칙에는 관여하지 않는다.</summary>
        public float Stage3ReadingSeconds {get;private set;}
        /// <summary>B 현관 담당: F 메뉴를 연 뒤 완료 상태 등 필요한 안내를 기존 말풍선에 표시한다. 배달 없는 집은 빈 문자열로 숨긴다.
        /// 인자는 화면용 한국어 문장. null/빈 문자열은 숨기며 3번 이외에는 무시한다. 주문/정산은 변경하지 않는다.</summary>
        public void ShowStage3InteractionHint(string text)
        {
            if(stage3Art==null)return;
            bool visible=!string.IsNullOrEmpty(text);noticeBubble.gameObject.SetActive(visible);notice.gameObject.SetActive(visible);speechTail.gameObject.SetActive(visible);
            if(!visible)return;
            DeliveryReadableStyle.TextStyle(notice,20);notice.text=text;notice.alignment=TextAnchor.MiddleLeft;
            notice.horizontalOverflow=HorizontalWrapMode.Wrap;noticeBubble.preserveAspect=false;LayoutStage3Speech();
        }
        Rect Stage3BodyBounds(RectTransform root)
        {
            var h=House3;bool twice=DoubleGatePose>=0;int frame=twice?DoubleGatePose:VisibleNpcFrame;
            var b=twice?h.doubleOpaque[frame]:h.npcOpaque[frame];var foot=twice?h.doubleFeet[frame]:h.feet[frame];
            float scale=twice?h.doubleScale:h.npcScale;
            return DeliveryUiLayout.Bounds(npc.rectTransform,new Rect((b.min-foot)*scale,b.size*scale),root);
        }
        void BeginStage3Reaction(DeliveryResult result)
        {
            Stage3SpokenLine=result.Success?House3.successLine:House3.failureLine;
            notice.text=Stage3SpokenLine;
            var font=DeliveryReadableStyle.GameFont;bool supported=font!=null;
            foreach(char c in Stage3SpokenLine)if(!char.IsWhiteSpace(c) && (font==null || !font.HasCharacter(c))){supported=false;break;}
            if(!supported) {
                if(residentFallbackFont==null)residentFallbackFont=Font.CreateDynamicFontFromOSFont("Malgun Gothic",20);
                font=residentFallbackFont;
            }
            notice.font=font;notice.fontSize=20;notice.fontStyle=FontStyle.Normal;notice.resizeTextForBestFit=false;
            noticeBubble.preserveAspect=false;
            notice.horizontalOverflow=HorizontalWrapMode.Wrap;notice.verticalOverflow=VerticalWrapMode.Truncate;
            notice.alignment=TextAnchor.MiddleLeft;notice.lineSpacing=1.12f;notice.supportRichText=false;
            Stage3ReadingSeconds=Mathf.Max(3.5f,Stage3SpokenLine.Length*.075f);
            GameAudio.PlayDelivery(result,result.Success,reactionVoice,this);
            noticeBubble.gameObject.SetActive(true);notice.gameObject.SetActive(true);LayoutStage3Speech();
        }
        void LayoutStage3Speech()
        {
            bool resident=npc.gameObject.activeSelf;
            var outline=resident?Stage3BodyBounds(composition):House3.opening;
            Vector2 target=resident?new Vector2(outline.xMin-12,outline.yMax-outline.height*.22f):
                new Vector2(House3.opening.xMin+12,House3.opening.yMax-64);
            LayoutResidentSpeech(outline,target);
        }
        void LayoutResidentSpeech(Rect outline,Vector2 target)
        {
            var viewport=DeliveryUiLayout.Bounds((RectTransform)overlay.transform,composition);
            const float gap=12,padding=18;
            float right=outline.xMin-gap,left=viewport.xMin+16;
            float width=Mathf.Min(400,Mathf.Max(80,right-left));
            // 본문은 항상 인물/닫힌 문 왼쪽 공간에 둔다. 일반 빈 공간 탐색으로 인물 쪽에 밀어 넣지 않는다.
            notice.rectTransform.sizeDelta=new Vector2(width-padding*2,1000);
            float height=Mathf.Min(viewport.height-32,Mathf.Max(86,notice.preferredHeight+32));
            float top=Mathf.Min(viewport.yMax-16,outline.yMax+28);
            var box=new Rect(right-width,top-height,width,height);
            // 프레임 중간의 주문 갱신도 본문을 오른쪽으로 옮기지 않고 세로 여유만 반영한다.
            foreach(var hud in FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None)) {
                var card=(RectTransform)hud.ordersPanel.transform;
                if(DeliveryUiLayout.Visible(card)) {
                    var occupied=DeliveryUiLayout.Bounds(card,composition);
                    if(box.Overlaps(occupied))box.y=occupied.yMin-12-height;
                }
            }
            box.y=Mathf.Max(viewport.yMin+16,box.y);
            noticeBubble.rectTransform.sizeDelta=box.size;noticeBubble.rectTransform.anchoredPosition=box.center;
            notice.rectTransform.anchoredPosition=box.center;notice.rectTransform.sizeDelta=new Vector2(width-padding*2,height-28);
            var edge=new Vector2(box.xMax-2,Mathf.Clamp(target.y,box.yMin+14,box.yMax-14));
            var direction=target-edge;speechTail.gameObject.SetActive(true);speechTail.pivot=new Vector2(.5f,1);
            speechTail.anchoredPosition=edge;speechTail.sizeDelta=new Vector2(16,Mathf.Max(12,direction.magnitude));
            speechTail.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg+90);
        }
    }
}
