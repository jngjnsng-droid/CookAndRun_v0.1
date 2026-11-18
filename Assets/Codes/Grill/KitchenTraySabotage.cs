using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Cooking
{
    /// <summary>Stage 4 Kitchen의 단일 방해 작업. 회차마다 한 번만 트레이를 엎고, 주방 왕복에는 진행을 유지한다.</summary>
    public sealed class KitchenTraySabotage : MonoBehaviour
    {
        enum Phase { Waiting, Emerging, Approaching, Overturning, Escaping, Cooldown, Finished }
        sealed class FallingPatty
        {
            public SpriteRenderer renderer;
            public Vector3 start, velocity;
        }
        static KitchenTraySabotage instance;
        readonly List<FallingPatty> fallingPatties = new List<FallingPatty>();
        KitchenTraySabotageSettings settings;
        KitchenCookingConfig cooking;
        SpriteRenderer map, actor, movingTray, drawer;
        Sprite drawerSprite;
        Transform player;
        Sprite[] overturnFrames, runFrames;
        Phase phase;
        int runToken = -1;
        float age, fallingAge, height;
        bool spilledThisEvent;
        int spillsThisAttempt;
        Vector3 trayCenter, stop, entrance, drawerPoint;
        float counterLip;
        Material material;
        SpriteMask counterMask;
        Sprite counterMaskSprite;

        /// <summary>표시/검증 담당이 읽는 현재 회차의 실제 엎기 완료 여부. 조회만 하며 주방 왕복으로 초기화하지 않는다.</summary>
        public bool HasOverturned => spillsThisAttempt > 0;
        /// <summary>표시/검증 담당이 읽는 접근·엎기·퇴장 재생 여부. 게임 진행이나 입력 잠금을 만들지 않는다.</summary>
        public bool IsPerforming => phase >= Phase.Emerging && phase <= Phase.Escaping;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }

        /// <summary>Kitchen 조리 설치 담당이 기존 캐릭터·맵·조리 설정을 연결한다. Stage 4 외에는 새 작업을 만들지 않는다.
        /// 같은 회차 재진입은 기존 작업을 이어 쓰며 재화·조리·트레이 수량을 초기화하지 않는다.</summary>
        public static void Connect(Transform character, SpriteRenderer background, KitchenCookingConfig config)
        {
            var data = Resources.Load<KitchenTraySabotageSettings>("Stage4Sabotage/Settings");
            if (!GameplayLoadingBridge.HasBusinessRun || data == null || !data.AffectsTray(GameplayLoadingBridge.CurrentChapterNumber) ||
                data.overturnAtlas == null || data.escapeAtlas == null || data.emptyTray == null || data.drawerTexture == null) return;
            if (instance == null) instance = new GameObject("Stage4TraySabotage").AddComponent<KitchenTraySabotage>();
            instance.Configure(character, background, config, data);
        }
        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            GameplayLoadingBridge.RunReset += ResetAttempt;
            SceneManager.sceneLoaded += SceneLoaded;
        }
        void Configure(Transform character, SpriteRenderer background, KitchenCookingConfig config, KitchenTraySabotageSettings data)
        {
            player = character; map = background; cooking = config; settings = data;
            if (actor == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                material = new Material(shader);
                actor = Renderer("RivalEmployee"); movingTray = Renderer("OverturnedPattyTray");
                // 모든 프레임의 발 기준점을 고정하고 포즈별로 크기를 바꾸지 않는다.
                overturnFrames = Slice(settings.overturnAtlas, 4, 512, new Vector2(232f / 384f, 11f / 512f), "Overturn");
                runFrames = Slice(settings.escapeAtlas, 6, 300, new Vector2(.5f, 11f / 300f), "Escape");
                movingTray.sprite = settings.emptyTray;
                drawer = Renderer("RivalOpenDrawer");
                drawerSprite = Sprite.Create(settings.drawerTexture, new Rect(198, 216, 1378, 438), Vector2.one * .5f);
                drawer.sprite = drawerSprite;
                // 직원은 카운터 뒤에 서며 아래쪽 몸통은 기존 카운터에 가려진다.
                counterMask = new GameObject("CounterOcclusion").AddComponent<SpriteMask>();
                counterMask.transform.SetParent(transform, false);
                counterMaskSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1, 0, SpriteMeshType.FullRect);
                counterMask.sprite = counterMaskSprite; counterMask.isCustomRangeActive = true;
                actor.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
            var body = player.GetComponent<SpriteRenderer>();
            height = (body != null ? body.bounds.size.y * .88f : 2.4f) * settings.characterHeightScale;
            trayCenter = background.transform.TransformPoint(new Vector3(
                background.sprite.bounds.min.x + background.sprite.bounds.size.x * config.pattyTrayCenter.x / 2048,
                background.sprite.bounds.min.y + background.sprite.bounds.size.y * config.pattyTrayCenter.y / 682, 0));
            stop = trayCenter + new Vector3(height * .45f, -height * .28f, 0);
            entrance = new Vector3(Mathf.Max(map.bounds.max.x, stop.x + height * 3) + height, stop.y, 0);
            actor.sortingLayerID = movingTray.sortingLayerID = body != null ? body.sortingLayerID : map.sortingLayerID;
            drawer.sortingLayerID = actor.sortingLayerID;
            actor.sortingOrder = (body != null ? body.sortingOrder : map.sortingOrder) + 3;
            movingTray.sortingOrder = actor.sortingOrder + 1;
            counterMask.backSortingLayerID = counterMask.frontSortingLayerID = actor.sortingLayerID;
            counterMask.backSortingOrder = actor.sortingOrder - 1; counterMask.frontSortingOrder = actor.sortingOrder + 1;
            counterLip = trayCenter.y - height * .06f;
            drawerPoint = trayCenter + new Vector3(height * 2.55f, -height * .48f, 0);
            drawer.sortingOrder = actor.sortingOrder + 1;
            SetOcclusion(counterLip);
            drawer.transform.position = drawerPoint;
            drawer.transform.localScale = Vector3.one * (height * .78f / drawerSprite.bounds.size.x);
            movingTray.transform.position = trayCenter;
            float width = map.bounds.size.x * config.pattyTrayColumnSpacing * 2.5f / 2048;
            movingTray.transform.localScale = Vector3.one * (width / settings.emptyTray.bounds.size.x);
            EnsureAttempt(); SetVisible(false);
        }
        void SetOcclusion(float lip)
        {
            float maskHeight = map.bounds.size.y * 2;
            counterMask.transform.position = new Vector3(map.bounds.center.x, lip + maskHeight * .5f, 0);
            counterMask.transform.localScale = new Vector3(map.bounds.size.x * 3, maskHeight, 1);
        }

        SpriteRenderer Renderer(string name)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false); renderer.sharedMaterial = material; renderer.enabled = false;
            return renderer;
        }
        static Sprite[] Slice(Texture2D texture, int columns, int cellHeight, Vector2 pivot, string name)
        {
            var frames = new Sprite[columns]; float width = (float)texture.width / columns;
            for (int i = 0; i < columns; i++)
            {
                frames[i] = Sprite.Create(texture, new Rect(i * width, texture.height - cellHeight, width, cellHeight), pivot, 100, 0, SpriteMeshType.FullRect);
                frames[i].name = name + i;
            }
            return frames;
        }
        void EnsureAttempt()
        {
            int current = GameplayLoadingBridge.ShopSession.RunId;
            if (current == runToken) return;
            ResetAttempt(); runToken = current;
        }
        void ResetAttempt()
        {
            phase = Phase.Waiting; age = 0; spilledThisEvent = false; spillsThisAttempt = 0; runToken = -1;
            ClearFallingPatties(); SetVisible(false);
        }
        void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Stage_Select") ResetAttempt();
            if (scene.name == "Kitchen") return;
            if (scene.name != "Making_Burger" && IsPerforming)
            {
                EndEvent();
                ClearFallingPatties();
            }
            SetVisible(false);
        }
        void Update()
        {
            bool inKitchen = SceneManager.GetActiveScene().name == "Kitchen";
            if (!inKitchen || BurgerAssemblyOverlay.BlocksKitchenInput || map == null || settings == null || !GameplayLoadingBridge.HasBusinessRun || !settings.AffectsTray(GameplayLoadingBridge.CurrentChapterNumber))
            { SetVisible(false); return; }
            EnsureAttempt();
            if (GameplayLoadingBridge.ShopSession.State == SessionState.Result || GameplayLoadingBridge.IsEndingPending)
            {
                phase = Phase.Finished;
                ClearFallingPatties();
                SetVisible(false);
                return;
            }
            bool canAdvance = Time.timeScale > 0 && !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsSystemMenuOpen &&
                !GameplayLoadingBridge.IsTransitionActive && GameplayLoadingBridge.CanAdvanceBackgroundCooking(false);
            SetVisible(true);
            if (!canAdvance) return;
            float delta = Time.deltaTime;
            if (phase == Phase.Cooldown)
            {
                age += delta;
                if (age >= settings.cooldownSeconds) phase = Phase.Waiting;
            }
            if (phase == Phase.Waiting && PattyTrayStock.Instance.Count >= Mathf.Max(1, settings.requiredPatties))
            {
                phase = Phase.Emerging;
                spilledThisEvent = false;
                age = 0;
            }
            Vector3 drawerExit = new Vector3(drawerPoint.x, stop.y, 0);
            if (phase == Phase.Emerging)
            {
                age += delta;
                float t = Mathf.Clamp01(age / Mathf.Max(.1f, settings.drawerSeconds));
                float open = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 4));
                drawer.enabled = true;
                drawer.transform.position = drawerPoint + Vector3.up * height * (.12f * (1 - open));
                float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.14f, .84f, t));
                SetOcclusion(Mathf.Lerp(drawerPoint.y, counterLip, rise));
                ShowActor(overturnFrames[0], 4.26f, Vector3.Lerp(drawerExit - Vector3.up * height * 1.25f, drawerExit, rise), false);
                if (t >= 1) { phase = Phase.Approaching; age = 0; }
            }
            else if (phase == Phase.Approaching)
            {
                age += delta; float t = Mathf.Clamp01(age / settings.approachSeconds);
                if (drawer.enabled)
                    drawer.transform.position = drawerPoint + Vector3.up * height * (.12f * Mathf.Clamp01(age / .42f));
                SetOcclusion(counterLip);
                ShowRun(Vector3.Lerp(drawerExit, stop, t), true);
                if (t >= 1) { phase = Phase.Overturning; age = 0; }
            }
            else if (phase == Phase.Overturning)
            {
                age += delta; float t = Mathf.Clamp01(age / settings.overturnSeconds);
                actor.sprite = overturnFrames[Mathf.Min(3, (int)(t * 4))]; actor.flipX = false;
                actor.transform.position = stop; actor.transform.localScale = Vector3.one * (height / 4.26f);
                movingTray.enabled = true;
                movingTray.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Mathf.Clamp01((t - .35f) / .65f) * Mathf.PI) * 125);
                if (!spilledThisEvent && t >= .5f)
                {
                    // 수량 변경 알림보다 먼저 표시하여 같은 회차에서 중복 실행되지 않게 한다.
                    spilledThisEvent = true;
                    int removed = PattyTrayStock.Instance.SpillAll();
                    if (removed > 0) { spillsThisAttempt++; Scatter(removed); }
                    CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.TrayPlace);
                }
                if (t >= 1) { movingTray.enabled = false; phase = Phase.Escaping; age = 0; }
            }
            else if (phase == Phase.Escaping)
            {
                age += delta; float t = Mathf.Clamp01(age / settings.escapeSeconds);
                ShowRun(Vector3.Lerp(stop, entrance, t), false);
                if (t >= 1)
                {
                    EndEvent();
                    actor.enabled = false;
                }
            }
            TickFallingPatties(delta);
        }
        void EndEvent()
        {
            phase = settings.limitPerAttempt > 0 && spillsThisAttempt >= settings.limitPerAttempt ? Phase.Finished : Phase.Cooldown;
            age = 0;
        }

        void ShowRun(Vector3 position, bool faceLeft)
        {
            ShowActor(runFrames[(int)(age * 8) % runFrames.Length], 2.62f, position, faceLeft);
        }

        void ShowActor(Sprite pose, float sourceHeight, Vector3 position, bool faceLeft)
        {
            counterMask.enabled = true;
            actor.enabled = true;
            actor.sprite = pose;
            actor.flipX = faceLeft;
            actor.transform.position = position;
            actor.transform.localScale = Vector3.one * (height / sourceHeight);
        }
        void Scatter(int count)
        {
            ClearFallingPatties(); fallingAge = 0;
            float width = map.bounds.size.x * cooking.pattyTrayPattyWidth / 2048;
            for (int i = 0; i < Mathf.Min(count, 8); i++)
            {
                var renderer = Renderer("SpilledPatty" + i); renderer.sprite = cooking.cookedPatty;
                renderer.sortingLayerID = actor.sortingLayerID; renderer.sortingOrder = actor.sortingOrder + 2;
                renderer.enabled = true; renderer.transform.localScale = Vector3.one * (width / cooking.cookedPatty.bounds.size.x);
                fallingPatties.Add(new FallingPatty { renderer = renderer, start = trayCenter + Vector3.right * width * (i % 2 - .5f),
                    velocity = new Vector3(-height * (.8f + i * .12f), height * (.9f + (i % 3) * .16f), 0) });
            }
        }
        void TickFallingPatties(float delta)
        {
            if (fallingPatties.Count == 0) return;
            fallingAge += delta; float t = fallingAge / settings.scatteredPattySeconds;
            foreach (var patty in fallingPatties)
            {
                patty.renderer.transform.position = patty.start + patty.velocity * fallingAge + Vector3.down * height * 2 * fallingAge * fallingAge;
                patty.renderer.transform.rotation = Quaternion.Euler(0, 0, -fallingAge * 220);
                patty.renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01(t));
            }
            if (t >= 1) ClearFallingPatties();
        }
        void SetVisible(bool visible)
        {
            if (actor != null) actor.enabled = visible && IsPerforming;
            if (counterMask != null) counterMask.enabled = visible && IsPerforming;
            if (drawer != null) drawer.enabled = visible && (phase == Phase.Emerging || phase == Phase.Approaching && age < .42f);
            if (movingTray != null) movingTray.enabled = visible && phase == Phase.Overturning;
            foreach (var patty in fallingPatties) if (patty.renderer != null) patty.renderer.enabled = visible;
        }
        void ClearFallingPatties()
        {
            foreach (var patty in fallingPatties) if (patty.renderer != null) Destroy(patty.renderer.gameObject);
            fallingPatties.Clear();
        }
        void OnDestroy()
        {
            GameplayLoadingBridge.RunReset -= ResetAttempt; SceneManager.sceneLoaded -= SceneLoaded;
            if (overturnFrames != null) foreach (var sprite in overturnFrames) Destroy(sprite);
            if (runFrames != null) foreach (var sprite in runFrames) Destroy(sprite);
            if (material != null) Destroy(material);
            if (drawerSprite != null) Destroy(drawerSprite);
            if (counterMaskSprite != null) Destroy(counterMaskSprite);
            if (instance == this) instance = null;
        }
    }
}
