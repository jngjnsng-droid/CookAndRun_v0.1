using System;
using System.Collections;
using System.Collections.Generic;
using CookAndRun.Presentation;
using CookAndRun.Progression;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Opening
{
    /// <summary>프론트 엔딩: A의 예약을 관찰해 기존 주방에서 연출하고 A에 완료만 요청한다.
    /// 씬에 수동 부착하지 않는다. 보상/클리어 기록을 직접 변경하지 않는다.</summary>
    public sealed class Stage2Ending : MonoBehaviour
    {
        [SerializeField] Stage2EndingSettings settings;
        static Stage2Ending instance;
        int token;
        bool running, skip, captured;
        GameObject canvasRoot, actorRoot;
        Image fade, phone, backdrop;
        CutsceneSkipRing skipRing;
        StageCutsceneDialogue dialogue;
        RectTransform viewport;
        readonly Image[] cards=new Image[3];
        float reviewScroll; int visibleCards;
        bool ownsSettings;
        Camera view;
        CinemachineBrain brain;
        PlayerMovement movement;
        SpriteRenderer player, actor;
        Animator animator;
        Rigidbody2D body;
        bool brainEnabled, movementEnabled, playerEnabled, animatorEnabled, bodySimulated;
        Vector3 cameraPosition;
        float cameraSize;
        AudioSource sound;
        readonly Dictionary<Canvas,bool> hiddenCanvases = new Dictionary<Canvas,bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance != null)return;
            instance = new GameObject("Stage2Ending").AddComponent<Stage2Ending>();
            DontDestroyOnLoad(instance.gameObject);
        }
        void Update()
        {
            if(!running && GameplayLoadingBridge.CanPlayStage2Ending)
            {
                running = true; token = GameplayLoadingBridge.Stage2EndingToken; skip = false;
                settings = settings != null ? settings : Resources.Load<Stage2EndingSettings>("Stage2EndingSettings");
                StartCoroutine(Play());
            }
            if (skipRing != null && skipRing.PollWhile(running && Current && !skip && settings.allowSpaceSkip && !GameplayLoadingBridge.IsTransitionActive)) Skip();
        }
        /// <summary>프론트 스킵 입력 담당: 재생 중 호출. 인자/반환 없음, 중복은 무해하다.
        /// 주방 로딩은 마친 뒤 A 완료를 한 번 요청한다. 재화/시간을 직접 변경하지 않는다.</summary>
        public void Skip()
        {
            if (!running || skip) return;
            skip = true;
            SetFade(1);
            if (skipRing != null) skipRing.SetVisible(false);
            if (sound != null) sound.Stop();
        }
        bool Current => GameplayLoadingBridge.IsStage2EndingPending && GameplayLoadingBridge.Stage2EndingToken == token;
        IEnumerator Play()
        {
            try
            {
                if(settings==null){settings=ScriptableObject.CreateInstance<Stage2EndingSettings>();ownsSettings=true;}
                BuildUI();
                yield return Animate(settings.fadeSeconds, t => { SetFade(t); CookAndRun.Presentation.SceneTransition.CoverMusic(t); });SetFade(1);
                if(!Current || !GameplayLoadingBridge.ReturnToStage2EndingKitchen(token))yield break;
                while(Current && (GameplayLoadingBridge.IsSceneLoading || GameplayLoadingBridge.IsTransitionActive))yield return null;
                if(!Current || skip)yield break;
                yield return null;
                if (!Current || skip) yield break;
                if(settings.characterFrames==null || settings.characterFrames.Length!=12 || Array.Exists(settings.characterFrames,f=>f==null) || !Capture())
                { Debug.LogWarning("Stage2Ending: 캐릭터 참조 누락. 주방 복귀 후 기존 성공 결과로 연결합니다.");yield break; }
                yield return Animate(settings.fadeSeconds,t=>SetFade(1-t));
                if (!Current || skip) yield break;
                SetFade(0);
                CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();
                yield return Pose(0);yield return Pose(1);
                Bounds bounds=settings.characterFrames[0].bounds;
                foreach(var frame in settings.characterFrames)bounds.Encapsulate(frame.bounds);
                float scale=actor.transform.localScale.x;
                var target=actor.transform.position+bounds.center*scale;target.z=cameraPosition.z;
                float size=Mathf.Max(bounds.extents.y,bounds.extents.x/Mathf.Max(.1f,view.aspect))*scale*settings.cameraPadding/.68f;
                target.y+=size*.24f;
                actor.sprite=settings.characterFrames[2];
                yield return Animate(settings.zoomSeconds,t=>{
                    float ease=Mathf.SmoothStep(0,1,t);view.transform.position=Vector3.Lerp(cameraPosition,target,ease);
                    view.orthographicSize=Mathf.Lerp(cameraSize,size,ease);
                });
                yield return Animate(FrameSeconds(2),null);
                yield return Pose(3);Say(settings.checkLine, StagePortrait.ReadingReviews);yield return Animate(settings.checkDialogueSeconds,null);Say(null);
                actor.sprite=settings.characterFrames[4];PlaySound(settings.surpriseSound,settings.surpriseVolume);
                yield return Animate(FrameSeconds(4),null);
                yield return Pose(5);Say(settings.surpriseLine, StagePortrait.ReviewSurprise);yield return Animate(settings.surpriseDialogueSeconds,null);Say(null);
                if(!skip && Current && settings.phoneScreen!=null)
                {
                    yield return Animate(settings.phoneFadeSeconds,t=>SetFade(t));
                    backdrop.gameObject.SetActive(true);phone.transform.parent.gameObject.SetActive(true);
                    yield return Animate(settings.phoneFadeSeconds,t=>SetFade(1-t));
                    yield return Animate(settings.phoneHeaderSeconds,null);
                    for(int i=0;i<3 && !skip && Current;i++)
                    {
                        if(cards[i].sprite==null)continue;
                        int index=i;visibleCards=i+1;cards[i].gameObject.SetActive(true);
                        PlaySound(settings.cardSound,settings.cardVolume);
                        float from=reviewScroll;
                        yield return Animate(settings.cardEnterSeconds,t=>{
                            float ease=Mathf.SmoothStep(0,1,t);reviewScroll=Mathf.Lerp(from,index,ease);
                            cards[index].color=new Color(1,1,1,ease);LayoutCards(index,1-ease);
                        });
                        yield return Animate(settings.cardReadSeconds,null);
                    }
                    float start=reviewScroll;
                    yield return Animate(settings.listFinalMoveSeconds,t=>{reviewScroll=start+settings.listFinalScroll*Mathf.SmoothStep(0,1,t);LayoutCards();});
                    yield return Animate(settings.listFinalHoldSeconds,null);
                    yield return Animate(settings.phoneFadeSeconds,t=>SetFade(t));
                    phone.transform.parent.gameObject.SetActive(false);backdrop.gameObject.SetActive(false);
                    yield return Animate(settings.phoneFadeSeconds,t=>SetFade(1-t));
                }
                yield return Pose(6);yield return Pose(7);yield return Pose(8);yield return Pose(9);
                Say(settings.resolveLine, StagePortrait.ReviewProud);yield return Animate(settings.resolveDialogueSeconds,null);
                Say(settings.cheerLine, StagePortrait.Cheer);
                Vector3 foot=actor.transform.position;
                for(int beat=0;beat<2 && !skip && Current;beat++)
                {
                    actor.sprite=settings.characterFrames[10+beat];
                    yield return Animate(FrameSeconds(10+beat),t=>actor.transform.position=foot+Vector3.up*(Mathf.Sin(t*Mathf.PI)*settings.cheerLift));
                }
                actor.transform.position=foot;
                yield return Animate(settings.finalHoldSeconds,null);Say(null);
                yield return Animate(settings.finalFadeSeconds,t=>{float cover=Mathf.SmoothStep(0,1,t);SetFade(cover);CookAndRun.Presentation.SceneTransition.CoverMusic(cover);});SetFade(1);
            }
            finally
            {
                if (skipRing != null) skipRing.SetVisible(false);
                skipRing = null;
                if (running && isActiveAndEnabled && Current)
                    StartCoroutine(SceneTransition.RevealResult(Finish));
                else Finish();
            }
        }
        float FrameSeconds(int i)=>settings.frameSeconds!=null && i<settings.frameSeconds.Length?Mathf.Max(0,settings.frameSeconds[i]):.3f;
        IEnumerator Pose(int i){if(!skip && Current)actor.sprite=settings.characterFrames[i];yield return Animate(FrameSeconds(i),null);}
        IEnumerator Animate(float seconds,Action<float> update)
        {
            if (skip || !Current) yield break;
            float elapsed=0;update?.Invoke(0);
            while(Current && !skip && elapsed<Mathf.Max(0,seconds))
            {elapsed+=Time.unscaledDeltaTime;update?.Invoke(Mathf.Clamp01(elapsed/Mathf.Max(.001f,seconds)));yield return null;}
            if (!skip && Current) update?.Invoke(1);
        }
        void Say(string line, StagePortrait portrait = StagePortrait.None, string speaker = "버거 셰프")
            => dialogue.Show(line, portrait, speaker);
        void PlaySound(AudioClip clip,float volume){if(!skip && Current && clip!=null)sound.PlayOneShot(clip,volume);}
        void LayoutCards(int entering=-1,float rise=0)
        {
            for(int i=0;i<visibleCards;i++)
            {
                float y=settings.cardCenterY+(reviewScroll-i)*settings.cardStep-(i==entering?rise*settings.cardRise:0);
                cards[i].rectTransform.anchorMin=new Vector2(.02f,y);
                cards[i].rectTransform.anchorMax=new Vector2(.98f,y);
            }
        }
        bool Capture()
        {
            movement=FindFirstObjectByType<PlayerMovement>(); view=Camera.main;
            player=movement!=null?movement.GetComponent<SpriteRenderer>():null;
            if(player==null || player.sprite==null || view==null)
            { Debug.LogError("Stage2Ending: 주방 플레이어/카메라 누락. 결과로 연결합니다."); return false; }
            cameraPosition=view.transform.position; cameraSize=view.orthographicSize;
            brain=view.GetComponent<CinemachineBrain>(); brainEnabled=brain!=null && brain.enabled;
            movementEnabled=movement.enabled; playerEnabled=player.enabled;
            animator=player.GetComponent<Animator>(); animatorEnabled=animator!=null && animator.enabled;
            body=player.GetComponent<Rigidbody2D>(); bodySimulated=body!=null && body.simulated;
            captured=true;
            if(brain!=null)brain.enabled=false;
            movement.enabled=false;
            if(animator!=null)animator.enabled=false;
            if(body!=null)body.simulated=false;
            bool known=player.sprite.texture.name=="Player_Sprite_0";
            float height=player.bounds.size.y*(known?245f/295f:1);
            Vector3 foot=player.transform.TransformPoint(new Vector3(
                player.sprite.bounds.min.x+player.sprite.bounds.size.x*(known?150f/295f:.5f),
                player.sprite.bounds.min.y+player.sprite.bounds.size.y*(known?32f/295f:0),0));
            actorRoot=new GameObject("Stage2EndingChef"); actorRoot.transform.SetParent(transform,false);
            actorRoot.transform.position=foot+(Vector3)settings.actorOffset;
            actorRoot.transform.localScale=Vector3.one*height*100/Mathf.Max(1,settings.referenceHeightPixels)*settings.characterScale;
            actor=actorRoot.AddComponent<SpriteRenderer>(); actor.sprite=settings.characterFrames[0];
            actor.flipX=player.flipX;actor.sortingLayerID=player.sortingLayerID; actor.sortingOrder=player.sortingOrder;
            player.enabled=false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if(canvas.gameObject.scene==movement.gameObject.scene)
                { hiddenCanvases[canvas]=canvas.enabled; canvas.enabled=false; }
            return true;
        }
        void BuildUI()
        {
            canvasRoot=new GameObject("Stage2EndingCanvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform,false);
            var scaler=canvasRoot.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var canvas=canvasRoot.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
            backdrop=Image("ReviewBackdrop",canvasRoot.transform);backdrop.color=settings.phoneBackdrop;backdrop.gameObject.SetActive(false);
            var area=new GameObject("PhoneFitArea",typeof(RectTransform)).GetComponent<RectTransform>();area.SetParent(canvasRoot.transform,false);
            float margin=(1-Mathf.Clamp(settings.phoneScreenFraction,.3f,.98f))*.5f;
            area.anchorMin=Vector2.one*margin;area.anchorMax=Vector2.one*(1-margin);area.offsetMin=area.offsetMax=Vector2.zero;
            phone=Image("Stage2ReviewPhone",area);phone.sprite=settings.phoneScreen;phone.preserveAspect=true;
            var fit=phone.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=settings.phoneScreen!=null?settings.phoneScreen.rect.width/settings.phoneScreen.rect.height:2f/3;
            viewport=new GameObject("ReviewViewport",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();viewport.SetParent(phone.transform,false);
            viewport.anchorMin=settings.reviewViewportMin;viewport.anchorMax=settings.reviewViewportMax;viewport.offsetMin=viewport.offsetMax=Vector2.zero;
            visibleCards=0;reviewScroll=0;
            for(int i=0;i<3;i++)
            {
                cards[i]=Image("ReviewCard"+(i+1),viewport);
                cards[i].sprite=settings.reviewCards!=null && i<settings.reviewCards.Length?settings.reviewCards[i]:null;
                cards[i].preserveAspect=true;cards[i].raycastTarget=false;
                cards[i].rectTransform.pivot=Vector2.one*.5f;
                cards[i].rectTransform.anchorMin=new Vector2(.02f,settings.cardCenterY);cards[i].rectTransform.anchorMax=new Vector2(.98f,settings.cardCenterY);
                var aspect=cards[i].gameObject.AddComponent<AspectRatioFitter>();aspect.aspectMode=AspectRatioFitter.AspectMode.WidthControlsHeight;
                aspect.aspectRatio=cards[i].sprite!=null?cards[i].sprite.rect.width/cards[i].sprite.rect.height:2.7f;
                cards[i].gameObject.SetActive(false);
            }
            area.gameObject.SetActive(false);
            dialogue = new StageCutsceneDialogue(canvasRoot.transform, "Stage2EndingSpeech", "Stage2EndingDialogue");
            fade=Image("Stage2EndingFade",canvasRoot.transform);SetFade(0);
            sound=canvasRoot.AddComponent<AudioSource>(); CookAndRun.Audio.SettingsAudioRouting.Register(sound);sound.playOnAwake=false;sound.spatialBlend=0;sound.mute=Application.isBatchMode;
            skipRing = CutsceneSkipRing.Create((RectTransform)canvasRoot.transform, CookAndRun.Delivery.DeliveryReadableStyle.GameFont);
        }
        static Image Image(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var image=go.GetComponent<Image>(); image.rectTransform.anchorMin=Vector2.zero;
            image.rectTransform.anchorMax=Vector2.one; image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;
            return image;
        }
        void SetFade(float alpha) { if(fade!=null)fade.color=new Color(0,0,0,alpha); }
        void Finish()
        {
            if(!running)return;
            if(captured)
            {
                if(player!=null)player.enabled=playerEnabled;
                if(animator!=null)animator.enabled=animatorEnabled;
                if(movement!=null)movement.enabled=movementEnabled;
                if(body!=null)body.simulated=bodySimulated;
                if(view!=null){view.transform.position=cameraPosition;view.orthographicSize=cameraSize;}
                if(brain!=null)brain.enabled=brainEnabled;
            }
            captured=false;
            foreach(var pair in hiddenCanvases)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            hiddenCanvases.Clear();
            if(actorRoot!=null)Destroy(actorRoot);
            if(canvasRoot!=null)Destroy(canvasRoot);
            if(Current)GameplayLoadingBridge.CompleteStage2Ending(token);
            if(ownsSettings){Destroy(settings);settings=null;ownsSettings=false;}
            running=false;
        }
        void OnDisable() { StopAllCoroutines(); Finish(); if (!GameplayLoadingBridge.IsReturningFromEnding) CookAndRun.Presentation.SceneTransition.RevealCoveredMusic(); }
    }
}
