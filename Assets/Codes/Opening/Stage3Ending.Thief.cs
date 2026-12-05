using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CookAndRun.Opening
{
    public sealed partial class Stage3Ending
    {
        GameObject thiefScene;
        SpriteRenderer thief,thiefBackdrop;
        AudioSource thiefAudio;
        Vector3 kitchenFoot;
        float thiefHeight;
        Bounds kitchenBounds;
        readonly Dictionary<SpriteRenderer,bool> hiddenSprites=new Dictionary<SpriteRenderer,bool>();

        bool HasThiefAssets => settings.alleyBackground!=null && settings.nightKitchenBackground!=null &&
            ValidFrames(settings.thiefPlanFrames,12) && ValidFrames(settings.thiefLaughFrames,4) &&
            ValidFrames(settings.thiefWalkFrames,6) && ValidFrames(settings.thiefLookFrames,3);
        static bool ValidFrames(Sprite[] frames,int count)=>frames!=null && frames.Length==count && !Array.Exists(frames,f=>f==null);

        IEnumerator PlayThiefEnding()
        {
            // 원래 결과 확정은 소유 Play의 finally에서만 실행한다. 이 시퀀스는 상태/보상을 변경하지 않는다.
            Say(null);
            yield return Animate(settings.thiefTransitionSeconds,t=>{
                SetFade(Mathf.SmoothStep(0,1,t));if(music!=null)music.volume=musicVolume*(1-t);
            });SetFade(1);
            if(skip || !Current)yield break;
            if(!HasThiefAssets)
            {Debug.LogWarning("Stage3Ending: 도둑 배경/프레임 누락. 암전 후 기존 완료 경로로 연결합니다.");yield break;}
            PrepareThiefScene();
            ShowAlley();
            yield return Animate(settings.thiefTransitionSeconds,t=>SetFade(1-Mathf.SmoothStep(0,1,t)));
            for(int beat=0;beat<settings.thiefBeats.Length;beat++)
            {
                var cue=settings.thiefBeats[beat];
                if(skip || !Current)yield break;
                for(int frame=Mathf.Clamp(cue.firstFrame,1,12)-1;frame<Mathf.Clamp(cue.lastFrame,1,12);frame++)
                {
                    SetThief(settings.thiefPlanFrames[frame],settings.planHeightPixels);
                    yield return Animate(settings.thiefPoseSeconds,null);
                }
                if(skip || !Current)yield break;
                string line=cue.line??"";
                Say(line, beat==0?StagePortrait.ThiefAnxious:beat==1?StagePortrait.ThiefWary:StagePortrait.ThiefSly, "도둑");
                // 기존 엔딩은 타이핑 없이 전체 문장을 즉시 표시한다. 같은 자동 진행/읽기 보장 규칙을 적용한다.
                yield return Animate(Mathf.Max(cue.readSeconds,line.Length/Mathf.Max(1,settings.charactersPerSecond)),null);
                Say(null);yield return Animate(cue.afterSeconds,null);
            }
            yield return Laugh(settings.alleyLaughSeconds);
            yield return Animate(settings.thiefTransitionSeconds,t=>SetFade(Mathf.SmoothStep(0,1,t)));SetFade(1);
            if(skip || !Current)yield break;
            ShowNightKitchen();
            yield return Animate(settings.thiefTransitionSeconds,t=>SetFade(1-Mathf.SmoothStep(0,1,t)));
            Vector3 from=thief.transform.position;
            float destination=view.ViewportToWorldPoint(new Vector3(settings.kitchenDestinationViewportX,.5f,-view.transform.position.z)).x;
            float distance=destination-from.x;
            float duration=Mathf.Abs(distance)/Mathf.Max(.01f,thiefHeight*settings.walkHeightsPerSecond);
            yield return Animate(duration,t=>{
                thief.transform.position=from+Vector3.right*(distance*t);
                int frame=Mathf.FloorToInt(Mathf.Abs(distance)*t/Mathf.Max(.01f,thiefHeight*settings.walkStrideHeights)*6)%6;
                SetThief(settings.thiefWalkFrames[frame],settings.walkHeightPixels);
            });
            for(int direction=0;direction<3 && !skip && Current;direction++)
            {
                SetThief(settings.thiefLookFrames[direction],settings.lookHeightPixels);
                yield return Animate(settings.lookSeconds,null);
            }
            yield return Laugh(settings.kitchenLaughSeconds);
            yield return Animate(settings.blackoutSeconds,t=>SetFade(Mathf.SmoothStep(0,1,t)));SetFade(1);
            if(skip || !Current)yield break;
            // 검은 화면을 확정한 다음에만 소리를 예약한다. 실제 행동/파손 이미지는 없다.
            yield return Animate(settings.blackSilenceSeconds,null);
            var cues=settings.noises??Array.Empty<Stage3EndingSettings.NoiseCue>();
            var played=new bool[cues.Length];
            yield return Animate(settings.commotionSeconds,t=>{
                if(skip || !Current)return;
                float now=t*settings.commotionSeconds;
                for(int i=0;i<cues.Length;i++)
                    if(!played[i] && cues[i]!=null && now>=cues[i].atSeconds)
                    {played[i]=true;if(cues[i].clip!=null)thiefAudio.PlayOneShot(cues[i].clip,cues[i].volume);}
            });
            thiefAudio.Stop();
            yield return Animate(settings.lastSilenceSeconds,null);
        }

        void PrepareThiefScene()
        {
            // 주방의 기존 렌더러/구도를 저장한다. 씬 에셋을 수정하거나 다른 조리 소품을 만들지 않는다.
            kitchenBounds=new Bounds(cameraPosition,new Vector3(cameraSize*2*view.aspect,cameraSize*2,0));
            foreach(var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if(renderer.gameObject.scene!=movement.gameObject.scene)continue;
                if(renderer.name=="Kitchen" && renderer.sprite!=null)kitchenBounds=renderer.bounds;
                hiddenSprites[renderer]=renderer.enabled;renderer.enabled=false;
            }
            actor.enabled=false;
            thiefScene=new GameObject("Stage3ThiefSequence");thiefScene.transform.SetParent(transform,false);
            thiefBackdrop=MakeThiefRenderer("Stage3ThiefBackdrop",-100);
            thief=MakeThiefRenderer("Stage3EndingThief",0);
            thiefAudio=thiefScene.AddComponent<AudioSource>(); CookAndRun.Audio.SettingsAudioRouting.Register(thiefAudio);thiefAudio.playOnAwake=false;
            thiefAudio.spatialBlend=0;thiefAudio.ignoreListenerPause=true;thiefAudio.mute=Application.isBatchMode;
        }
        SpriteRenderer MakeThiefRenderer(string name,int order)
        {
            var root=new GameObject(name);root.transform.SetParent(thiefScene.transform,false);
            var renderer=root.AddComponent<SpriteRenderer>();renderer.sortingLayerID=actor.sortingLayerID;
            renderer.sortingOrder=order;return renderer;
        }
        void SetThief(Sprite sprite,float referencePixels)
        {
            thief.sprite=sprite;thief.flipX=false;
            thief.transform.localScale=Vector3.one*(thiefHeight*100/Mathf.Max(1,referencePixels));
        }
        void ShowAlley()
        {
            view.transform.position=cameraPosition;
            view.orthographicSize=thiefHeight/(2*Mathf.Max(.1f,settings.alleyActorScreenHeight));
            thiefBackdrop.sprite=settings.alleyBackground;
            thiefBackdrop.transform.position=new Vector3(view.transform.position.x,view.transform.position.y,0);
            float scale=Mathf.Max(view.orthographicSize*2/thiefBackdrop.sprite.bounds.size.y,
                view.orthographicSize*2*view.aspect/thiefBackdrop.sprite.bounds.size.x);
            thiefBackdrop.transform.localScale=Vector3.one*scale;
            SetThief(settings.thiefPlanFrames[0],settings.planHeightPixels);
            Vector3 foot=view.ViewportToWorldPoint(new Vector3(.5f,settings.alleyFootViewportY,-view.transform.position.z));foot.z=kitchenFoot.z;
            thief.transform.position=foot;thief.color=Color.white;
        }
        void ShowNightKitchen()
        {
            // 기존 Kitchen 배경의 폭/중심을 그대로 쓴다. 원본의 약 3:1 비율을 균일 배율로 보존한다.
            thiefBackdrop.sprite=settings.nightKitchenBackground;
            float scale=kitchenBounds.size.x/thiefBackdrop.sprite.bounds.size.x;
            thiefBackdrop.transform.localScale=Vector3.one*scale;
            thiefBackdrop.transform.position=new Vector3(kitchenBounds.center.x,kitchenBounds.center.y,0);
            var bounds=thiefBackdrop.bounds;
            view.orthographicSize=Mathf.Min(cameraSize,bounds.extents.y,bounds.extents.x/Mathf.Max(.1f,view.aspect));
            float halfWidth=view.orthographicSize*view.aspect;
            view.transform.position=new Vector3(
                Mathf.Clamp(cameraPosition.x,bounds.min.x+halfWidth,bounds.max.x-halfWidth),
                Mathf.Clamp(cameraPosition.y,bounds.min.y+view.orthographicSize,bounds.max.y-view.orthographicSize),cameraPosition.z);
            SetThief(settings.thiefWalkFrames[0],settings.walkHeightPixels);
            float left=view.ViewportToWorldPoint(new Vector3(0,.5f,-view.transform.position.z)).x;
            thief.transform.position=new Vector3(left-thiefHeight,kitchenFoot.y,kitchenFoot.z);
            thief.color=settings.thiefNightTint;
        }
        IEnumerator Laugh(float seconds)
        {
            if(skip || !Current)yield break;
            Say(null);
            if(settings.laughSound!=null)thiefAudio.PlayOneShot(settings.laughSound,settings.laughVolume);
            yield return Animate(seconds,t=>SetThief(settings.thiefLaughFrames[
                Mathf.FloorToInt(t*seconds/Mathf.Max(.01f,settings.laughFrameSeconds))%4],settings.laughHeightPixels));
            thiefAudio.Stop();
        }
        void RestoreThiefScene()
        {
            if(thiefAudio!=null)thiefAudio.Stop();
            if(thiefScene!=null){thiefScene.SetActive(false);Destroy(thiefScene);}
            foreach(var item in hiddenSprites)if(item.Key!=null)item.Key.enabled=item.Value;
            hiddenSprites.Clear();thief=null;thiefBackdrop=null;thiefAudio=null;thiefScene=null;
        }
    }
}
