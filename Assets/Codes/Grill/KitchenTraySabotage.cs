using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Cooking
{
    /// <summary>Stage 4 주방의 문 열기 → 접근 → 엎기 → 도주 연출. 실제 손실은 트레이 보관함에 한 번만 요청한다.</summary>
    public sealed class KitchenTraySabotage : MonoBehaviour
    {
        enum Phase { Waiting, OpeningDoor, Crawling, ClosingDoor, Rising, Approaching, Overturning, Escaping, Cooldown, Finished }
        sealed class FallingPatty
        {
            public SpriteRenderer renderer;
            public Vector3 start, velocity, initialScale;
            public float initialAngle, landingAfter, floorY, spin;
            public bool hitsGlass;
            public Vector2 glassTarget;
        }
        static KitchenTraySabotage instance;
        const int GrabFrame = 5, ReleaseFrame = 8;
        const float PoseBodyHeight = 3.38f;
        const float GlassImpactTime = .34f, GlassSlideSeconds = .44f;
        const float GlassFadeDelay = .34f, GlassFadeEnd = .65f;
        const float LiftProgress = .28f, TipProgress = .58f;
        static readonly int[] CrawlSoles = { 286, 290, 289, 289 };
        static readonly int[] RiseSoles = { 305, 305, 305, 305, 340, 341, 341, 341 };
        static readonly int[] ThrowSoles = { 353, 353, 353, 353, 353, 353, 353, 353, 352, 352, 352, 352 };
        readonly List<FallingPatty> fallingPatties = new List<FallingPatty>();
        readonly RaycastHit2D[] movementHits = new RaycastHit2D[24];
        KitchenTraySabotageSettings settings;
        KitchenCookingConfig cooking;
        SpriteRenderer map, actor, movingTray, doorLeaf, doorInterior, restoredCountertop, grippingHand, proneFront;
        PattyTrayStation pattyTray;
        Transform trayPose, trayHome;
        Collider2D playerLeftBoundary;
        Sprite doorSprite, apertureSprite, exitMaskSprite, independentTraySprite, countertopSprite;
        SpriteMask doorMask, frontExitMask;
        Transform player;
        Sprite[] crawlFrames, riseFrames, overturnFrames, runFrames, handFrames;
        Phase phase;
        int runToken = -1;
        float age, fallingAge, height, doorOpen, movedDistance, footstepDistance;
        bool spilledThisEvent, trayHeld, trayInFlight;
        int carryFrame;
        float trayFlightAge, releaseAngle, emergeDuration, crawlAge;
        Vector3 throwOrigin, trayGripOffset, throwVelocity;
        float throwSpin;
        int spillsThisAttempt;
        Vector3 trayCenter, stop, entrance, crawlStart, leftExit;
        Material material, rivalMaterial;
        int movementMask;

        /// <summary>표시/검증 담당이 읽는 현재 회차의 실제 엎기 완료 여부. 조회만 하며 주방 왕복으로 초기화하지 않는다.</summary>
        public bool HasOverturned => spillsThisAttempt > 0;
        /// <summary>표시/검증 담당이 읽는 문 열기부터 왼쪽 화면 밖 퇴장까지의 재생 여부. 게임 진행이나 입력 잠금은 만들지 않는다.</summary>
        public bool IsPerforming => phase >= Phase.OpeningDoor && phase <= Phase.Escaping;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }

        /// <summary>Kitchen 설치 담당이 로드 직후 기존 플레이어·배경·설정을 연결한다. 적용 스테이지 외에는 생성하지 않는다.
        /// station은 이번 Kitchen의 기존 트레이 표시이며 저장소/입력 처리는 그대로 둔다.
        /// 같은 회차의 주방/조립 왕복은 진행을 이어 쓰며 트레이·인벤토리는 초기화하지 않는다.</summary>
        public static void Connect(Transform character, SpriteRenderer background, KitchenCookingConfig config, PattyTrayStation station)
        {
            var data = Resources.Load<KitchenTraySabotageSettings>("Stage4Sabotage/Settings");
            if (!GameplayLoadingBridge.HasBusinessRun || data == null || !data.AffectsTray(GameplayLoadingBridge.CurrentChapterNumber) ||
                station == null || data.crawlRiseAtlas == null || data.escapeAtlas == null ||
                data.trayLiftAtlas == null || data.restoredCountertop == null || data.trayHandPixels == null || data.trayHandPixels.Length != 12) return;
            if (instance == null) instance = new GameObject("Stage4TraySabotage").AddComponent<KitchenTraySabotage>();
            instance.Configure(character, background, config, data, station);
        }
        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            GameplayLoadingBridge.RunReset += ResetAttempt;
            SceneManager.sceneLoaded += SceneLoaded;
        }
        void Configure(Transform character, SpriteRenderer background, KitchenCookingConfig config, KitchenTraySabotageSettings data, PattyTrayStation station)
        {
            player = character; map = background; cooking = config; settings = data; pattyTray = station;
            if (actor == null) CreateVisuals();
            var body = player.GetComponent<SpriteRenderer>();
            height = (body != null ? body.bounds.size.y * .88f : 2.4f) * settings.characterHeightScale;
            movementMask = Physics2D.GetLayerCollisionMask(player.gameObject.layer);
            trayCenter = MapPoint(config.pattyTrayCenter);
            Rect door = settings.doorMapRect;
            // 기존 플레이어와 같은 바닥을 사용한다. 문에서 나오는 짧은 동작 이외에는 발 높이를 고정한다.
            float floor = FindFloor(body);
            trayGripOffset = MapPoint(new Vector2(settings.trayMapRect.xMin + 15, settings.trayMapRect.yMin + 18)) - trayCenter;
            // 실제로 잡는 자세의 손 높이를 작업대에 맞추고 모든 동작에 같은 신체 높이를 사용한다.
            height = (trayCenter.y + trayGripOffset.y - floor) * PoseBodyHeight / HandLocalPosition(GrabFrame).y * settings.characterHeightScale;
            Vector3 firstGrip = HandLocalPosition(GrabFrame) * (height / PoseBodyHeight);
            stop = new Vector3(trayCenter.x + trayGripOffset.x - firstGrip.x, floor, 0);
            // 마지막 기어가기 자세의 몸 전체가 문틀을 벗어날 거리까지 이동한다.
            float rearExtent = -crawlFrames[0].bounds.min.x * (height / PoseBodyHeight);
            entrance = new Vector3(MapPoint(door.max).x + Mathf.Max(height * .6f, rearExtent + height * .06f), floor, 0);
            crawlStart = new Vector3(MapPoint(door.max).x - height * .05f, floor, 0);
            emergeDuration = Mathf.Max(settings.emergeSeconds, Mathf.Abs(entrance.x - crawlStart.x) /
                Mathf.Max(.1f, settings.approachSpeed * settings.crawlSpeedRatio));
            playerLeftBoundary = FindPlayerLeftBoundary();
            trayHome.position = trayCenter;
            actor.sortingLayerID = movingTray.sortingLayerID = body != null ? body.sortingLayerID : map.sortingLayerID;
            actor.sortingOrder = (body != null ? body.sortingOrder : map.sortingOrder) + 1;
            proneFront.sortingLayerID = actor.sortingLayerID; proneFront.sortingOrder = actor.sortingOrder + 2;
            frontExitMask.backSortingLayerID = frontExitMask.frontSortingLayerID = actor.sortingLayerID;
            frontExitMask.backSortingOrder = proneFront.sortingOrder - 1; frontExitMask.frontSortingOrder = proneFront.sortingOrder;
            movingTray.sortingOrder = actor.sortingOrder + 1;
            grippingHand.sortingLayerID = actor.sortingLayerID; grippingHand.sortingOrder = actor.sortingOrder + 3;
            restoredCountertop.sortingLayerID = map.sortingLayerID; restoredCountertop.sortingOrder = map.sortingOrder + 1;
            doorLeaf.sortingLayerID = actor.sortingLayerID; doorLeaf.sortingOrder = actor.sortingOrder - 1;
            doorInterior.sortingLayerID = map.sortingLayerID; doorInterior.sortingOrder = map.sortingOrder + 1;
            doorMask.backSortingLayerID = doorMask.frontSortingLayerID = actor.sortingLayerID;
            doorMask.backSortingOrder = actor.sortingOrder - 1; doorMask.frontSortingOrder = actor.sortingOrder;
            Vector3 low = MapPoint(door.min), high = MapPoint(door.max);
            doorInterior.transform.position = (low + high) * .5f;
            doorInterior.transform.localScale = new Vector3(high.x - low.x, high.y - low.y, 1);
            ConfigureExitMask(low, high, floor);
            doorLeaf.transform.position = MapPoint(new Vector2(door.xMax, door.center.y));
            doorLeaf.transform.localScale = new Vector3((high.x - low.x) / doorSprite.bounds.size.x, (high.y - low.y) / doorSprite.bounds.size.y, 1);
            if (!trayHeld && !trayInFlight) RestoreTrayPose();
            movingTray.transform.localPosition = Vector3.zero;
            movingTray.transform.localScale = new Vector3(map.bounds.size.x * 100 / 2048, map.bounds.size.y * 100 / 682, 1);
            Rect patch = settings.countertopMapRect;
            Vector3 patchLow = MapPoint(patch.min), patchHigh = MapPoint(patch.max);
            restoredCountertop.transform.position = (patchLow + patchHigh) * .5f;
            restoredCountertop.transform.localScale = new Vector3((patchHigh.x - patchLow.x) / countertopSprite.bounds.size.x,
                (patchHigh.y - patchLow.y) / countertopSprite.bounds.size.y, 1);
            pattyTray.BindTrayPresentation(trayInFlight ? trayHome : trayPose);
            EnsureAttempt(); SetDoorOpen(doorOpen); SetVisible(true);
        }
        void CreateVisuals()
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            material = new Material(shader);
            actor = Renderer("RivalEmployee"); movingTray = Renderer("Stage4PattyTray");
            proneFront = Renderer("ProneOutsideDoor"); proneFront.transform.SetParent(actor.transform, false);
            proneFront.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            trayPose = new GameObject("Stage4PattyTrayPose").transform; trayPose.SetParent(transform, false);
            trayHome = new GameObject("Stage4PattyTrayHome").transform; trayHome.SetParent(transform, false);
            movingTray.transform.SetParent(trayPose, false);
            restoredCountertop = Renderer("Stage4RestoredCountertop");
            grippingHand = Renderer("TrayGripForegroundHand"); grippingHand.transform.SetParent(actor.transform, false);
            var rivalShader = Shader.Find("CookAndRun/TugSprite");
            if (rivalShader != null)
            {
                rivalMaterial = new Material(rivalShader);
                actor.sharedMaterial = grippingHand.sharedMaterial = rivalMaterial;
            }
            CreateIndependentTray();
            Rect patch = settings.countertopMapRect;
            countertopSprite = Sprite.Create(settings.restoredCountertop, new Rect(patch.x / 2048 * settings.restoredCountertop.width,
                patch.y / 682 * settings.restoredCountertop.height, patch.width / 2048 * settings.restoredCountertop.width,
                patch.height / 682 * settings.restoredCountertop.height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            restoredCountertop.sprite = countertopSprite;
            // 원본 PNG의 같은 크기 셀을 자르고, 실제 발 접점으로 피벗을 고정한다.
            crawlFrames = CreatePoseFrames(settings.crawlRiseAtlas, 0, 4, CrawlSoles, "Crawl");
            riseFrames = CreatePoseFrames(settings.crawlRiseAtlas, 4, 8, RiseSoles, "Rise");
            overturnFrames = CreatePoseFrames(settings.trayLiftAtlas, 0, 12, ThrowSoles, "TrayLift");
            handFrames = new Sprite[overturnFrames.Length];
            for (int frame = 0; frame < handFrames.Length; frame++)
            {
                Rect cell = overturnFrames[frame].rect;
                Vector2 palm = settings.trayHandPixels[frame];
                handFrames[frame] = Sprite.Create(settings.trayLiftAtlas,
                    new Rect(cell.x + palm.x - 18, cell.y + cell.height - palm.y - 18, 36, 36), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            }
            runFrames = CreateRevealedRunFrames(settings.escapeAtlas);
            doorLeaf = Renderer("GrillRightDoor"); doorInterior = Renderer("GrillCabinetInterior");
            Rect source = map.sprite.rect, door = settings.doorMapRect;
            Rect crop = new Rect(source.x + door.x / 2048 * source.width, source.y + door.y / 682 * source.height,
                door.width / 2048 * source.width, door.height / 682 * source.height);
            doorSprite = Sprite.Create(map.sprite.texture, crop, new Vector2(1, .5f), 100, 0, SpriteMeshType.FullRect);
            doorLeaf.sprite = doorSprite;
            apertureSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1, 0, SpriteMeshType.FullRect);
            doorInterior.sprite = apertureSprite; doorInterior.color = new Color(.105f, .074f, .055f);
            doorMask = new GameObject("CabinetDoorOcclusion").AddComponent<SpriteMask>(); doorMask.transform.SetParent(transform, false);
            exitMaskSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1, 0, SpriteMeshType.FullRect);
            doorMask.sprite = exitMaskSprite; doorMask.isCustomRangeActive = true;
            frontExitMask = new GameObject("ProneFrontOcclusion").AddComponent<SpriteMask>(); frontExitMask.transform.SetParent(transform, false);
            frontExitMask.sprite = apertureSprite; frontExitMask.isCustomRangeActive = true;
        }
        Collider2D FindPlayerLeftBoundary()
        {
            foreach (var root in map.gameObject.scene.GetRootGameObjects())
                foreach (var collider in root.GetComponentsInChildren<Collider2D>())
                {
                    var image = collider.GetComponent<SpriteRenderer>();
                    if (collider.name == "SideConfider1" && image != null && image.color.a <= .001f &&
                        collider.bounds.center.x < map.bounds.min.x + height * .25f) return collider;
                }
            return null;
        }
        void ConfigureExitMask(Vector3 low, Vector3 high, float floor)
        {
            // 같은 몸의 문 안쪽/바깥쪽을 별도 마스크로 나눠 문짝 앞뒤 가림을 유지한다.
            doorMask.transform.position = (low + high) * .5f;
            doorMask.transform.localScale = new Vector3(high.x - low.x, high.y - low.y, 1);
            float right = entrance.x + height, bottom = floor - height * .1f, top = floor + height * 1.2f;
            frontExitMask.transform.position = new Vector3((high.x + right) * .5f, (bottom + top) * .5f, 0);
            frontExitMask.transform.localScale = new Vector3(right - high.x, top - bottom, 1);
        }
        void CreateIndependentTray()
        {
            // 공용 배경의 원래 트레이를 다각형 스프라이트로 분리하여 모양/색을 그대로 재사용한다.
            Rect area = settings.trayMapRect, source = map.sprite.rect;
            Vector2 pivotPixels = cooking.pattyTrayCenter - area.position;
            var crop = new Rect(source.x + area.x / 2048 * source.width, source.y + area.y / 682 * source.height,
                area.width / 2048 * source.width, area.height / 682 * source.height);
            independentTraySprite = Sprite.Create(map.sprite.texture, crop, pivotPixels / area.size, 100, 0, SpriteMeshType.FullRect);
            Vector2[] outline = { new Vector2(0, 2), new Vector2(5, 0), new Vector2(134, 0), new Vector2(140, 5),
                new Vector2(148, 50), new Vector2(144, 54), new Vector2(22, 54), new Vector2(16, 48) };
            for (int i = 0; i < outline.Length; i++)
            {
                // OverrideGeometry는 피벗 상대 월드 단위가 아닌, 잘라낸 이미지 내부의 픽셀 좌표를 받는다.
                outline[i] = new Vector2(Mathf.Clamp(outline[i].x, .05f, crop.width - .05f), Mathf.Clamp(outline[i].y, .05f, crop.height - .05f));
            }
            ushort[] triangles = new ushort[(outline.Length - 2) * 3];
            for (int i = 0; i < outline.Length - 2; i++) { triangles[i * 3] = 0; triangles[i * 3 + 1] = (ushort)(i + 1); triangles[i * 3 + 2] = (ushort)(i + 2); }
            independentTraySprite.OverrideGeometry(outline, triangles); independentTraySprite.name = "Stage4IndependentPattyTray";
            movingTray.sprite = independentTraySprite;
        }
        Vector3 HandLocalPosition(int frame)
        {
            Vector2 point = settings.trayHandPixels[frame];
            Sprite pose = overturnFrames[frame];
            return new Vector3((point.x - pose.pivot.x) / 100, (pose.rect.height - point.y - pose.pivot.y) / 100, 0);
        }
        void RestoreTrayPose()
        {
            trayHeld = trayInFlight = false; trayFlightAge = 0;
            if (trayPose != null) trayPose.SetPositionAndRotation(trayCenter, Quaternion.identity);
            if (movingTray != null && map != null) movingTray.sortingOrder = map.sortingOrder + 2;
            if (pattyTray != null)
            {
                pattyTray.BindTrayPresentation(trayPose); pattyTray.SyncTrayPresentation(); pattyTray.SetTrayDrawOrder(actor.sortingOrder - 2);
            }
        }
        Vector3 MapPoint(Vector2 pixels)
        {
            Bounds b = map.sprite.bounds;
            return map.transform.TransformPoint(new Vector3(b.min.x + b.size.x * pixels.x / 2048, b.min.y + b.size.y * pixels.y / 682, 0));
        }
        float FindFloor(SpriteRenderer body)
        {
            Vector2 origin = player.position + Vector3.up * height;
            int count = Physics2D.Raycast(origin, Vector2.down, MovementFilter(), movementHits, height * 4);
            float floor = body != null ? body.bounds.min.y : player.position.y - height * .5f;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = movementHits[i];
                if (hit.collider.transform.IsChildOf(player) || hit.normal.y < .7f || hit.distance >= nearest) continue;
                nearest = hit.distance; floor = hit.point.y;
            }
            return floor + .015f;
        }
        SpriteRenderer Renderer(string name)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false); renderer.sharedMaterial = material; renderer.enabled = false;
            return renderer;
        }
        static Sprite[] CreatePoseFrames(Texture2D texture, int start, int count, int[] soles, string name)
        {
            int width = texture.width / 4, cellHeight = texture.height / 3;
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                int cell = start + i;
                Rect area = new Rect(cell % 4 * width, texture.height - (cell / 4 + 1) * cellHeight, width, cellHeight);
                frames[i] = Sprite.Create(texture, area, new Vector2(175f / width, 1f - (float)soles[i] / cellHeight), 100, 0, SpriteMeshType.FullRect);
                frames[i].name = name + i;
            }
            return frames;
        }
        static Sprite[] CreateRevealedRunFrames(Texture2D atlas)
        {
            const int width = 256, frameHeight = 300;
            // 배달 씬의 정체 공개 후 달리기 프레임과 기준점을 쓰고, 주방 자세와 키를 맞춘다.
            const float pixelsPerUnit = 258f / PoseBodyHeight;
            var frames = new Sprite[6];
            for (int i = 0; i < frames.Length; i++)
            {
                Rect area = new Rect(i * width, atlas.height - frameHeight, width, frameHeight);
                frames[i] = Sprite.Create(atlas, area, new Vector2(.5f, 14f / frameHeight), pixelsPerUnit, 0, SpriteMeshType.FullRect);
                frames[i].name = "Sprint" + i;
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
            movedDistance = footstepDistance = crawlAge = 0;
            ClearFallingPatties(); RestoreTrayPose(); SetDoorOpen(0); SetVisible(false);
        }
        void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Stage_Select") ResetAttempt();
            if (scene.name == "Kitchen") return;
            if (scene.name != "Making_Burger")
            {
                if (IsPerforming) EndEvent();
                ClearFallingPatties();
                if (trayInFlight) RestoreTrayPose();
            }
            SetVisible(false);
        }
        void Update()
        {
            if (SceneManager.GetActiveScene().name != "Kitchen" || map == null || settings == null ||
                !GameplayLoadingBridge.HasBusinessRun || !settings.AffectsTray(GameplayLoadingBridge.CurrentChapterNumber))
            { SetVisible(false); return; }
            EnsureAttempt();
            if (GameplayLoadingBridge.ShopSession.State == SessionState.Result || GameplayLoadingBridge.IsEndingPending)
            { phase = Phase.Finished; ClearFallingPatties(); RestoreTrayPose(); SetDoorOpen(0); SetVisible(true); return; }
            if (BurgerAssemblyOverlay.BlocksKitchenInput || Time.timeScale <= 0 || GameplayLoadingBridge.IsLoading || GameplayLoadingBridge.IsSystemMenuOpen ||
                GameplayLoadingBridge.IsTransitionActive || !GameplayLoadingBridge.CanAdvanceBackgroundCooking(false))
            {
                SetVisible(true);
                return;
            }
            float delta = Time.deltaTime;
            if (phase == Phase.Cooldown && (age += delta) >= settings.cooldownSeconds) ChangePhase(Phase.Waiting);
            if (phase == Phase.Waiting && PattyTrayStock.Instance.Count >= Mathf.Max(1, settings.requiredPatties))
            {
                spilledThisEvent = false; crawlAge = 0;
                RestoreTrayPose();
                ChangePhase(Phase.OpeningDoor);
            }
            TickThrownTray(delta);
            TickFallingPatties(delta);
            // 해제 프레임에서는 트레이와 패티가 아직 손을 떠난 위치에 보인다.
            TickSequence(delta);
            SetVisible(true);
        }
        void TickSequence(float delta)
        {
            if (!IsPerforming) return;
            age += delta;
            switch (phase)
            {
                case Phase.OpeningDoor:
                    SetDoorOpen(Mathf.SmoothStep(0, 1, age / Mathf.Max(.1f, settings.doorOpenSeconds)));
                    // 문이 열리는 동안 이미 엎드린 몸을 움직인다. 닫힌 문 앞으로 먼저 나오지는 않는다.
                    crawlAge = Mathf.Min(crawlAge + delta, emergeDuration * doorOpen * .3f);
                    ShowCrawl(Mathf.Clamp01(crawlAge / emergeDuration));
                    if (doorOpen >= 1) ChangePhase(Phase.Crawling);
                    break;
                case Phase.Crawling:
                    crawlAge += delta;
                    float crawl = Mathf.Clamp01(crawlAge / Mathf.Max(.1f, emergeDuration));
                    ShowCrawl(crawl);
                    if (crawl >= 1 && actor.bounds.min.x >= MapPoint(settings.doorMapRect.max).x) ChangePhase(Phase.ClosingDoor);
                    break;
                case Phase.ClosingDoor:
                    // 몸이 문틀 밖에 있으므로 문을 닫는 동안 같은 자리에서 일어선다.
                    ShowRise(RiseProgress(age));
                    float closing = Mathf.Clamp01(age / Mathf.Max(.1f, settings.doorCloseSeconds));
                    SetDoorOpen(Mathf.SmoothStep(1, 0, closing));
                    if (closing >= 1) ChangePhase(Phase.Rising, age);
                    break;
                case Phase.Rising:
                    float rise = RiseProgress(age);
                    ShowRise(rise);
                    if (rise >= 1) ChangePhase(Phase.Approaching);
                    break;
                case Phase.Approaching:
                    float approachDuration = Mathf.Max(KitchenTraySabotageSettings.MinimumActionSeconds, settings.approachSeconds);
                    float approachSpeed = Mathf.Abs(stop.x - entrance.x) / approachDuration;
                    if (RunAlongFloor(stop, approachSpeed, delta) && age + .0001f >= approachDuration)
                        ChangePhase(Phase.Overturning);
                    break;
                case Phase.Overturning:
                    TickOverturn();
                    break;
                case Phase.Escaping:
                    var camera = Camera.main;
                    if (camera == null) break;
                    if (RightmostViewportX(camera, actor.bounds) <= 0) { EndEvent(); break; }
                    float depth = camera.WorldToViewportPoint(actor.transform.position).z;
                    float screenLeft = camera.ViewportToWorldPoint(new Vector3(0, .5f, depth)).x;
                    float rightExtent = actor.bounds.max.x - actor.transform.position.x;
                    // 몸 전체가 왼쪽 경계를 막 벗어나는 지점까지 설정된 시간으로 달린다.
                    leftExit = new Vector3(screenLeft - rightExtent - .02f, stop.y, 0);
                    float routeLength = movedDistance + Mathf.Max(0, actor.transform.position.x - leftExit.x);
                    float escapeSpeed = routeLength / Mathf.Max(.1f, settings.escapeSeconds);
                    RunAlongFloor(leftExit, escapeSpeed, delta, true);
                    if (RightmostViewportX(camera, actor.bounds) <= 0) EndEvent();
                    break;
            }
        }
        float RiseProgress(float seconds) => Mathf.Clamp01(seconds / Mathf.Max(.1f, settings.riseSeconds));

        void ChangePhase(Phase next, float elapsed = 0)
        {
            phase = next; age = elapsed; movedDistance = footstepDistance = 0;
            if (next == Phase.OpeningDoor) ShowCrawl(0);
            if (next == Phase.Crawling) ShowCrawl(Mathf.Clamp01(crawlAge / emergeDuration));
            if (next == Phase.ClosingDoor || next == Phase.Rising) ShowRise(RiseProgress(elapsed));
            if (next == Phase.Approaching) ShowActor(runFrames[0], entrance, false);
            if (next == Phase.Overturning) TickOverturn();
            if (next == Phase.Escaping) ShowActor(runFrames[0], stop, true);
            SetVisible(true);
        }
        void ShowCrawl(float progress)
        {
            Vector3 position = Vector3.Lerp(crawlStart, entrance, progress);
            float distance = Mathf.Abs(position.x - crawlStart.x);
            int frame = progress >= .96f ? 0 : (int)(distance / Mathf.Max(.1f, height * .55f) * crawlFrames.Length) % crawlFrames.Length;
            ShowActor(crawlFrames[frame], position, false);
            // 문이 열리는 첫 프레임부터 몸 전체를 배경 앞에 표시한다.
            actor.maskInteraction = SpriteMaskInteraction.None;
            proneFront.sprite = actor.sprite; proneFront.flipX = actor.flipX; proneFront.color = actor.color;
            proneFront.enabled = false;
            doorLeaf.sortingOrder = actor.sortingOrder - 1;
        }
        void ShowRise(float progress)
        {
            int frame = Mathf.Min(riseFrames.Length - 1, (int)(progress * riseFrames.Length));
            ShowActor(riseFrames[frame], entrance, false);
            doorLeaf.sortingOrder = actor.sortingOrder - 1;
        }
        static float RightmostViewportX(Camera camera, Bounds bounds)
        {
            float right = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                right = Mathf.Max(right, camera.WorldToViewportPoint(p).x);
            }
            return right;
        }
        ContactFilter2D MovementFilter() => new ContactFilter2D { useLayerMask = true, layerMask = movementMask, useTriggers = false };
        bool RunAlongFloor(Vector3 target, float speed, float delta, bool leavingScreen = false)
        {
            Vector3 current = actor.transform.position;
            float remaining = target.x - current.x;
            if (Mathf.Abs(remaining) < .015f) return true;
            float direction = Mathf.Sign(remaining);
            float requested = Mathf.Min(Mathf.Abs(remaining), speed * delta);
            Vector2 size = new Vector2(height * .4f, height * .42f);
            Vector2 center = (Vector2)current + Vector2.up * (size.y * .5f + .025f);
            int count = Physics2D.BoxCast(center, size, 0, Vector2.right * direction, MovementFilter(), movementHits, requested + .02f);
            float allowed = requested;
            for (int i = 0; i < count; i++)
            {
                var hit = movementHits[i];
                if (hit.collider.transform.IsChildOf(player) || Mathf.Abs(hit.normal.x) < .5f || leavingScreen && hit.collider == playerLeftBoundary) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0, hit.distance - .02f));
            }
            float nextX = current.x + direction * allowed;
            // 직원의 퇴장만 투명 플레이어 경계 바깥까지 허용한다. 실제 기구/장애물 Cast는 그대로 유지한다.
            if (!leavingScreen) nextX = Mathf.Clamp(nextX, map.bounds.min.x + size.x * .5f, map.bounds.max.x - size.x * .5f);
            float moved = Mathf.Abs(nextX - current.x);
            movedDistance += moved; footstepDistance += moved;
            float stride = leavingScreen ? settings.runningStride :
                Mathf.Min(settings.approachStride, Mathf.Abs(stop.x - entrance.x));
            stride = Mathf.Max(.1f, stride);
            int frame = moved > .0001f ? (int)(movedDistance / stride * runFrames.Length) % runFrames.Length : 0;
            ShowActor(runFrames[frame], new Vector3(nextX, target.y, 0), direction < 0);
            if (footstepDistance >= stride * .5f)
            {
                footstepDistance %= stride * .5f;
                CookAndRun.Audio.GameAudio.PlayThrottled(CookAndRun.Audio.SoundCue.FootstepKitchen, .12f);
            }
            return Mathf.Abs(target.x - nextX) < .015f;
        }
        void TickOverturn()
        {
            float duration = Mathf.Max(KitchenTraySabotageSettings.MinimumActionSeconds, settings.overturnSeconds);
            float t = age + .0001f >= duration ? 1 : age / duration;
            carryFrame = t >= 1 ? ReleaseFrame : t >= TipProgress ? GrabFrame + 2 : t >= LiftProgress ? GrabFrame + 1 : GrabFrame;
            // 수평으로 들어 올렸다가 발을 축으로 몸을 틀어 기울인다. 트레이는 손 접점에서 회전한다.
            // 가장 짧게 재생할 때도 손을 놓기 직전에 기울어진 자세가 보이게 한다.
            float tipEnd = duration == KitchenTraySabotageSettings.MinimumActionSeconds ? 2f / 3f : 1f;
            float tip = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(TipProgress, tipEnd, t));
            float lean = t < TipProgress ? Mathf.SmoothStep(0, 8, Mathf.InverseLerp(LiftProgress, TipProgress, t)) :
                Mathf.Lerp(8, -8, tip);
            ShowActor(overturnFrames[carryFrame], stop, false, lean);
            Vector3 hand = HandLocalPosition(carryFrame);
            grippingHand.sprite = handFrames[carryFrame]; grippingHand.transform.localPosition = hand;
            grippingHand.transform.localScale = Vector3.one;
            trayHeld = true;
            Quaternion tilt = Quaternion.Euler(0, 0, -Mathf.Max(settings.spillAngle, 75) * tip);
            trayPose.SetPositionAndRotation(actor.transform.TransformPoint(hand) - tilt * trayGripOffset, tilt);
            movingTray.sortingOrder = actor.sortingOrder + 1;
            pattyTray.SetTrayDrawOrder(actor.sortingOrder + 2); pattyTray.SyncTrayPresentation();
            if (t < 1) return;
            BeginTrayThrow();
            ChangePhase(Phase.Escaping);
        }
        void BeginTrayThrow()
        {
            // 충분히 기울어진 마지막 접점에서 그대로 놓는다. 해제 순간 위치/각도를 다시 보정하지 않는다.
            pattyTray.SyncTrayPresentation();
            throwOrigin = trayPose.position; releaseAngle = trayPose.eulerAngles.z;
            float duration = Mathf.Max(.2f, settings.trayReturnSeconds), gravity = height * 5;
            throwVelocity = new Vector3((trayCenter.x - throwOrigin.x) / duration,
                (trayCenter.y - throwOrigin.y + .5f * gravity * duration * duration) / duration, 0);
            throwSpin = Mathf.DeltaAngle(releaseAngle, 0) - 720;
            SpillFromHeldTray();
            trayHeld = false; trayInFlight = true; trayFlightAge = 0;
            pattyTray.BindTrayPresentation(trayHome);
        }
        void SpillFromHeldTray()
        {
            // 기존 재고를 바꾸기 전에 실제 패티의 월드 위치/회전을 보관한다. 표시 수를 임의로 줄이지 않는다.
            spilledThisEvent = true; ClearFallingPatties(); fallingAge = 0;
            var originals = pattyTray.DisplayedPatties;
            for (int i = 0; i < originals.Count; i++)
            {
                var source = originals[i]; var falling = Renderer("SpilledPatty" + i);
                falling.sprite = source.sprite; falling.sortingLayerID = actor.sortingLayerID; falling.sortingOrder = actor.sortingOrder + 2;
                falling.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                falling.transform.localScale = source.transform.lossyScale; falling.enabled = true;
                bool hitsGlass = i == 0 || i == 2;
                if (hitsGlass) falling.sortingOrder = actor.sortingOrder + 12;
                float spread = Mathf.Lerp(-1.35f, 1.35f, (i + .5f) / originals.Count);
                Vector3 velocity = throwVelocity * .35f + new Vector3(height * spread, height * (.42f + (i % 3) * .18f), 0);
                float floorY = stop.y + height * .035f;
                float fall = Mathf.Max(0, source.transform.position.y - floorY);
                float landing = (velocity.y + Mathf.Sqrt(velocity.y * velocity.y + 8 * height * fall)) / (4 * height);
                fallingPatties.Add(new FallingPatty
                {
                    renderer = falling, start = source.transform.position, initialScale = source.transform.lossyScale,
                    initialAngle = source.transform.eulerAngles.z, velocity = velocity, landingAfter = Mathf.Max(0, landing), floorY = floorY,
                    spin = i % 2 == 0 ? -255 - i * 12 : 210 + i * 10,
                    hitsGlass = hitsGlass, glassTarget = i == 0 ? new Vector2(.70f, .63f) : new Vector2(.32f, .75f)
                });
            }
            int removed = PattyTrayStock.Instance.SpillAll();
            if (removed > 0) spillsThisAttempt++;
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.TrayPlace);
        }
        void TickThrownTray(float delta)
        {
            if (!trayInFlight) return;
            trayFlightAge += delta;
            float duration = Mathf.Max(.2f, settings.trayReturnSeconds), t = Mathf.Min(trayFlightAge, duration);
            trayPose.position = throwOrigin + throwVelocity * t + Vector3.down * height * 2.5f * t * t;
            float spinProgress = Mathf.Lerp(t / duration, 1 - Mathf.Pow(1 - t / duration, 2), .35f);
            trayPose.rotation = Quaternion.Euler(0, 0, releaseAngle + throwSpin * spinProgress);
            if (trayFlightAge >= duration) RestoreTrayPose();
        }
        void EndEvent()
        {
            phase = settings.limitPerAttempt > 0 && spillsThisAttempt >= settings.limitPerAttempt ? Phase.Finished : Phase.Cooldown;
            age = 0; if (!trayInFlight) RestoreTrayPose(); SetDoorOpen(0); SetVisible(true);
        }
        void SetDoorOpen(float value)
        {
            doorOpen = Mathf.Clamp01(value);
            if (doorLeaf != null) doorLeaf.transform.rotation = Quaternion.Euler(0, -105 * doorOpen, 0);
        }
        void ShowActor(Sprite pose, Vector3 position, bool faceLeft, float lean = 0)
        {
            actor.enabled = true; actor.color = Color.white; actor.sprite = pose; actor.flipX = faceLeft;
            actor.maskInteraction = SpriteMaskInteraction.None;
            actor.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, lean));
            actor.transform.localScale = Vector3.one * (height / PoseBodyHeight);
        }
        void TickFallingPatties(float delta)
        {
            if (fallingPatties.Count == 0) return;
            fallingAge += delta;
            float groundTime = Mathf.Max(.1f, settings.scatteredPattySeconds);
            float t = fallingAge / groundTime;
            float glassSlideAge = fallingAge - GlassImpactTime - Mathf.Max(0, settings.glassHoldSeconds);
            var camera = Camera.main;
            foreach (var patty in fallingPatties)
            {
                if (patty.hitsGlass && camera != null)
                {
                    TickGlassPatty(patty, camera, glassSlideAge);
                    continue;
                }
                float flight = Mathf.Min(fallingAge, patty.landingAfter);
                Vector3 position = patty.start + patty.velocity * flight + Vector3.down * height * 2 * flight * flight;
                if (fallingAge >= patty.landingAfter)
                {
                    position.y = patty.floorY;
                    position.x += patty.velocity.x * .18f * (fallingAge - patty.landingAfter);
                }
                patty.renderer.transform.position = position;
                patty.renderer.transform.rotation = Quaternion.Euler(0, 0, patty.initialAngle + flight * patty.spin);
                patty.renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01(t));
            }
            if (fallingAge >= groundTime && glassSlideAge >= GlassFadeEnd) ClearFallingPatties();
        }
        void TickGlassPatty(FallingPatty patty, Camera camera, float slideAge)
        {
            float airborne = Mathf.Min(fallingAge, GlassImpactTime);
            float flight = airborne / GlassImpactTime;
            float approach = Mathf.SmoothStep(0, 1, flight);
            float onGlass = Mathf.Max(0, fallingAge - GlassImpactTime);
            var target = new Vector3(patty.glassTarget.x, patty.glassTarget.y, camera.nearClipPlane + .2f);
            // 실제 분리 지점과 초기 투척 속도로 출발해 접촉점에서 감속한다.
            Vector3 arc = patty.start + patty.velocity * airborne + Vector3.down * height * airborne * airborne;
            Vector3 viewport = Vector3.Lerp(camera.WorldToViewportPoint(arc), target, approach);
            float slide = Mathf.SmoothStep(0, 1, slideAge / GlassSlideSeconds);
            viewport.y -= .14f * slide;
            float growth = Mathf.Lerp(1, 4.5f, approach);
            float compression = Mathf.SmoothStep(0, 1, onGlass / .065f);
            float rebound = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.07f, .16f, onGlass));
            float squash = compression * Mathf.Lerp(1, .65f, rebound);
            Vector3 flat = new Vector3(1 + .2f * squash, 1 - .32f * squash, 1);
            float spin = 1 - (1 - flight) * (1 - flight);
            float airborneAngle = patty.initialAngle + spin * patty.spin * GlassImpactTime * .65f;
            float angle = airborneAngle + (patty.glassTarget.x > .5f ? -8 : 8) * squash;
            patty.renderer.transform.SetPositionAndRotation(camera.ViewportToWorldPoint(viewport),
                camera.transform.rotation * Quaternion.Euler(0, 0, angle));
            patty.renderer.transform.localScale = Vector3.Scale(patty.initialScale * growth, flat);
            patty.renderer.color = new Color(1, 1, 1, 1 - Mathf.InverseLerp(GlassFadeDelay, GlassFadeEnd, slideAge));
        }
        void SetVisible(bool visible)
        {
            if (actor != null) actor.enabled = visible && IsPerforming;
            bool showingEntrance = phase >= Phase.OpeningDoor && phase <= Phase.Rising;
            if (proneFront != null) proneFront.enabled = false;
            if (frontExitMask != null) frontExitMask.enabled = false;
            if (restoredCountertop != null) restoredCountertop.enabled = visible;
            if (grippingHand != null) grippingHand.enabled = visible && phase == Phase.Overturning && carryFrame >= GrabFrame && carryFrame < ReleaseFrame;
            if (doorMask != null) doorMask.enabled = visible && IsPerforming && !showingEntrance;
            bool showDoor = visible && IsPerforming && (doorOpen > 0 || phase == Phase.OpeningDoor);
            if (doorLeaf != null) doorLeaf.enabled = showDoor;
            if (doorInterior != null) doorInterior.enabled = showDoor;
            if (movingTray != null) movingTray.enabled = visible;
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
            foreach (var frames in new[] { crawlFrames, riseFrames, overturnFrames, runFrames, handFrames })
                if (frames != null) foreach (var sprite in frames) Destroy(sprite);
            if (rivalMaterial != null) Destroy(rivalMaterial);
            if (material != null) Destroy(material);
            if (independentTraySprite != null) Destroy(independentTraySprite);
            if (countertopSprite != null) Destroy(countertopSprite);
            if (doorSprite != null) Destroy(doorSprite);
            if (apertureSprite != null) Destroy(apertureSprite);
            if (exitMaskSprite != null) Destroy(exitMaskSprite);
            if (instance == this) instance = null;
        }
    }
}
