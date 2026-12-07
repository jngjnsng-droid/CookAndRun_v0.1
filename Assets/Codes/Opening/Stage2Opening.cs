using System.Collections;
using System.Collections.Generic;
using CookAndRun.Delivery;
using CookAndRun.Presentation;
using CookAndRun.Progression;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Opening
{
    /// <summary>2번 프론트: 기존 주방/공통 로더/말풍선/배너 형식을 사용한다. 주문 생성은 A 완료 이벤트의 B가 담당한다.</summary>
    public sealed class Stage2Opening : MonoBehaviour
    {
        [SerializeField] Stage2OpeningSettings settings;
        Camera view; CinemachineBrain brain; PlayerMovement movement;
        SpriteRenderer player,actor; Animator animator; Rigidbody2D body;
        bool brainEnabled,movementEnabled,playerEnabled,animatorEnabled,bodySimulated;
        bool captured,released,skip; int attempt;
        Vector3 cameraPosition; float cameraSize,actorHeight;
        CutsceneSkipRing skipRing;
        GameObject presentation; Image banner,fade; StageCutsceneDialogue dialogue;
        CanvasGroup bannerGroup; AudioSource audioSource;
        readonly Dictionary<Canvas,bool> inventoryCanvases=new Dictionary<Canvas,bool>();
        bool Current => GameplayLoadingBridge.IsStage2OpeningPending &&
            GameplayLoadingBridge.Stage2OpeningToken==attempt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded; }
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="Kitchen" || !GameplayLoadingBridge.IsStage2OpeningPending)return;
            foreach(var root in scene.GetRootGameObjects())if(root.GetComponentInChildren<Stage2Opening>(true)!=null)return;
            var go=new GameObject("Stage2Opening");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<Stage2Opening>();
        }
        void Update()
        {
            if (skipRing != null && skipRing.PollWhile(Current && !skip && settings.allowSpaceSkip)) Skip();
        }
        /// <summary>프론트 스킵 입력 담당: 재생 중 호출, 인자/반환 없음. 카메라/입력 복원 후 A에 현재 토큰을 한 번 완료 요청한다.</summary>
        public void Skip()
        {
            if (!captured || released || skip) return;
            skip = true;
            if (presentation != null) presentation.SetActive(false);
        }
        IEnumerator Start()
        {
            if(!GameplayLoadingBridge.IsStage2OpeningPending){Destroy(gameObject);yield break;}
            attempt=GameplayLoadingBridge.Stage2OpeningToken;
            settings=settings!=null?settings:Resources.Load<Stage2OpeningSettings>("Stage2OpeningSettings");
            movement=FindFirstObjectByType<PlayerMovement>();view=Camera.main;
            player=movement!=null?movement.GetComponent<SpriteRenderer>():null;
            try
            {
                bool valid=settings!=null && player!=null && player.sprite!=null && view!=null &&
                    settings.characterFrames!=null && settings.characterFrames.Length==12 &&
                    !System.Array.Exists(settings.characterFrames,s=>s==null) && settings.stageBanner!=null;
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
                if(valid)yield return Play();
                else Debug.LogError("Stage2Opening: 필수 참조 누락. 기존 주문 시작으로 연결합니다.",this);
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
            presentation = new GameObject("Stage2Presentation"); presentation.transform.SetParent(transform, false);
            actor = Visual("WakeChef", foot, player.sortingOrder);
            float scale = actorHeight * 100f / Mathf.Max(1, settings.referenceHeightPixels) * settings.characterScale;
            actor.transform.localScale = Vector3.one * scale;
            actor.sprite = settings.characterFrames[0]; actor.enabled = true; actor.flipX=player.flipX;

            foreach (var inventory in FindObjectsByType<CookAndRun.Cooking.KitchenInventoryView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (inventory.gameObject.scene == gameObject.scene)
                    foreach (var canvas in inventory.GetComponentsInChildren<Canvas>(true))
                        if (!inventoryCanvases.ContainsKey(canvas)) { inventoryCanvases.Add(canvas, canvas.enabled); canvas.enabled = false; }
            BuildUI();
            audioSource = presentation.AddComponent<AudioSource>(); CookAndRun.Audio.SettingsAudioRouting.Register(audioSource); audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0; audioSource.volume = .7f; audioSource.mute = Application.isBatchMode;
        }


        IEnumerator Play()
        {
            yield return Animate(settings.fadeSeconds,t=>fade.color=new Color(0,0,0,1-t));
            yield return Animate(settings.sleepSeconds,t=>actor.sprite=settings.characterFrames[Mathf.FloorToInt(t*settings.sleepSeconds/Mathf.Max(.01f,settings.sleepFrameSeconds))%2]);
            if(!skip && Current && settings.notificationSound!=null)audioSource.PlayOneShot(settings.notificationSound);
            for(int i=2;i<12 && Current && !skip;i++)
            {
                actor.sprite=settings.characterFrames[i];
                yield return Animate(settings.frameSeconds!=null && i<settings.frameSeconds.Length?settings.frameSeconds[i]:.4f,null);
                if(i==5 || i==7 || i==11)
                {
                    Say(i==5?settings.wakeLine:i==7?settings.embarrassedLine:settings.expectationLine,
                        i==5?StagePortrait.Groggy:i==7?StagePortrait.Embarrassed:StagePortrait.Hopeful);
                    yield return Animate(i==5?settings.wakeDialogueSeconds:i==7?settings.embarrassedDialogueSeconds:settings.expectationDialogueSeconds,null);
                    Say(null);
                }
            }
            yield return Animate(settings.finalHoldSeconds,null);Say(null);
            var close=view.transform.position;float closeSize=view.orthographicSize;
            yield return Animate(settings.returnCameraSeconds,t=>{
                float ease=Mathf.SmoothStep(0,1,t);view.transform.position=Vector3.Lerp(close,cameraPosition,ease);
                view.orthographicSize=Mathf.Lerp(closeSize,cameraSize,ease);
            });
            // 동일 바닥/균일 몸체 배율에서 기존 기본 자세로 짧게 교차 페이드한다.
            if (skip || !Current) yield break;
            var original=player.color;player.enabled=playerEnabled;
            try { yield return Animate(settings.actorBlendSeconds,t=>{
                actor.color=new Color(1,1,1,1-t);player.color=new Color(original.r,original.g,original.b,original.a*t);
            }); } finally { if(player!=null)player.color=original; }
            if (skip || !Current) yield break;
            RestoreActor();banner.gameObject.SetActive(true);bannerGroup.alpha=1;
            yield return Animate(settings.bannerHoldSeconds,null);
            yield return Animate(settings.bannerFadeSeconds,t=>bannerGroup.alpha=1-t);
            banner.gameObject.SetActive(false);
        }
        IEnumerator Animate(float seconds,System.Action<float> update)
        {
            if (skip || !Current) yield break;
            float elapsed=0;update?.Invoke(0);
            while(Current && !skip && elapsed<Mathf.Max(0,seconds))
            {
                elapsed+=Time.unscaledDeltaTime;update?.Invoke(Mathf.Clamp01(elapsed/Mathf.Max(.001f,seconds)));yield return null;
            }
            if (!skip && Current) update?.Invoke(1);
        }
        SpriteRenderer Visual(string name, Vector3 position, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(presentation.transform, false); go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sortingLayerID = player.sortingLayerID; renderer.sortingOrder = order;
            return renderer;
        }
        void BuildUI()
        {
            var root = Rect("Stage2OpeningCanvas", presentation.transform, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            var canvas = root.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1000;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var blocker = Rect("InputBlocker", root, Vector2.one * .5f, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            blocker.rectTransform.anchorMin = Vector2.zero; blocker.rectTransform.anchorMax = Vector2.one;
            blocker.color = Color.clear;
            dialogue = new StageCutsceneDialogue(root, "Speech", "Dialogue");
            banner = Rect("Stage2Banner", root, new Vector2(.5f, 1), settings.bannerPosition, settings.bannerSize).gameObject.AddComponent<Image>();
            banner.rectTransform.pivot = new Vector2(.5f, 1);
            banner.sprite = settings.stageBanner; banner.preserveAspect = true; banner.raycastTarget = false;
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>(); banner.gameObject.SetActive(false);
            fade=Rect("OpeningFade",root,Vector2.one*.5f,Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
            fade.rectTransform.anchorMin=Vector2.zero;fade.rectTransform.anchorMax=Vector2.one;
            fade.rectTransform.offsetMin=fade.rectTransform.offsetMax=Vector2.zero;fade.color=Color.black;
            Say(null);
            skipRing = CutsceneSkipRing.Create(root, DeliveryReadableStyle.GameFont);
        }
        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        void Say(string line, StagePortrait portrait = StagePortrait.None, string speaker = "버거 셰프")
            => dialogue.Show(line, portrait, speaker);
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
            GameplayLoadingBridge.CompleteStage2Opening(attempt);
        }
        void OnDisable() { StopAllCoroutines();Restore();if(attempt!=0)Release(); }
    }
}
