using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Cinemachine;
using CookAndRun.Progression;
using CookAndRun.Audio;
using CookAndRun.Presentation;

namespace CookAndRun.Opening
{
    /// <summary>프론트 연출 전용. Kitchen 원본 씬을 변경하지 않고 첫 진입의 잔액/뉴스/결심 오프닝을 연결한다.</summary>
    public sealed class KitchenOpening : MonoBehaviour
    {
        private const float StorySpeed = 1.25f;
        private static bool played;
        private readonly List<Sprite> ownedSprites = new List<Sprite>();
        private readonly Dictionary<Sprite, float> frameReferenceHeights = new Dictionary<Sprite, float>();
        private readonly Dictionary<Canvas, bool> inventoryVisibility = new Dictionary<Canvas, bool>();
        private Camera view;
        private CinemachineBrain brain;
        private bool brainWasEnabled, animatorWasEnabled, holding, restored, showingTitle;
        private AnimatorUpdateMode animatorUpdateMode;
        private Animator animator;
        private SpriteRenderer actor, playerRenderer;
        private PlayerMovement playerMovement;
        private Rigidbody2D playerBody;
        private Transform playerTransform;
        private bool movementWasEnabled, bodyWasSimulated;
        private Vector3 playerStartPosition;
        private bool playerWasVisible;
        private float actorHeight;
        private Sprite originalSprite;
        private Vector3 cameraPosition;
        private float cameraSize;
        
        [SerializeField] private TutorialOpeningSettings settings;
        private Sprite[] sigh, resolve;
        private CanvasGroup phoneCut;
        private Image phoneScreen;
        private bool hasPhoneStory, skip;
        private GameFlowController flow;
        private int loadingId;
        private Canvas canvas;
        private Image blocker;
        private TutorialPortraitDialogue dialogueCard;
        private GuidedTutorialArt portraitArt;
        private CutsceneSkipRing skipRing;
        private SpriteRenderer notice;
        private Button receipt;
        private Font font;

        /// <summary>프론트/튜토리얼 담당: 주문서 클릭 완료 때 호출된다. OnEnable에서 구독, OnDisable에서 해제한다.
        /// 새 화면은 IsOrderChecked를 읽는다. 재화/시간/주문 판정은 변경하지 않으므로 실제 상태 요청은 GameFlowController를 사용한다.</summary>
        public event Action OrderChecked;
        /// <summary>프론트 담당: 화면을 열 때 읽는 주문서 확인 여부. false면 아직 첫 주문서를 누르지 않은 상태다.</summary>
        public bool IsOrderChecked { get; private set; }
        /// <summary>튜토리얼 표시 담당이 읽는 왼쪽 위 주문 요청사항 버튼. 첫 주문 알림이 끝나기 전에는 null이다.</summary>
        public Button OrderReceiptButton => receipt;
        /// <summary>메뉴 담당: 새 게임을 시작한 직후 호출. 다음 Kitchen에서 오프닝 재생을 허용하며 진행 데이터는 변경하지 않는다.</summary>
        public static void AllowReplay() { played = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() { played = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
            // 같은 실행에서 새 0번 회차를 다시 선택해도 오프닝과 첫 주문을 다시 표시한다.
            GameplayLoadingBridge.RunReset -= AllowReplay;
            GameplayLoadingBridge.RunReset += AllowReplay;
        }
        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Kitchen" || played) return;
            if (GameplayLoadingBridge.HasBusinessRun && GameplayLoadingBridge.CurrentChapterNumber == 4) return;
            // 1번 선택 연출/본편 왕복은 튜토리얼 오프닝을 재생하지 않는다.
            var progression = CookAndRun.Progression.GameplayLoadingBridge.IsTutorialMode;
            if (!progression && (CookAndRun.Delivery.Stage1Run.Instance != null || GameplayLoadingBridge.IsStage1OpeningPending || GameplayLoadingBridge.IsStage2OpeningPending || GameplayLoadingBridge.IsStage3OpeningPending)) return;
            CookAndRun.Delivery.Stage1HUD.OpeningOrderPending = true;
            CookAndRun.Delivery.Stage1HUD.OpeningOrderReady = false;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<KitchenOpening>(true) != null) return;
            var rootObject = new GameObject("KitchenOpening");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            rootObject.AddComponent<KitchenOpening>();
        }

        private IEnumerator Start()
        {
            var player = FindFirstObjectByType<PlayerMovement>();
            view = Camera.main;
            actor = player == null ? null : player.GetComponent<SpriteRenderer>();
            settings=settings!=null?settings:Resources.Load<TutorialOpeningSettings>("TutorialOpeningSettings");
            var sighTexture = settings!=null?settings.sighSheet:null;
            var resolveTexture = settings!=null?settings.resolveSheet:null;
            if (actor == null || view == null || sighTexture == null || resolveTexture == null)
            {
                Debug.LogError("KitchenOpening: Player/Main Camera/Opening 이미지가 없어 연출을 건너뜁니다.");
                Destroy(gameObject); yield break;
            }
            played = true;
            playerTransform = player.transform;
            playerStartPosition = playerTransform.position;
            playerMovement = player;
            movementWasEnabled = player.enabled;
            playerBody = player.GetComponent<Rigidbody2D>();
            bodyWasSimulated = playerBody != null && playerBody.simulated;
            playerRenderer = actor;
            playerWasVisible = actor.enabled;
            // Player_Sprite_0의 첫 칸(295×295)에서 실제 캐릭터 영역은 (63,32,174,245).
            // 프레임 전체의 투명 여백을 키에 포함하지 않는다. 원본 에셋은 변경하지 않는다.
            bool knownPlayer = actor.sprite.texture.name == "Player_Sprite_0";
            float visibleHeightRatio = knownPlayer ? 245f / 295f : 1f;
            actorHeight = actor.bounds.size.y * visibleHeightRatio;
            originalSprite = actor.sprite;
            animator = actor.GetComponent<Animator>();
            animatorWasEnabled = animator != null && animator.enabled;
            if (animator != null) animatorUpdateMode = animator.updateMode;
            var visual = new GameObject("OpeningActor");
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(
                originalSprite.bounds.min.x + originalSprite.bounds.size.x * (knownPlayer ? 150f / 295f : 0.5f),
                originalSprite.bounds.min.y + originalSprite.bounds.size.y * (knownPlayer ? 32f / 295f : 0f), 0);
            actor = visual.AddComponent<SpriteRenderer>();
            actor.sortingLayerID = playerRenderer.sortingLayerID;
            actor.sortingOrder = playerRenderer.sortingOrder;
            visual.SetActive(false);
            brain = view.GetComponent<CinemachineBrain>();
            brainWasEnabled = brain != null && brain.enabled;
            // 기존 카메라의 첫 프레임 계산 후 복귀 구도를 보관한다.
            flow = GameFlowController.EnsureExists();
            loadingId = flow.BeginLoading(); holding = true;
            HideInventory();
            yield return null;
            if (view == null || actor == null) yield break;
            cameraPosition = view.transform.position;
            cameraSize = view.orthographicSize;
            if (brain != null) brain.enabled = false;
            // 시트의 불투명 몸체를 측정한 발 중심/바닥과 기준 키(원본 픽셀 단위).
            // 한숨 입김은 몸체 측정에서 제외한다. 같은 시트 안에서는 키를 고정해 숙이는 동작을 보존한다.
            sigh = Frames(sighTexture, new[] { 263f, 240.5f, 223.5f, 209.5f }, 82f, 503f, true);
            resolve = Frames(resolveTexture, new[] { 273f, 279.5f, 279.5f, 279f }, 62f, 566f);
            hasPhoneStory=settings.phoneFrames!=null && settings.phoneFrames.Length==8 &&
                !Array.Exists(settings.phoneFrames,f=>f==null) && settings.walletPhone!=null && settings.newsPhone!=null;
            if(hasPhoneStory)
                foreach(var frame in settings.phoneFrames)frameReferenceHeights[frame]=settings.phoneReferenceHeightPixels/100f;
            else Debug.LogWarning("KitchenOpening: 휴대폰 참조 누락. 기존 한숨/결심 연출로 이어갑니다.");
            BuildUI();
            var closePosition = new Vector3(playerRenderer.bounds.center.x, playerRenderer.bounds.center.y + 0.4f, cameraPosition.z);
            float closeSize = Mathf.Max(1.3f, actorHeight * 0.9f);
            view.transform.position = closePosition;
            view.orthographicSize = closeSize;
            SetFrame(sigh[0]);
            var fryer = FindFirstObjectByType<CookAndRun.Cooking.FryerSystem>();
            float fryerX = fryer != null ? fryer.TutorialTargetPosition.x : playerStartPosition.x - 2f;
            float entranceX = fryerX < playerStartPosition.x - .5f ? fryerX : playerStartPosition.x - 2f;
            var entrance = new Vector3(entranceX, playerStartPosition.y, playerStartPosition.z);
            var walkingCameraPosition = new Vector3((entranceX + playerStartPosition.x) * .5f,
                closePosition.y, closePosition.z);
            float walkingCameraSize = Mathf.Max(closeSize,
                (playerStartPosition.x - entranceX) / Mathf.Max(.1f, view.aspect * 1.5f));
            playerTransform.position = entrance;
            view.transform.position = walkingCameraPosition;
            view.orthographicSize = walkingCameraSize;
            if (playerMovement != null) playerMovement.enabled = false;
            if (playerBody != null) playerBody.simulated = false;
            if (animator != null)
            {
                // A의 로딩 잠금은 Time.timeScale을 0으로 두므로 걷기 프레임만 실시간으로 재생한다.
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.enabled = true;
                animator.SetBool("isWalking", true);
                animator.SetFloat("SpeedY", .5f);
            }
            // 검정 로딩 뒤 주방이 밝아지기 시작하면 튀김기 쪽에서 천천히 걸어온다.
            if (GameplayLoadingBridge.IsTransitionActive)
            {
                while (GameplayLoadingBridge.IsTransitionActive &&
                    !CookAndRun.Presentation.SceneTransition.IsKitchenRevealActive) yield return null;
                yield return WalkToStart(entrance, playerStartPosition, walkingCameraPosition,
                    closePosition, walkingCameraSize, closeSize, 3f);
            }
            else yield return WalkToStart(entrance, playerStartPosition, walkingCameraPosition,
                closePosition, walkingCameraSize, closeSize, 1.6f);
            // 도착한 자리에서 기본 대기 자세로 잠깐 멈춘 뒤 대사와 연출을 시작한다.
            if (animator != null) animator.SetBool("isWalking", false);
            yield return WaitForPresentation(0.5f);
            if (animator != null) { animator.enabled = false; animator.updateMode = animatorUpdateMode; }
            playerRenderer.enabled = false;
            actor.gameObject.SetActive(true);
            if(hasPhoneStory)
            {
                Say(settings.checkLine, portraitArt.calm);
                yield return PhonePose(0);yield return PhonePose(1);yield return PhonePose(2);
                yield return WaitForPresentation(Mathf.Max(0,ReadSeconds(settings.checkLine,settings.checkSeconds)-PhoneSeconds(0)-PhoneSeconds(1)-PhoneSeconds(2)));
                Say(settings.balanceLine, portraitArt.surprised);
                yield return ShowPhone(settings.walletPhone,settings.walletReadSeconds);
                yield return PhonePose(3);yield return PhonePose(6);yield return PhonePose(7);
            }
            else Say(settings.balanceLine, portraitArt.surprised);
            SetFrame(sigh[0]); yield return WaitForPresentation(0.5f);
            SetFrame(sigh[1]); yield return WaitForPresentation(0.6f);
            SetFrame(sigh[2]); yield return WaitForPresentation(0.6f);
            SetFrame(sigh[3]); yield return WaitForPresentation(0.7f);
            yield return WaitForPresentation(Mathf.Max(0,ReadSeconds(settings.balanceLine,settings.balanceSeconds)-2.4f));
            Say(settings.sighLine, portraitArt.studying);
            yield return WaitForPresentation(ReadSeconds(settings.sighLine,settings.sighSeconds));
            Say(null);
            if(hasPhoneStory)
            {
                yield return PhonePose(0);yield return PhonePose(1);yield return PhonePose(2);yield return PhonePose(4);
                Say(settings.newsLine, portraitArt.speaking);
                yield return ShowPhone(settings.newsPhone, Mathf.Max(settings.newsReadSeconds, ReadSeconds(settings.newsLine, settings.newsSeconds)));
                SetFrame(settings.phoneFrames[5]);Say(settings.dreamLine, portraitArt.realization);
                yield return WaitForPresentation(ReadSeconds(settings.dreamLine,settings.dreamSeconds));
                Say(null);yield return PhonePose(6);yield return PhonePose(7);
            }
            SetFrame(resolve[0]);Say(settings.resolveLine, portraitArt.confident);
            yield return WaitForPresentation(ReadSeconds(settings.resolveLine,settings.resolveSeconds));
            Say(null);
            // 같은 공간의 배경 전체가 들어오도록 실제 카메라를 뒤로 이동한다.
            Bounds shop = ShopBounds();
            var widePosition = new Vector3(shop.center.x, shop.center.y, cameraPosition.z);
            float wideSize = Mathf.Max(shop.extents.y, shop.extents.x / Mathf.Max(0.1f, view.aspect)) * 1.03f;
            yield return MoveCamera(closePosition, closeSize, widePosition, wideSize, 2.5f);
            SetFrame(resolve[1]); notice.enabled=settings.orderExclamation!=null;
            PositionNotice();
            if (!skip) GameAudio.Play(SoundCue.OrderArrived);
            Say(settings.orderLine, portraitArt.surprised);
            yield return WaitForPresentation(ReadSeconds(settings.orderLine, 1.8f));
            notice.enabled=false;Say(null);
            // 가게 전경을 보여 준 뒤 마지막 결심은 표정과 동작이 읽히는 가까운 구도로 돌아온다.
            yield return MoveCamera(widePosition,wideSize,closePosition,closeSize,.7f);
            Say(settings.startLine, portraitArt.confident);
            SetFrame(resolve[2]); yield return WaitForPresentation(0.45f);
            SetFrame(resolve[3]); yield return WaitForPresentation(Mathf.Max(0,ReadSeconds(settings.startLine,settings.startSeconds)-.45f));
            Say(null);
            yield return MoveCamera(closePosition, closeSize, cameraPosition, cameraSize, 0.8f);
            yield return FinishSceneTransition();
            yield return ShowStageBanner();
            CompleteOpening();
        }

        private static IEnumerator FinishSceneTransition()
        {
            while (GameplayLoadingBridge.IsSceneSwitching || GameplayLoadingBridge.IsTransitionActive)
                yield return null;
        }

        private IEnumerator ShowStageBanner()
        {
            showingTitle = true;
            skipRing.SetVisible(false);
            actor.gameObject.SetActive(false);
            playerRenderer.sprite = originalSprite;
            playerRenderer.enabled = playerWasVisible;
            var banner = CookAndRun.Delivery.StageOpeningBanner.Create((RectTransform)canvas.transform, 0);
            yield return CookAndRun.Delivery.StageOpeningBanner.Present(banner);
        }

        private void CompleteOpening()
        {
            if (GameplayLoadingBridge.IsTutorialMode) GameplayLoadingBridge.ConfirmTutorialBriefing();
            Restore();
            skipRing.SetVisible(false);
            blocker.raycastTarget = false;
            // 첫 주문도 이후 조리 중 사용할 왼쪽 위 주문 요청사항 버튼으로 확인한다.
            var run=CookAndRun.Delivery.Stage1Run.Instance;
            receipt=run!=null&&run.hud!=null?run.hud.orders:null;
            if(receipt!=null) {
                receipt.onClick.AddListener(CheckOrder);
                CookAndRun.Delivery.Stage1HUD.OpeningOrderReady = true;
            }
            // 첫 주문 데이터는 미정: 확인 동작만 연결하고 임의의 레시피/보상을 지급하지 않는다.
        }

        private static float ReadSeconds(string line,float minimum)=>Mathf.Max(minimum,0.6f + (line??"").Length/10f);
        private float PhoneSeconds(int frame)=>settings.phoneFrameSeconds!=null && frame<settings.phoneFrameSeconds.Length?Mathf.Max(0,settings.phoneFrameSeconds[frame]):.35f;
        private IEnumerator PhonePose(int frame)
        {
            SetFrame(settings.phoneFrames[frame]);yield return WaitForPresentation(PhoneSeconds(frame));
        }
        private IEnumerator ShowPhone(Sprite sprite,float readSeconds)
        {
            phoneScreen.sprite=sprite;phoneCut.gameObject.SetActive(true);
            yield return FadePhone(0,1);
            yield return WaitForPresentation(readSeconds);
            yield return FadePhone(1,0);
            phoneCut.gameObject.SetActive(false);
        }
        private IEnumerator FadePhone(float from,float to)
        {
            float elapsed=0;phoneCut.alpha=from;
            while(!skip && elapsed<settings.phoneFadeSeconds)
            {
                if(!GameplayLoadingBridge.IsSystemMenuOpen)elapsed+=Time.unscaledDeltaTime * StorySpeed;
                phoneCut.alpha=Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,elapsed/Mathf.Max(.001f,settings.phoneFadeSeconds)));
                yield return null;
            }
            phoneCut.alpha=to;
        }

        private IEnumerator WaitForPresentation(float seconds)
        {
            float elapsed = 0;
            while (!skip && elapsed < seconds)
            {
                if (!GameplayLoadingBridge.IsSystemMenuOpen) elapsed += Time.unscaledDeltaTime * StorySpeed;
                yield return null;
            }
        }

        private IEnumerator WalkToStart(Vector3 from, Vector3 to, Vector3 cameraFrom,
            Vector3 cameraTo, float sizeFrom, float sizeTo, float seconds)
        {
            float elapsed = 0f;
            while (!skip && elapsed < seconds)
            {
                if (!GameplayLoadingBridge.IsSystemMenuOpen) elapsed += Time.unscaledDeltaTime * StorySpeed;
                float t = Mathf.Clamp01(elapsed / seconds);
                playerTransform.position = Vector3.Lerp(from, to, t);
                view.transform.position = Vector3.Lerp(cameraFrom, cameraTo, t);
                view.orthographicSize = Mathf.Lerp(sizeFrom, sizeTo, t);
                yield return null;
            }
            playerTransform.position = to;
            view.transform.position = cameraTo;
            view.orthographicSize = sizeTo;
        }

        private Sprite[] Frames(Texture2D texture, float[] footCenters, float footY, float referenceHeight,
            bool hideFinalBreath = false)
        {
            var frames = new Sprite[4];
            float width = texture.width / 4f;
            for (int i = 0; i < 4; i++)
            {
                // 가져오기 해상도가 바뀌어도 원본 2172×724 기준 비율을 유지한다.
                frames[i] = MakeSprite(texture, new Rect(i * width, 0, width, texture.height),
                    new Vector2(footCenters[i] / 543f, footY / 724f));
                if (hideFinalBreath && i == 3) HideBreathWithoutCroppingHat(frames[i], width, texture.height);
                frameReferenceHeights.Add(frames[i], referenceHeight / 724f * texture.height / 100f);
            }
            return frames;
        }
        private static void HideBreathWithoutCroppingHat(Sprite sprite, float width, float height)
        {
            // 마지막 칸의 입김은 오른쪽 중간에만 있다. 위쪽 모자는 전체 폭을 유지한다.
            // OverrideGeometry의 좌표는 피벗 기준 월드 단위가 아니라 스프라이트 사각형의 픽셀 좌표다.
            float left=1f,bottom=1f,right=width-1f,top=height-1f;
            float breathLeft=width*390f/543f;
            float breathBottom=height*200f/724f;
            float breathTop=height*345f/724f;
            var vertices = new Vector2[]
            {
                new(left, bottom), new(right, bottom), new(left, breathBottom), new(right, breathBottom),
                new(left, breathBottom), new(breathLeft, breathBottom), new(left, breathTop), new(breathLeft, breathTop),
                new(left, breathTop), new(right, breathTop), new(left, top), new(right, top)
            };
            sprite.OverrideGeometry(vertices, new ushort[]
            {
                0, 2, 1, 1, 2, 3, 4, 6, 5, 5, 6, 7, 8, 10, 9, 9, 10, 11
            });
        }
        private Sprite MakeSprite(Texture2D texture, Rect rect, Vector2 pivot)
        {
            var sprite = Sprite.Create(texture, rect, pivot, 100, 0, SpriteMeshType.FullRect);
            ownedSprites.Add(sprite); return sprite;
        }
        private void SetFrame(Sprite sprite)
        {
            actor.sprite = sprite; actor.flipX = false;
            float scale = actorHeight / frameReferenceHeights[sprite];
            // 부모의 비균등 스케일을 상쇄하고 x/y에 같은 월드 배율을 적용한다.
            Vector3 parentScale = actor.transform.parent.lossyScale;
            actor.transform.localScale = new Vector3(scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                scale / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1);
        }
        private void HideInventory()
        {
            // Canvas만 숨겨 보관함 데이터, 구독, 기존 활성 상태를 그대로 유지한다.
            foreach (var inventory in FindObjectsByType<CookAndRun.Cooking.KitchenInventoryView>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (inventory.gameObject.scene != gameObject.scene) continue;
                foreach (var hud in inventory.GetComponentsInChildren<Canvas>(true))
                {
                    if (inventoryVisibility.ContainsKey(hud)) continue;
                    inventoryVisibility.Add(hud, hud.enabled);
                    hud.enabled = false;
                }
            }
        }
        private Bounds ShopBounds()
        {
            foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if (renderer.gameObject.scene == gameObject.scene && renderer.name == "Kitchen" && renderer.sprite != null)
                    return renderer.bounds;
            return new Bounds(cameraPosition + Vector3.forward * 10, new Vector3(cameraSize * 2 * view.aspect, cameraSize * 2, 0));
        }
        private IEnumerator MoveCamera(Vector3 from, float fromSize, Vector3 to, float toSize, float duration)
        {
            float elapsed = 0;
            while (!skip && elapsed < duration)
            {
                if (GameplayLoadingBridge.IsSystemMenuOpen) { yield return null; continue; }
                elapsed += Time.unscaledDeltaTime * StorySpeed;
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / duration));
                view.transform.position = Vector3.Lerp(from, to, t);
                view.orthographicSize = Mathf.Lerp(fromSize, toSize, t);
                yield return null;
            }
            view.transform.position = to;
            view.orthographicSize = toSize;
        }
        private void BuildUI()
        {
            font = CookAndRun.Delivery.DeliveryReadableStyle.GameFont;
            var ui = new GameObject("OpeningCanvas", typeof(RectTransform));
            ui.transform.SetParent(transform, false);
            canvas = ui.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
            ui.AddComponent<GraphicRaycaster>();
            var scaler = ui.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            blocker = Rect("InputBlocker", ui.transform, Vector2.one * 0.5f, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            blocker.rectTransform.anchorMin = Vector2.zero; blocker.rectTransform.anchorMax = Vector2.one;
            blocker.color = Color.clear;
            portraitArt = Resources.Load<GuidedTutorialArt>("GuidedTutorialArt");
            dialogueCard = TutorialPortraitDialogue.Create(ui.transform, "OpeningDialogueCard");
            skipRing = CutsceneSkipRing.Create((RectTransform)ui.transform, font);
            var exclamation=new GameObject("FirstOrderExclamation");exclamation.transform.SetParent(transform,false);
            notice=exclamation.AddComponent<SpriteRenderer>();notice.sprite=settings.orderExclamation;
            notice.sortingLayerID=actor.sortingLayerID;notice.sortingOrder=actor.sortingOrder+1;notice.enabled=false;
            // 대사창 윗변과 화면 오른쪽 사이에 원본 비율로 휴대폰만 띄운다.
            var phoneRoot=Rect("TutorialPhoneCut",ui.transform,Vector2.one*.5f,Vector2.zero,Vector2.zero);
            phoneRoot.anchorMin = new Vector2(.63f, 0);
            phoneRoot.anchorMax = new Vector2(.98f, .97f);
            var speech = (RectTransform)dialogueCard.transform;
            phoneRoot.offsetMin = new Vector2(0, speech.anchoredPosition.y + speech.rect.height + 16);
            phoneRoot.offsetMax = Vector2.zero;
            phoneCut = phoneRoot.gameObject.AddComponent<CanvasGroup>();
            phoneCut.alpha = 0;
            phoneCut.blocksRaycasts = false;
            var phone=Rect("TutorialPhoneScreen",phoneRoot,Vector2.one*.5f,Vector2.zero,Vector2.zero);
            phoneScreen=phone.gameObject.AddComponent<Image>();phoneScreen.preserveAspect=true;phoneScreen.raycastTarget=false;
            var fit=phone.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=2f/3f;
            phoneRoot.gameObject.SetActive(false);
            skipRing.transform.parent.SetAsLastSibling();
            Say(null);
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        private void Say(string text, Texture2D face = null)
        {
            if (string.IsNullOrEmpty(text))
            {
                dialogueCard.gameObject.SetActive(false);
                return;
            }
            dialogueCard.Show(text, face);
        }
        /// <summary>프론트 입력 담당: 오프닝 중 호출. 인자/반환 없음. 현재 화면을 짧게 페이드 아웃/인한 뒤 연출을 건너뛴다. 전환 중 중복/시스템 메뉴 요청은 무시하고 첫 주문 확인은 유지한다.</summary>
        public void Skip()
        {
            if (!holding || restored || skip || showingTitle || GameplayLoadingBridge.IsSystemMenuOpen) return;
            if (blocker == null) return;
            skip = true;
            // 걷기는 별도 Animator에서 재생되므로 스토리 코루틴과 함께 바로 멈춘다.
            StopAllCoroutines();
            if (animator != null) animator.enabled = false;
            StartCoroutine(SkipToFirstOrder());
        }
        private IEnumerator SkipToFirstOrder()
        {
            skipRing.SetVisible(false);
            blocker.transform.SetAsLastSibling();
            yield return FadeSkip(0, 1, .25f);
            Say(null);
            phoneCut.alpha = 0;
            phoneCut.gameObject.SetActive(false);
            notice.enabled = false;
            playerTransform.position = playerStartPosition;
            view.transform.position = cameraPosition;
            view.orthographicSize = cameraSize;
            actor.gameObject.SetActive(false);
            playerRenderer.sprite = originalSprite;
            playerRenderer.enabled = playerWasVisible;
            if (animator != null && animatorWasEnabled)
            {
                animator.updateMode = animatorUpdateMode;
                animator.enabled = true;
                animator.Rebind();
                animator.Update(0);
            }
            // 주방 로딩이 먼저 끝나야 첫 주문을 받을 수 있다.
            yield return FinishSceneTransition();
            yield return FadeSkip(1, 0, .4f);
            yield return ShowStageBanner();
            // 화면이 밝아질 때까지 기존 로딩 잠금을 유지해 이동/첫 주문 입력을 차단한다.
            CompleteOpening();
        }
        private IEnumerator FadeSkip(float from, float to, float seconds)
        {
            float elapsed = 0;
            blocker.color = new Color(0, 0, 0, from);
            while (elapsed < seconds)
            {
                if (GameplayLoadingBridge.IsSystemMenuOpen) { yield return null; continue; }
                elapsed += Time.unscaledDeltaTime;
                blocker.color = new Color(0, 0, 0,
                    Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / seconds))));
                yield return null;
            }
            blocker.color = new Color(0, 0, 0, to);
        }
        private void Update()
        {
            if (skipRing != null && skipRing.PollWhile(holding && !restored && !skip && !showingTitle)) Skip();
        }
        private void LateUpdate()=>PositionNotice();
        private void PositionNotice()
        {
            if(notice==null || !notice.enabled || notice.sprite==null || actor==null)return;
            // 투명 여백을 포함한 actor.bounds.max 대신 실제 몸체 키와 발 위치를 사용한다.
            notice.transform.position=actor.transform.position+new Vector3(settings.orderExclamationOffset.x,settings.orderExclamationOffset.y,0)*actorHeight;
            notice.transform.localScale=Vector3.one*(actorHeight*settings.orderExclamationHeight/notice.sprite.bounds.size.y);
        }
        private void CheckOrder()
        {
            if (IsOrderChecked) return;
            IsOrderChecked = true;
            if(receipt!=null)receipt.onClick.RemoveListener(CheckOrder);
            CookAndRun.Delivery.Stage1HUD.OpeningOrderPending = false;
            CookAndRun.Delivery.Stage1HUD.OpeningOrderReady = false;
            skipRing.SetVisible(false);
            OrderChecked?.Invoke();
            var run=CookAndRun.Delivery.Stage1Run.Instance;
            if(run!=null && run.hud!=null) {
                run.hud.OpenOrders();
                if(canvas!=null)canvas.gameObject.SetActive(false);
            }
        }
        private void Restore()
        {
            if (restored) return; restored = true;
            if(notice!=null)notice.enabled=false;
            if (playerTransform != null) playerTransform.position = playerStartPosition;
            if (playerBody != null) playerBody.simulated = bodyWasSimulated;
            if (playerMovement != null) playerMovement.enabled = movementWasEnabled;
            foreach (var entry in inventoryVisibility)
                if (entry.Key != null) entry.Key.enabled = entry.Value;
            inventoryVisibility.Clear();
            if (actor != null && actor != playerRenderer) actor.gameObject.SetActive(false);
            if (playerRenderer != null) playerRenderer.enabled = playerWasVisible;
            if (animator != null) { animator.updateMode = animatorUpdateMode; animator.enabled = animatorWasEnabled; }
            if (view != null && cameraSize > 0) { view.transform.position = cameraPosition; view.orthographicSize = cameraSize; }
            if (brain != null) brain.enabled = brainWasEnabled;
            if (holding && flow != null) flow.EndLoading(loadingId);
            holding = false;
        }
        private void OnDisable() { if(receipt!=null)receipt.onClick.RemoveListener(CheckOrder); CookAndRun.Delivery.Stage1HUD.OpeningOrderPending = false; CookAndRun.Delivery.Stage1HUD.OpeningOrderReady = false; StopAllCoroutines(); Restore(); if (canvas != null) canvas.gameObject.SetActive(false); }
        private void OnDestroy()
        {
            foreach (var sprite in ownedSprites) if (sprite != null) Destroy(sprite);
            // 공용 Resources 글꼴은 다른 화면도 사용하므로 파괴하지 않는다.
        }
    }
}
