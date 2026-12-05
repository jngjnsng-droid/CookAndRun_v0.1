using System.Collections;
using UnityEngine;

namespace CookAndRun.Opening
{
    public sealed partial class Stage5Ending
    {
        IEnumerator Story()
        {
            if(!Active)yield break;
            Phase="Announcement";
            yield return Line(host,settings.opening.host,0,StagePortrait.HostIntroduction);
            yield return Line(host,settings.opening.host,1,StagePortrait.HostSuspense);
            yield return Wait(settings.suspenseSeconds);
            if(!Active)yield break;
            chef.sprite=settings.chef[1];rival.sprite=settings.rival[1];
            yield return Line(host,settings.opening.host,2,StagePortrait.HostAnnouncement);
            if(!Active)yield break;
            chef.sprite=settings.chef[2];rival.sprite=settings.rival[2];
            yield return Wait(settings.joySeconds);

            if(!Active)yield break;
            Phase="Refusal";Focus(false);
            yield return Line(chef,settings.chef,3,StagePortrait.ContestFirm);
            yield return Line(chef,settings.chef,4,StagePortrait.ContestFirm);
            yield return Wait(settings.poseSeconds);
            yield return Line(rival,settings.rival,5,StagePortrait.ContestBossAngry);
            yield return Line(rival,settings.rival,6,StagePortrait.ContestBossAngry);
            if(!Active)yield break;
            yield return Wait(settings.poseSeconds,t=>Music(Mathf.Lerp(1,.2f,t)));
            chef.sprite=settings.chef[4];yield return Wait(settings.silenceSeconds);
            yield return Line(chef,settings.chef,7,StagePortrait.ContestResolved);
            yield return Line(chef,settings.chef,8,StagePortrait.ContestResolved);

            if(!Active)yield break;
            Phase="Evidence";
            yield return Fade(0,1,settings.fadeSeconds);
            if(!Active)yield break;
            ShowCard(settings.evidence);yield return Fade(1,0,settings.fadeSeconds);
            // 휴대폰이 완전히 켜진 뒤 2초 읽고, 같은 화면에서 바로 전송한다.
            yield return Wait(settings.evidenceSeconds);
            if(!Active)yield break;
            Phase="Send";chef.sprite=settings.chef[7];Canvas.ForceUpdateCanvases();
            // 원본 PNG 속 버튼만 짧게 강조한다. 클릭/네트워크 전송/외부 서비스는 호출하지 않는다.
            var area=card.rectTransform.rect;
            float height=Mathf.Min(area.height,area.width/settings.evidence.rect.width*settings.evidence.rect.height);
            float width=height*settings.evidence.rect.width/settings.evidence.rect.height;
            var button=sendHighlight.rectTransform;button.anchorMin=button.anchorMax=Vector2.one*.5f;
            button.sizeDelta=new Vector2(width*.58f,height*.075f);button.anchoredPosition=new Vector2(0,-height*.375f);
            sendHighlight.gameObject.SetActive(true);
            yield return Wait(settings.sendSeconds,t=>sendHighlight.color=new Color(1,1,.7f,Mathf.Sin(t*Mathf.PI)*.45f));
            if(!Active)yield break;
            yield return Fade(0,1,settings.fadeSeconds);
            if(!Active)yield break;
            Phase="RivalReaction";HideCard();rival.sprite=settings.rival[5];
            yield return Fade(1,0,settings.fadeSeconds);
            yield return Wait(settings.poseSeconds);
            yield return Line(rival,settings.rival,9,StagePortrait.ContestBossSpeechless);
            if(!Active)yield break;
            rival.sprite=settings.rival[7];yield return Wait(1);
            yield return Fade(0,1,settings.fadeSeconds);

            if(!Active)yield break;
            Phase="FirstNews";ShowCard(settings.firstNews);
            yield return Fade(1,0,settings.fadeSeconds);yield return Wait(settings.newsSeconds);yield return Fade(0,1,settings.fadeSeconds);
            if(!Active)yield break;
            Phase="DaysLater";ShowCard(null);card.enabled=false;caption.text="며칠 뒤…";caption.gameObject.SetActive(true);
            yield return Fade(1,0,settings.fadeSeconds);yield return Wait(settings.daysLaterSeconds);yield return Fade(0,1,settings.fadeSeconds);
            if(!Active)yield break;
            Phase="ClosureNews";caption.gameObject.SetActive(false);card.enabled=true;ShowCard(settings.closureNews);
            yield return Fade(1,0,settings.fadeSeconds);yield return Wait(settings.newsSeconds);yield return Fade(0,1,settings.fadeSeconds);
            if(!Active)yield break;
            Phase="ClosedStore";ShowCard(settings.closedStore);
            yield return Fade(1,0,settings.fadeSeconds);yield return Wait(settings.exteriorSeconds);yield return Fade(0,1,settings.fadeSeconds);

            if(!Active)yield break;
            Phase="Home";ShowHome();Music(.5f);
            yield return Fade(1,0,settings.fadeSeconds);yield return Wait(settings.poseSeconds);
            yield return Line(chef,settings.homeChef,10,StagePortrait.EpilogueRelieved);
            if(!Active)yield break;
            chef.sprite=settings.homeChef[2];yield return Wait(settings.poseSeconds);
            if(!Active)yield break;
            chef.sprite=settings.homeChef[3];yield return Wait(settings.poseSeconds);
            yield return Line(chef,settings.homeChef,11,StagePortrait.EpilogueRelieved);
            yield return Line(chef,settings.homeChef,12,StagePortrait.EpilogueProud);
            yield return Wait(settings.quietSeconds);
            if(!Active)yield break;
            Phase="OrderNotice";chef.sprite=settings.homeChef[6];OrderNotificationCount++;
            if(settings.orderSound!=null)sound.PlayOneShot(settings.orderSound);
            yield return Wait(settings.poseSeconds);
            if(!Active)yield break;
            Phase="FinalSmile";chef.sprite=settings.homeChef[7];dialogue.Show(FinalLine,StagePortrait.EpiloguePeaceful);
            // 기존 대사 UI처럼 즉시 완성 표시한다. 마지막 글자가 보인 뒤 최소 2초 미소를 유지한다.
            yield return Wait(Mathf.Max(2,settings.finalHoldSeconds));
            if(!Active)yield break;
            Phase="FinalFade";
            yield return Wait(settings.finalFadeSeconds,t=>{SetFade(Mathf.SmoothStep(0,1,t));Music(.5f*(1-t));});
        }
    }
}
