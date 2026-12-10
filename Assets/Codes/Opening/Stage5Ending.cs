using System;
using System.Collections;
using System.Collections.Generic;
using CookAndRun.Presentation;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Opening
{
    /// <summary>프론트 최종 엔딩. A의 성공 예약만 관찰하고 종료 시 완료 요청만 한다. 원본 씬/게임 캐릭터는 수정하지 않는다.</summary>
    public sealed partial class Stage5Ending : MonoBehaviour
    {
        // 31번은 에디터 프리뷰용 예약 레이어이므로 실제 Game View 연출에는 사용하지 않는다.
        const int PresentationLayer=30;
        static Stage5Ending instance;
        Stage5EndingSettings settings;
        int token=-1,sceneHandle;
        bool running,skip,finishing;
        GameObject world,ui,title;
        Camera view;
        SpriteRenderer backdrop,chef,rival,host;
        Image fade,card,cardShade,sendHighlight;
        Text caption;
        CutsceneSkipRing skipRing;
        StageCutsceneDialogue dialogue;
        Material spriteMaterial;
        AudioSource sound;
        Bounds backgroundBounds;
        readonly Dictionary<Canvas,bool> canvases=new Dictionary<Canvas,bool>();
        readonly Dictionary<Camera,bool> cameras=new Dictionary<Camera,bool>();
        readonly Dictionary<AudioSource,float> music=new Dictionary<AudioSource,float>();
        readonly List<AudioSource> pausedSounds=new List<AudioSource>();
        /// <summary>프론트/테스트 읽기: 현재 연출 단계. 구독 없이 새 화면에서 읽으며 게임 진행 변경에는 사용하지 않는다.</summary>
        public string Phase { get; private set; }="Idle";
        /// <summary>프론트/테스트 읽기: 마지막 대사는 이 문구로 고정한다. 이후에는 추가 대사를 출력하지 않는다.</summary>
        public const string FinalLine="좋아, 오늘도 시작해볼까?";
        /// <summary>검증 담당 읽기: 현재 재생에서 주문 알림을 울린 횟수. 실제 주문 생성/정산과 무관하다.</summary>
        public int OrderNotificationCount { get; private set; }
        bool Current => GameplayLoadingBridge.IsStage5EndingPending && GameplayLoadingBridge.Stage5EndingToken==token;
        bool Active => Current && !skip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic(){instance=null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance!=null)return;
            instance=new GameObject("Stage5Ending").AddComponent<Stage5Ending>();DontDestroyOnLoad(instance.gameObject);
        }
        void Update()
        {
            if(title!=null && (GameplayLoadingBridge.CurrentRunToken!=token || SceneManager.GetActiveScene().handle!=sceneHandle))
                ClearTitle();
            if(running && (SceneManager.GetActiveScene().handle!=sceneHandle || !Current))
            { StopAllCoroutines();Finish(Current);return; }
            if(!running && !CookAndRun.Delivery.StudioFirstPersonHandOff.ShowingHandoff && GameplayLoadingBridge.IsStage5EndingPending && !GameplayLoadingBridge.IsSceneLoading && !GameplayLoadingBridge.IsTransitionActive)
            {
                token=GameplayLoadingBridge.Stage5EndingToken;sceneHandle=SceneManager.GetActiveScene().handle;
                skip=false;running=true;OrderNotificationCount=0;ClearTitle();
                settings=Resources.Load<Stage5EndingSettings>("Stage5EndingSettings");StartCoroutine(Play());
            }
            if (skipRing != null && skipRing.PollWhile(running && Current && !skip && !finishing)) Skip();
        }
        /// <summary>프론트/테스트 담당: 재생 중 즉시 스킵을 요청할 때 호출. 인자/반환 없음, 재생 전·종료 후는 무시한다.
        /// 예약 동작을 중단하고 기존 결과 경로에 한 번만 완료를 요청한다. 시간/재화를 화면에서 변경하지 않는다.</summary>
        public void Skip()
        {
            if (!running || skip || finishing) return;
            skip = true;
            SetFade(1);
            if (skipRing != null) skipRing.SetVisible(false);
            if (sound != null) sound.Stop();
        }
        bool ValidAssets()=>settings!=null && settings.opening!=null && settings.opening.kitchen!=null &&
            Valid(settings.opening.host,8) && Valid(settings.chef,8) && Valid(settings.rival,8) &&
            Valid(settings.homeChef,8) && settings.homeKitchen!=null &&
            settings.evidence!=null && settings.firstNews!=null && settings.closureNews!=null && settings.closedStore!=null &&
            settings.lines!=null && settings.lines.Length==13 && !Array.Exists(settings.lines,l=>l==null);
        static bool Valid(Sprite[] frames,int count)=>frames!=null && frames.Length==count && !Array.Exists(frames,f=>f==null);
        IEnumerator Play()
        {
            try
            {
                if(!ValidAssets()) { Debug.LogError("Stage5Ending: 필수 엔딩 에셋 누락. 기존 결과로 복구합니다.",this);yield break; }
                Capture();Build();
                Phase="Entry";
                yield return Wait(settings.fadeSeconds,t=>
                {
                    float cover=Mathf.SmoothStep(0,1,t);
                    SetFade(cover);
                    CookAndRun.Presentation.SceneTransition.CoverMusic(cover);
                });
                if (Active)
                {
                    ShowDuel();
                    yield return Fade(1,0,settings.fadeSeconds);
                    if (Active)
                    {
                        CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();
                        yield return Story();
                    }
                }
                if(Current)
                {
                    finishing=true;SetFade(1);
                    yield return CookAndRun.Presentation.SceneTransition.RevealResult(()=>Finish(true));
                }
            }
            finally { if(running)Finish(Current); }
        }
        void Capture()
        {
            foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {canvases[c]=c.enabled;c.enabled=false;}
            foreach(var c in FindObjectsByType<Camera>(FindObjectsSortMode.None))cameras[c]=c.enabled;
            foreach(var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if(!source.isPlaying)continue;
                if(source.loop)music[source]=source.volume;
                else {source.Pause();pausedSounds.Add(source);}
            }
        }
        void Build()
        {
            world=new GameObject("Stage5EndingWorld");world.transform.SetParent(transform,false);
            var cameraObject=new GameObject("Stage5EndingCamera");cameraObject.transform.SetParent(world.transform,false);
            view=cameraObject.AddComponent<Camera>();view.enabled=false;view.orthographic=true;
            view.cullingMask=1<<PresentationLayer;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=Color.black;view.depth=100;
            view.transform.position=new Vector3(0,0,-10);view.orthographicSize=5;
            // 조명 없는 전용 레이어에서도 원본 색을 유지한다. URP의 기본 Lit 재질은 주방 조명에 의존한다.
            spriteMaterial=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            backdrop=Visual("Stage5EndingBackdrop",null,0);chef=Visual("Stage5EndingChef",settings.chef[0],2);
            rival=Visual("Stage5EndingRival",settings.rival[0],2);host=Visual("Stage5EndingHost",settings.opening.host[0],3);
            sound=world.AddComponent<AudioSource>(); CookAndRun.Audio.SettingsAudioRouting.Register(sound);sound.playOnAwake=false;sound.spatialBlend=0;sound.mute=Application.isBatchMode;
            ui=CanvasRoot("Stage5EndingCanvas");
            CutsceneOverlay.CreateImage("InputBlocker",ui.transform).color=Color.clear;
            dialogue = new StageCutsceneDialogue(ui.transform, "Stage5EndingSpeech", "Stage5EndingDialogue");
            cardShade=CutsceneOverlay.CreateImage("Stage5EndingCardShade",ui.transform);cardShade.color=Color.black;cardShade.gameObject.SetActive(false);
            card=CutsceneOverlay.CreateImage("Stage5EndingCard",cardShade.transform);card.preserveAspect=true;card.raycastTarget=false;
            card.rectTransform.anchorMin=new Vector2(.02f,.02f);card.rectTransform.anchorMax=new Vector2(.98f,.98f);
            sendHighlight=CutsceneOverlay.CreateImage("SendButtonHighlight",card.transform);sendHighlight.raycastTarget=false;
            sendHighlight.gameObject.SetActive(false);
            caption=Label("Stage5EndingCaption",ui.transform,36);caption.gameObject.SetActive(false);
            fade=CutsceneOverlay.CreateImage("Stage5EndingFade",ui.transform);SetFade(0);
            // Overlay와 카메라 기반 캡처 모두 같은 연출 레이어를 렌더한다.
            foreach(var child in ui.GetComponentsInChildren<Transform>(true))child.gameObject.layer=PresentationLayer;
            skipRing = CutsceneSkipRing.Create((RectTransform)ui.transform, CookAndRun.Delivery.DeliveryReadableStyle.GameFont);
        }
        static GameObject CanvasRoot(string name)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Canvas));
            var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=32760;
            var scaler=go.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            go.AddComponent<GraphicRaycaster>();return go;
        }
        static Text Label(string name,Transform parent,int size)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var text=go.GetComponent<Text>();text.font=CookAndRun.Delivery.DeliveryReadableStyle.GameFont;text.fontSize=size;
            text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;
            text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;
            text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;return text;
        }
        SpriteRenderer Visual(string name,Sprite sprite,int order)
        {
            var go=new GameObject(name);go.layer=PresentationLayer;go.transform.SetParent(world.transform,false);
            var renderer=go.AddComponent<SpriteRenderer>();renderer.sharedMaterial=spriteMaterial;renderer.sprite=sprite;renderer.sortingOrder=order;renderer.flipX=false;return renderer;
        }
        void SetBackground(Sprite sprite)
        {
            backdrop.sprite=sprite;backdrop.transform.localScale=Vector3.one*(10/sprite.bounds.size.y);backgroundBounds=backdrop.bounds;
        }
        Vector3 Point(Vector2 p)=>new Vector3(Mathf.Lerp(backgroundBounds.min.x,backgroundBounds.max.x,p.x),Mathf.Lerp(backgroundBounds.min.y,backgroundBounds.max.y,p.y),0);
        void ShowDuel()
        {
            foreach(var pair in cameras)if(pair.Key!=null)pair.Key.enabled=false;
            view.enabled=true;view.tag="MainCamera";
            SetBackground(settings.opening.kitchen);
            float height=10*settings.opening.characterHeight;
            chef.transform.localScale=Vector3.one*height;rival.transform.localScale=Vector3.one*(height*1.18f);host.transform.localScale=Vector3.one*height;
            chef.transform.position=Point(new Vector2(settings.opening.chefMeetX,settings.opening.floorY));
            rival.transform.position=Point(new Vector2(settings.opening.rivalMeetX,settings.opening.floorY));
            host.transform.position=(chef.transform.position+rival.transform.position)*.5f+Vector3.right*6;
            Focus(true);
        }
        void Focus(bool includeHost)
        {
            host.enabled=includeHost;
            Bounds actors=chef.bounds;actors.Encapsulate(rival.bounds);if(includeHost)actors.Encapsulate(host.bounds);
            float size=Mathf.Max(actors.size.y*.95f,actors.size.x/(Mathf.Max(.1f,view.aspect)*1.65f));
            view.orthographicSize=size;
            view.transform.position=new Vector3(actors.center.x,actors.center.y+actors.size.y*.24f,-10);
        }
        void ShowHome()
        {
            HideCard();SetBackground(settings.homeKitchen);rival.enabled=host.enabled=false;
            chef.enabled=true;chef.sprite=settings.homeChef[0];chef.transform.localScale=Vector3.one*(10*settings.homeHeight);
            chef.transform.position=Point(settings.homePosition);
            view.orthographicSize=Mathf.Max(chef.bounds.size.y*.95f,chef.bounds.size.x/view.aspect);
            view.transform.position=new Vector3(chef.transform.position.x,chef.bounds.center.y+chef.bounds.size.y*.25f,-10);
        }
        void ShowCard(Sprite sprite)
        {
            dialogue.Show(null);card.sprite=sprite;card.rectTransform.localScale=Vector3.one;cardShade.gameObject.SetActive(true);
        }
        void HideCard(){cardShade.gameObject.SetActive(false);caption.gameObject.SetActive(false);sendHighlight.gameObject.SetActive(false);}
        IEnumerator Wait(float seconds,Action<float> sample=null)
        {
            if(!Active)yield break;
            float elapsed=0;sample?.Invoke(0);
            while(Active && elapsed<Mathf.Max(0,seconds))
            {
                if(!GameplayLoadingBridge.IsSystemMenuOpen){elapsed+=Time.unscaledDeltaTime;sample?.Invoke(Mathf.Clamp01(elapsed/Mathf.Max(.001f,seconds)));}
                yield return null;
            }
            if(Active)sample?.Invoke(1);
        }
        IEnumerator Fade(float from,float to,float seconds)=>Wait(seconds,t=>SetFade(Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t))));
        void SetFade(float alpha){if(fade!=null)fade.color=new Color(0,0,0,alpha);}
        void Music(float fraction){foreach(var pair in music)if(pair.Key!=null)pair.Key.volume=pair.Value*fraction;}
        IEnumerator Line(SpriteRenderer actor,Sprite[] frames,int line,StagePortrait portrait)
        {
            if(!Active)yield break;
            var cue=settings.lines[line];actor.sprite=frames[Mathf.Clamp(cue.frame,1,frames.Length)-1];
            dialogue.Show(cue.text,portrait,actor==host?"사회자":actor==rival?"라이벌 대표":"버거 셰프");
            yield return Wait(Mathf.Max(cue.seconds,(cue.text??"").Length/Mathf.Max(1,settings.charactersPerSecond)));
            dialogue.Show(null);
        }
        void Finish(bool complete)
        {
            if(!running)return;
            running=false;finishing=true;
            bool accepted=complete && Current;
            Cleanup();
            if(accepted)accepted=GameplayLoadingBridge.CompleteStage5Ending(token);
            Phase=accepted?"Finished":"Cancelled";
            // Stage5_Start 미리보기에는 기존 HUD가 없다. 그 경우에만 검은 종료 화면을 제공한다.
            if(accepted && isActiveAndEnabled && SceneManager.GetActiveScene().handle==sceneHandle)
            {
                var hud=FindFirstObjectByType<CookAndRun.Delivery.Stage1HUD>();
                if(hud==null || hud.resultPanel==null)BuildTitle();
            }
            finishing=false;
        }
        void Cleanup()
        {
            foreach(var pair in cameras)if(pair.Key!=null)pair.Key.enabled=pair.Value;cameras.Clear();
            foreach(var pair in canvases)if(pair.Key!=null)pair.Key.enabled=pair.Value;canvases.Clear();
            Music(1);music.Clear();
            foreach(var source in pausedSounds)if(source!=null)source.UnPause();pausedSounds.Clear();
            if(sound!=null)sound.Stop();
            if(world!=null){world.SetActive(false);Destroy(world);}
            if(ui!=null){ui.SetActive(false);Destroy(ui);}
            if(spriteMaterial!=null)Destroy(spriteMaterial);
        }
        void BuildTitle()
        {
            title=CanvasRoot("Stage5EndingReturnCanvas");var black=CutsceneOverlay.CreateImage("Black",title.transform);black.color=Color.black;
            var buttonImage=CutsceneOverlay.CreateImage("ReturnToTitle",title.transform);
            buttonImage.rectTransform.anchorMin=buttonImage.rectTransform.anchorMax=Vector2.one*.5f;
            buttonImage.rectTransform.sizeDelta=new Vector2(320,90);buttonImage.color=new Color(.2f,.12f,.06f);
            var button=buttonImage.gameObject.AddComponent<Button>();button.targetGraphic=buttonImage;Label("Title",button.transform,32).text="타이틀로";
            button.onClick.AddListener(()=>{GameplayLoadingBridge.ReturnToMenu();ClearTitle();});
        }
        void ClearTitle(){if(title!=null){title.SetActive(false);Destroy(title);}}
        void OnDisable(){StopAllCoroutines();Finish(Current);Cleanup();ClearTitle();CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();}
        void OnDestroy(){if(instance==this)instance=null;}
    }
}
