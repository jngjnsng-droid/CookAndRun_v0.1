using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Cooking
{
    /// <summary>Stage 4 주방의 문 열기 → 접근 → 엎기 → 도주 연출. 실제 손실은 트레이 보관함에 한 번만 요청한다.</summary>
    public sealed class KitchenTraySabotage : MonoBehaviour
    {
        enum Phase { Waiting, OpeningDoor, Emerging, Approaching, Overturning, Escaping, Cooldown, Finished }
        sealed class FallingPatty
        {
            public SpriteRenderer renderer;
            public Vector3 start, velocity;
            public float initialAngle, landingAfter, floorY;
        }
        static KitchenTraySabotage instance;
        static readonly float[] LiftAngles = { 0, 0, 0, -10, -45, -110 };
        readonly List<FallingPatty> fallingPatties = new List<FallingPatty>();
        readonly RaycastHit2D[] movementHits = new RaycastHit2D[24];
        KitchenTraySabotageSettings settings;
        KitchenCookingConfig cooking;
        SpriteRenderer map, actor, movingTray, doorLeaf, doorInterior, restoredCountertop, grippingHand;
        PattyTrayStation pattyTray;
        Transform trayPose;
        Sprite doorSprite, apertureSprite, independentTraySprite, countertopSprite;
        SpriteMask doorMask;
        Transform player;
        Sprite[] emergeFrames, overturnFrames, walkFrames, runFrames, handFrames;
        Phase phase;
        int runToken = -1;
        float age, fallingAge, height, doorOpen, movedDistance, footstepDistance;
        bool spilledThisEvent, trayHeld, trayReturning;
        int carryFrame;
        float trayReturnAge, droppedTrayAngle, grabJumpHeight;
        Vector3 droppedTrayPosition, trayGripOffset;
        int spillsThisAttempt;
        Vector3 trayCenter, stop, entrance, insideDoor, leftExit;
        Material material;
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
                station == null || data.walkingAtlas == null || data.cabinetMotionAtlas == null || data.escapeAtlas == null ||
                data.trayLiftAtlas == null || data.restoredCountertop == null || data.trayHandPixels == null || data.trayHandPixels.Length != 8) return;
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
            insideDoor = MapPoint(new Vector2(door.center.x, door.yMin + 2));
            // 기존 플레이어와 같은 바닥을 사용한다. 문에서 나오는 짧은 동작 이외에는 발 높이를 고정한다.
            float floor = FindFloor(body);
            entrance = new Vector3(insideDoor.x + height * .5f, floor, 0);
            trayGripOffset = MapPoint(new Vector2(settings.trayMapRect.xMin + 15, settings.trayMapRect.yMin + 18)) - trayCenter;
            Vector3 firstGrip = HandLocalPosition(1) * (height / 3.67f);
            stop = new Vector3(trayCenter.x + trayGripOffset.x - firstGrip.x, floor, 0);
            grabJumpHeight = Mathf.Max(0, trayCenter.y + trayGripOffset.y - floor - firstGrip.y);
            leftExit = new Vector3(map.bounds.min.x + height * .205f + .02f, floor, 0);
            actor.sortingLayerID = movingTray.sortingLayerID = body != null ? body.sortingLayerID : map.sortingLayerID;
            actor.sortingOrder = (body != null ? body.sortingOrder : map.sortingOrder) + 1;
            movingTray.sortingOrder = actor.sortingOrder + 1;
            grippingHand.sortingLayerID = actor.sortingLayerID; grippingHand.sortingOrder = actor.sortingOrder + 3;
            restoredCountertop.sortingLayerID = map.sortingLayerID; restoredCountertop.sortingOrder = map.sortingOrder + 1;
            doorLeaf.sortingLayerID = actor.sortingLayerID; doorLeaf.sortingOrder = actor.sortingOrder + 1;
            doorInterior.sortingLayerID = map.sortingLayerID; doorInterior.sortingOrder = map.sortingOrder + 1;
            doorMask.backSortingLayerID = doorMask.frontSortingLayerID = actor.sortingLayerID;
            doorMask.backSortingOrder = actor.sortingOrder - 1; doorMask.frontSortingOrder = actor.sortingOrder;
            Vector3 low = MapPoint(door.min), high = MapPoint(door.max);
            doorInterior.transform.position = doorMask.transform.position = (low + high) * .5f;
            doorInterior.transform.localScale = doorMask.transform.localScale = new Vector3(high.x - low.x, high.y - low.y, 1);
            doorLeaf.transform.position = MapPoint(new Vector2(door.xMax, door.center.y));
            doorLeaf.transform.localScale = new Vector3((high.x - low.x) / doorSprite.bounds.size.x, (high.y - low.y) / doorSprite.bounds.size.y, 1);
            if (!trayHeld && !trayReturning) RestoreTrayPose();
            movingTray.transform.localPosition = Vector3.zero;
            movingTray.transform.localScale = new Vector3(map.bounds.size.x * 100 / 2048, map.bounds.size.y * 100 / 682, 1);
            Rect patch = settings.countertopMapRect;
            Vector3 patchLow = MapPoint(patch.min), patchHigh = MapPoint(patch.max);
            restoredCountertop.transform.position = (patchLow + patchHigh) * .5f;
            restoredCountertop.transform.localScale = new Vector3((patchHigh.x - patchLow.x) / countertopSprite.bounds.size.x,
                (patchHigh.y - patchLow.y) / countertopSprite.bounds.size.y, 1);
            pattyTray.BindTrayPresentation(trayPose);
            EnsureAttempt(); SetDoorOpen(doorOpen); SetVisible(true);
        }
        void CreateVisuals()
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            material = new Material(shader);
            actor = Renderer("RivalEmployee"); movingTray = Renderer("Stage4PattyTray");
            trayPose = new GameObject("Stage4PattyTrayPose").transform; trayPose.SetParent(transform, false);
            movingTray.transform.SetParent(trayPose, false);
            restoredCountertop = Renderer("Stage4RestoredCountertop");
            grippingHand = Renderer("TrayGripForegroundHand"); grippingHand.transform.SetParent(actor.transform, false);
            CreateIndependentTray();
            Rect patch = settings.countertopMapRect;
            countertopSprite = Sprite.Create(settings.restoredCountertop, new Rect(patch.x / 2048 * settings.restoredCountertop.width,
                patch.y / 682 * settings.restoredCountertop.height, patch.width / 2048 * settings.restoredCountertop.width,
                patch.height / 682 * settings.restoredCountertop.height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            restoredCountertop.sprite = countertopSprite;
            // 프레임마다 발의 실제 접지점을 맞추되 재생 중 프레임 크기/캐릭터 배율은 바꾸지 않는다.
            emergeFrames = Slice(settings.cabinetMotionAtlas, 4, 512, 0, 497, new[] { 223f, 224f, 205f, 194f }, "Emerge");
            overturnFrames = new Sprite[8]; handFrames = new Sprite[8];
            for (int frame = 0; frame < 8; frame++)
            {
                int row = frame / 4, col = frame % 4, feet = row == 0 ? 494 : 479;
                Rect cell = new Rect(col * 384, settings.trayLiftAtlas.height - (row + 1) * 512, 384, 512);
                overturnFrames[frame] = Sprite.Create(settings.trayLiftAtlas, cell, new Vector2(188f / 384, 1f - feet / 512f), 100, 0, SpriteMeshType.FullRect);
                overturnFrames[frame].name = "TrayLift" + frame;
                Vector2 palm = settings.trayHandPixels[frame];
                handFrames[frame] = Sprite.Create(settings.trayLiftAtlas,
                    new Rect(cell.x + palm.x - 22, cell.y + 512 - palm.y - 22, 44, 44), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            }
            walkFrames = Slice(settings.walkingAtlas, 6, 360, 0, 338, null, "Walk", 146f);
            runFrames = Slice(settings.escapeAtlas, 6, 300, 0, 289, null, "Escape", 128f);
            doorLeaf = Renderer("GrillRightDoor"); doorInterior = Renderer("GrillCabinetInterior");
            Rect source = map.sprite.rect, door = settings.doorMapRect;
            Rect crop = new Rect(source.x + door.x / 2048 * source.width, source.y + door.y / 682 * source.height,
                door.width / 2048 * source.width, door.height / 682 * source.height);
            doorSprite = Sprite.Create(map.sprite.texture, crop, new Vector2(1, .5f), 100, 0, SpriteMeshType.FullRect);
            doorLeaf.sprite = doorSprite;
            apertureSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1, 0, SpriteMeshType.FullRect);
            doorInterior.sprite = apertureSprite; doorInterior.color = new Color(.105f, .074f, .055f);
            doorMask = new GameObject("CabinetDoorOcclusion").AddComponent<SpriteMask>(); doorMask.transform.SetParent(transform, false);
            doorMask.sprite = apertureSprite; doorMask.isCustomRangeActive = true;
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
            return new Vector3((point.x - 188) / 100, ((frame < 4 ? 494 : 479) - point.y) / 100, 0);
        }
        void RestoreTrayPose()
        {
            trayHeld = trayReturning = false; trayReturnAge = 0;
            if (trayPose != null) trayPose.SetPositionAndRotation(trayCenter, Quaternion.identity);
            if (movingTray != null && map != null) movingTray.sortingOrder = map.sortingOrder + 2;
            if (pattyTray != null) { pattyTray.SyncTrayPresentation(); pattyTray.SetTrayDrawOrder(actor.sortingOrder - 2); }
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
        static Sprite[] Slice(Texture2D texture, int columns, int cellHeight, int topOffset, int feetFromTop,
            float[] roots, string name, float root = 192)
        {
            var frames = new Sprite[columns]; float width = (float)texture.width / columns;
            for (int i = 0; i < columns; i++)
            {
                var pivot = new Vector2((roots != null ? roots[i] : root) / width, 1f - (float)feetFromTop / cellHeight);
                frames[i] = Sprite.Create(texture, new Rect(i * width, texture.height - topOffset - cellHeight, width, cellHeight), pivot, 100, 0, SpriteMeshType.FullRect);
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
            movedDistance = footstepDistance = 0;
            ClearFallingPatties(); RestoreTrayPose(); SetDoorOpen(0); SetVisible(false);
        }
        void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Stage_Select") ResetAttempt();
            if (scene.name == "Kitchen") return;
            if (scene.name != "Making_Burger" && IsPerforming) { EndEvent(); ClearFallingPatties(); }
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
            SetVisible(true);
            if (BurgerAssemblyOverlay.BlocksKitchenInput || Time.timeScale <= 0 || GameplayLoadingBridge.IsLoading || GameplayLoadingBridge.IsSystemMenuOpen ||
                GameplayLoadingBridge.IsTransitionActive || !GameplayLoadingBridge.CanAdvanceBackgroundCooking(false)) return;
            float delta = Time.deltaTime;
            if (phase == Phase.Cooldown && (age += delta) >= settings.cooldownSeconds) ChangePhase(Phase.Waiting);
            if (phase == Phase.Waiting && PattyTrayStock.Instance.Count >= Mathf.Max(1, settings.requiredPatties))
            {
                spilledThisEvent = false; actor.transform.position = insideDoor; actor.sprite = emergeFrames[0];
                RestoreTrayPose();
                ChangePhase(Phase.OpeningDoor);
            }
            TickSequence(delta);
            TickEmptyTrayReturn(delta);
            TickFallingPatties(delta);
        }
        void TickSequence(float delta)
        {
            if (!IsPerforming) return;
            age += delta;
            switch (phase)
            {
                case Phase.OpeningDoor:
                    SetDoorOpen(Mathf.SmoothStep(0, 1, age / Mathf.Max(.1f, settings.doorOpenSeconds)));
                    if (doorOpen >= 1) ChangePhase(Phase.Emerging);
                    break;
                case Phase.Emerging:
                    float emerge = Mathf.Clamp01(age / Mathf.Max(.1f, settings.emergeSeconds));
                    ShowCabinetExit(emerge);
                    if (emerge >= 1) ChangePhase(Phase.Approaching);
                    break;
                case Phase.Approaching:
                    SetDoorOpen(1 - Mathf.Clamp01(age / Mathf.Max(.1f, settings.doorCloseSeconds)));
                    if (MoveAlongFloor(stop, Mathf.Max(.1f, settings.walkSpeed), false, delta)) ChangePhase(Phase.Overturning);
                    break;
                case Phase.Overturning:
                    TickOverturn();
                    break;
                case Phase.Escaping:
                    SetDoorOpen(0);
                    MoveAlongFloor(leftExit, Mathf.Max(settings.walkSpeed + .1f, settings.escapeSpeed), true, delta);
                    var camera = Camera.main;
                    if (camera != null && camera.WorldToViewportPoint(new Vector3(actor.bounds.max.x, actor.bounds.center.y, 0)).x < 0)
                        EndEvent();
                    break;
            }
        }
        void ChangePhase(Phase next)
        {
            phase = next; age = 0; movedDistance = footstepDistance = 0;
            if (next == Phase.Overturning) carryFrame = 0;
            SetVisible(true);
        }
        void ShowCabinetExit(float progress)
        {
            Vector3 behindFrame = MapPoint(new Vector2(settings.doorMapRect.xMin, settings.doorMapRect.yMin + 2)) - Vector3.right * height * .6f;
            Vector3 position = progress < .3f
                ? Vector3.Lerp(behindFrame, insideDoor, Mathf.SmoothStep(0, 1, progress / .3f))
                : Vector3.Lerp(insideDoor, entrance, Mathf.SmoothStep(0, 1, (progress - .3f) / .7f));
            ShowActor(emergeFrames[Mathf.Min(3, (int)(progress * 4))], 4.33f, position, true);
            // 안쪽의 낮은 자세가 문틀 안에 들어가고, 앞으로 나올 때만 원근에 맞게 커진다.
            actor.transform.localScale *= Mathf.Lerp(.8f, 1, Mathf.Clamp01(progress / .65f));
            actor.maskInteraction = progress < .32f ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        }
        ContactFilter2D MovementFilter() => new ContactFilter2D { useLayerMask = true, layerMask = movementMask, useTriggers = false };
        bool MoveAlongFloor(Vector3 target, float speed, bool running, float delta)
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
                if (hit.collider.transform.IsChildOf(player) || Mathf.Abs(hit.normal.x) < .5f) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0, hit.distance - .02f));
            }
            float nextX = Mathf.Clamp(current.x + direction * allowed, map.bounds.min.x + size.x * .5f, map.bounds.max.x - size.x * .5f);
            float moved = Mathf.Abs(nextX - current.x);
            movedDistance += moved; footstepDistance += moved;
            float stride = Mathf.Max(.1f, running ? settings.runningStride : settings.walkingStride);
            Sprite[] frames = running ? runFrames : walkFrames;
            int frame = moved > .0001f ? (int)(movedDistance / stride * frames.Length) % frames.Length : 1;
            ShowActor(frames[frame], running ? 2.62f : 3.06f, new Vector3(nextX, target.y, 0), direction < 0);
            if (footstepDistance >= stride * .5f)
            {
                footstepDistance %= stride * .5f;
                CookAndRun.Audio.GameAudio.PlayThrottled(CookAndRun.Audio.SoundCue.FootstepKitchen, running ? .12f : .2f);
            }
            return Mathf.Abs(target.x - nextX) < .015f;
        }
        void TickOverturn()
        {
            float t = Mathf.Clamp01(age / Mathf.Max(.1f, settings.overturnSeconds));
            carryFrame = Mathf.Min(7, (int)(t * 8));
            // 높은 작업대에 손이 닿는 짧은 도약. 접지 피벗은 모든 포즈에서 동일하다.
            float jump = t < .125f ? Mathf.SmoothStep(0, 1, t / .125f) : t < .65f ? 1 : 1 - Mathf.SmoothStep(0, 1, (t - .65f) / .3f);
            ShowActor(overturnFrames[carryFrame], 3.67f, stop + Vector3.up * grabJumpHeight * jump, false);
            grippingHand.sprite = handFrames[carryFrame]; grippingHand.transform.localPosition = HandLocalPosition(carryFrame);
            grippingHand.transform.localScale = Vector3.one;
            if (carryFrame >= 1 && carryFrame <= 5)
            {
                trayHeld = true;
                float tiltAngle = carryFrame == 5 ? -Mathf.Max(110, settings.spillAngle) : LiftAngles[carryFrame];
                Quaternion tilt = Quaternion.Euler(0, 0, tiltAngle);
                movingTray.sortingOrder = actor.sortingOrder + 1;
                Vector3 palm = actor.transform.TransformPoint(HandLocalPosition(carryFrame));
                trayPose.SetPositionAndRotation(palm - tilt * trayGripOffset, tilt);
                pattyTray.SetTrayDrawOrder(actor.sortingOrder + 2); pattyTray.SyncTrayPresentation();
                if (!spilledThisEvent && Mathf.Abs(tiltAngle) >= settings.spillAngle) SpillFromHeldTray();
            }
            else if (trayHeld)
            {
                trayHeld = false; trayReturning = true; trayReturnAge = 0;
                droppedTrayPosition = trayPose.position; droppedTrayAngle = trayPose.eulerAngles.z;
            }
            if (t >= 1) { actor.transform.position = stop; ChangePhase(Phase.Escaping); }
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
                Vector3 velocity = trayPose.right * height * (1 + (i % 3) * .12f) + Vector3.up * height * .45f;
                float floorY = stop.y + height * .035f;
                float fall = Mathf.Max(0, source.transform.position.y - floorY);
                float landing = (velocity.y + Mathf.Sqrt(velocity.y * velocity.y + 8 * height * fall)) / (4 * height);
                fallingPatties.Add(new FallingPatty { renderer = falling, start = source.transform.position, initialAngle = source.transform.eulerAngles.z,
                    velocity = velocity, landingAfter = Mathf.Max(0, landing), floorY = floorY });
            }
            int removed = PattyTrayStock.Instance.SpillAll();
            if (removed > 0) spillsThisAttempt++;
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.TrayPlace);
        }
        void TickEmptyTrayReturn(float delta)
        {
            if (!trayReturning) return;
            trayReturnAge += delta; float t = Mathf.Clamp01(trayReturnAge / Mathf.Max(.1f, settings.trayReturnSeconds));
            trayPose.position = Vector3.Lerp(droppedTrayPosition, trayCenter, Mathf.SmoothStep(0, 1, t)) + Vector3.up * height * .08f * Mathf.Sin(t * Mathf.PI);
            trayPose.rotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(droppedTrayAngle, 0, t));
            pattyTray.SyncTrayPresentation();
            if (t >= 1) RestoreTrayPose();
        }
        void EndEvent()
        {
            phase = settings.limitPerAttempt > 0 && spillsThisAttempt >= settings.limitPerAttempt ? Phase.Finished : Phase.Cooldown;
            age = 0; RestoreTrayPose(); SetDoorOpen(0); SetVisible(true);
        }
        void SetDoorOpen(float value)
        {
            doorOpen = Mathf.Clamp01(value);
            if (doorLeaf != null) doorLeaf.transform.rotation = Quaternion.Euler(0, -105 * doorOpen, 0);
        }
        void ShowActor(Sprite pose, float sourceHeight, Vector3 position, bool faceLeft)
        {
            actor.enabled = true; actor.sprite = pose; actor.flipX = faceLeft;
            actor.maskInteraction = SpriteMaskInteraction.None;
            actor.transform.position = position; actor.transform.localScale = Vector3.one * (height / sourceHeight);
        }
        void TickFallingPatties(float delta)
        {
            if (fallingPatties.Count == 0) return;
            fallingAge += delta; float t = fallingAge / settings.scatteredPattySeconds;
            foreach (var patty in fallingPatties)
            {
                float flight = Mathf.Min(fallingAge, patty.landingAfter);
                Vector3 position = patty.start + patty.velocity * flight + Vector3.down * height * 2 * flight * flight;
                if (fallingAge >= patty.landingAfter)
                {
                    position.y = patty.floorY;
                    position.x += patty.velocity.x * .18f * (fallingAge - patty.landingAfter);
                }
                patty.renderer.transform.position = position;
                patty.renderer.transform.rotation = Quaternion.Euler(0, 0, patty.initialAngle - flight * 220);
                patty.renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01(t));
            }
            if (t >= 1) ClearFallingPatties();
        }
        void SetVisible(bool visible)
        {
            if (actor != null) actor.enabled = visible && IsPerforming && phase != Phase.OpeningDoor;
            if (restoredCountertop != null) restoredCountertop.enabled = visible;
            if (grippingHand != null) grippingHand.enabled = visible && phase == Phase.Overturning && carryFrame >= 1 && carryFrame <= 5;
            if (doorMask != null) doorMask.enabled = visible && IsPerforming;
            bool showDoor = visible && IsPerforming && doorOpen > 0;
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
            foreach (var frames in new[] { emergeFrames, overturnFrames, walkFrames, runFrames, handFrames })
                if (frames != null) foreach (var sprite in frames) Destroy(sprite);
            if (material != null) Destroy(material);
            if (independentTraySprite != null) Destroy(independentTraySprite);
            if (countertopSprite != null) Destroy(countertopSprite);
            if (doorSprite != null) Destroy(doorSprite);
            if (apertureSprite != null) Destroy(apertureSprite);
            if (instance == this) instance = null;
        }
    }
}
