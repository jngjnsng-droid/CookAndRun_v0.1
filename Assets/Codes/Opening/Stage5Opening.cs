using System;
using System.Collections;
using System.Collections.Generic;
using CookAndRun.Presentation;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Cinemachine;

namespace CookAndRun.Opening
{
    /// <summary>5번 오프닝. 일반 플레이는 기존 최종전 주방으로 연결하고 에디터 프리뷰는 독립 이동을 유지한다.</summary>
    public sealed class Stage5Opening : MonoBehaviour
    {
        Stage5OpeningSettings settings;
        Camera view;
        GameObject world,ui;
        SpriteRenderer backdrop,host,chef,rival;
        Image fade;
        CutsceneSkipRing skipRing;
        StageCutsceneDialogue dialogue;
        int token;
        bool skip,completed,ready,disposed,facingLeft=true;
        float stepDistance;
        Bounds kitchenBounds;
        Vector3 originalCameraPosition;
        float originalCameraSize;
        Rect originalCameraRect;
        Color originalBackground;
        CameraClearFlags originalClear;
        readonly Dictionary<SpriteRenderer,bool> previousRenderers=new Dictionary<SpriteRenderer,bool>();
        readonly Dictionary<Behaviour,bool> previousDrivers=new Dictionary<Behaviour,bool>();
        readonly Dictionary<Canvas,bool> previousCanvases=new Dictionary<Canvas,bool>();
        /// <summary>테스트/프론트 읽기: 단계 이름. 구독 없이 현재 상태를 읽으며 게임 상태 변경에 사용하지 않는다.</summary>
        public string Phase { get; private set; }="Loading";
        /// <summary>프론트/B 읽기: 이동 미리보기 준비 여부. 실제 완료 이벤트는 GameFlowController.Stage5OpeningCompleted를 구독한다.</summary>
        public bool PreviewReady => ready;
        bool Current => GameplayLoadingBridge.Stage3OpeningToken==token && GameplayLoadingBridge.IsStage3OpeningPending;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="Stage5_Start")return;
            foreach(var root in scene.GetRootGameObjects())if(root.GetComponentInChildren<Stage5Opening>(true)!=null)return;
            var go=new GameObject("Stage5Opening");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<Stage5Opening>();
        }
        void Awake()
        {
            // 시작 씬에 편집용 주방/캐릭터가 저장돼 있어도 연출 전용 표시와 겹치지 않게 보관한다.
            // 오프닝 소유 오브젝트는 이후 Build에서 만들므로 여기에 포함되지 않는다.
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                foreach(var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                { previousRenderers[renderer]=renderer.enabled;renderer.enabled=false; }
                foreach(var driver in root.GetComponentsInChildren<Behaviour>(true))
                    if(driver is CinemachineBrain || driver is CookAndRun.Cooking.BurgerCameraFraming || driver is PlayerMovement || driver is Animator)
                    { previousDrivers[driver]=driver.enabled;driver.enabled=false; }
            }
        }
        IEnumerator Start()
        {
            while(GameplayLoadingBridge.IsSceneLoading || GameplayLoadingBridge.IsTransitionActive)yield return null;
            if(!GameplayLoadingBridge.IsStage3OpeningPending || GameplayLoadingBridge.CurrentChapterNumber!=5) {
                if (!GameplayLoadingBridge.StartStage3Opening(5)) yield break;
            }
            token=GameplayLoadingBridge.Stage3OpeningToken;
            settings=Resources.Load<Stage5OpeningSettings>("Stage5OpeningSettings");
            if(settings==null || settings.spotlight==null ||
                !Valid(settings.host,8) || !Valid(settings.chef,8) || !Valid(settings.rival,8) ||
                !Valid(settings.chefMotion,18) || !Valid(settings.rivalMotion,18)) {
                Phase="MissingAssets";Debug.LogError("Stage5Opening: 필수 배경/프레임이 누락되었습니다. Stage 5/Connect Opening Assets로 연결하세요.",this);yield break;
            }
            Build();
            // 오프닝 중에는 실제 경기 시계를 멈추고, 독립 프리뷰에서는 종료 후에도 보류한다.
            GameplayLoadingBridge.HoldStage5PreviewClock(this,true);
            yield return Play();
            skipRing.SetVisible(false);
            skipRing = null;
            if(Current) {
                if(settings.kitchen!=null)Finish();
                else Phase="MissingKitchen";
            }
        }
        static bool Valid(Sprite[] frames,int count)=>frames!=null && frames.Length==count && !Array.Exists(frames,s=>s==null);
        /// <summary>프론트/테스트: 재생 중 Space 또는 스킵 요청. 인자/반환 없음. 두 인물 배치 후 A 완료 요청을 한 번만 보낸다.</summary>
        public void Skip()
        {
            if (ready || skip || skipRing == null || fade == null || !Current) return;
            skip = true;
            skipRing.SetVisible(false);
            fade.color = Color.black;
        }
        void Update()
        {
            if (skipRing != null && skipRing.PollWhile(!ready && !completed && !skip && Current)) Skip();
            var keyboard=Keyboard.current;
            if(keyboard==null)return;
            if(keyboard.escapeKey.wasPressedThisFrame){GameplayLoadingBridge.ReturnToStageSelection();return;}
            if(!ready)return;
            if(!GameplayLoadingBridge.CanPreviewStage5)return;
            float direction=(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed?1:0)-(keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed?1:0);
            if(direction==0){chef.sprite=settings.chef[facingLeft?7:0];chef.flipX=false;return;}
            facingLeft=direction<0;
            float before=chef.transform.position.x;
            float x=Mathf.Clamp(before+direction*Time.deltaTime*1.8f,kitchenBounds.min.x+1,kitchenBounds.center.x-1);
            chef.transform.position=new Vector3(x,chef.transform.position.y,0);
            stepDistance+=Mathf.Abs(x-before);
            chef.sprite=settings.chefMotion[(direction<0?12:6)+(int)(stepDistance/.20f)%6];chef.flipX=false;
            SetCamera(x,kitchenBounds.size.y*.5f);
        }
        void Build()
        {
            view=Camera.main;originalCameraPosition=view.transform.position;originalCameraSize=view.orthographicSize;originalCameraRect=view.rect;
            originalBackground=view.backgroundColor;originalClear=view.clearFlags;
            view.orthographic=true;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=Color.black;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
                // 공통 로더는 본편 주방 이동과 ESC 복귀 때 계속 화면을 덮을 수 있어야 한다.
                if(canvas.name=="LoadingCanvas")continue;
                previousCanvases[canvas]=canvas.enabled;canvas.enabled=false;
            }
            world=new GameObject("Stage5World");world.transform.SetParent(transform,false);
            var initial=settings.kitchen!=null?settings.kitchen:settings.spotlight;
            backdrop=Visual("Stage5Backdrop",initial,Vector3.zero,0,1);
            backdrop.transform.localScale=Vector3.one*(10/initial.bounds.size.y);
            kitchenBounds=backdrop.bounds;
            float height=kitchenBounds.size.y*settings.characterHeight;
            chef=Visual("Stage5Chef",settings.chef[0],Point(settings.chefMeetX),2,height);
            // 발바닥 피벗/좌표는 유지하고 대표의 얼굴이 주인공과 비슷해지도록 고정 배율만 보정한다.
            rival=Visual("Stage5Rival",settings.rival[0],Point(settings.rivalMeetX),2,height*1.18f);
            host=Visual("Stage5Host",settings.host[0],new Vector3(0,-3.5f,0),2,3.3f);
            chef.enabled=rival.enabled=false;
            backdrop.sprite=settings.spotlight;backdrop.transform.localScale=Vector3.one*(10/settings.spotlight.bounds.size.y);
            view.orthographicSize=Mathf.Min(5,backdrop.bounds.size.x/(2*view.aspect));view.transform.position=new Vector3(0,0,-10);
            // Overlay Canvas는 씬 루트에 둔다. 연출 오브젝트 아래에 두면 실제 Game View에서 누락될 수 있다.
            ui=new GameObject("Stage5CutsceneCanvas",typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(ui,gameObject.scene);
            var canvasUI=ui.AddComponent<Canvas>();canvasUI.renderMode=RenderMode.ScreenSpaceOverlay;canvasUI.sortingOrder=1000;
            var scaler=ui.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            ui.AddComponent<GraphicRaycaster>();
            CutsceneOverlay.CreateImage("InputBlocker",ui.transform).color=Color.clear;
            dialogue = new StageCutsceneDialogue(ui.transform, "Stage5Speech", "Stage5Dialogue");
            fade=CutsceneOverlay.CreateImage("Stage5Fade",ui.transform);fade.color=Color.black;fade.raycastTarget=false;
            skipRing = CutsceneSkipRing.Create((RectTransform)ui.transform, CookAndRun.Delivery.DeliveryReadableStyle.GameFont);
        }
        SpriteRenderer Visual(string name,Sprite sprite,Vector3 position,int order,float scale)
        {
            var go=new GameObject(name);go.transform.SetParent(world.transform,false);go.transform.position=position;
            go.transform.localScale=Vector3.one*scale;var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;sr.flipX=false;return sr;
        }
        Vector3 Point(float fraction)=>new Vector3(Mathf.Lerp(kitchenBounds.min.x,kitchenBounds.max.x,fraction),Mathf.Lerp(kitchenBounds.min.y,kitchenBounds.max.y,settings.floorY),0);
        IEnumerator Wait(float seconds,Action<float> update=null)
        {
            float elapsed=0;
            while(Current && !skip && elapsed<seconds) {
                update?.Invoke(Mathf.Clamp01(elapsed/Mathf.Max(.001f,seconds)));elapsed+=Time.unscaledDeltaTime;yield return null;
            }
            if(Current && !skip)update?.Invoke(1);
        }
        IEnumerator Line(SpriteRenderer actor,Sprite[] sheet,string who,string text,float duration,int pose,StagePortrait portrait)
        {
            if(!Current || skip)yield break;
            actor.sprite=sheet[pose];
            dialogue.Show(text,portrait,who);
            yield return Wait(duration);
        }
        IEnumerator Play()
        {
            Phase="Host";dialogue.Show(null);
            yield return Wait(.5f);yield return Wait(.7f,t=>fade.color=new Color(0,0,0,1-t));
            yield return Line(host,settings.host,"사회자","요즘 핫한 두 가게의 대결!",3,0,StagePortrait.HostIntroduction);
            yield return Line(host,settings.host,"사회자","여기서 승리한 가게는 더 많은 인기를 차지하게 될 텐데요~?",4.5f,2,StagePortrait.HostSuspense);
            yield return Line(host,settings.host,"사회자","과연 어느 가게가 승리하게 될지...",3,4,StagePortrait.HostSuspense);
            yield return Line(host,settings.host,"사회자","지금부터 시작합니다!",2.5f,6,StagePortrait.HostAnnouncement);
            dialogue.Show(null);yield return Wait(.5f,t=>fade.color=new Color(0,0,0,t));
            if(!Current || skip)yield break;
            if(settings.kitchen==null) {
                Phase="MissingKitchen";
                Debug.LogWarning("Stage5Opening: 사회자 구간은 완료했지만 대결 주방 배경이 없어 진행을 대기합니다.",this);
                yield break;
            }
            ShowKitchen();Phase="Pan";
            float size=kitchenBounds.size.y*.5f;
            SetCamera(kitchenBounds.min.x,size);float left=view.transform.position.x;
            SetCamera(kitchenBounds.max.x,size);float right=view.transform.position.x;
            SetCamera(left,size);
            yield return Wait(.5f,t=>fade.color=new Color(0,0,0,1-t));
            yield return Wait(2.5f,t=>SetCamera(Mathf.Lerp(left,right,Mathf.SmoothStep(0,1,t)),size));
            yield return Wait(.8f,t=>SetCamera(Mathf.Lerp(right,kitchenBounds.center.x,Mathf.SmoothStep(0,1,t)),size));
            if(!Current || skip)yield break;
            Phase="Confrontation";
            chef.sprite=settings.chef[1];
            yield return Line(rival,settings.rival,"라이벌 대표","이 많은 사람들 앞에서 망신을 당해도 괜찮겠나?",4,1,StagePortrait.ContestBossSneer);
            rival.sprite=settings.rival[3];
            yield return Line(chef,settings.chef,"버거 셰프","약속이나 잊지 마세요.",3,2,StagePortrait.ContestFirm);
            yield return Line(chef,settings.chef,"버거 셰프","제가 이기면, 우리 가게는 더 이상 건드리지 않는 겁니다.",4.5f,3,StagePortrait.ContestResolved);
            chef.sprite=settings.chef[3];
            yield return Line(rival,settings.rival,"라이벌 대표","흥. 이길 수 있다면 말이지.",3,4,StagePortrait.ContestBossSneer);
            yield return Line(chef,settings.chef,"버거 셰프","그럼, 실력으로 보여드리죠!",3,4,StagePortrait.ContestConfident);
            dialogue.Show(null);yield return Wait(.5f);
            Phase="Walk";
            yield return Wait(.6f,t=> {chef.sprite=settings.chef[6+Mathf.Min(1,(int)(t*3))];rival.sprite=settings.rival[5+Mathf.Min(2,(int)(t*3))];});
            Vector3 chefFrom=chef.transform.position,rivalFrom=rival.transform.position;
            yield return Wait(2.4f,t=> {
                chef.transform.position=Vector3.Lerp(chefFrom,Point(settings.chefStartX),t);
                rival.transform.position=Vector3.Lerp(rivalFrom,Point(settings.rivalStartX),t);
                chef.sprite=settings.chefMotion[12+(int)(Vector3.Distance(chefFrom,chef.transform.position)/(kitchenBounds.size.y*settings.characterHeight*.13f))%6];
                rival.sprite=settings.rivalMotion[6+(int)(Vector3.Distance(rivalFrom,rival.transform.position)/(kitchenBounds.size.y*settings.characterHeight*.13f))%6];
                // 두 사람이 갈라져 걷는 모습을 중앙 구도로 유지하며 암전한다.
                float cover = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1,t));
                fade.color=new Color(0,0,0,cover);
                CookAndRun.Presentation.SceneTransition.CoverMusic(cover);
            });
            if(!Current || skip)yield break;
            chef.sprite=settings.chef[7];rival.sprite=settings.rival[7];
            // 본편은 걷기 암전 아래 실제 주방을 준비한다. 제목은 준비된 게임 화면에서 한 번만 표시한다.
            if(!GameplayLoadingBridge.BusinessFlow.IsEditorCutscenePreview)yield break;
            Phase="Arrival";
            SetCamera(chef.transform.position.x,size);
            yield return Wait(.2f);
            yield return Wait(.8f,t=>fade.color=new Color(0,0,0,1-t));
            CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();
            yield return ShowTitle();
        }
        IEnumerator ShowTitle()
        {
            if(!Current || skip)yield break;
            Phase="Banner";
            var previous=Resources.Load<Stage2OpeningSettings>("Stage2OpeningSettings");
            var art=Resources.Load<CookAndRun.Delivery.DeliveryArtAssets>("DeliveryUiArtwork");
            var panel=CutsceneOverlay.CreateImage("Stage5Banner",ui.transform);
            panel.sprite=art!=null?art.stageInfoPanel:null;panel.preserveAspect=true;panel.raycastTarget=false;
            var rect=panel.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=previous!=null?previous.bannerPosition:new Vector2(0,-56);
            rect.sizeDelta=previous!=null?previous.bannerSize:new Vector2(760,190);
            var label=new GameObject("Stage5Title",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(rect,false);label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            label.font=CookAndRun.Delivery.DeliveryReadableStyle.GameFont;label.fontSize=36;
            label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.22f,.1f,.04f);label.text="STAGE 5";label.raycastTarget=false;
            var group=panel.gameObject.AddComponent<CanvasGroup>();
            skipRing.transform.parent.SetAsLastSibling();
            yield return Wait(previous!=null?previous.bannerHoldSeconds:3);
            yield return Wait(previous!=null?previous.bannerFadeSeconds:1,t=>group.alpha=1-t);
            panel.gameObject.SetActive(false);
        }
        void ShowKitchen()
        {
            backdrop.sprite=settings.kitchen;backdrop.transform.localScale=Vector3.one*(10/settings.kitchen.bounds.size.y);
            chef.enabled=rival.enabled=true;host.enabled=false;
            // 주방도 단일 전체 화면 카메라로 렌더링한다. 배경 위아래는 카메라의 검정색으로 채운다.
            // 별도 지우기 카메라/부분 viewport는 Overlay 대사를 누락시키므로 사용하지 않는다.

        }
        void SetCamera(float x,float size)
        {
            size=Mathf.Min(size/.7f,kitchenBounds.extents.x/Mathf.Max(.1f,view.aspect));
            view.orthographicSize=size;
            view.transform.position=new Vector3(Mathf.Clamp(x,kitchenBounds.min.x+size*view.aspect,kitchenBounds.max.x-size*view.aspect),kitchenBounds.center.y,-10);
        }
        void Finish()
        {
            if(completed || !Current)return;
            ShowKitchen();dialogue.Show(null);
            chef.transform.position=Point(settings.chefStartX);rival.transform.position=Point(settings.rivalStartX);
            chef.sprite=settings.chef[7];rival.sprite=settings.rival[7];chef.flipX=rival.flipX=false;
            SetCamera(chef.transform.position.x,kitchenBounds.size.y*.5f);
            if(host!=null)Destroy(host.gameObject);
            if (GameplayLoadingBridge.BusinessFlow.IsEditorCutscenePreview)
            {
                ui.SetActive(false);
                CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();
            }
            completed=GameplayLoadingBridge.CompleteStage5Opening(token);ready=completed && GameplayLoadingBridge.BusinessFlow.IsEditorCutscenePreview;Phase=ready?"Ready":"Waiting";
        }
        void OnDisable()
        {
            StopAllCoroutines();ready=false;
            if(disposed)return;disposed=true;
            CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();
            GameplayLoadingBridge.HoldStage5PreviewClock(this,false);
            if(world!=null)world.SetActive(false);if(ui!=null)ui.SetActive(false);
            foreach(var pair in previousCanvases)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            foreach(var pair in previousRenderers)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            foreach(var pair in previousDrivers)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            if(view!=null){view.transform.position=originalCameraPosition;view.orthographicSize=originalCameraSize;view.rect=originalCameraRect;view.backgroundColor=originalBackground;view.clearFlags=originalClear;}
        }
        void OnDestroy(){if(ui!=null)Destroy(ui);}
    }
}
