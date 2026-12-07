using CookAndRun.Audio;
using UnityEngine;
using CookAndRun.Progression;

namespace CookAndRun.Cooking
{
    /// <summary>냉장고 앞에서만 1~4번 음료 획득을 허용한다. 실제 보관 상태는 공용 인벤토리에만 있다.</summary>
    public sealed class RefrigeratorStation : MonoBehaviour
    {
        private Transform player;
        private Vector2 rangeStart, rangeEnd;
        private KitchenPattyInventory inventory;
        private KitchenCookingConfig config;
        private GameRuleUI[] ruleWindows;
        private SpriteRenderer menu;
        private Sprite menuSprite;
        private bool inputBlocked;
        private float fullFlashUntil;
        private Vector3 tutorialTarget;
        /// <summary>튜토리얼 프론트가 읽는 냉장고의 보이는 왼쪽 문 위치(월드 좌표). 생성 전에는 루트 위치다.</summary>
        public Vector3 TutorialTargetPosition => tutorialTarget;

        /// <summary>프론트 표시 담당이 읽는 근접 여부. 냉장고 앞 선분까지의 거리로 판정한다.</summary>
        public bool IsInRange
        {
            get
            {
                if (player == null || config == null) return false;
                Vector2 position = player.position;
                Vector2 segment = rangeEnd - rangeStart;
                float t = segment.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(position - rangeStart, segment) / segment.sqrMagnitude) : 0;
                return Vector2.Distance(position, rangeStart + segment * t) <= config.refrigeratorInteractionDistance;
            }
        }
        /// <summary>프론트가 제조/포장 창을 열고 닫을 때 호출해 냉장고 입력과 안내를 차단/복원한다.</summary>
        public void SetInputBlocked(bool blocked) { inputBlocked = blocked; RefreshPrompt(); }
        /// <summary>주방 설치 담당이 시작 전에 플레이어/공용 보관함/배경을 연결한다. 씬·원본 이미지를 변경하지 않는다.</summary>
        public void Initialize(Transform character, KitchenPattyInventory target, SpriteRenderer background, KitchenCookingConfig settings)
        {
            player = character;
            inventory = target;
            config = settings;
            ruleWindows = FindObjectsByType<GameRuleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Bounds bounds = background.sprite.bounds;
            Vector3 start = background.transform.TransformPoint(new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, config.refrigeratorHorizontalRange.x), 0, 0));
            Vector3 end = background.transform.TransformPoint(new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, config.refrigeratorHorizontalRange.y), 0, 0));
            tutorialTarget=background.transform.TransformPoint(new Vector3(Mathf.Lerp(bounds.min.x,bounds.max.x,Mathf.Lerp(config.refrigeratorHorizontalRange.x,config.refrigeratorHorizontalRange.y,.25f)),bounds.center.y,0));
            rangeStart = new Vector2(start.x, player.position.y);
            rangeEnd = new Vector2(end.x, player.position.y);
            transform.position = new Vector3((start.x + end.x) / 2, player.position.y, 0);
            var obj = new GameObject("RefrigeratorChoices");
            obj.transform.SetParent(transform, false);
            menu = obj.AddComponent<SpriteRenderer>();
            menu.sortingLayerID = background.sortingLayerID;
            menu.sortingOrder = 30;
            menuSprite = KitchenFoodSprites.Crop(config.refrigeratorMenuTexture, config.refrigeratorMenuRect,
                config.refrigeratorMenuSourceSize, "RefrigeratorChoices_RuntimeCrop");
            menu.sprite = menuSprite;
            if (menuSprite != null)
            {
                float scale = config.refrigeratorMenuWidth / menuSprite.bounds.size.x;
                obj.transform.localScale = new Vector3(scale, scale, 1);
            }
            obj.transform.localPosition = config.refrigeratorMenuOffset;
            RefreshPrompt();
        }
        private bool CanInteract()
        {
            if (GameplayLoadingBridge.IsTutorialMode && (GameplayLoadingBridge.GuideStep != TutorialGuideStep.TakeDrink ||
                CookAndRun.Delivery.Stage1HUD.ReadingChefDialogue)) return false;
            if (player != null && !CookAndRun.Stage5.Stage5KitchenPresentation.CanUseKitchenAt(player.position)) return false;
            if (!isActiveAndEnabled || player == null || !player.gameObject.activeInHierarchy || inventory == null || config == null ||
                inputBlocked || BurgerAssemblyOverlay.BlocksKitchenInput || Time.timeScale <= 0 || !IsInRange) return false;
            var flow = GameFlowController.Instance;
            if (flow != null && flow.IsLoading) return false;
            foreach (var window in ruleWindows)
                if (window != null && window.IsOpen) return false;
            return true;
        }
        /// <summary>획득 담당이 1~4 선택 시 호출한다. 1캔/2페트/3제로캔/4제로페트. 거리 밖·차단·빈 이미지·만원이면 지급 없이 false.</summary>
        public bool TryTakeDrink(int number)
        {
            if (number < 1 || number > 4 || !CanInteract() || config.beverageTextures == null ||
                config.beverageTextures.Length < number || config.beverageTextures[number - 1] == null) return false;
            if (!inventory.TryAddItem((FoodItem)((int)FoodItem.ColaCan + number - 1)))
            {
                fullFlashUntil = Time.unscaledTime + 0.3f;
                GameAudio.Play(SoundCue.Rejected);
                RefreshPrompt();
                return false;
            }
            GameAudio.Play(SoundCue.DrinkPickup);
            return true;
        }
        private void Update()
        {
            RefreshPrompt();
            if (!CanInteract()) return;
            // 주문창을 열었을 때 1~3은 주문 조회에 우선 배정한다. 4번 음료는 계속 선택할 수 있다.
            int first = CookAndRun.Delivery.Stage1Run.Instance?.hud?.OrderNumberShortcutsActive == true ? 3 : 0;
            for (int i = first; i < 4; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1 + i)))
                { TryTakeDrink(i + 1); break; }
        }
        private void RefreshPrompt()
        {
            if (menu == null) return;
            menu.enabled = menu.sprite != null && CanInteract();
            menu.color = Time.unscaledTime < fullFlashUntil ? new Color(1, 0.55f, 0.55f) : Color.white;
        }
        private void OnDisable() { if (menu != null) menu.enabled = false; }
        private void OnDestroy()
        {
            if (menuSprite == null) return;
            if (Application.isPlaying) Destroy(menuSprite); else DestroyImmediate(menuSprite);
        }
    }
}
