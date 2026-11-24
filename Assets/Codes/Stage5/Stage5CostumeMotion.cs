using CookAndRun.Progression;
using UnityEngine;

namespace CookAndRun.Stage5
{
    /// <summary>프론트 전용 코스튬 표시. 이동은 실제 달리기 스프라이트, 정지 작업은 원화의 작은 손동작을 사용한다.
    /// 물리/이동 속도/재고는 수정하지 않는다.</summary>
    public sealed class Stage5CostumeMotion : MonoBehaviour
    {
        SpriteRenderer actor;
        Sprite original, costume;
        Animator animator;
        bool animatorEnabled;
        Vector3 originalScale, previous;
        Vector2[] rest;
        ushort[] triangles;
        float phase, height;
        bool rival;
        Mesh mesh;
        MeshRenderer meshRenderer;
        Material material;
        GameObject meshObject;
        bool originalForceRenderingOff;
        Vector3[] pose;
        float workAmount, smoothSpeed;
        Sprite[] runFrames, walkFrames;
        bool showingWalk;
        float runDistance, stillSeconds, worldHeight;
        bool showingRun, cinematicPose;
        bool kitchenSheet, facingRight;
        Sprite[] idleFrames, leftWalkFrames, leftRunFrames;
        float idleSeconds;
        internal CookAndRun.Delivery.StudioDeliveryHall hall;
        /// <summary>프론트/검증 담당 읽기: 준비된 달리기 프레임 수. 6이 아니면 원화 표시를 유지하고 오류를 기록한다.</summary>
        public int RunFrameCount => runFrames == null ? 0 : runFrames.Length;
        /// <summary>프론트/검증 담당 읽기: 현재 실제 달리기 프레임을 표시하는지 여부. 시간/이동을 변경하지 않는다.</summary>
        public bool IsUsingRunFrames => showingRun && !showingWalk;
        /// <summary>프론트 검증 담당 읽기: 기존 걷기 포즈를 보존한 흰색 코스튬 프레임 수. 상태를 변경하지 않는다.</summary>
        public int WalkFrameCount => walkFrames == null ? 0 : walkFrames.Length;
        /// <summary>프론트/검증 읽기: 정지/이동 전환에서 유지하는 캐릭터 기준 키(월드 단위). 공중 자세의 높이 변화와 구분한다.</summary>
        public float ReferenceHeight => worldHeight;
        /// <summary>사장 연출 담당이 설비 도착/작업 종료 때 지정한다. 실제 조리·재고·진행도를 변경하지 않는다.</summary>
        public bool Working { get; set; }

        /// <summary>프론트 주방/배달 연결이 생성 직후 한 번 호출. source는 기존 표시자, texture는 읽기 가능한 코스튬,
        /// visibleHeight는 기존 캐릭터 실제 높이(월드 단위), boss는 사장 여부. 누락은 false로 원본 유지.
        /// 위치·회차·시간은 변경하지 않으며 OnDestroy에서 원본을 복구한다.</summary>
        public bool Initialize(SpriteRenderer source, Texture2D texture, float visibleHeight, bool boss)
        {
            if (source == null || source.sprite == null || texture == null || visibleHeight <= 0) return false;
            actor = source; original = actor.sprite; originalScale = actor.transform.localScale; rival = boss;
            animator = actor.GetComponent<Animator>(); animatorEnabled = animator != null && animator.enabled;
            if (animator != null) animator.enabled = false;
            kitchenSheet = texture.name.EndsWith("KitchenIdleWalk");
            facingRight = !boss;
            bool usesIdleSheet = kitchenSheet || (!boss && texture.name == "ProtagonistIdleWalkV4");
            var bounds = usesIdleSheet ? PixelBounds(texture.GetPixels32(), texture.width,
                new Rect(0, texture.height * 2 / 3, texture.width / 6, texture.height / 3)) : OpaqueBounds(texture);
            if (usesIdleSheet && !kitchenSheet) BuildWalkFrames(texture, bounds);
            costume = Sprite.Create(texture, bounds, new Vector2(.5f, 0), 100, 0, SpriteMeshType.FullRect);
            height = bounds.height / 100;
            worldHeight = visibleHeight;
            var runTexture = Resources.Load<Texture2D>(kitchenSheet
                ? (boss ? "Stage5/RivalKitchenRun" : "Stage5/ProtagonistKitchenRun")
                : (boss ? "Stage5/RivalRunV3" : "Stage5/ProtagonistRunV3"));
            if (kitchenSheet)
            {
                idleFrames = BuildKitchenRow(texture, 3, 0, bounds.height, "Idle");
                walkFrames = BuildKitchenRow(texture, 3, 1, bounds.height, "WalkRight");
                leftWalkFrames = BuildKitchenRow(texture, 3, 2, bounds.height, "WalkLeft");
                if (runTexture != null)
                {
                    runFrames = BuildKitchenRow(runTexture, 2, 0, bounds.height, "RunRight");
                    leftRunFrames = BuildKitchenRow(runTexture, 2, 1, bounds.height, "RunLeft");
                }
                else Debug.LogError("Stage5: 주방 달리기 시트 연결이 없습니다.", this);
            }
            else if (runTexture != null) BuildRunFrames(texture, bounds, runTexture);
            else Debug.LogError("Stage5: 달리기 시트 연결이 없습니다.", this);
            float factor = visibleHeight / height;
            actor.transform.localScale = new Vector3(factor / Mathf.Abs(actor.transform.parent == null ? 1 : actor.transform.parent.lossyScale.x),
                factor / Mathf.Abs(actor.transform.parent == null ? 1 : actor.transform.parent.lossyScale.y), 1);
            const int columns = 20, rows = 32;
            rest = new Vector2[(columns + 1) * (rows + 1)];
            triangles = new ushort[columns * rows * 6];
            for (int y = 0; y <= rows; y++) for (int x = 0; x <= columns; x++)
                rest[y * (columns + 1) + x] = new Vector2((x / (float)columns - .5f) * bounds.width / 100, y / (float)rows * height);
            int t = 0;
            for (int y = 0; y < rows; y++) for (int x = 0; x < columns; x++)
            {
                ushort a = (ushort)(y * (columns + 1) + x), b = (ushort)(a + 1), c = (ushort)(a + columns + 1), d = (ushort)(c + 1);
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }
            actor.sprite = costume;
            originalForceRenderingOff = actor.forceRenderingOff; actor.forceRenderingOff = true;
            meshObject = new GameObject("Costume Mesh", typeof(MeshFilter), typeof(MeshRenderer));
            meshObject.transform.SetParent(actor.transform, false);
            mesh = new Mesh { name = "Stage5 Costume Pose" }; mesh.MarkDynamic();
            var vertices = new Vector3[rest.Length]; var uv = new Vector2[rest.Length];
            for (int i = 0; i < rest.Length; i++)
            {
                vertices[i] = rest[i];
                uv[i] = new Vector2((bounds.x + (rest[i].x * 100 + bounds.width / 2)) / texture.width,
                    (bounds.y + rest[i].y * 100) / texture.height);
            }
            var indices = new int[triangles.Length]; for (int i = 0; i < indices.Length; i++) indices[i] = triangles[i];
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = indices;
            pose = new Vector3[rest.Length];
            meshObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = meshObject.GetComponent<MeshRenderer>();
            material = new Material(Shader.Find("Sprites/Default")); material.mainTexture = texture;
            meshRenderer.sharedMaterial = material; meshRenderer.sortingLayerID = actor.sortingLayerID; meshRenderer.sortingOrder = actor.sortingOrder;
            previous = transform.position; return true;
        }

        internal static Rect OpaqueBounds(Texture2D texture)
        {
            var pixels = texture.GetPixels32();
            int left = texture.width, right = -1, bottom = texture.height, top = -1;
            for (int y = 0; y < texture.height; y++) for (int x = 0; x < texture.width; x++)
                if (pixels[y * texture.width + x].a >= 64)
                { left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
            return right < left ? new Rect(0, 0, texture.width, texture.height) : new Rect(left, bottom, right - left + 1, top - bottom + 1);
        }

        Sprite[] BuildKitchenRow(Texture2D sheet, int rows, int row, float referenceHeight, string action)
        {
            var pixels = sheet.GetPixels32();
            var cells = new Rect[6];
            var bounds = new Rect[6];
            float floor = float.MaxValue, tallest = 0;
            for (int i = 0; i < 6; i++)
            {
                // 원본 크기가 6/3의 배수가 아니어도 마지막 픽셀까지 각 셀에 포함한다.
                int x = i * sheet.width / 6, right = (i + 1) * sheet.width / 6;
                int y = (rows - row - 1) * sheet.height / rows, top = (rows - row) * sheet.height / rows;
                cells[i] = new Rect(x, y, right - x, top - y);
                bounds[i] = PixelBounds(pixels, sheet.width, cells[i]);
                if (bounds[i].height <= 0) { Debug.LogError("Stage5: 주방 애니메이션 셀이 비어 있습니다.", this); return null; }
                floor = Mathf.Min(floor, bounds[i].yMin - y);
                tallest = Mathf.Max(tallest, bounds[i].height);
            }
            var frames = new Sprite[6];
            float ppu = 100 * tallest / referenceHeight;
            for (int i = 0; i < 6; i++)
            {
                var cell = cells[i];
                var hat = PixelBounds(pixels, sheet.width, new Rect(cell.x, bounds[i].yMax - bounds[i].height * .35f, cell.width, bounds[i].height * .35f));
                frames[i] = Sprite.Create(sheet, cell, new Vector2((hat.center.x - cell.x) / cell.width, floor / cell.height), ppu, 0, SpriteMeshType.FullRect);
                frames[i].name = (rival ? "Rival" : "Protagonist") + action + i;
            }
            return frames;
        }

        void BuildWalkFrames(Texture2D sheet, Rect idleBounds)
        {
            var pixels = sheet.GetPixels32();
            int width = sheet.width / 6, cellHeight = sheet.height / 3;
            var bounds = new Rect[6];
            float floor = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                bounds[i] = PixelBounds(pixels, sheet.width, new Rect(i * width, cellHeight, width, cellHeight));
                floor = Mathf.Min(floor, bounds[i].yMin - cellHeight);
            }
            walkFrames = new Sprite[6];
            var idleHat = PixelBounds(pixels, sheet.width,
                new Rect(idleBounds.x, idleBounds.yMax - idleBounds.height * .35f, idleBounds.width, idleBounds.height * .35f));
            for (int i = 0; i < 6; i++)
            {
                var cell = new Rect(i * width, cellHeight, width, cellHeight);
                var hat = PixelBounds(pixels, sheet.width,
                    new Rect(cell.x, bounds[i].yMax - bounds[i].height * .35f, width, bounds[i].height * .35f));
                float pivotX = (hat.center.x - cell.x - (idleHat.center.x - idleBounds.center.x)) / width;
                walkFrames[i] = Sprite.Create(sheet, cell, new Vector2(pivotX, floor / cellHeight), 100, 0, SpriteMeshType.FullRect);
                walkFrames[i].name = "ProtagonistWalk" + i;
            }
        }

        void BuildRunFrames(Texture2D idle, Rect idleBounds, Texture2D sheet)
        {
            var pixels = sheet.GetPixels32();
            int width = sheet.width / 3, cellHeight = sheet.height / 2;
            var bounds = new Rect[6];
            var hats = new Rect[6];
            var floors = new[] { float.MaxValue, float.MaxValue };
            for (int i = 0; i < 6; i++)
            {
                var cell = new Rect(i % 3 * width, (1 - i / 3) * cellHeight, width, cellHeight);
                bounds[i] = PixelBounds(pixels, sheet.width, cell);
                if (bounds[i].width <= 0) { Debug.LogError("Stage5: 달리기 프레임이 비어 있습니다.", this); return; }
                hats[i] = PixelBounds(pixels, sheet.width, new Rect(cell.x, bounds[i].yMax - bounds[i].height * .35f, cell.width, bounds[i].height * .35f));
                floors[i / 3] = Mathf.Min(floors[i / 3], bounds[i].yMin - cell.y);
            }
            var idleHat = PixelBounds(idle.GetPixels32(), idle.width,
                new Rect(idleBounds.x, idleBounds.yMax - idleBounds.height * .35f, idleBounds.width, idleBounds.height * .35f));
            float referencePixels = 0;
            foreach (var item in bounds) referencePixels = Mathf.Max(referencePixels, item.height);
            runFrames = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                var cell = new Rect(i % 3 * width, (1 - i / 3) * cellHeight, width, cellHeight);
                // 기존 6컷의 동일 배율을 유지한다. 정지 원화 기준 키와 행별 바닥에 맞추고 자세 변화는 보존한다.
                float ppu = 100 * referencePixels / idleBounds.height;
                float idleHeadOffset = idleHat.center.x - idleBounds.center.x;
                float pivotX = (hats[i].center.x - cell.x - idleHeadOffset * ppu / 100) / width;
                runFrames[i] = Sprite.Create(sheet, cell, new Vector2(pivotX, floors[i / 3] / cellHeight), ppu, 0, SpriteMeshType.FullRect);
                runFrames[i].name = (rival ? "Rival" : "Protagonist") + "Run" + i;
            }
        }

        static Rect PixelBounds(Color32[] pixels, int textureWidth, Rect area)
        {
            int left = int.MaxValue, right = -1, bottom = int.MaxValue, top = -1;
            for (int y = Mathf.CeilToInt(area.yMin); y < Mathf.FloorToInt(area.yMax); y++)
                for (int x = Mathf.CeilToInt(area.xMin); x < Mathf.FloorToInt(area.xMax); x++)
                    if (pixels[y * textureWidth + x].a >= 64)
                    { left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
            return right < left ? Rect.zero : new Rect(left, bottom, right - left + 1, top - bottom + 1);
        }

        void LateUpdate()
        {
            if (costume == null || actor == null) return;
            float dx = transform.position.x - previous.x; previous = transform.position;
            if (hall != null && hall.ShowingFaceplant)
            {
                meshRenderer.enabled = false;
                actor.forceRenderingOff = true;
                cinematicPose = true;
                return;
            }
            if (hall != null && hall.CourierStride >= 0 && runFrames != null)
            {
                cinematicPose = true;
                showingRun = true;
                showingWalk = false;
                meshRenderer.enabled = false;
                actor.forceRenderingOff = false;
                actor.flipX = false;
                actor.sprite = runFrames[Mathf.FloorToInt(hall.CourierStride) % runFrames.Length];
                return;
            }
            if (cinematicPose) { showingRun = false; cinematicPose = false; }
            var flow = GameplayLoadingBridge.BusinessFlow;
            float speed = Time.deltaTime > 0 ? Mathf.Abs(dx) / Time.deltaTime : 0;
            bool moving = speed > .15f && speed < 40 && Time.deltaTime > 0;
            bool active = flow != null && flow.CanAcceptActions && !flow.IsClockSuspended;
            if (!moving) speed = 0;
            var body = rival ? null : GetComponentInParent<Rigidbody2D>();
            if (body != null && body.simulated)
            { speed = Mathf.Abs(body.linearVelocity.x); moving = Time.deltaTime > 0 && speed > .15f; }
            var movement = rival ? null : GetComponentInParent<PlayerMovement>();
            var inputAnimator = movement == null ? null : movement.GetComponent<Animator>();
            bool inputDriven = movement != null && movement.enabled && inputAnimator != null;
            bool walking = speed < 7.5f;
            if (inputDriven)
            {
                moving = inputAnimator.GetBool("isWalking");
                walking = inputAnimator.GetFloat("SpeedY") < .75f;
                speed = moving ? (walking ? movement.walkSpeed : movement.runSpeed) : 0;
            }
            if (active)
            {
                showingWalk = walkFrames != null && walking;
                stillSeconds = moving ? 0 : stillSeconds + Time.deltaTime;
                showingRun = runFrames != null && (moving || (rival && showingRun && stillSeconds < .08f));
                if (moving) runDistance += speed * Time.deltaTime;
                else if (!showingRun) runDistance = 0;
                smoothSpeed = Mathf.Lerp(smoothSpeed, speed, 1 - Mathf.Exp(-12 * Time.deltaTime));
                workAmount = Mathf.MoveTowards(workAmount, rival && Working && !moving ? 1 : 0, Time.deltaTime * 6);
                phase += Time.deltaTime * (2 + smoothSpeed * 1.9f + workAmount * 5);
            }
            float direction = body != null ? body.linearVelocity.x : dx;
            if (kitchenSheet)
            {
                if (active && moving)
                {
                    facingRight = inputDriven ? !movement.GetComponent<SpriteRenderer>().flipX : direction > 0;
                    idleSeconds = 0;
                }
                else if (active) idleSeconds += Time.deltaTime;
                // 이동 시트는 좌우 원화를 각각 사용한다. 정지 원화만 마지막 진행 방향으로 뒤집는다.
                var kitchenFrames = showingRun
                    ? (showingWalk ? (facingRight ? walkFrames : leftWalkFrames) : (facingRight ? runFrames : leftRunFrames))
                    : idleFrames;
                meshRenderer.enabled = false;
                actor.forceRenderingOff = false;
                actor.flipX = !showingRun && (rival ? facingRight : !facingRight);
                if (kitchenFrames != null)
                    actor.sprite = kitchenFrames[showingRun ? Mathf.FloorToInt(runDistance / (showingWalk ? 2.5f : 5f) * 6) % 6 : Mathf.FloorToInt(idleSeconds * 6) % 6];
                return;
            }
            if (active && inputDriven) actor.flipX = movement.GetComponent<SpriteRenderer>().flipX;
            else if (active && moving && Mathf.Abs(direction) > .0001f) actor.flipX = rival ? direction > 0 : direction < 0;
            float work = Mathf.Sin(phase) * workAmount;
            for (int i = 0; i < pose.Length; i++)
            {
                var p = rest[i]; float y = p.y / height;
                float arm = Mathf.Clamp01((Mathf.Abs(p.x) / (costume.rect.width / 100) - .23f) * 7) *
                    Mathf.Clamp01((.47f - y) * 12) * Mathf.Clamp01((y - .14f) * 15);
                p.y += work * height * .025f * arm;
                pose[i] = p;
            }
            mesh.vertices = pose; mesh.RecalculateBounds();
            meshRenderer.enabled = actor.enabled && !showingRun;
            meshObject.transform.localScale = new Vector3(actor.flipX ? -1 : 1, 1, 1);
            material.color = actor.color;
            actor.forceRenderingOff = !showingRun;
            var frames = showingWalk ? walkFrames : runFrames;
            actor.sprite = showingRun ? frames[Mathf.FloorToInt(runDistance / (showingWalk ? 2.5f : 5f) * 6) % 6] : costume;
        }

        void OnDestroy()
        {
            if (actor != null) { actor.sprite = original; actor.transform.localScale = originalScale; actor.forceRenderingOff = originalForceRenderingOff; }
            if (animator != null) animator.enabled = animatorEnabled;
            if (costume != null) Destroy(costume);
            if (walkFrames != null) foreach (var frame in walkFrames) if (frame != null) Destroy(frame);
            if (runFrames != null) foreach (var frame in runFrames) if (frame != null) Destroy(frame);
            if (idleFrames != null) foreach (var frame in idleFrames) if (frame != null) Destroy(frame);
            if (leftWalkFrames != null) foreach (var frame in leftWalkFrames) if (frame != null) Destroy(frame);
            if (leftRunFrames != null) foreach (var frame in leftRunFrames) if (frame != null) Destroy(frame);
            if (mesh != null) Destroy(mesh); if (material != null) Destroy(material); if (meshObject != null) Destroy(meshObject);
        }
    }
}
