using System.Collections;
using CookAndRun.Progression;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Stage5
{
    /// <summary>5번 전용 프론트 배치. 기존 주방 왼쪽의 월드 크기를 보존하고 사장 주방만 오른쪽으로 확장한다.</summary>
    public sealed class Stage5KitchenPresentation : MonoBehaviour
    {
        /// <summary>5번 프론트 배치 담당이 사용하는 사장 체격 보정 배율. 발 기준/물리는 유지한다.</summary>
        public const float RivalVisualScale = 1.15f;
        SpriteRenderer background, boss;
        PlayerMovement player;
        Camera view;
        CinemachineBrain brain;
        bool brainEnabled;
        Bounds fullBounds;
        float floor, originalCameraY, originalSize;
        Vector3 originalCameraPosition;
        int token;
        bool holding, firstEntry;
        Stage5CostumeMotion bossMotion;
        SpriteRenderer rightBackground;
        Stage5RivalCooking rivalCooking;
        Sprite leftSprite, rightSprite;
        bool built;
        static Stage5KitchenPresentation activeKitchen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { activeKitchen = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterDeliveryCostume()
        {
            SceneManager.sceneLoaded -= DressCourier;
            SceneManager.sceneLoaded += DressCourier;
        }

        static void DressCourier(Scene scene, LoadSceneMode mode)
        {
            if (!GameplayLoadingBridge.IsStage5DeliveryScene(scene.name)) return;
            var movement = FindFirstObjectByType<PlayerMovement>();
            if (movement != null) movement.StartCoroutine(DressAfterPlacement(movement));
        }

        static IEnumerator DressAfterPlacement(PlayerMovement movement)
        {
            yield return null;
            var display = movement.GetComponent<CookAndRun.Delivery.DeliveryCharacterPresentation>()?.display;
            if (display == null || display.sprite == null) yield break;
            var bounds = display.bounds;
            AttachCostume(movement, Resources.Load<Texture2D>("Stage5/ProtagonistIdleWalkV4"),
                bounds.size.y * .83f, bounds.min.y + bounds.size.y * .12f);
            var costume = movement.transform.Find("Stage5 Costume");
            var visibility = costume.GetComponent<Stage5CostumeVisibility>();
            visibility.deliveryDisplay = display;
            display.forceRenderingOff = true;
            var controller = FindFirstObjectByType<CookAndRun.Delivery.Stage1DeliveryController>();
            if (controller == null) yield break;
            CookAndRun.Delivery.StudioDeliveryHall hall;
            while ((hall = controller.GetComponent<CookAndRun.Delivery.StudioDeliveryHall>()) == null)
            {
                yield return null;
                if (controller == null) yield break;
            }
            visibility.BindEncounter(hall);
            costume.GetComponent<Stage5CostumeMotion>().hall = hall;
        }

        /// <summary>프론트 주방 설치가 조리 스테이션 생성 전에 호출. 5번 외에는 null, 5번은 이번 표시 루트 반환.
        /// 기존 Kitchen/씬 파일과 공유 설정은 수정하지 않고 런타임 표시만 교체한다.</summary>
        public static Stage5KitchenPresentation Prepare(Scene scene)
        {
            if (!GameplayLoadingBridge.IsStage5KitchenScene(scene.name) || !GameplayLoadingBridge.BusinessFlow.Stage5Mode) return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var existing = root.GetComponentInChildren<Stage5KitchenPresentation>();
                if (existing != null) { if (!existing.built) existing.Build(scene); return existing; }
            }
            var go = new GameObject("Stage5 Duel Kitchen"); SceneManager.MoveGameObjectToScene(go, scene);
            var presentation = go.AddComponent<Stage5KitchenPresentation>();
            presentation.Build(scene); return presentation;
        }

        void Build(Scene scene)
        {
            if (built) return;
            built = true;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerMovement>();
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (renderer.name == "Kitchen") background = renderer;
                    if (renderer.name == "Boss Kitchen") rightBackground = renderer;
                    if (renderer.name == "Stage5 Editor Player") renderer.gameObject.SetActive(false);
                }
            }
            var texture = Resources.Load<Texture2D>("Stage5/DuelKitchen");
            if (background == null || player == null || texture == null)
            {
                Debug.LogError($"Stage5: 주방/캐릭터/에셋 연결 누락 (주방={background != null}, 캐릭터={player != null}, 배경 원화={texture != null})");
                return;
            }
            var oldBounds = background.bounds;
            var oldSprite = background.sprite;
            if (rightBackground == null)
            {
            leftSprite = Sprite.Create(texture, new Rect(0, 0, texture.width / 2, texture.height), oldSprite.pivot / oldSprite.rect.size,
                oldSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            background.sprite = leftSprite;
            float fit = oldBounds.size.x / background.bounds.size.x;
            background.transform.localScale *= fit;
            var leftBounds = background.bounds;
            var right = new GameObject("Boss Kitchen"); right.transform.SetParent(transform, false);
            var newRight = right.AddComponent<SpriteRenderer>(); rightBackground = newRight;
            rightSprite = Sprite.Create(texture, new Rect(texture.width / 2, 0, texture.width / 2, texture.height),
                oldSprite.pivot / oldSprite.rect.size, oldSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            newRight.sprite = rightSprite; newRight.sharedMaterial = background.sharedMaterial;
            newRight.sortingLayerID = background.sortingLayerID; newRight.sortingOrder = background.sortingOrder;
            right.transform.position = background.transform.position + Vector3.right * leftBounds.size.x;
            right.transform.localScale = background.transform.lossyScale;
            }
            var rendererRight = rightBackground;
            var b = background.bounds;
            fullBounds = b; fullBounds.Encapsulate(rendererRight.bounds);
            activeKitchen = this;
            ConfigureWalkableArea(scene, fullBounds);
            var actor = player.GetComponent<SpriteRenderer>();
            actor.forceRenderingOff = true; actor.enabled = true;
            float visibleRatio = actor.sprite != null && actor.sprite.texture.name == "Player_Sprite_0" ? 245f / 295f : 1;
            float actorHeight = actor.bounds.size.y * visibleRatio;
            // 원본 맵의 y=550px 바닥 윗면에 발을 놓는다. NPOT 보정 뒤에도 고정 오프셋으로 뜨지 않게 한다.
            floor = b.min.y + b.size.y * (132f / 682f) + .02f;
            bool initial = GameplayLoadingBridge.BusinessFlow.IsStage5OpeningPending;
            var opening = Resources.Load<CookAndRun.Opening.Stage5OpeningSettings>("Stage5OpeningSettings");
            firstEntry = initial;
            if (initial)
            {
                // 오프닝에서 각자 걸어 도착한 위치를 전체 주방 비율로 이어받는다.
                float startX = Mathf.Lerp(fullBounds.min.x, fullBounds.max.x, opening != null ? opening.chefStartX : .371f);
                player.transform.position = new Vector3(startX, player.transform.position.y, player.transform.position.z);
                token = GameplayLoadingBridge.BusinessFlow.BeginLoading(); holding = true;
            }
            actor.sortingOrder = 18; // 사장(15)·직원/심판(16) 앞, 기존 F 안내(20/30) 뒤.
            AttachCostume(player, Resources.Load<Texture2D>("Stage5/ProtagonistIdleWalkV4"), actorHeight, floor);
            GameObject bossObject = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var item in root.GetComponentsInChildren<SpriteRenderer>())
                    if (item.name == "Boss Chef") bossObject = item.gameObject;
            if (bossObject == null) bossObject = new GameObject("Boss Chef");
            bossObject.transform.SetParent(transform, false);
            float rivalStart = Mathf.Lerp(fullBounds.min.x, fullBounds.max.x, opening != null ? opening.rivalStartX : .616f);
            bossObject.transform.position = new Vector3(rivalStart, floor, actor.transform.position.z);
            boss = bossObject.GetComponent<SpriteRenderer>(); if (boss == null) boss = bossObject.AddComponent<SpriteRenderer>(); boss.sprite = actor.sprite;
            boss.sharedMaterial = actor.sharedMaterial; boss.sortingLayerID = actor.sortingLayerID; boss.sortingOrder = 15;
            bossMotion = bossObject.AddComponent<Stage5CostumeMotion>();
            bossMotion.Initialize(boss, Resources.Load<Texture2D>("Stage5/Rival"), actorHeight * RivalVisualScale, true);
            boss.flipX = false; // 사장 원화는 왼쪽을 향한다.
            rivalCooking = gameObject.AddComponent<Stage5RivalCooking>();
            rivalCooking.Initialize(rendererRight, boss, bossMotion, player.runSpeed);
            if (!initial) rivalCooking.Refresh(GameplayLoadingBridge.BusinessFlow.Session.RivalElapsedSeconds,
                GameplayLoadingBridge.BusinessFlow.Session.RivalCookingSeconds,
                GameplayLoadingBridge.BusinessFlow.Session.RivalProgress01 >= 1);
            gameObject.AddComponent<Stage5KitchenMonitors>().Initialize(background, rendererRight, floor);
            gameObject.AddComponent<Stage5KitchenFoulPresentation>().Initialize(rendererRight, boss, player, rivalCooking, floor, actorHeight);
            view = Camera.main;
            if (view != null)
            {
                originalCameraPosition = view.transform.position; originalCameraY = view.transform.position.y;
                originalSize = view.orthographicSize;
                brain = view.GetComponent<CinemachineBrain>(); brainEnabled = brain != null && brain.enabled;
                if (brain != null) brain.enabled = false;
                var framing = view.GetComponent<CookAndRun.Cooking.BurgerCameraFraming>();
                if (framing != null) framing.enabled = false;
                view.gameObject.AddComponent<Stage5CameraView>().presentation = this;
                FollowCamera(true);
            }
        }

        /// <summary>프론트 조리 입력 담당이 현재 플레이어 월드 위치로 읽는다. 사장 주방에서는 false이며,
        /// 다른 씬/기존 주방에서는 true다. 음식·시간·세션은 변경하지 않는다.</summary>
        public static bool CanUseKitchenAt(Vector3 position)
        {
            return activeKitchen == null || activeKitchen.background == null ||
                !GameplayLoadingBridge.IsStage5KitchenScene(SceneManager.GetActiveScene().name) ||
                position.x < activeKitchen.background.bounds.max.x;
        }

        /// <summary>5번 씬 저장/설치 담당이 두 주방의 전체 월드 경계로 한 번 호출한다.
        /// 바닥 높이와 왼쪽 벽은 유지하고 바닥 폭/오른쪽 끝 벽만 확장한다. 다른 씬은 변경하지 않는다.</summary>
        public static void ConfigureWalkableArea(Scene scene, Bounds area)
        {
            if (!GameplayLoadingBridge.IsStage5KitchenScene(scene.name)) return;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var collider in root.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (collider.name == "Ground")
                {
                    var bounds = collider.bounds;
                    float right = area.max.x + .7f;
                    var center = bounds.center; center.x = (bounds.min.x + right) * .5f;
                    collider.offset = collider.transform.InverseTransformPoint(center);
                    var size = collider.size;
                    size.x = (right - bounds.min.x) / Mathf.Abs(collider.transform.lossyScale.x);
                    collider.size = size;
                }
                else if (collider.name == "SideConfider2")
                {
                    var position = collider.transform.position;
                    position.x = area.max.x + .37f; collider.transform.position = position;
                }
            }
        }

        internal static void AttachCostume(PlayerMovement movement, Texture2D texture, float visibleHeight, float feet)
        {
            var source = movement.GetComponent<SpriteRenderer>();
            var go = new GameObject("Stage5 Costume"); go.transform.SetParent(movement.transform, false);
            go.transform.position = new Vector3(source.bounds.center.x, feet, source.transform.position.z);
            var visual = go.AddComponent<SpriteRenderer>(); visual.sprite = source.sprite; visual.sharedMaterial = source.sharedMaterial;
            visual.sortingLayerID = source.sortingLayerID; visual.sortingOrder = source.sortingOrder;
            var follow = go.AddComponent<Stage5CostumeVisibility>(); follow.source = source; follow.visual = visual;
            go.AddComponent<Stage5CostumeMotion>().Initialize(visual, texture, visibleHeight, false);
            source.forceRenderingOff = true;
        }

        IEnumerator Start()
        {
            if (!holding) yield break;
            var flow = GameplayLoadingBridge.BusinessFlow;
            int attempt = flow.Session.RunId;
            try
            {
                while (flow.IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || flow.Session.LoadingDepth > 1) yield return null;
                var run = CookAndRun.Delivery.Stage1Run.Instance;
                if (run != null) run.EnsureStarted();
                if (run != null && run.hud != null) yield return run.hud.PresentStage5Introduction();
                // 제목이 사라진 그 구도에서 즉시 조작/경쟁 시계를 시작한다.
                flow.CompleteStage5KitchenIntroduction(attempt);
            }
            finally
            {
                flow.EndLoading(token); holding = false; firstEntry = false;
            }
        }

        void LateUpdate()
        {
            if (player == null || boss == null || GameplayLoadingBridge.BusinessFlow == null) return;
            if (!firstEntry) FollowCamera(false);
            var flow = GameplayLoadingBridge.BusinessFlow;
            if (firstEntry || !flow.CanAcceptActions || flow.IsClockSuspended) return;
            bossMotion.Suspended = flow.Session.KitchenFoul?.IsPenalized == true;
            rivalCooking.Refresh(flow.Session.RivalElapsedSeconds, flow.Session.RivalCookingSeconds, flow.Session.RivalProgress01 >= 1);
        }

        Vector3 FollowPosition()
        {
            float half = view.orthographicSize * view.aspect;
            var b = fullBounds;
            float x = b.size.x <= half * 2 ? b.center.x : Mathf.Clamp(player.transform.position.x, b.min.x + half, b.max.x - half);
            return new Vector3(x, originalCameraY, originalCameraPosition.z);
        }
        void FollowCamera(bool immediate)
        {
            if (view == null || player == null) return;
            if (firstEntry)
            {
                // 제목 전부터 실제 플레이 구도를 사용해 제목 뒤 카메라/인물이 이동하지 않게 한다.
                view.orthographicSize = originalSize * Mathf.Max(1, (16f / 9) / Mathf.Max(.1f, view.aspect));
                view.transform.position = FollowPosition();
            }
            else
            {
                view.orthographicSize = originalSize * Mathf.Max(1, (16f / 9) / Mathf.Max(.1f, view.aspect));
                view.transform.position = immediate ? FollowPosition() : Vector3.Lerp(view.transform.position, FollowPosition(), 1 - Mathf.Exp(-7 * Time.deltaTime));
            }
        }

        internal void RefreshForRender()
        {
            if (view == null || firstEntry) return;
            view.orthographicSize = originalSize * Mathf.Max(1, (16f / 9) / Mathf.Max(.1f, view.aspect));
            float half = view.orthographicSize * view.aspect;
            var b = fullBounds;
            var position = view.transform.position;
            position.x = b.size.x <= half * 2 ? b.center.x : Mathf.Clamp(position.x, b.min.x + half, b.max.x - half);
            view.transform.position = position;
        }

        void OnDestroy()
        {
            if (activeKitchen == this) activeKitchen = null;
            if (holding && GameplayLoadingBridge.ExistingBusinessFlow != null) GameplayLoadingBridge.ExistingBusinessFlow.EndLoading(token);
            if (view != null) { view.transform.position = originalCameraPosition; view.orthographicSize = originalSize; }
            if (brain != null) brain.enabled = brainEnabled;
            if (leftSprite != null) Destroy(leftSprite); if (rightSprite != null) Destroy(rightSprite);
        }
    }

    sealed class Stage5CostumeVisibility : MonoBehaviour
    {
        internal SpriteRenderer source, visual, deliveryDisplay;
        CookAndRun.Delivery.StudioDeliveryHall hall;
        Vector3 restPosition, restScale;

        internal void BindEncounter(CookAndRun.Delivery.StudioDeliveryHall encounters)
        {
            hall = encounters;
            restPosition = transform.localPosition;
            restScale = transform.localScale;
        }

        void LateUpdate()
        {
            if (source == null || visual == null) return;
            visual.enabled = source.enabled;
            visual.flipX = (hall == null || hall.CourierStride < 0) && source.flipX;
            if (deliveryDisplay != null) transform.rotation = deliveryDisplay.transform.rotation;
            if (hall == null) return;
            transform.localPosition = restPosition + transform.parent.InverseTransformVector(Vector3.up * hall.CourierLift);
            float squash = hall.CourierSquash;
            transform.localScale = Vector3.Scale(restScale, new Vector3(1 - .45f * squash, 1 + .18f * squash, 1));
        }
        void OnDestroy() { if (source != null) source.forceRenderingOff = false; }
    }
}
