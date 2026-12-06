using System.Collections;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Opening
{
    public sealed partial class Stage3Opening
    {
        bool IsStage4 => GameplayLoadingBridge.CurrentChapterNumber == 4;
        const float PoseSeconds = .16f;
        void PositionStage4Actor()
        {
            // Capture에서 계산한 실제 플레이어의 발 위치를 그대로 사용한다.
            // 연출 전용 위치로 옮기면 줌아웃 후 본체가 나타날 때 순간이동처럼 보인다.
            actor.flipX=false;
            SetStage4Frame(0);
        }
        void SetStage4Frame(int index)
        {
            actor.sprite=settings.characterFrames[index];
            float height=settings.frameHeights!=null && index<settings.frameHeights.Length?settings.frameHeights[index]:400f;
            actor.transform.localScale=Vector3.one*(actorHeight*100f/Mathf.Max(1,height)*settings.characterScale);
        }
        IEnumerator Stage4Pose(int first,int count,string line=null,StagePortrait portrait=StagePortrait.None)
        {
            if(!Current || skip)yield break;
            Say(line,portrait);
            for(int i=0;i<count && Current && !skip;i++)
            {
                SetStage4Frame(first+i);
                yield return Animate(PoseSeconds,null);
            }
            // 기존 3번 자동 대사 방식: 마지막 자세를 유지하며 한국어를 읽을 시간을 확보한다.
            if(!string.IsNullOrEmpty(line))yield return Animate(Mathf.Max(2.5f,line.Length/9f),null);
        }
        IEnumerator Stage4DiscoveryReaction()
        {
            if(!Current || skip)yield break;
            var art=Resources.Load<TutorialOpeningSettings>("TutorialOpeningSettings");
            SpriteRenderer notice=null;
            try {
                SetStage4Frame(2); // 눈이 커지는 자세만 사용하고 양팔을 들어 벌리는 다음 프레임은 제외한다.
                if(art!=null && art.orderExclamation!=null) {
                    notice=Visual("Stage4DiscoveryExclamation",actor.transform.position+
                        new Vector3(.45f,.86f,0)*actorHeight,actor.sortingOrder+1);
                    notice.sprite=art.orderExclamation;
                    notice.transform.localScale=Vector3.one*(actorHeight*.30f/notice.sprite.bounds.size.y);
                }
                yield return Animate(.7f,null);
            } finally { if(notice!=null)notice.gameObject.SetActive(false); }
        }
        IEnumerator PlayStage4()
        {
            Say(null);
            yield return Animate(.8f,t=>fade.color=new Color(0,0,0,1-t));
            yield return Stage4Pose(0,2);
            yield return Animate(.68f,null);
            yield return Stage4DiscoveryReaction();
            yield return Stage4Pose(1,1,"어? 햄버거 재료들이 왜 이러지...?",StagePortrait.IngredientsShock);
            yield return ShowStage4Ingredients();
            // 기본 자세에서 바로 턱을 괴는 동작으로 연결한다. 팔을 벌렸다 내리는 중간 자세는 생략한다.
            yield return Stage4Pose(5,3,"이게 어떻게 된 일이지...",StagePortrait.IngredientsThinking);
            // 시트 전환 직후 팔 교차가 튀는 첫 고민 프레임(8)은 제외한다.
            yield return Stage4Pose(9,3,"그 사람 짓이 분명해!",StagePortrait.IngredientsAngry);
            yield return Stage4Pose(12,2,"어디 한번 해보자는 거지?",StagePortrait.IngredientsAngry);
            yield return Stage4Pose(14,2,"마주치기만 해봐라...",StagePortrait.IngredientsAngry);
            Say(null);yield return Animate(.5f,null);
            if(Current && !skip && settings.orderSound!=null)audioSource.PlayOneShot(settings.orderSound);
            // 시트 18번에 알림 효과가 포함되어 있으므로 별도 느낌표/실제 주문 HUD를 만들지 않는다.
            yield return Stage4Pose(16,4,"앗, 주문!",StagePortrait.TutorialSurprised);
            yield return Stage4Pose(20,2,"이런 장난에 우리 가게가 망할 줄 알고??",StagePortrait.TutorialConfident);
            yield return Stage4Pose(22,2,"좋아, 제대로 보여주겠어!",StagePortrait.TutorialConfident);
            Say(null);yield return Animate(.7f,null);
        }
        IEnumerator ShowStage4Ingredients()
        {
            if(!Current || skip || settings.disturbedIngredients==null)yield break;
            Say(null);
            try {
                // 기존 회의실 이미지/페이드 레이어를 재사용하는 연출 전용 컷이다.
                yield return Animate(.2f,t=>fade.color=new Color(0,0,0,t));
                if(!Current || skip)yield break;
                meeting.sprite=settings.disturbedIngredients;
                meeting.preserveAspect=true;
                var fit=meeting.GetComponent<AspectRatioFitter>();
                fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio=meeting.sprite.rect.width/meeting.sprite.rect.height;
                meeting.gameObject.SetActive(true);
                yield return Animate(.2f,t=>fade.color=new Color(0,0,0,1-t));
                yield return Animate(1.5f,null);
                yield return Animate(.2f,t=>fade.color=new Color(0,0,0,t));
                meeting.gameObject.SetActive(false);
                yield return Animate(.2f,t=>fade.color=new Color(0,0,0,1-t));
            } finally {
                if(meeting!=null)meeting.gameObject.SetActive(false);
                if(fade!=null)fade.color=Color.clear;
            }
        }
        IEnumerator PullBackStage4Camera()
        {
            if(!Current || skip)yield break;
            // 팻말이 완전히 사라진 뒤 2초 동안 원래 게임플레이 구도로 복귀한다.
            // 완료 토큰은 이 코루틴 종료 후에만 해제하므로 줌아웃 중에도 시계/입력은 잠긴다.
            var from=view.transform.position;
            float fromSize=view.orthographicSize;
            yield return Animate(2f,t=> {
                float ease=Mathf.SmoothStep(0,1,t);
                view.transform.position=Vector3.Lerp(from,cameraPosition,ease);
                view.orthographicSize=Mathf.Lerp(fromSize,cameraSize,ease);
            });
            if(!Current || skip)yield break;
            var original=player.color;
            player.enabled=playerEnabled;
            try {
                yield return Animate(settings.actorBlendSeconds,t=> {
                    actor.color=new Color(1,1,1,1-t);
                    player.color=new Color(original.r,original.g,original.b,original.a*t);
                });
            } finally { if(player!=null)player.color=original; }
            RestoreActor();
        }
        IEnumerator ShowStageBanner()
        {
            if(!Current || skip || settings.stageBanner==null)yield break;
            Say(null);
            // 1·2번과 동일한 상단 중앙 앵커/피벗, 크기, 여백, 유지/페이드를 사용한다.
            var previous=Resources.Load<Stage2OpeningSettings>("Stage2OpeningSettings");
            var banner=Rect("Stage"+GameplayLoadingBridge.CurrentChapterNumber+"Banner",fade.transform.parent,new Vector2(.5f,1),
                previous!=null?previous.bannerPosition:new Vector2(0,-56),
                previous!=null?previous.bannerSize:new Vector2(760,190)).gameObject.AddComponent<Image>();
            banner.rectTransform.pivot=new Vector2(.5f,1);
            banner.sprite=settings.stageBanner;banner.preserveAspect=true;banner.raycastTarget=false;
            System.Action<float> fadeBanner=t=>banner.color=new Color(1,1,1,1-t);
            if(!string.IsNullOrEmpty(settings.stageTitle))
            {
                var opacity=banner.gameObject.AddComponent<CanvasGroup>();
                opacity.interactable=false;opacity.blocksRaycasts=false;
                string number = "STAGE " + GameplayLoadingBridge.CurrentChapterNumber;
                var labelSize = new Vector2(460, 60);
                BannerLabel(banner.rectTransform, "StageBannerNumber", number, 18, 30,
                    labelSize, new Color(.69f,.13f,.07f));
                BannerLabel(banner.rectTransform, "StageBannerTitle", settings.stageTitle, -12, 36,
                    labelSize, CookAndRun.Delivery.DeliveryReadableStyle.Ink);
                fadeBanner=t=>opacity.alpha=1-t;
            }
            yield return Animate(previous!=null?previous.bannerHoldSeconds:3f,null);
            yield return Animate(previous!=null?previous.bannerFadeSeconds:1f,fadeBanner);
            banner.gameObject.SetActive(false);
        }


        static void BannerLabel(RectTransform parent, string name, string words, float y, int size,
            Vector2 labelSize, Color color, Font font = null)
        {
            var text = Rect(name, parent, Vector2.one * .5f, new Vector2(0, y), labelSize)
                .gameObject.AddComponent<Text>();
            CookAndRun.Delivery.DeliveryReadableStyle.TextStyle(text, size);
            if (font != null) text.font = font;
            text.text = words;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
        }
    }
}
