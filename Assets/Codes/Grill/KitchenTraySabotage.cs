using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Cooking
{
    /// <summary>Stage 4 주방의 문 열기 → 접근 → 엎기 → 도주 연출. 실제 손실은 트레이 보관함에 한 번만 요청한다.</summary>
    public sealed class KitchenTraySabotage : MonoBehaviour
    {
        enum Phase { Waiting, OpeningDoor, Emerging, Approaching, Overturning, Escaping, EnteringDoor, ClosingDoor, Cooldown, Finished }
        sealed class FallingPatty
        {
            public SpriteRenderer renderer;
            public Vector3 start, velocity;
        }
        static KitchenTraySabotage instance;
        readonly List<FallingPatty> fallingPatties = new List<FallingPatty>();
        readonly RaycastHit2D[] movementHits = new RaycastHit2D[24];
        KitchenTraySabotageSettings settings;
        KitchenCookingConfig cooking;
        SpriteRenderer map, actor, movingTray, doorLeaf, doorInterior;
        Sprite doorSprite, apertureSprite;
        SpriteMask doorMask;
        Transform player;
        Sprite[] emergeFrames, overturnFrames, walkFrames, runFrames;
        Phase phase;
        int runToken = -1;
        float age, fallingAge, height, doorOpen, movedDistance, footstepDistance;
        bool spilledThisEvent;
        int spillsThisAttempt;
        Vector3 trayCenter, stop, entrance, insideDoor;
        Material material;
        int movementMask;

        /// <summary>표시/검증 담당이 읽는 현재 회차의 실제 엎기 완료 여부. 조회만 하며 주방 왕복으로 초기화하지 않는다.</summary>
        public bool HasOverturned => spillsThisAttempt > 0;
        /// <summary>표시/검증 담당이 읽는 문 열기부터 문 닫기까지의 재생 여부. 게임 진행이나 입력 잠금은 만들지 않는다.</summary>
        public bool IsPerforming => phase >= Phase.OpeningDoor && phase <= Phase.ClosingDoor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }

        /// <summary>Kitchen 설치 담당이 로드 직후 기존 플레이어·배경·설정을 연결한다. 적용 스테이지 외에는 생성하지 않는다.
        /// 같은 회차의 주방/조립 왕복은 진행을 이어 쓰며 트레이·인벤토리는 초기화하지 않는다.</summary>
        public static void Connect(Transform character, SpriteRenderer background, KitchenCookingConfig config)
        {
            var data = Resources.Load<KitchenTraySabotageSettings>("Stage4Sabotage/Settings");
            if (!GameplayLoadingBridge.HasBusinessRun || data == null || !data.AffectsTray(GameplayLoadingBridge.CurrentChapterNumber) ||
                data.walkingAtlas == null || data.cabinetMotionAtlas == null || data.escapeAtlas == null || data.emptyTray == null) return;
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
            stop = new Vector3(trayCenter.x - height * .32f, floor, 0);
            actor.sortingLayerID = movingTray.sortingLayerID = body != null ? body.sortingLayerID : map.sortingLayerID;
            actor.sortingOrder = (body != null ? body.sortingOrder : map.sortingOrder) + 1;
            movingTray.sortingOrder = actor.sortingOrder + 1;
            doorLeaf.sortingLayerID = actor.sortingLayerID; doorLeaf.sortingOrder = actor.sortingOrder + 1;
            doorInterior.sortingLayerID = map.sortingLayerID; doorInterior.sortingOrder = map.sortingOrder + 1;
            doorMask.backSortingLayerID = doorMask.frontSortingLayerID = actor.sortingLayerID;
            doorMask.backSortingOrder = actor.sortingOrder - 1; doorMask.frontSortingOrder = actor.sortingOrder;
            Vector3 low = MapPoint(door.min), high = MapPoint(door.max);
            doorInterior.transform.position = doorMask.transform.position = (low + high) * .5f;
            doorInterior.transform.localScale = doorMask.transform.localScale = new Vector3(high.x - low.x, high.y - low.y, 1);
            doorLeaf.transform.position = MapPoint(new Vector2(door.xMax, door.center.y));
            doorLeaf.transform.localScale = new Vector3((high.x - low.x) / doorSprite.bounds.size.x, (high.y - low.y) / doorSprite.bounds.size.y, 1);
            movingTray.transform.position = trayCenter;
            float width = map.bounds.size.x * config.pattyTrayColumnSpacing * 2.5f / 2048;
            movingTray.transform.localScale = Vector3.one * (width / settings.emptyTray.bounds.size.x);
            EnsureAttempt(); SetDoorOpen(doorOpen); SetVisible(false);
        }
        void CreateVisuals()
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            material = new Material(shader);
            actor = Renderer("RivalEmployee"); movingTray = Renderer("OverturnedPattyTray"); movingTray.sprite = settings.emptyTray;
            // 프레임마다 발의 실제 접지점을 맞추되 재생 중 프레임 크기/캐릭터 배율은 바꾸지 않는다.
            emergeFrames = Slice(settings.cabinetMotionAtlas, 4, 512, 0, 497, new[] { 223f, 224f, 205f, 194f }, "Emerge");
            overturnFrames = Slice(settings.cabinetMotionAtlas, 4, 512, 512, 467, new[] { 192f, 204f, 200f, 194f }, "Overturn");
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
            ClearFallingPatties(); SetDoorOpen(0); SetVisible(false);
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
            if (SceneManager.GetActiveScene().name != "Kitchen" || BurgerAssemblyOverlay.BlocksKitchenInput || map == null || settings == null ||
                !GameplayLoadingBridge.HasBusinessRun || !settings.AffectsTray(GameplayLoadingBridge.CurrentChapterNumber))
            { SetVisible(false); return; }
            EnsureAttempt();
            if (GameplayLoadingBridge.ShopSession.State == SessionState.Result || GameplayLoadingBridge.IsEndingPending)
            { phase = Phase.Finished; ClearFallingPatties(); SetDoorOpen(0); SetVisible(false); return; }
            SetVisible(true);
            if (Time.timeScale <= 0 || GameplayLoadingBridge.IsLoading || GameplayLoadingBridge.IsSystemMenuOpen ||
                GameplayLoadingBridge.IsTransitionActive || !GameplayLoadingBridge.CanAdvanceBackgroundCooking(false)) return;
            float delta = Time.deltaTime;
            if (phase == Phase.Cooldown && (age += delta) >= settings.cooldownSeconds) ChangePhase(Phase.Waiting);
            if (phase == Phase.Waiting && PattyTrayStock.Instance.Count >= Mathf.Max(1, settings.requiredPatties))
            {
                spilledThisEvent = false; actor.transform.position = insideDoor; actor.sprite = emergeFrames[0];
                movingTray.transform.position = trayCenter; movingTray.transform.rotation = Quaternion.identity;
                ChangePhase(Phase.OpeningDoor);
            }
            TickSequence(delta);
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
                    ShowCabinetMotion(emerge, false);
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
                    // 돌아갈 때도 같은 벽 판정을 사용하고 문 앞에 도착한 뒤에만 몸을 숙인다.
                    SetDoorOpen(Mathf.Clamp01((height * 1.7f - Mathf.Abs(actor.transform.position.x - entrance.x)) / height));
                    if (MoveAlongFloor(entrance, Mathf.Max(settings.walkSpeed + .1f, settings.escapeSpeed), true, delta))
                    { SetDoorOpen(1); ChangePhase(Phase.EnteringDoor); }
                    break;
                case Phase.EnteringDoor:
                    float enter = Mathf.Clamp01(age / Mathf.Max(.1f, settings.emergeSeconds * .55f));
                    ShowCabinetMotion(1 - enter, true);
                    if (enter >= 1) ChangePhase(Phase.ClosingDoor);
                    break;
                case Phase.ClosingDoor:
                    SetDoorOpen(1 - Mathf.Clamp01(age / Mathf.Max(.1f, settings.doorCloseSeconds)));
                    if (doorOpen <= 0) EndEvent();
                    break;
            }
        }
        void ChangePhase(Phase next)
        {
            phase = next; age = 0; movedDistance = footstepDistance = 0;
            SetVisible(true);
        }
        void ShowCabinetMotion(float progress, bool returning)
        {
            Vector3 behindFrame = MapPoint(new Vector2(settings.doorMapRect.xMin, settings.doorMapRect.yMin + 2)) - Vector3.right * height * .6f;
            Vector3 position = progress < .3f
                ? Vector3.Lerp(behindFrame, insideDoor, Mathf.SmoothStep(0, 1, progress / .3f))
                : Vector3.Lerp(insideDoor, entrance, Mathf.SmoothStep(0, 1, (progress - .3f) / .7f));
            ShowActor(emergeFrames[Mathf.Min(3, (int)(progress * 4))], 4.33f, position, !returning);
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
            // 짧은 발돋움으로 높은 작업대에 손을 뻗고 같은 바닥 위치에서 도망간다.
            Vector3 reach = stop + Vector3.up * (height * .24f * Mathf.Sin(t * Mathf.PI));
            ShowActor(overturnFrames[Mathf.Min(3, (int)(t * 4))], 4.05f, reach, false);
            float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .5f));
            movingTray.transform.position = trayCenter + new Vector3(-height * .12f * lift, -height * .08f * lift, 0);
            movingTray.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Mathf.Clamp01((t - .25f) / .75f) * Mathf.PI) * 125);
            if (!spilledThisEvent && t >= .5f)
            {
                // 수량 변경 알림보다 먼저 표시하여 같은 회차에서 중복 실행되지 않게 한다.
                spilledThisEvent = true;
                int removed = PattyTrayStock.Instance.SpillAll();
                if (removed > 0) { spillsThisAttempt++; Scatter(removed); }
                CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.TrayPlace);
            }
            if (t >= 1) { actor.transform.position = stop; ChangePhase(Phase.Escaping); }
        }
        void EndEvent()
        {
            phase = settings.limitPerAttempt > 0 && spillsThisAttempt >= settings.limitPerAttempt ? Phase.Finished : Phase.Cooldown;
            age = 0; SetDoorOpen(0); SetVisible(false);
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
            if (actor != null) actor.enabled = visible && IsPerforming && phase != Phase.OpeningDoor && phase != Phase.ClosingDoor;
            if (doorMask != null) doorMask.enabled = visible && IsPerforming;
            bool showDoor = visible && IsPerforming && doorOpen > 0;
            if (doorLeaf != null) doorLeaf.enabled = showDoor;
            if (doorInterior != null) doorInterior.enabled = showDoor;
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
            foreach (var frames in new[] { emergeFrames, overturnFrames, walkFrames, runFrames })
                if (frames != null) foreach (var sprite in frames) Destroy(sprite);
            if (material != null) Destroy(material);
            if (doorSprite != null) Destroy(doorSprite);
            if (apertureSprite != null) Destroy(apertureSprite);
            if (instance == this) instance = null;
        }
    }
}
