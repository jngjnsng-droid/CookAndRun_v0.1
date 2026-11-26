using System.Collections;
using System.Collections.Generic;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace CookAndRun.Opening
{
    /// <summary>프론트 전용: 선택 화면 1번으로 예약된 주방 진입만 재생한다. 기존 배경/플레이어는 보존한다.</summary>
    public sealed class Stage1Opening : MonoBehaviour
    {
        [Tooltip("Resources/Stage1OpeningSettings. 재생 수치와 실제 분할 Sprite 참조를 이 에셋에서 조절한다.")]
        [SerializeField] Stage1OpeningSettings settings;
        Stage1Run run;
        Camera view;
        CinemachineBrain brain;
        PlayerMovement movement;
        SpriteRenderer player, actor, effect;
        Animator animator;
        Rigidbody2D body;
        bool brainEnabled, movementEnabled, playerEnabled, animatorEnabled, bodySimulated;
        Vector3 cameraPosition;
        float cameraSize, actorHeight;
        int attempt;
        bool captured, completed, released, skip;
        GameObject presentation;
        Image bubble, banner;
        Text dialogue;
        CanvasGroup bannerGroup;
        CanvasGroup invoiceGroup;
        Image invoice, stampTool, stampImpact;
        AudioSource audioSource;
        Sprite bubbleSprite;
        readonly Dictionary<Canvas, bool> inventoryCanvases = new Dictionary<Canvas, bool>();
        readonly Dictionary<Canvas, bool> titleCanvases = new Dictionary<Canvas, bool>();
        bool showingTitle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Kitchen" || !GameplayLoadingBridge.IsStage1OpeningPending) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<Stage1Opening>(true) != null) return;
            var go = new GameObject("Stage1Opening");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<Stage1Opening>();
        }

        void Update()
        {
            if (captured && !released && !GameplayLoadingBridge.IsSystemMenuOpen &&
                Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Skip();
        }
        /// <summary>프론트 입력 담당: 연출 중 호출. 인자/반환 없음. 기존 복원 및 완료 경로로 진행하며 중복 보상을 지급하지 않는다.</summary>
        public void Skip() { if (captured && !released) skip = true; }

        IEnumerator Start()
        {
            if (!GameplayLoadingBridge.IsStage1OpeningPending) { Destroy(gameObject); yield break; }
            attempt = GameplayLoadingBridge.Stage1OpeningToken;
            settings = settings != null ? settings : Resources.Load<Stage1OpeningSettings>("Stage1OpeningSettings");
            movement = FindFirstObjectByType<PlayerMovement>();
            view = Camera.main;
            player = movement != null ? movement.GetComponent<SpriteRenderer>() : null;
            if (settings == null || player == null || player.sprite == null ||
                view == null || settings.characterFrames == null || settings.characterFrames.Length != 12 ||
                System.Array.Exists(settings.characterFrames, frame => frame == null) || settings.tutorialBubble == null || settings.stageBanner == null ||
                settings.invoice == null || settings.overdueInvoice == null || settings.stampTool == null)
            {
                Debug.LogError("Stage1Opening: 필수 연출 참조가 없어 기존 주문 시작으로 연결합니다.", this);
                while (GameplayLoadingBridge.IsSceneLoading || GameplayLoadingBridge.IsTransitionActive) yield return null;
                run = Stage1Run.Instance; if (run != null) run.EnsureStarted();
                attempt = GameplayLoadingBridge.Stage1OpeningToken;
                Release(); Destroy(gameObject); yield break;
            }
            // Cinemachine의 마지막 추적 구도가 계산된 후 저장한다.
            yield return null;
            Capture();
            // 검정 로딩 아래에서 튜토리얼과 같은 인물 구도를 준비한다. 밝아진 뒤 순간적으로 줌하지 않는다.
            view.transform.position = ClosePosition(); view.orthographicSize = CloseSize();
            try
            {
                while (GameplayLoadingBridge.IsSceneLoading || GameplayLoadingBridge.IsTransitionActive) yield return null;
                run = Stage1Run.Instance; if (run != null) run.EnsureStarted();
                attempt = GameplayLoadingBridge.Stage1OpeningToken;
                if (run != null && !run.IsTutorial && run.Batch != null) yield return Play();
            }
            finally { Restore(); Release(); }
            completed = true;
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
            presentation = new GameObject("Stage1Presentation"); presentation.transform.SetParent(transform, false);
            actor = Visual("RentChef", foot, player.sortingOrder);
            float scale = actorHeight * 100f / Mathf.Max(1, settings.referenceHeightPixels) * settings.characterScale;
            actor.transform.localScale = Vector3.one * scale;
            actor.sprite = settings.characterFrames[0]; actor.enabled = true;
            effect = Visual("OpeningEffect", foot, player.sortingOrder + 3); effect.enabled = false;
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
            Vector3 close = ClosePosition(); float closeSize = CloseSize();
            Bounds shop = ShopBounds();
            Vector3 wide = new Vector3(shop.center.x, shop.center.y, cameraPosition.z);
            float wideSize = Mathf.Max(shop.extents.y, shop.extents.x / Mathf.Max(.1f, view.aspect)) * settings.overviewPadding;
            yield return StampInvoice();
            yield return Animate(settings.openingHoldSeconds, null);
            Say(settings.worryLine);
            for (int i = 0; i < 8; i++)
            {
                actor.sprite = settings.characterFrames[i];
                int frame = i;
                yield return Animate(FrameSeconds(i), t =>
                {
                    bool sighing = frame >= 5 && frame <= 6 && settings.sighFrames != null && settings.sighFrames.Length > 0;
                    var sprite = sighing ? settings.sighFrames[Mathf.Min(settings.sighFrames.Length - 1, (frame - 5) * 2 + (int)(t * 2))] : null;
                    // 입김 꼬리는 입 쪽(왼쪽), 구름은 바깥쪽(오른쪽)으로 향하게 한다.
                    // 작은→큰 프레임의 원래 크기 비율을 유지하며 입에서 멀어지게 재생한다.
                    float breathT = Mathf.Clamp01((frame - 5 + t) / 2);
                    var largestBreath = sighing ? settings.sighFrames[settings.sighFrames.Length - 1] : null;
                    float referenceHeight = largestBreath != null ? largestBreath.bounds.size.y : 1;
                    float breathHeight = sprite != null ? actorHeight * .22f * sprite.bounds.size.y / Mathf.Max(.001f, referenceHeight) : 0;
                    effect.flipX = sighing;
                    ShowEffect(sprite, actor.transform.position + new Vector3(actorHeight * Mathf.Lerp(.38f, .6f, breathT), actorHeight * .42f), breathHeight, sighing);
                    effect.color = new Color(1, 1, 1, 1 - Mathf.InverseLerp(.7f, 1, breathT));
                });
            }
            Say(settings.resolveLine); effect.enabled = false; effect.flipX = false; effect.color = Color.white;
            float resolveElapsed = 0, resolveDuration = 0;
            for (int i = 8; i < 12; i++) resolveDuration += FrameSeconds(i);
            for (int i = 8; i < 12; i++)
            {
                actor.sprite = settings.characterFrames[i];
                if (i == 10) PlaySound(settings.resolveSound);
                int frame = i;
                float frameStart = resolveElapsed, duration = FrameSeconds(i);
                yield return Animate(duration, t =>
                {
                    float cameraT = Mathf.SmoothStep(0, 1, (frameStart + t * duration) / resolveDuration);
                    view.transform.position = Vector3.Lerp(close, wide, cameraT);
                    view.orthographicSize = Mathf.Lerp(closeSize, wideSize, cameraT);
                    ShowEffect(settings.sparkle, actor.transform.position + new Vector3(actorHeight * .46f, actorHeight * .8f),
                        actorHeight * .2f, frame == 10);
                });
                resolveElapsed += duration;
            }
            Say(null); effect.enabled = false;
            yield return Animate(settings.returnCameraSeconds, t =>
            {
                float eased = Mathf.SmoothStep(0, 1, t);
                view.transform.position = Vector3.Lerp(wide, cameraPosition, eased);
                view.orthographicSize = Mathf.Lerp(wideSize, cameraSize, eased);
            });
            RestoreActor(); // 같은 발 위치/몸체 크기에서 실제 플레이어로 전환한다. 입력 잠금은 배너 종료까지 유지.
            showingTitle = true;
            HideTitleUI();
            banner.gameObject.SetActive(true); bannerGroup.alpha = 1;
            yield return Animate(settings.bannerHoldSeconds, null);
            yield return Animate(settings.bannerFadeSeconds, t => bannerGroup.alpha = 1 - t);
            banner.gameObject.SetActive(false);
            RestoreTitleUI();
        }

        void LateUpdate()
        {
            // HUD가 같은 프레임에 다시 켜지거나 새 Canvas가 생겨도 이름 화면은 유지한다.
            if (showingTitle) HideTitleUI();
        }

        void HideTitleUI()
        {
            var titleCanvas = banner.GetComponentInParent<Canvas>();
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas == titleCanvas) continue;
                if (!titleCanvases.ContainsKey(canvas)) titleCanvases.Add(canvas, canvas.enabled);
                canvas.enabled = false;
            }
        }

        void RestoreTitleUI()
        {
            showingTitle = false;
            foreach (var pair in titleCanvases) if (pair.Key != null) pair.Key.enabled = pair.Value;
            titleCanvases.Clear();
        }

        IEnumerator StampInvoice()
        {
            // 카메라는 인물 구도에 고정한다. 종이/도장 UI만 움직여 구도 전환이 튀지 않게 한다.
            bool stamped = false;
            // 종이가 페이드 중부터 노출되어 오래 기다리는 느낌이 나지 않게, 실제 재생 때만 연다.
            actor.enabled = false;
            invoiceGroup.gameObject.SetActive(true); invoiceGroup.alpha = 1;
            float lead = Mathf.Max(0, settings.stampWaitSeconds);
            float impactAt = lead + Mathf.Max(.01f, settings.stampDescentSeconds);
            float totalSeconds = Mathf.Max(settings.stampSeconds, impactAt + .5f);
            float liftAt = impactAt + .1f, liftEnd = liftAt + .22f;
            Vector2 impactPosition = new Vector2(40, 45);
            yield return Animate(totalSeconds, t =>
            {
                float seconds = t * totalSeconds;
                float descent = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lead, impactAt, seconds));
                stampTool.gameObject.SetActive(seconds >= lead && seconds < liftEnd);
                stampTool.rectTransform.anchoredPosition = seconds < liftAt
                    ? Vector2.Lerp(new Vector2(160, 350), impactPosition, descent)
                    : Vector2.Lerp(impactPosition, impactPosition + new Vector2(70, 130), Mathf.InverseLerp(liftAt, liftEnd, seconds));
                stampTool.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1, descent);
                stampTool.color = new Color(1, 1, 1, seconds < liftAt ? 1 : 1 - Mathf.InverseLerp(liftAt, liftEnd, seconds));
                if (seconds >= impactAt && !stamped)
                {
                    stamped = true; invoice.sprite = settings.overdueInvoice;
                    PlaySound(settings.stampSound);
                }
                stampImpact.gameObject.SetActive(settings.stampImpact != null && seconds >= impactAt && seconds < impactAt + .12f);
                // 짧은 눌림만 주고 미납 표시가 찍힌 종이는 제자리에 남긴다.
                invoice.rectTransform.localScale = Vector3.one * (seconds >= impactAt && seconds < impactAt + .1f
                    ? Mathf.Lerp(1.025f, 1, Mathf.InverseLerp(impactAt, impactAt + .1f, seconds)) : 1);
                invoiceGroup.alpha = t < .8f ? 1 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.8f, 1, t));
            });
            invoiceGroup.gameObject.SetActive(false);
            actor.enabled = true;
        }

        Vector3 ClosePosition() => new Vector3(player.bounds.center.x, player.bounds.center.y + .4f, cameraPosition.z);
        float CloseSize() => Mathf.Max(1.3f, actorHeight * settings.characterCameraHeight);
        Bounds ShopBounds()
        {
            foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if (renderer.gameObject.scene == gameObject.scene && renderer.name == "Kitchen" && renderer.sprite != null) return renderer.bounds;
            return new Bounds(cameraPosition, new Vector3(cameraSize * 2 * view.aspect, cameraSize * 2, 0));
        }

        float FrameSeconds(int i) => settings.frameSeconds != null && i < settings.frameSeconds.Length ? Mathf.Max(.01f, settings.frameSeconds[i]) : .2f;
        IEnumerator Animate(float seconds, System.Action<float> update)
        {
            float elapsed = 0;
            update?.Invoke(0);
            while (!skip && elapsed < Mathf.Max(0, seconds))
            {
                if (!GameplayLoadingBridge.IsSystemMenuOpen && Time.timeScale > 0)
                { elapsed += Time.unscaledDeltaTime; update?.Invoke(Mathf.Clamp01(elapsed / Mathf.Max(.001f, seconds))); }
                yield return null;
            }
            update?.Invoke(1);
        }
        void PlaySound(AudioClip clip) { if (!skip && clip != null && audioSource != null) audioSource.PlayOneShot(clip); }
        SpriteRenderer Visual(string name, Vector3 position, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(presentation.transform, false); go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sortingLayerID = player.sortingLayerID; renderer.sortingOrder = order;
            return renderer;
        }
        static void FitHeight(SpriteRenderer renderer, float height)
        {
            if (renderer.sprite != null) renderer.transform.localScale = Vector3.one * height / renderer.sprite.bounds.size.y;
        }
        void ShowEffect(Sprite sprite, Vector3 position, float height, bool visible)
        {
            effect.enabled = visible && sprite != null;
            if (!effect.enabled) return;
            effect.sprite = sprite; effect.transform.position = position; FitHeight(effect, height);
        }
        void BuildUI()
        {
            var root = Rect("Stage1OpeningCanvas", presentation.transform, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            var canvas = root.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1000;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var blocker = Rect("InputBlocker", root, Vector2.one * .5f, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            blocker.rectTransform.anchorMin = Vector2.zero; blocker.rectTransform.anchorMax = Vector2.one;
            blocker.color = Color.clear;
            var invoiceRoot = Rect("RentInvoicePresentation", root, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            invoiceGroup = invoiceRoot.gameObject.AddComponent<CanvasGroup>();
            var shade = Rect("InvoiceBackdrop", invoiceRoot, Vector2.one * .5f, Vector2.zero, new Vector2(5000, 5000)).gameObject.AddComponent<Image>();
            shade.color = new Color(0, 0, 0, .18f); shade.raycastTarget = false;
            invoice = Rect("RentInvoice", invoiceRoot, Vector2.one * .5f, new Vector2(0, -20), settings.invoiceSize).gameObject.AddComponent<Image>();
            invoice.sprite = settings.invoice; invoice.preserveAspect = true; invoice.raycastTarget = false;
            stampTool = Rect("RentStampTool", invoice.transform, Vector2.one * .5f, new Vector2(160, 350), new Vector2(225, 240)).gameObject.AddComponent<Image>();
            stampTool.sprite = settings.stampTool; stampTool.preserveAspect = true; stampTool.raycastTarget = false; stampTool.gameObject.SetActive(false);
            stampImpact = Rect("RentStampImpact", invoice.transform, Vector2.one * .5f, new Vector2(0, 200), new Vector2(170, 105)).gameObject.AddComponent<Image>();
            stampImpact.sprite = settings.stampImpact; stampImpact.preserveAspect = true; stampImpact.raycastTarget = false; stampImpact.gameObject.SetActive(false);
            invoiceRoot.gameObject.SetActive(false);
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
            CutsceneSpeechLayout.Attach(bubble,dialogue,()=>actor,()=>view);
            banner = Rect("Stage1Banner", root, new Vector2(.5f, 1), settings.bannerPosition, settings.bannerSize).gameObject.AddComponent<Image>();
            banner.rectTransform.pivot = new Vector2(.5f, 1);
            banner.sprite = settings.stageBanner; banner.preserveAspect = true; banner.raycastTarget = false;
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>(); banner.gameObject.SetActive(false);
            Say(null);
        }
        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        void Say(string line) { if (bubble != null) bubble.gameObject.SetActive(!string.IsNullOrEmpty(line)); if (dialogue != null) dialogue.text = DeliveryReadableStyle.DisplayText(line); }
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
            RestoreTitleUI();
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
            if (released) return;
            released = true;
            // 이미 준비된 묶음은 건드리지 않는다. OnDisable/finally의 중복 호출도 무해하다.
            GameplayLoadingBridge.CompleteStage1Opening(attempt);
        }
        void OnDisable()
        {
            StopAllCoroutines(); Restore();
            if (!completed) Release();
        }
        void OnDestroy() { if (bubbleSprite != null) Destroy(bubbleSprite); }
    }
}
