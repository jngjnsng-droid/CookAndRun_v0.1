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
    public sealed partial class Stage3Ending : MonoBehaviour
    {
        [SerializeField] Stage3EndingSettings settings;
        static Stage3Ending instance;
        int token;
        bool running, skip, captured;
        GameObject canvasRoot, actorRoot;
        Image fade;
        CutsceneSkipRing skipRing;
        StageCutsceneDialogue dialogue;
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
        AudioSource music; float musicVolume;
        readonly Dictionary<Canvas,bool> hiddenCanvases = new Dictionary<Canvas,bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance != null)return;
            instance = new GameObject("Stage3Ending").AddComponent<Stage3Ending>();
            DontDestroyOnLoad(instance.gameObject);
        }
        void Update()
        {
            if(!running && GameplayLoadingBridge.IsStage3EndingPending)
            {
                running = true; token = GameplayLoadingBridge.Stage3EndingToken; skip = false;
                settings = settings != null ? settings : Resources.Load<Stage3EndingSettings>("Stage3EndingSettings");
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
            if (thiefAudio != null) thiefAudio.Stop();
        }
        bool Current => GameplayLoadingBridge.IsStage3EndingPending && GameplayLoadingBridge.Stage3EndingToken == token;
        IEnumerator Play()
        {
            try
            {
                if(settings==null){settings=ScriptableObject.CreateInstance<Stage3EndingSettings>();ownsSettings=true;}
                BuildUI();
                yield return Animate(settings.fadeSeconds, t => { SetFade(t); CookAndRun.Presentation.SceneTransition.CoverMusic(t); });SetFade(1);
                if(!Current || !GameplayLoadingBridge.ReturnToStage3EndingKitchen(token))yield break;
                while(Current && (GameplayLoadingBridge.IsSceneLoading || GameplayLoadingBridge.IsTransitionActive))yield return null;
                if(!Current || skip)yield break;
                yield return null;
                if (!Current || skip) yield break;
                if(settings.characterFrames==null || settings.characterFrames.Length!=12 || Array.Exists(settings.characterFrames,f=>f==null) || !Capture())
                { Debug.LogWarning("Stage3Ending: 캐릭터 참조 누락. 주방 복귀 후 기존 성공 결과로 연결합니다.");yield break; }
                yield return Animate(settings.fadeSeconds,t=>SetFade(1-t));
                if (!Current || skip) yield break;
                SetFade(0);
                CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();
                Vector3 closePosition=cameraPosition;
                closePosition.x=actor.transform.position.x;
                // 기존 주방의 수직 구도를 유지해 확대 시 맵 아래 빈 공간이 드러나지 않게 한다.
                float closeSize=cameraSize*settings.zoomRatio;
                for(int beat=0;beat<settings.beats.Length && !skip && Current;beat++)
                {
                    var cue=settings.beats[beat];
                    if(beat==1)
                    {
                        actor.sprite=settings.characterFrames[2];
                        yield return Animate(settings.zoomSeconds,t=>{
                            float ease=Mathf.SmoothStep(0,1,t);
                            view.transform.position=Vector3.Lerp(cameraPosition,closePosition,ease);
                            view.orthographicSize=Mathf.Lerp(cameraSize,closeSize,ease);
                        });
                    }
                    for(int frame=Mathf.Clamp(cue.firstFrame,1,12)-1;frame<Mathf.Clamp(cue.lastFrame,1,12);frame++)
                        yield return Pose(frame);
                    if(skip || !Current)break;
                    string line=(cue.line??"").Replace("{competitor}",settings.competitorName);
                    Say(line, ChefPortraits[Mathf.Min(beat,ChefPortraits.Length-1)]);
                    // 기존 엔딩처럼 전체 문장을 즉시 표시. 긴 문장은 글자 수 기반 최소 읽기 시간을 보장한다.
                    yield return Animate(Mathf.Max(cue.readSeconds,line.Length/Mathf.Max(1,settings.charactersPerSecond)),null);
                    Say(null);
                    yield return Animate(cue.afterSeconds,null);
                }
                if(!skip && Current)yield return PlayThiefEnding();
                SetFade(1);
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
        static readonly StagePortrait[] ChefPortraits =
        {
            StagePortrait.TiredRelief, StagePortrait.Recalling, StagePortrait.Recalling,
            StagePortrait.Suspicious, StagePortrait.Suspicious, StagePortrait.Worried
        };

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
        bool Capture()
        {
            movement=FindFirstObjectByType<PlayerMovement>(); view=Camera.main;
            player=movement!=null?movement.GetComponent<SpriteRenderer>():null;
            if(player==null || player.sprite==null || view==null)
            { Debug.LogError("Stage3Ending: 주방 플레이어/카메라 누락. 결과로 연결합니다."); return false; }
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
            thiefHeight=height*settings.thiefHeightRatio;
            Vector3 foot=player.transform.TransformPoint(new Vector3(
                player.sprite.bounds.min.x+player.sprite.bounds.size.x*(known?150f/295f:.5f),
                player.sprite.bounds.min.y+player.sprite.bounds.size.y*(known?32f/295f:0),0));
            kitchenFoot=foot;
            actorRoot=new GameObject("Stage3EndingChef"); actorRoot.transform.SetParent(transform,false);
            actorRoot.transform.position=foot+(Vector3)settings.actorOffset;
            actorRoot.transform.localScale=Vector3.one*height*100/Mathf.Max(1,settings.referenceHeightPixels)*settings.characterScale;
            actor=actorRoot.AddComponent<SpriteRenderer>(); actor.sprite=settings.characterFrames[0];
            // KitchenOpening의 기존 입구는 플레이어 왼쪽이다. 원본의 오른쪽 시선을 수평 반전한다.
            actor.flipX=settings.faceLeft;actor.sortingLayerID=player.sortingLayerID; actor.sortingOrder=player.sortingOrder;
            player.enabled=false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if(canvas.gameObject.scene==movement.gameObject.scene)
                { hiddenCanvases[canvas]=canvas.enabled; canvas.enabled=false; }
            var bgm=GameObject.Find("BGMPlayer");music=bgm!=null?bgm.GetComponent<AudioSource>():null;
            if(music!=null)musicVolume=music.volume;
            return true;
        }
        void BuildUI()
        {
            canvasRoot=new GameObject("Stage3EndingCanvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform,false);
            var scaler=canvasRoot.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var canvas=canvasRoot.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
            dialogue = new StageCutsceneDialogue(canvasRoot.transform, "Stage3EndingSpeech", "Stage3EndingDialogue");
            fade=Image("Stage3EndingFade",canvasRoot.transform);SetFade(0);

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
            RestoreThiefScene();
            if(captured)
            {
                if(player!=null)player.enabled=playerEnabled;
                if(animator!=null)animator.enabled=animatorEnabled;
                if(movement!=null)movement.enabled=movementEnabled;
                if(body!=null)body.simulated=bodySimulated;
                if(view!=null){view.transform.position=cameraPosition;view.orthographicSize=cameraSize;}
                if(brain!=null)brain.enabled=brainEnabled;
            }
            if(music!=null)music.volume=musicVolume;
            music=null;
            captured=false;
            foreach(var pair in hiddenCanvases)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            hiddenCanvases.Clear();
            if(actorRoot!=null){actorRoot.SetActive(false);Destroy(actorRoot);}
            if(canvasRoot!=null){canvasRoot.SetActive(false);Destroy(canvasRoot);}
            if(Current)GameplayLoadingBridge.CompleteStage3Ending(token);
            if(ownsSettings){Destroy(settings);settings=null;ownsSettings=false;}
            running=false;
        }
        void OnDisable() { StopAllCoroutines(); Finish(); if (!GameplayLoadingBridge.IsReturningFromEnding) CookAndRun.Presentation.SceneTransition.RevealCoveredMusic(); }
    }
}
