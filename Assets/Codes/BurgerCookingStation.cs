using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Cooking
{
    /// <summary>기존 근접/F 입력 조건을 공유하는 햄버거 조리 장소. 진입 시에는 패티를 소비하지 않는다.</summary>
    public sealed class BurgerCookingStation : MonoBehaviour, ICookingInteraction
    {
        private Transform player;
        private BurgerCookingConfig config;
        private PattyTrayStock stock;
        private SpriteRenderer prompt;
        private GameRuleUI[] ruleWindows;
        private Vector2 interactionPoint;
        private bool inputBlocked;
        private Vector3 tutorialTarget;
        /// <summary>튜토리얼 프론트가 중복 안내를 숨길 때 읽는 기존 F 표시. 실제 입력 판정은 변경하지 않는다.</summary>
        public SpriteRenderer TutorialPrompt => prompt;
        /// <summary>튜토리얼 프론트의 조립대 화살표용 실제 월드 위치. 입력/재고는 변경하지 않는다.</summary>
        public Vector3 TutorialTargetPosition => tutorialTarget;
        /// <summary>프론트가 읽는 실제 조립대 근접 여부. 설치 전에는 false다.</summary>
        public bool IsTutorialInRange => player!=null&&config!=null&&((Vector2)player.position-interactionPoint).sqrMagnitude<=config.interactionDistance*config.interactionDistance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSetup()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(scene.name)) return;
            if (CookAndRun.Progression.GameplayLoadingBridge.IsStage5KitchenScene(scene.name)) CookAndRun.Stage5.Stage5KitchenPresentation.Prepare(scene);
            var settings = Resources.Load<BurgerCookingConfig>("BurgerCookingConfig");
            if (settings == null) return;
            PlayerMovement character = null;
            SpriteRenderer background = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<BurgerCookingStation>(true) != null) return;
                if (character == null) character = root.GetComponentInChildren<PlayerMovement>(true);
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (renderer.name == "Kitchen") background = renderer;
            }
            if (character == null || background == null || background.sprite == null) return;
            var station = new GameObject("BurgerCookingStation");
            SceneManager.MoveGameObjectToScene(station, scene);
            station.AddComponent<BurgerCookingStation>().Initialize(character.transform, background, settings);
        }

        /// <summary>설치 담당이 Kitchen 로드 직후 한 번 호출. 원본 씬을 바꾸지 않고 안내와 현재 트레이 개수를 연결한다.</summary>
        public void Initialize(Transform character, SpriteRenderer background, BurgerCookingConfig settings)
        {
            if (CookAndRun.Progression.GameplayLoadingBridge.IsStage5KitchenScene(gameObject.scene.name)) { settings = Object.Instantiate(settings); settings.preparationPoint = new Vector2(1060, 310); gameObject.AddComponent<CookAndRun.Stage5.Stage5OwnedConfig>().asset = settings; }
            player = character;
            config = settings;
            stock = PattyTrayStock.Instance;
            ruleWindows = FindObjectsByType<GameRuleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Bounds bounds = background.sprite.bounds;
            Vector3 local = new Vector3(bounds.min.x + bounds.size.x * config.preparationPoint.x / 2048,
                bounds.min.y + bounds.size.y * config.preparationPoint.y / 682, 0);
            Vector3 position = background.transform.TransformPoint(local);
            interactionPoint = new Vector2(position.x, player.position.y);tutorialTarget=position;
            prompt = new GameObject("Making_Burger_UI").AddComponent<SpriteRenderer>();
            prompt.transform.SetParent(transform, false);
            prompt.sprite = config.makingBurgerUI;
            prompt.sortingLayerID = background.sortingLayerID;
            prompt.sortingOrder = 30;
            if (prompt.sprite != null)
                prompt.transform.localScale = Vector3.one * (KitchenFoodSprites.InteractionPromptScale(prompt.sprite));
            prompt.transform.position = position + config.promptOffset -
                Vector3.Scale(prompt.sprite != null ? prompt.sprite.bounds.center : Vector3.zero, prompt.transform.localScale);
            Subscribe();
            RefreshPrompt();
        }

        /// <summary>공유 F 담당이 읽는 거리 제곱(월드 단위²). 차단/범위 밖이면 양의 무한대다.</summary>
        public float InteractionDistanceSquared
        {
            get
            {
                if (!CanInteract()) return float.PositiveInfinity;
                float distance = ((Vector2)player.position - interactionPoint).sqrMagnitude;
                return distance <= config.interactionDistance * config.interactionDistance
                    ? distance : float.PositiveInfinity;
            }
        }

        /// <summary>버튼 표시 담당이 매 프레임 읽는다. 근접·최단 거리·기존 입력 허용 조건을 모두 만족해야 true다.</summary>
        public bool CanEnterBurger => !float.IsPositiveInfinity(InteractionDistanceSquared) && GrillInteractionInput.IsNearest(this);

        private bool CanInteract()
        {
            if (GameplayLoadingBridge.IsTutorialMode && (GameplayLoadingBridge.GuideStep != TutorialGuideStep.AssembleBurger ||
                CookAndRun.Delivery.Stage1HUD.ReadingChefDialogue)) return false;
            if (player != null && !CookAndRun.Stage5.Stage5KitchenPresentation.CanUseKitchenAt(player.position)) return false;
            if (!isActiveAndEnabled || config == null || stock == null || player == null ||
                !player.gameObject.activeInHierarchy || inputBlocked || BurgerAssemblyOverlay.BlocksKitchenInput || Time.timeScale <= 0 ||
                Input.GetKeyDown(KeyCode.Escape)) return false;
            var flow = GameFlowController.Instance;
            if (flow != null && flow.IsLoading) return false;
            if (ruleWindows != null)
                foreach (var window in ruleWindows) if (window != null && window.IsOpen) return false;
            return true;
        }

        /// <summary>입력/버튼 담당이 호출. 근접 조건 충족 시 Kitchen을 유지한 채 조립 화면을 연다.
        /// 성공은 true, 입력 차단/화면 누락은 false이며 진입 때 패티는 차감하지 않는다. ESC로 닫는다.</summary>
        public bool TryEnterBurger()
        {
            if (!CanEnterBurger) return false;
            bool opened = BurgerAssemblyOverlay.TryOpen();
            RefreshPrompt();
            return opened;
        }

        /// <summary>다른 조리 창을 열 때 true, 닫을 때 false로 호출. 거리와 재고는 유지하고 입력·안내만 차단한다.</summary>
        public void SetInputBlocked(bool blocked) { inputBlocked = blocked; RefreshPrompt(); }

        private void Update()
        {
            if (CanEnterBurger && GrillInteractionInput.TryConsumePress(this)) TryEnterBurger();
            RefreshPrompt();
        }

        private void Subscribe()
        {
            if (stock == null) return;
            stock.Changed -= OnStockChanged;
            stock.Changed += OnStockChanged;
        }
        private void OnStockChanged(int count) { RefreshPrompt(); }
        private void RefreshPrompt() { if (prompt != null) prompt.enabled = prompt.sprite != null && CanEnterBurger; }
        private void OnEnable() { GrillInteractionInput.Register(this); Subscribe(); RefreshPrompt(); }
        private void OnDisable()
        {
            GrillInteractionInput.Unregister(this);
            if (stock != null) stock.Changed -= OnStockChanged;
            if (prompt != null) prompt.enabled = false;
        }
    }
}
