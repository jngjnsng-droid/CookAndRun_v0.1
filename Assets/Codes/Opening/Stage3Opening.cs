using System.Collections;
using System.Collections.Generic;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Opening
{
    /// <summary>3번 프론트: 기존 주방/공통 로더/말풍선/배너 형식을 사용한다. 주문 생성은 A 완료 이벤트의 B가 담당한다.</summary>
    public sealed partial class Stage3Opening : MonoBehaviour
    {
        [SerializeField] Stage3OpeningSettings settings;
        Camera view; CinemachineBrain brain; PlayerMovement movement;
        SpriteRenderer player,actor; Animator animator; Rigidbody2D body;
        bool brainEnabled,movementEnabled,playerEnabled,animatorEnabled,bodySimulated;
        bool captured,released,skip; int attempt;
        Vector3 cameraPosition; float cameraSize,actorHeight;
        GameObject presentation; Image bubble,meeting,fade; Text dialogue; StageCutsceneDialogue parkDialogue;
         AudioSource audioSource; Sprite bubbleSprite;
        readonly Dictionary<Canvas,bool> inventoryCanvases=new Dictionary<Canvas,bool>();
        bool Current => GameplayLoadingBridge.IsStage3OpeningPending &&
            GameplayLoadingBridge.Stage3OpeningToken==attempt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded; }
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="Stage3_Start" && scene.name!="Stage4_Start" && scene.name!="Stage5_Start" && (scene.name!="Kitchen" || !GameplayLoadingBridge.IsStage3OpeningPending))return;
            foreach(var root in scene.GetRootGameObjects())if(root.GetComponentInChildren<Stage3Opening>(true)!=null)return;
            var go=new GameObject("Stage3Opening");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<Stage3Opening>();
        }
        void Update()
        {
            if(settings!=null && settings.allowSpaceSkip && Keyboard.current!=null && Keyboard.current.spaceKey.wasPressedThisFrame)Skip();
        }
        /// <summary>프론트 스킵 입력 담당: 재생 중 호출, 인자/반환 없음. 카메라/입력 복원 후 A에 현재 토큰을 한 번 완료 요청한다.</summary>
        public void Skip() { skip=true; }
        IEnumerator Start()
        {
            string sceneName=SceneManager.GetActiveScene().name;
            if(sceneName=="Stage3_Start" || sceneName=="Stage4_Start" || sceneName=="Stage5_Start")
            {
                while(GameplayLoadingBridge.IsSceneLoading || GameplayLoadingBridge.IsTransitionActive)yield return null;
                if(sceneName=="Stage4_Start")GameplayLoadingBridge.ContinueStage4StartToKitchen();
                else GameplayLoadingBridge.StartStage3Opening(sceneName[5]-'0');
                yield break;
            }
            if(!GameplayLoadingBridge.IsStage3OpeningPending){Destroy(gameObject);yield break;}
            attempt=GameplayLoadingBridge.Stage3OpeningToken;
            settings=settings!=null?settings:Resources.Load<Stage3OpeningSettings>(GameplayLoadingBridge.CurrentChapterNumber==4?"Stage4OpeningSettings":"Stage3OpeningSettings");
            movement=FindFirstObjectByType<PlayerMovement>();view=Camera.main;
            player=movement!=null?movement.GetComponent<SpriteRenderer>():null;
            try
            {
                bool cinematic=GameplayLoadingBridge.CurrentChapterNumber==3 || IsStage4;
                bool valid=cinematic && settings!=null && settings.bossLines!=null && settings.bossLines.Length>=2 &&
                    settings.chefLines!=null && settings.chefLines.Length>=3 && player!=null && player.sprite!=null && view!=null &&
                    settings.characterFrames!=null && settings.characterFrames.Length==(IsStage4?24:12) &&
                    !System.Array.Exists(settings.characterFrames,s=>s==null) && (IsStage4 || (settings.meetingFrames!=null && settings.meetingFrames.Length==4 && !System.Array.Exists(settings.meetingFrames,s=>s==null)));
                if(valid)
                {
                    yield return null;Capture();
                    Bounds bounds=settings.characterFrames[0].bounds;
                    foreach(var sprite in settings.characterFrames)bounds.Encapsulate(sprite.bounds);
                    float size=Mathf.Max(bounds.extents.y,bounds.extents.x/Mathf.Max(.1f,view.aspect))*actor.transform.localScale.x*settings.cameraPadding/.68f;
                    var center=actor.transform.position+bounds.center*actor.transform.localScale.x;
                    view.transform.position=new Vector3(center.x,center.y+size*.24f,cameraPosition.z);view.orthographicSize=size;
                }
                while(Current && (GameplayLoadingBridge.IsSceneLoading || GameplayLoadingBridge.IsTransitionActive))yield return null;
                if(!Current)yield break;
                var run=Stage1Run.Instance;if(run!=null)run.EnsureStarted();
                if(valid)
                {
                    yield return IsStage4?PlayStage4():Play();
                    if(IsStage4)yield return ShowStageBanner();
                    if(IsStage4)yield return PullBackStage4Camera();
                }
                else if(cinematic)Debug.LogError("Stage3Opening: 필수 참조 누락. 기존 주문 시작으로 연결합니다.",this);
            }
            finally { Restore();Release(); }
            Destroy(gameObject);
        }
        void Capture()
        {
            cameraPosition = view.transform.position; cameraSize = view.orthographicSize;
            brain = view.GetComponent<CinemachineBrain>(); brainEnabled = brain != null && brain.enabled;
            movementEnabled = movement.enabled; playerEnabled = player.enabled;
            animator = player.GetComponent<Animator>(); animatorEnabled = animator != null && animator.enabled;
            body = movement.GetComponent<Rigidbody2D>(); bodySimulated = body != null && body.simulated;
            captured = true;
            if (brain != null) brain.enabled = false;
            movement.enabled = false;
            if (animator != null) animator.enabled = false;
            if (body != null) body.simulated = false;
            player.enabled = false;
            // 튜토리얼 오프닝과 동일한 실제 몸체 기준. 투명 셀 전체 크기를 키로 사용하지 않는다.
            bool knownPlayer = player.sprite.texture.name == "Player_Sprite_0";
            actorHeight = player.bounds.size.y * (knownPlayer ? 245f / 295f : 1f);
            Vector3 foot = player.transform.TransformPoint(new Vector3(
                player.sprite.bounds.min.x + player.sprite.bounds.size.x * (knownPlayer ? 150f / 295f : .5f),
                player.sprite.bounds.min.y + player.sprite.bounds.size.y * (knownPlayer ? 32f / 295f : 0), 0));
            presentation = new GameObject("Stage3Presentation"); presentation.transform.SetParent(transform, false);
            actor = Visual("Stage3Chef", foot, player.sortingOrder);
            float scale = actorHeight * 100f / Mathf.Max(1, settings.referenceHeightPixels) * settings.characterScale;
            actor.transform.localScale = Vector3.one * scale;
            actor.sprite = settings.characterFrames[0]; actor.enabled = true; actor.flipX=player.flipX;
            if(IsStage4)PositionStage4Actor();

            foreach (var inventory in FindObjectsByType<CookAndRun.Cooking.KitchenInventoryView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (inventory.gameObject.scene == gameObject.scene)
                    foreach (var canvas in inventory.GetComponentsInChildren<Canvas>(true))
                        if (!inventoryCanvases.ContainsKey(canvas)) { inventoryCanvases.Add(canvas, canvas.enabled); canvas.enabled = false; }
            BuildUI();
            audioSource = presentation.AddComponent<AudioSource>(); audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0; audioSource.volume = .7f; audioSource.mute = Application.isBatchMode;
        }


        IEnumerator Play()
        {
            Say(null);meeting.gameObject.SetActive(true);
            yield return Animate(settings.fadeSeconds,t=>fade.color=new Color(0,0,0,1-t));
            yield return Animate(settings.meetingLeadInSeconds,t=>SetMeetingFrame(t*settings.meetingLeadInSeconds));
            for(int line=0;line<2 && Current && !skip;line++)
            {
                Say(settings.bossLines[line]);
                yield return Animate(settings.bossDialogueSeconds,t=>SetMeetingFrame(settings.meetingLeadInSeconds+(line+t)*settings.bossDialogueSeconds));
            }
            yield return Animate(settings.meetingFadeOutSeconds,t=>fade.color=new Color(0,0,0,t));
            Say(null);meeting.gameObject.SetActive(false);
            yield return Animate(settings.kitchenBlackHoldSeconds,null);
            yield return Animate(settings.kitchenFadeInSeconds,t=>fade.color=new Color(0,0,0,1-t));
            for(int row=0;row<3 && Current && !skip;row++)
            {
                int first=row*4;
                Say(settings.chefLines[row]);
                yield return Animate(settings.chefDialogueSeconds,t=>actor.sprite=settings.characterFrames[first+Mathf.Min(3,Mathf.FloorToInt(t*4))]);
            }
            Say(null);
            var close=view.transform.position;float closeSize=view.orthographicSize;
            yield return Animate(settings.returnCameraSeconds,t=>{
                float ease=Mathf.SmoothStep(0,1,t);view.transform.position=Vector3.Lerp(close,cameraPosition,ease);
                view.orthographicSize=Mathf.Lerp(closeSize,cameraSize,ease);
            });
            // 동일 바닥/균일 몸체 배율에서 기존 기본 자세로 짧게 교차 페이드한다.
            var original=player.color;player.enabled=playerEnabled;
            try { yield return Animate(settings.actorBlendSeconds,t=>{
                actor.color=new Color(1,1,1,1-t);player.color=new Color(original.r,original.g,original.b,original.a*t);
            }); } finally { if(player!=null)player.color=original; }
            RestoreActor();
        }
        void SetMeetingFrame(float elapsed)
        {
            meeting.sprite=settings.meetingFrames[Mathf.FloorToInt(elapsed/Mathf.Max(.01f,settings.meetingFrameSeconds))%settings.meetingFrames.Length];
        }
        IEnumerator Animate(float seconds,System.Action<float> update)
        {
            float elapsed=0;update?.Invoke(0);
            while(Current && !skip && elapsed<Mathf.Max(0,seconds))
            {
                elapsed+=Time.unscaledDeltaTime;update?.Invoke(Mathf.Clamp01(elapsed/Mathf.Max(.001f,seconds)));yield return null;
            }
            update?.Invoke(1);
        }
        SpriteRenderer Visual(string name, Vector3 position, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(presentation.transform, false); go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sortingLayerID = player.sortingLayerID; renderer.sortingOrder = order;
            return renderer;
        }
        void BuildUI()
        {
            var root = Rect("Stage3OpeningCanvas", presentation.transform, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            var canvas = root.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1000;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var blocker = Rect("InputBlocker", root, Vector2.one * .5f, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            blocker.rectTransform.anchorMin = Vector2.zero; blocker.rectTransform.anchorMax = Vector2.one;
            blocker.color = Color.clear;
            meeting=Rect("Stage3Meeting",root,Vector2.one*.5f,Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
            meeting.sprite=IsStage4?null:settings.meetingFrames[0];meeting.raycastTarget=false;
            meeting.rectTransform.anchorMin=Vector2.zero;meeting.rectTransform.anchorMax=Vector2.one;
            meeting.rectTransform.offsetMin=meeting.rectTransform.offsetMax=Vector2.zero;
            var fit=meeting.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio=meeting.sprite!=null?meeting.sprite.rect.width/meeting.sprite.rect.height:1;
            if(IsStage4){meeting.gameObject.SetActive(false);parkDialogue=new StageCutsceneDialogue(root,"Speech","Dialogue");}
            else {
            // KitchenOpening.BuildUI와 같은 말풍선 영역/크기/기존 GameFont를 사용한다.
            var speech = Rect("Speech", root, new Vector2(.5f, 1), new Vector2(0, -205), new Vector2(1180, 350));
            bubble = speech.gameObject.AddComponent<Image>(); bubble.raycastTarget = false;
            var texture = settings.tutorialBubble;
            bubbleSprite = Sprite.Create(texture, new Rect(35, 110, texture.width - 70, texture.height - 250), Vector2.one * .5f, 100);
            bubble.sprite = bubbleSprite;
            dialogue = Rect("Dialogue", speech, Vector2.one * .5f, new Vector2(0, 20), new Vector2(1040, 195)).gameObject.AddComponent<Text>();
            dialogue.font = settings.dialogueFont != null ? settings.dialogueFont : DeliveryReadableStyle.GameFont;
            dialogue.fontSize = 36; dialogue.alignment = TextAnchor.MiddleCenter; dialogue.color = new Color(.22f, .1f, .04f);
            dialogue.raycastTarget = false; dialogue.resizeTextForBestFit = true; dialogue.resizeTextMinSize = 18; dialogue.resizeTextMaxSize = 36;
            dialogue.horizontalOverflow = HorizontalWrapMode.Wrap; dialogue.verticalOverflow = VerticalWrapMode.Truncate;
            CutsceneSpeechLayout.Attach(bubble,dialogue,()=>actor,()=>view,()=>meeting!=null && meeting.gameObject.activeSelf);
            }
            fade=Rect("OpeningFade",root,Vector2.one*.5f,Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
            fade.rectTransform.anchorMin=Vector2.zero;fade.rectTransform.anchorMax=Vector2.one;
            fade.rectTransform.offsetMin=fade.rectTransform.offsetMax=Vector2.zero;fade.color=Color.black;
            Say(null);
        }
        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        void Say(string line, StagePortrait portrait=StagePortrait.None) { if(parkDialogue!=null){parkDialogue.Show(line,portrait);return;} if (bubble != null) bubble.gameObject.SetActive(!string.IsNullOrEmpty(line)); if (dialogue != null) dialogue.text = line ?? ""; }
        void RestoreActor()
        {
            if (actor != null) actor.enabled = false;
            if (player != null) player.enabled = playerEnabled;
            if (animator != null) animator.enabled = animatorEnabled;
        }
        void Restore()
        {
            if (!captured) return;
            captured = false;
            RestoreActor();
            if (movement != null) movement.enabled = movementEnabled;
            if (body != null) body.simulated = bodySimulated;
            if (view != null) { view.transform.position = cameraPosition; view.orthographicSize = cameraSize; }
            if (brain != null) brain.enabled = brainEnabled;
            foreach (var pair in inventoryCanvases) if (pair.Key != null) pair.Key.enabled = pair.Value;
            inventoryCanvases.Clear();
            if (presentation != null) presentation.SetActive(false);
        }

        void Release()
        {
            if(released)return;released=true;
            GameplayLoadingBridge.CompleteStage3Opening(attempt);
        }
        void OnDisable() { StopAllCoroutines();Restore();if(attempt!=0)Release(); }
        void OnDestroy() { if(bubbleSprite!=null)Destroy(bubbleSprite); }
    }
}
