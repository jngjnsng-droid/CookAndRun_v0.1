using CookAndRun.Audio;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>결승 복도의 실제 문 기준으로 이동, 비서의 등장과 입력을 연결한다. 시간·승패·배달 정산은 A가 소유한다.</summary>
    public sealed class StudioDeliveryHall : MonoBehaviour
    {
        const float KickDuration = 1.3f;
        const float CounterSlowSeconds = 1.2f, CounterLandingSeconds = .45f;
        bool kickChasing;
        double kickChaseStarted;
        float kickChaseAge;
        Sprite[] kickFrames;
        float kickStaffPixels, kickCourierPixels;
        double kickImpactTime = -1, counterFlightStarted;
        bool kickCounterHit, spinning;
        Vector3 counterFlightOrigin;
        const float RevealSeconds = .58f, TripFirstSweep = .94f, TripAcceleration = .12f;
        const float TripFallSeconds = .44f;
        const float SecretarySizeMultiplier = 1.1f;
        const int TripLaps = 3;
        const float ParcelGrabSeconds = .55f;
        bool parcelChasing;
        double parcelChaseStarted;
        float parcelChaseAge, parcelReachX;
        Sprite[] idolFrames;
        float idolPixelScale, tugCourierPixelScale;
        float[] idolFloors;
        Vector3 parcelRestScale;
        int lastPressFrame = -1;
        Stage1DeliveryController scene;
        Stage1Run run;
        GameFlowController flow;
        Stage5DeliveryRace race;
        StudioCast cast;
        StudioFirstPersonHandOff guest;
        StudioEncounterPanel panel;
        RectTransform canvas;
        Transform[] doors;
        Camera hallCamera;
        Stage1CameraFollow follow;
        SpriteRenderer secretary, bag, playerArt, faceplant;
        Material courierGroundMaterial;
        Vector3 fallScale;
        Sprite[] tripFrames;
        Sprite[] courierGroundFrames;
        Sprite[] fleeFrames;
        float[] fleeHeights;
        bool fleeing;
        int fleeRoom;
        double fleeStarted;
        float fleeOriginX;
        Vector3 secretaryRestScale;
        float crawlDistance, previousCrawlX;
        bool crawlFacingLeft;
        SpriteRenderer[] whistleNotes;
        Sprite[] whistleSprites;
        SpriteRenderer tutorialSweat;
        Sprite[] sweatSprites;
        float tripContactX, tripApproachSeconds;
        Quaternion playerRest;
        bool movementEnabled, movementLocked, tipped;
        int token, presses, eventFrame, resolvedFrame, focusedRoom;
        float worldHeight, floorY, secretaryFootInset;
        double eventStart, decisionTime;
        float encounterOrigin, decisionX, attackX, attackHeight, zoom;
        bool decided, evaded;
        Sprite toothSprite;
        Texture2D toothTexture;
        SpriteRenderer[] teeth;
        /// <summary>결승 의상 표시자가 LateUpdate에서 읽는 달리기 프레임 위치. 음수이면 일반 이동 포즈를 사용한다.</summary>
        public float CourierStride { get; private set; } = -1;
        /// <summary>의상 표시 전용 점프 높이(월드 단위). 물리 바닥과 문 판정은 따로 유지한다.</summary>
        public float CourierLift { get; private set; }
        /// <summary>의상 표시 전용 착지 압축률(0~1). 낙법의 충격이 지난 뒤 0으로 복원된다.</summary>
        public float CourierSquash { get; private set; }

        /// <summary>결승 의상 담당이 매 프레임 읽는다. 전용 넘어짐/기어가기 포즈가 보이는 동안 일반 의상 렌더링을 쉰다.</summary>
        public bool ShowingFaceplant => faceplant != null && faceplant.enabled;

        float AmbushX => race.RoomNumber == 1 ? Door.position.x - 6.25f : doors[1].position.x + 6.5f;
        // 기존 화분 앞 직원 자리는 급습 발동 지점으로 남기고, 춤은 그보다 왼쪽에서 춘다.
        float ParcelAmbushX => follow.map.bounds.min.x + follow.map.bounds.size.x * (789f + 496 + 720) / 4344;
        float IdolX => ParcelAmbushX - worldHeight * 3.25f;
        float KickTriggerX => follow.map.bounds.min.x + follow.map.bounds.size.x * (1418f + 496 + 720 + 804 - 55) / 4344;
        float TriggerX => race.RoomNumber == 1 ? AmbushX - 2.7f :
            race.RoomNumber == 3 ? KickTriggerX : ParcelAmbushX;

        float TripContactRootX
        {
            get
            {
                if (tripFrames == null || courierGroundFrames == null) return AmbushX - .9f;
                float staffScale = SecretaryHeight / tripFrames[8].bounds.size.y;
                float staffWidth = tripFrames[11].bounds.size.x * staffScale;
                float staffToe = AmbushX - staffWidth * .5f + staffWidth * .055f;
                float courierScale = worldHeight / courierGroundFrames[0].bounds.size.y;
                // 이 포즈는 손끝이 신발보다 앞에 있다. 외곽 끝 대신 실제 앞 신발의 발등/발끝 안쪽을 기준으로 맞춘다.
                float courierToe = courierGroundFrames[0].bounds.max.x * courierScale - worldHeight * .085f;
                return staffToe - courierToe;
            }
        }
        float TripApproachStartX => Mathf.Min(AmbushX - 1.8f, TripContactRootX - worldHeight * .55f);

        bool AtDoor => Mathf.Abs(scene.player.position.x - Door.position.x) <= scene.doorInteractionRadius;
        Transform Door => doors[race.RoomNumber - 1];
        bool GuestOpen => guest != null && guest.IsOpen;
        float SecretaryHeight => worldHeight * .93f * SecretarySizeMultiplier;

        /// <summary>공용 HUD에서 주문/이동 버튼 표시를 결정할 때 읽는다. 직원 접근·방해·회복·VIP 응대 도중 true다.
        /// 접근 중 좌우 이동은 별도로 유지하므로 이 값으로 PlayerMovement를 잠그지 않는다.</summary>
        public bool IsBusy => GuestOpen || IsKickApproaching || IsParcelApproaching || race != null &&
            (race.Phase == Stage5RacePhase.Encounter || race.Phase == Stage5RacePhase.Recovering);
        /// <summary>표시·검증 담당이 매 프레임 읽는 제3대기실 접근 여부. 이 동안은 기존 이동·달리기·시계를 유지한다.
        /// 직원과 거리가 가까워져 실제 조우가 시작되면 false다. 구독 불필요, 상태 변경 요청이 아니다.</summary>
        public bool IsKickApproaching => kickChasing && race != null && race.RoomNumber == 3 && race.Phase == Stage5RacePhase.AwaitingEncounter;

        /// <summary>B/검증 담당이 매 프레임 읽는 제2대기실 급습 접근 여부. 기존 직원 자리를 통과한 뒤부터
        /// 실제로 따라잡을 때까지 true다. 구독/해제는 불필요하다. 새 화면은 현재 값을 읽으며
        /// 이동·시간·재화를 이 값으로 변경하지 않는다. 상태 변경은 GameFlowController만 요청한다.</summary>
        public bool IsParcelApproaching => parcelChasing && race != null && race.RoomNumber == 2 && race.Phase == Stage5RacePhase.AwaitingEncounter;

        /// <summary>배달 씬 시작 시 B가 현재 컨트롤러와 회차로 한 번 호출한다. 기존 문·카메라·플레이어를 재사용한다.</summary>
        public void Initialize(Stage1DeliveryController delivery, Stage1Run owner)
        {
            scene = delivery;
            run = owner;
            flow = GameFlowController.Instance;
            race = flow.Session.StudioRace;
            token = run.AttemptToken;
            doors = scene.doors;
            if (run.ReturnPositionX.HasValue)
            {
                var position = scene.player.position;
                position.x = run.ReturnPositionX.Value;
                scene.player.position = position;
            }
            hallCamera = Camera.main;
            follow = hallCamera != null ? hallCamera.GetComponent<Stage1CameraFollow>() : null;
            if (follow != null) follow.enabled = false;
            foreach (var minimap in FindObjectsByType<DeliveryMinimap>(FindObjectsSortMode.None))
            {
                minimap.enabled = false;
                if (minimap.panel != null) minimap.panel.gameObject.SetActive(false);
            }
            canvas = (RectTransform)scene.view.GetComponentInParent<Canvas>().rootCanvas.transform;
            cast = StudioCast.Load();
            panel = new StudioEncounterPanel(canvas, scene.view.assetPack?.prompt?.normal, cast.counterSpeechBubble);
            var display = scene.player.GetComponent<DeliveryCharacterPresentation>();
            playerArt = display != null && display.display != null ? display.display : scene.player.GetComponent<SpriteRenderer>();
            playerRest = playerArt.transform.localRotation;
            worldHeight = Mathf.Max(.7f, playerArt.bounds.size.y * .83f);
            floorY = playerArt.bounds.min.y + playerArt.bounds.size.y * .12f;
            // 384px 셀에서 서 있는 비서의 신체는 248px이고 신발 아래에 4px 투명 여백이 있다.
            // 공중 자세도 같은 픽셀 배율을 써서 웅크린 만큼만 작아 보이게 한다.
            var idle = SecretaryIdle(race.RoomNumber);
            float secretaryPixel = SecretaryHeight / 248;
            secretaryFootInset = 4 * secretaryPixel;
            secretary = Actor("경쟁사 비서", idle, idle != null ? idle.rect.height * secretaryPixel : worldHeight);
            // 복도에서 겹쳐 지나가거나 방해받는 동안에도 주인공이 NPC 앞에 표시된다.
            secretary.sortingOrder = playerArt.sortingOrder - 1;
            bag = Actor("배달 음식 봉투", scene.view.art.Food("bag"), worldHeight * .44f);
            parcelRestScale = bag.transform.localScale;
            faceplant = Actor("얼굴부터 착지", cast.courierFaceplant, worldHeight * .55f);
            // 평상시 Stage5CostumeMotion과 같은 비조명 표시를 사용하고 장면/원본의 공유 틴트와 분리한다.
            courierGroundMaterial = new Material(Shader.Find("Sprites/Default")) { color = Color.white };
            faceplant.sharedMaterial = courierGroundMaterial;
            fallScale = faceplant.transform.localScale;
            secretaryRestScale = secretary.transform.localScale;
            LoadTripFrames();
            LoadCourierGroundFrames();
            LoadFleeFrames();
            LoadWhistleNotes();
            LoadCrawlSweat();
            LoadIdolFrames();
            LoadKickFrames();
            previousCrawlX = scene.player.position.x;
            // 한 회차 안에서 씬을 다시 열어도 유효한 현재 문으로 시작한다.
            focusedRoom = race.RoomNumber;
            SetCamera(true);
        }

        SpriteRenderer Actor(string label, Sprite sprite, float height)
        {
            var actor = new GameObject(label).AddComponent<SpriteRenderer>();
            actor.transform.SetParent(transform, false);
            actor.sortingLayerID = playerArt.sortingLayerID;
            actor.sortingOrder = playerArt.sortingOrder + 4;
            actor.sharedMaterial = playerArt.sharedMaterial;
            actor.sprite = sprite;
            if (sprite != null) actor.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
            actor.enabled = false;
            return actor;
        }

        Sprite SecretaryIdle(int room) => room == 1 ? cast?.secretaryTripIdle :
            room == 2 ? cast?.secretaryIdol : cast?.secretaryKickIdle;

        void LoadIdolFrames()
        {
            var sheet = Resources.Load<Texture2D>("Stage5/IdolParcelV1");
            if (sheet == null) { Debug.LogError("Stage5: 아이돌 춤/봉투 쟁탈 시트 누락", this); return; }
            idolFrames = new Sprite[18];
            idolFloors = new float[3];
            var pixels = sheet.GetPixels32();
            int width = sheet.width / 6;
            var bounds = new Rect[18];
            for (int row = 0; row < 3; row++)
            {
                int top = sheet.height - row * sheet.height / 3;
                int bottom = sheet.height - (row + 1) * sheet.height / 3;
                float floor = top;
                for (int col = 0; col < 6; col++)
                {
                    int i = row * 6 + col;
                    bounds[i] = GroundBodyBounds(pixels, sheet.width, col * width, bottom, width, top - bottom);
                    floor = Mathf.Min(floor, bounds[i].yMin);
                }
                idolFloors[row] = sheet.height - top + (top - floor);
                for (int col = 0; col < 6; col++)
                {
                    int i = row * 6 + col;
                    var rect = bounds[i];
                    idolFrames[i] = Sprite.Create(sheet, rect,
                        new Vector2((col * width + width * .5f - rect.x) / rect.width, (floor - rect.y) / rect.height),
                        100, 0, SpriteMeshType.FullRect);
                    idolFrames[i].name = "IdolParcelV1_" + i;
                }
            }
            idolPixelScale = SecretaryHeight / bounds[7].height;
            tugCourierPixelScale = worldHeight / bounds[13].height;
            idolFloors[1] -= sheet.height / 3;
            idolFloors[2] -= 2 * sheet.height / 3;
        }

        void DanceIdol()
        {
            if (idolFrames == null) return;
            int frame = (int)(flow.Session.ElapsedSeconds * 7) % 6;
            secretary.sprite = idolFrames[frame];
            secretary.transform.localScale = Vector3.one * (idolPixelScale * 100);
            secretary.transform.localRotation = Quaternion.identity;
            secretary.flipX = false; secretary.enabled = true;
            secretary.transform.position = new Vector3(IdolX, floorY, secretary.transform.position.z);
        }

        float ParcelGrip(SpriteRenderer actor, int frame, float pixelX, float pixelY, float x, bool courier)
        {
            float scale = courier ? tugCourierPixelScale : idolPixelScale;
            actor.sprite = idolFrames[frame]; actor.enabled = true; actor.flipX = true;
            actor.transform.localRotation = Quaternion.identity;
            actor.transform.localScale = Vector3.one * (scale * 100);
            actor.transform.position = new Vector3(x + (pixelX - 128) * scale, floorY, actor.transform.position.z);
            return floorY + (idolFloors[frame / 6] - pixelY) * scale;
        }

        void DrawParcelTug(float age, bool release = false)
        {
            if (idolFrames == null) return;
            int frame = release ? 5 : age < ParcelGrabSeconds ? 0 : 1 + (int)((age - ParcelGrabSeconds) * 7) % 4;
            float strength = (float)race.ParcelTug.Gauge / 100;
            float bagX = encounterOrigin - worldHeight * (.44f + (.5f - strength) * .16f);
            float[] rivalHandX = { 78, 87, 98, 83, 93, 80 };
            float[] rivalHandY = { 215, 216, 216, 210, 217, 214 };
            float[] courierHandX = { 194, 185, 183, 188, 187, 194 };
            float[] courierHandY = { 211, 211, 211, 211, 211, 211 };
            bag.enabled = true;
            bag.transform.localRotation = Quaternion.identity;
            bag.transform.localScale = Vector3.one * (worldHeight * .34f / bag.sprite.bounds.size.y);
            float halfGripWidth = bag.bounds.size.x * .32f;
            float courierGrip = ParcelGrip(faceplant, 12 + frame, courierHandX[frame], courierHandY[frame], bagX + halfGripWidth, true);
            faceplant.sharedMaterial = courierGroundMaterial; faceplant.color = Color.white;
            CourierStride = -1; CourierLift = CourierSquash = 0;
            float rivalGrip = ParcelGrip(secretary, 6 + frame, rivalHandX[frame], rivalHandY[frame], bagX - halfGripWidth, false);
            // 종이 봉투 접힌 윗변의 두 모서리를 손 접점에 맞춘다. 사각 셀의 위 중앙은 실제 접는 선이 아니다.
            float width = bag.sprite.bounds.size.x * bag.transform.localScale.x;
            float height = bag.sprite.bounds.size.y * bag.transform.localScale.y;
            float angle = (Mathf.Atan2(courierGrip - rivalGrip, halfGripWidth * 2) - Mathf.Atan2(height * .10f, width * .64f)) * Mathf.Rad2Deg;
            bag.transform.localRotation = Quaternion.Euler(0, 0, angle);
            var grip = new Vector3(bagX, (courierGrip + rivalGrip) * .5f, bag.transform.position.z);
            bag.transform.position = grip - bag.transform.localRotation * (Vector3.up * height * .40f);
            if (!release && age < ParcelGrabSeconds)
            {
                float reach = Mathf.SmoothStep(0, 1, age / ParcelGrabSeconds);
                var courierPosition = faceplant.transform.position;
                courierPosition.x = Mathf.Lerp(scene.player.position.x, courierPosition.x, reach);
                faceplant.transform.position = courierPosition;
                var idolPosition = secretary.transform.position;
                idolPosition.x = Mathf.Lerp(parcelReachX, idolPosition.x, reach);
                secretary.transform.position = idolPosition;
                bag.enabled = age >= .18f;
            }
        }

        void UpdateParcelEncounter(float age, bool held)
        {
            if (decided)
            {
                DrawParcelTug(age, true);
                panel.Hide();
                float outcome = (float)(flow.Session.ElapsedSeconds - decisionTime);
                if (!evaded)
                {
                    UpdateSecretaryExit();
                    Place(bag, secretary.bounds.center.x - worldHeight * .15f, floorY + worldHeight * .34f);
                }
                else
                {
                    secretary.transform.position += Vector3.left * worldHeight * Mathf.SmoothStep(0, .35f, outcome / .4f);
                    Place(bag, faceplant.bounds.center.x - worldHeight * .25f, floorY + worldHeight * .28f);
                }
                if (outcome >= (evaded ? .4f : .8f)) FinishEncounter(evaded);
                return;
            }
            DrawParcelTug(age);
            if (age < ParcelGrabSeconds) { panel.Hide(); return; }
            flow.TickStudioParcelTug(token, Time.deltaTime, held);
            panel.ParcelTug((float)race.ParcelTug.Gauge);
            if (race.ParcelTug.Encountered && !race.ParcelTug.Active)
            {
                decided = true; evaded = race.ParcelTug.Won;
                decisionTime = flow.Session.ElapsedSeconds;
                if (!evaded) StartSecretaryExit();
            }
        }

        void LoadKickFrames()
        {
            var sheet = Resources.Load<Texture2D>("Stage5/KickCounterV1");
            if (sheet == null) { Debug.LogError("Stage5: 날아차기/반격 시트 누락", this); return; }
            kickFrames = new Sprite[18];
            var pixels = sheet.GetPixels32();
            int width = sheet.width / 6;
            var bounds = new Rect[18];
            for (int row = 0; row < 3; row++)
            {
                int top = sheet.height - row * sheet.height / 3;
                int bottom = sheet.height - (row + 1) * sheet.height / 3;
                float floor = top;
                for (int col = 0; col < 6; col++)
                {
                    int i = row * 6 + col;
                    bounds[i] = GroundBodyBounds(pixels, sheet.width, col * width, bottom, width, top - bottom);
                    floor = Mathf.Min(floor, bounds[i].yMin);
                }
                for (int col = 0; col < 6; col++)
                {
                    int i = row * 6 + col;
                    var rect = bounds[i];
                    var pivot = row == 2 ? Vector2.one * .5f :
                        new Vector2((col * width + width * .5f - rect.x) / rect.width, (floor - rect.y) / rect.height);
                    kickFrames[i] = Sprite.Create(sheet, rect, pivot, 100, 0, SpriteMeshType.FullRect);
                    kickFrames[i].name = "KickCounterV1_" + i;
                }
            }
            kickStaffPixels = SecretaryHeight / bounds[0].height;
            kickCourierPixels = worldHeight / bounds[6].height;
        }

        void DrawKickAttack(float flight)
        {
            if (kickFrames == null) return;
            int frame = flight < .14f ? 1 : flight < .38f ? 2 : flight < .78f ? 3 : 4;
            secretary.sprite = kickFrames[frame];
            secretary.transform.localScale = Vector3.one * (kickStaffPixels * 100);
            secretary.transform.localRotation = Quaternion.identity;
            secretary.flipX = false; secretary.enabled = true;
            secretary.transform.position = new Vector3(
                Mathf.Lerp(encounterOrigin - worldHeight * 1.85f, encounterOrigin - worldHeight * .28f, flight),
                floorY + Mathf.Sin(flight * Mathf.PI) * worldHeight * .18f, secretary.transform.position.z);
        }

        void CounterCourier(int frame, float lift)
        {
            faceplant.sprite = kickFrames[6 + frame];
            faceplant.sharedMaterial = courierGroundMaterial; faceplant.color = Color.white;
            faceplant.enabled = true; faceplant.flipX = false;
            faceplant.transform.localRotation = Quaternion.identity;
            faceplant.transform.localScale = Vector3.one * (kickCourierPixels * 100);
            faceplant.transform.position = new Vector3(encounterOrigin - worldHeight * .16f, floorY + lift, faceplant.transform.position.z);
            CourierStride = -1; CourierLift = lift; CourierSquash = 0;
        }

        void StartCounterFlight()
        {
            kickCounterHit = true;
            spinning = fleeing = true;
            fleeRoom = 3;
            counterFlightStarted = flow.Session.ElapsedSeconds;
            counterFlightOrigin = secretary.bounds.center;
            GameAudio.Play(SoundCue.TrayPlace);
            // 발차기 접촉 프레임에 기존 배달 카메라로 즉시 돌아온다.
            zoom = 0;
            SetCamera(true);
            UpdateCounterFlight();
        }

        void UpdateCounterFlight()
        {
            if (!spinning) return;
            float age = Mathf.Max(0, (float)(flow.Session.ElapsedSeconds - counterFlightStarted));
            secretary.sprite = kickFrames[12 + Mathf.Min(5, (int)(age * 10))];
            secretary.transform.localScale = Vector3.one * (kickStaffPixels * 100);
            secretary.transform.position = counterFlightOrigin + new Vector3(-worldHeight * 6f * age,
                worldHeight * (.7f * age - 1.4f * age * age), 0);
            secretary.transform.localRotation = Quaternion.Euler(0, 0, age * 1080);
            secretary.flipX = false; secretary.enabled = true;
            float left = hallCamera.transform.position.x - hallCamera.orthographicSize * hallCamera.aspect;
            if (secretary.bounds.max.x < left - worldHeight * .25f)
            {
                secretary.enabled = false; spinning = fleeing = false;
            }
        }

        void StartParcelChase()
        {
            parcelChasing = true;
            parcelChaseStarted = flow.Session.ElapsedSeconds;
            parcelChaseAge = 0;
            if (run.hud != null && run.hud.ordersPanel.activeSelf) run.hud.CloseOrders();
            UpdateParcelChase();
        }

        void UpdateParcelChase()
        {
            float age = Mathf.Max(0, (float)(flow.Session.ElapsedSeconds - parcelChaseStarted));
            float delta = Mathf.Max(0, age - parcelChaseAge);
            parcelChaseAge = age;
            secretary.sprite = fleeFrames[6 + (int)(age * 14) % 6];
            secretary.transform.localScale = Vector3.one * (SecretaryHeight / fleeHeights[1]);
            secretary.transform.localRotation = Quaternion.identity;
            secretary.flipX = false; secretary.enabled = true;
            float closeDistance = worldHeight * .95f;
            float speed = Mathf.Max(worldHeight * 12, Mathf.Abs(scene.playerBody.linearVelocity.x) * 1.7f + worldHeight * 3);
            var position = secretary.transform.position;
            position.x = Mathf.Min(position.x + speed * delta, scene.playerBody.position.x - closeDistance);
            secretary.transform.position = position;
            panel.Hide();
            if (scene.playerBody.position.x - position.x > closeDistance + .001f || !flow.RecordStudioEncounter(token, 2)) return;
            parcelChasing = false;
            parcelReachX = position.x;
            eventStart = flow.Session.ElapsedSeconds;
            eventFrame = Time.frameCount;
            decided = false;
            encounterOrigin = scene.playerBody.position.x;
            LockMovement(true);
            GameAudio.Play(SoundCue.TimeWarning);
            UpdateEncounter();
        }

        void StartKickChase()
        {
            kickChasing = true;
            kickChaseStarted = flow.Session.ElapsedSeconds;
            kickChaseAge = 0;
            secretary.transform.position = new Vector3(scene.playerBody.position.x - worldHeight * 7.5f, floorY, secretary.transform.position.z);
            if (run.hud != null && run.hud.ordersPanel.activeSelf) run.hud.CloseOrders();
            UpdateKickChase();
        }

        void UpdateKickChase()
        {
            float age = Mathf.Max(0, (float)(flow.Session.ElapsedSeconds - kickChaseStarted));
            float delta = Mathf.Max(0, age - kickChaseAge);
            kickChaseAge = age;
            int frame = (int)(age * 11) % 6;
            secretary.sprite = fleeFrames[12 + frame];
            secretary.transform.localScale = Vector3.one * (SecretaryHeight / fleeHeights[2]);
            secretary.transform.localRotation = Quaternion.identity;
            secretary.flipX = false; secretary.enabled = true;
            float closeDistance = worldHeight * 1.85f;
            // 플레이어가 걷거나 뛰어도 실제 속도보다 빠르게 따라잡는다. 고정 시간이나 과거 위치로 순간 이동하지 않는다.
            float speed = Mathf.Max(worldHeight * 9, Mathf.Abs(scene.playerBody.linearVelocity.x) * 1.5f + worldHeight * 2.5f);
            var position = secretary.transform.position;
            position.x = Mathf.Min(position.x + speed * delta, scene.playerBody.position.x - closeDistance);
            secretary.transform.position = position;
            panel.Hide();
            if (scene.playerBody.position.x - position.x > closeDistance + .001f || !flow.RecordStudioEncounter(token, 3)) return;
            kickChasing = false;
            eventStart = flow.Session.ElapsedSeconds;
            eventFrame = Time.frameCount;
            decided = false; kickCounterHit = false; kickImpactTime = -1;
            encounterOrigin = scene.playerBody.position.x;
            LockMovement(true);
            GameAudio.Play(SoundCue.TimeWarning);
            UpdateEncounter();
        }

        void UpdateKickEncounter(float age, bool pressed)
        {
            if (kickFrames == null) return;
            if (decided)
            {
                float sinceDecision = (float)(flow.Session.ElapsedSeconds - decisionTime);
                panel.Hide();
                if (evaded)
                {
                    // 명중 전 반격 구간만 로컬 슬로우로 늘린다. 영업/사장 시계나 전역 timeScale은 변경하지 않는다.
                    float p = sinceDecision < CounterSlowSeconds
                        ? Mathf.Clamp01(sinceDecision / CounterSlowSeconds) * .43f
                        : .43f + .57f * Mathf.Clamp01((sinceDecision - CounterSlowSeconds) / CounterLandingSeconds);
                    int frame = p < .12f ? 0 : p < .27f ? 1 : p < .43f ? 2 : p < .65f ? 3 : p < .83f ? 4 : 5;
                    CounterCourier(frame, worldHeight * .22f * Mathf.Sin(p * Mathf.PI));
                    if (!kickCounterHit)
                    {
                        DrawKickAttack(Mathf.Min(.88f, .70f + p * .33f));
                        if (p >= .43f) StartCounterFlight();
                    }
                    panel.CounterSpeech(hallCamera.WorldToViewportPoint(new Vector3(faceplant.bounds.center.x, faceplant.bounds.max.y + worldHeight * .08f, 0)));
                    if (p >= 1) FinishEncounter(true);
                    return;
                }
                float flight = Mathf.Clamp01(age / KickDuration);
                DrawKickAttack(flight);
                if (kickImpactTime < 0)
                {
                    // 타이밍을 놓쳐도 실제로 날아온 신발이 주인공에 닿기 전에는 넘어지지 않는다.
                    if (flight < .72f || secretary.bounds.max.x < scene.player.position.x - worldHeight * .12f) return;
                    kickImpactTime = flow.Session.ElapsedSeconds;
                    GameAudio.Play(SoundCue.TrayPlace);
                }
                float fallAge = (float)(flow.Session.ElapsedSeconds - kickImpactTime);
                MoveCourier(encounterOrigin + worldHeight * .52f * Mathf.SmoothStep(0, 1, fallAge / TripFallSeconds), 0);
                TripFallPose(fallAge);
                if (fallAge >= TripFallSeconds) FinishEncounter(false);
                return;
            }
            float marker = Mathf.Clamp01(age / KickDuration);
            DrawKickAttack(marker);
            bool ready = marker >= .62f && marker <= .83f;
            panel.Encounter(3, marker, 0, 0, .62f, .83f, ready);
            panel.ShowActionKey(hallCamera.WorldToViewportPoint(new Vector3(encounterOrigin, floorY + worldHeight * 1.2f, 0)), false, ready);
            if (!pressed && marker < 1) return;
            decided = true; evaded = pressed && ready && marker < 1;
            decisionTime = flow.Session.ElapsedSeconds;
            UpdateKickEncounter(age, false);
        }

        void LoadTripFrames()
        {
            var sheet = Resources.Load<Texture2D>("Stage5/TripAndCrawlV1");
            if (sheet == null) { Debug.LogError("Stage5: 다리걸기/기어가기 전용 시트가 없습니다.", this); return; }
            tripFrames = new Sprite[12];
            var pixels = sheet.GetPixels32();
            int width = sheet.width / 4;
            // 생성 원화의 실제 행 사이 여백에 맞춘 경계. 등분하면 기어가기 셀에 다음 행 모자 끝이 섞인다.
            int[] rowTops = { 0, sheet.height * 34 / 100, sheet.height * 62 / 100, sheet.height };
            for (int i = 0; i < tripFrames.Length; i++)
            {
                int row = i / 4;
                int height = rowTops[row + 1] - rowTops[row];
                int ox = i % 4 * width, oy = sheet.height - rowTops[row + 1];
                int left = width, right = -1, bottom = height, top = -1;
                for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
                    if (pixels[(oy + y) * sheet.width + ox + x].a >= 64)
                    { left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
                if (right < left) { Debug.LogError("Stage5: 빈 다리걸기 프레임 " + i, this); continue; }
                tripFrames[i] = Sprite.Create(sheet, new Rect(ox + left, oy + bottom, right - left + 1, top - bottom + 1),
                    new Vector2(.5f, 0), 100, 0, SpriteMeshType.FullRect);
                tripFrames[i].name = "TripAndCrawl" + i;
            }
        }

        void TripSecretary(int frame)
        {
            if (tripFrames == null || tripFrames[frame] == null) return;
            secretary.sprite = tripFrames[frame];
            secretary.flipX = false;
            secretary.transform.localScale = Vector3.one * (SecretaryHeight / tripFrames[8].bounds.size.y);
        }

        void LoadCourierGroundFrames()
        {
            var sheet = Resources.Load<Texture2D>("Stage5/CourierGroundV8");
            if (sheet == null) { Debug.LogError("Stage5: 네 발 기어가기 전용 시트가 없습니다.", this); return; }
            courierGroundFrames = new Sprite[18];
            var pixels = sheet.GetPixels32();
            int width = sheet.width / 6, height = sheet.height / 3;
            for (int i = 0; i < courierGroundFrames.Length; i++)
            {
                int ox = i % 6 * width, oy = (2 - i / 6) * height;
                // 낙법의 뒷신발은 셀 왼쪽으로 최대 12px 넘어간다. 이웃 본체는 연결 성분으로 제외하고
                // 양옆 24px를 더 읽어 같은 몸에 연결된 신발 전체를 보존한다.
                int left = Mathf.Max(0, ox - 24), right = Mathf.Min(sheet.width, ox + width + 24);
                var bounds = GroundBodyBounds(pixels, sheet.width, left, oy, right - left, height);
                if (bounds.width <= 0) { Debug.LogError("Stage5: 빈 네 발 이동 프레임 " + i, this); continue; }
                // 손을 뻗을 때마다 외곽 중앙으로 재정렬하지 않고 같은 셀 중심을 기준으로 이어 붙인다.
                var pivot = new Vector2((ox + width * .5f - bounds.x) / bounds.width, 0);
                courierGroundFrames[i] = Sprite.Create(sheet, bounds,
                    pivot, 100, 0, SpriteMeshType.FullRect);
                courierGroundFrames[i].name = "CourierGroundV8_" + i;
            }
        }

        static Rect GroundBodyBounds(Color32[] pixels, int sheetWidth, int ox, int oy, int width, int height)
        {
            // 셀 경계를 살짝 넘은 이웃 포즈의 신발 끝을 제외하고 연결된 본체의 범위만 사용한다.
            var visited = new bool[width * height];
            var queue = new int[visited.Length];
            int largest = 0;
            Rect result = Rect.zero;
            for (int seed = 0; seed < visited.Length; seed++)
            {
                if (visited[seed] || pixels[(oy + seed / width) * sheetWidth + ox + seed % width].a < 64) continue;
                int head = 0, tail = 1, left = width, right = -1, bottom = height, top = -1;
                queue[0] = seed; visited[seed] = true;
                while (head < tail)
                {
                    int point = queue[head++], x = point % width, y = point / width;
                    left = Mathf.Min(left, x); right = Mathf.Max(right, x);
                    bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y);
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                        int next = ny * width + nx;
                        if (visited[next] || pixels[(oy + ny) * sheetWidth + ox + nx].a < 64) continue;
                        visited[next] = true; queue[tail++] = next;
                    }
                }
                if (tail <= largest) continue;
                largest = tail;
                result = new Rect(ox + left, oy + bottom, right - left + 1, top - bottom + 1);
            }
            return result;
        }

        void LoadFleeFrames()
        {
            var sheet = Resources.Load<Texture2D>("Stage5/StaffFleeV1");
            if (sheet == null) { Debug.LogError("Stage5: 직원 도주 달리기 시트가 없습니다.", this); return; }
            var pixels = sheet.GetPixels32();
            int width = sheet.width / 6, height = sheet.height / 3;
            fleeFrames = new Sprite[18]; fleeHeights = new float[3];
            for (int row = 0; row < 3; row++)
            {
                var bounds = new Rect[6];
                float floor = float.MaxValue;
                for (int i = 0; i < 6; i++)
                {
                    bounds[i] = GroundBodyBounds(pixels, sheet.width, i * width, (2 - row) * height, width, height);
                    if (bounds[i].width <= 0) { Debug.LogError("Stage5: 빈 직원 도주 프레임", this); return; }
                    floor = Mathf.Min(floor, bounds[i].yMin);
                    fleeHeights[row] = Mathf.Max(fleeHeights[row], bounds[i].height / 100);
                }
                for (int i = 0; i < 6; i++)
                {
                    var rect = bounds[i];
                    var pivot = new Vector2((i * width + width * .5f - rect.x) / rect.width, (floor - rect.y) / rect.height);
                    fleeFrames[row * 6 + i] = Sprite.Create(sheet, rect, pivot, 100, 0, SpriteMeshType.FullRect);
                    fleeFrames[row * 6 + i].name = "StaffFleeV1_" + (row + 1) + "_" + i;
                }
            }
        }

        void StartSecretaryExit()
        {
            spinning = false;
            secretary.transform.localRotation = Quaternion.identity;
            fleeRoom = race.RoomNumber;
            fleeOriginX = secretary.bounds.center.x;
            fleeStarted = flow.Session.ElapsedSeconds;
            fleeing = true;
            UpdateSecretaryExit();
        }

        void UpdateSecretaryExit()
        {
            if (!fleeing) return;
            if (spinning) { UpdateCounterFlight(); return; }
            float distance = Mathf.Max(0, (float)(flow.Session.ElapsedSeconds - fleeStarted)) * worldHeight * 6.5f;
            int row = fleeRoom - 1;
            if (fleeFrames != null && fleeFrames[row * 6] != null)
            {
                int frame = Mathf.FloorToInt(distance / (worldHeight * 2.6f) * 6) % 6;
                secretary.sprite = fleeFrames[row * 6 + frame];
                secretary.transform.localScale = Vector3.one * (SecretaryHeight / fleeHeights[row]);
            }
            secretary.enabled = true;
            int direction = fleeRoom == 2 ? -1 : 1;
            secretary.flipX = direction < 0;
            secretary.transform.position = new Vector3(fleeOriginX + direction * distance, floorY, secretary.transform.position.z);
            if (hallCamera == null) return;
            float rightEdge = hallCamera.transform.position.x + hallCamera.orthographicSize * hallCamera.aspect;
            // 타이머로 지우지 않는다. 몸 전체가 현재 카메라의 오른쪽 밖으로 나간 뒤에만 표시를 마친다.
            float leftEdge = hallCamera.transform.position.x - hallCamera.orthographicSize * hallCamera.aspect;
            if (direction > 0 ? secretary.bounds.min.x > rightEdge + worldHeight * .25f : secretary.bounds.max.x < leftEdge - worldHeight * .25f)
            { secretary.enabled = false; fleeing = false; }
        }

        void GroundCourier(int frame)
        {
            if (courierGroundFrames == null || courierGroundFrames[frame] == null) return;
            TipPlayer(0);
            CourierStride = -1; CourierLift = CourierSquash = 0;
            faceplant.sprite = courierGroundFrames[frame];
            faceplant.color = Color.white;
            faceplant.sharedMaterial = courierGroundMaterial;
            faceplant.enabled = true;
            faceplant.flipX = crawlFacingLeft;
            faceplant.transform.localScale = Vector3.one * (worldHeight / courierGroundFrames[0].bounds.size.y);
            faceplant.transform.position = new Vector3(scene.player.position.x, floorY, faceplant.transform.position.z);
        }

        void TripFallPose(float age)
        {
            // 낙법은 빠르게 가속하고, 철푸덕 닿은 뒤 잠시 쉬었다가 회복 끝에 손·무릎으로 몸을 받친다.
            // Encounter → Recovering에서도 동일한 연속 시각을 사용해 앞 포즈로 되돌아가지 않는다.
            float riseAt = TripFallSeconds + (float)Stage5DeliveryRace.TripProneHoldSeconds;
            int frame = age < TripFallSeconds ? Mathf.Min(5, Mathf.FloorToInt(age / TripFallSeconds * 6)) :
                age < riseAt ? 5 : 6 + Mathf.Min(5, Mathf.FloorToInt((age - riseAt) / .12f));
            GroundCourier(frame);
        }

        void UpdateCrawl()
        {
            float delta = scene.player.position.x - previousCrawlX;
            if (Mathf.Abs(delta) > .001f) crawlFacingLeft = delta < 0;
            crawlDistance += Mathf.Abs(delta);
            previousCrawlX = scene.player.position.x;
            GroundCourier(12 + Mathf.FloorToInt(crawlDistance / Mathf.Max(.01f, worldHeight * .11f)) % 6);
            if (Mathf.Abs(delta) > .001f || Mathf.Abs(scene.playerBody.linearVelocity.x) > .01f)
                ShowCrawlSweat();
        }

        void LoadCrawlSweat()
        {
            var sheet = cast.tutorialRunSweatSource;
            if (sheet == null) { Debug.LogError("Stage5: 튜토리얼 달리기 땀 원본 연결이 없습니다.", this); return; }
            // Player0.run 6컷의 파란 땀 원본만 잘라 쓴다. 원본 픽셀/Importer/Animator는 수정하지 않는다.
            // 좌표는 1536x1024 원본의 좌상단 기준이며, 프레임별 한두 방울 배치까지 그대로 유지한다.
            var areas = new[] { new Rect(132,71,31,35), new Rect(639,71,55,64), new Rect(1151,81,36,33),
                new Rect(133,558,63,57), new Rect(683,575,28,31), new Rect(1138,561,59,65) };
            sweatSprites = new Sprite[6];
            float sx = sheet.width / 1536f, sy = sheet.height / 1024f;
            for (int i = 0; i < 6; i++)
            {
                var area = areas[i];
                var rect = new Rect(area.x * sx, (1024 - area.y - area.height) * sy, area.width * sx, area.height * sy);
                var anchor = new Vector2((i % 3 * 512 + 164) * sx, (1024 - (i / 3 * 512 + 96)) * sy);
                var pivot = new Vector2((anchor.x - rect.x) / rect.width, (anchor.y - rect.y) / rect.height);
                sweatSprites[i] = Sprite.Create(sheet, rect, pivot, 100, 0, SpriteMeshType.FullRect);
                sweatSprites[i].name = "TutorialRunSweat_" + i;
            }
            tutorialSweat = Actor("튜토리얼 달리기 땀", sweatSprites[0], worldHeight * .085f);
            tutorialSweat.transform.localScale = Vector3.one * (worldHeight * 100 / (384 * sy));
            tutorialSweat.sortingOrder = faceplant.sortingOrder + 1;
        }

        void HideCrawlSweat()
        {
            if (tutorialSweat != null) tutorialSweat.enabled = false;
        }

        void ShowCrawlSweat()
        {
            if (tutorialSweat == null) return;
            float direction = crawlFacingLeft ? -1 : 1;
            var bounds = faceplant.bounds;
            tutorialSweat.sprite = sweatSprites[Mathf.FloorToInt((float)flow.Session.ElapsedSeconds * 12) % 6];
            tutorialSweat.flipX = crawlFacingLeft;
            tutorialSweat.enabled = true;
            tutorialSweat.transform.position = new Vector3(bounds.center.x - direction * worldHeight * .16f,
                bounds.max.y - worldHeight * .045f, faceplant.transform.position.z);
        }

        void LoadWhistleNotes()
        {
            var sheet = Resources.Load<Texture2D>("Stage5/WhistleNotesV1");
            if (sheet == null) { Debug.LogError("Stage5: 휘파람 음표 시트가 없습니다.", this); return; }
            whistleNotes = new SpriteRenderer[3];
            whistleSprites = new Sprite[3];
            int width = sheet.width / 3;
            for (int i = 0; i < 3; i++)
            {
                whistleSprites[i] = Sprite.Create(sheet, new Rect(i * width, 0, width, sheet.height), Vector2.one * .5f, 100);
                whistleNotes[i] = Actor("휘파람 음표 " + i, whistleSprites[i], worldHeight * .23f);
            }
        }

        void HideWhistle()
        {
            if (whistleNotes != null) foreach (var note in whistleNotes) note.enabled = false;
        }

        void ShowWhistle()
        {
            if (whistleNotes == null) return;
            var bounds = secretary.bounds;
            for (int i = 0; i < whistleNotes.Length; i++)
            {
                // 입에서 왼쪽 위로 세 음표가 엇갈려 떠오른다. 영업 시계를 쓰므로 메뉴에서 정지한다.
                float t = Mathf.Repeat((float)flow.Session.ElapsedSeconds * .65f + i / 3f, 1);
                var note = whistleNotes[i];
                note.enabled = true;
                note.color = new Color(0, 0, 0, Mathf.Sin(t * Mathf.PI));
                note.transform.position = new Vector3(bounds.min.x + bounds.size.x * .23f - worldHeight * (.05f + t * .45f),
                    bounds.min.y + bounds.size.y * .61f + worldHeight * (.03f + t * .38f), secretary.transform.position.z);
                note.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 2 + i) * 10);
            }
        }

        void Update()
        {
            if (race == null) return;
            HideWhistle();
            HideCrawlSweat();
            if (run.Ended || race.IsFinished || flow.Session.RunId != token)
            {
                panel.Hide(); secretary.enabled = bag.enabled = false; ResetPose(); LockMovement(true);
                return;
            }
            if (!flow.Session.CanAcceptActions || flow.IsSystemMenuOpen || flow.IsSwitchingScene ||
                flow.IsClockSuspended || GameplayLoadingBridge.IsTransitionActive)
            {
                if (race.RoomNumber == 2 && race.Phase == Stage5RacePhase.Encounter && race.ParcelTug.Encountered)
                    flow.TickStudioParcelTug(token, 0, Keyboard.current?.fKey.isPressed == true);
                panel.Hide(); return;
            }
            UpdateSecretaryExit();
            if (GuestOpen)
            {
                panel.Hide(); LockMovement(true); bag.enabled = false;
                if (!fleeing) secretary.enabled = false;
                return;
            }
            focusedRoom = race.RoomNumber;
            if (IsParcelApproaching)
            {
                LockMovement(false);
                KeepPlayerInCurrentSection();
                UpdateParcelChase();
                return;
            }
            if (IsKickApproaching)
            {
                LockMovement(false);
                KeepPlayerInCurrentSection();
                UpdateKickChase();
                return;
            }
            LockMovement(IsBusy);
            if (race.Phase == Stage5RacePhase.Encounter) { UpdateEncounter(); return; }
            if (race.Phase == Stage5RacePhase.Recovering) { UpdateFall(); return; }
            KeepPlayerInCurrentSection();
            ResetPose(); bag.enabled = false;
            if (race.IsCrawling) UpdateCrawl();
            if (!fleeing) secretary.transform.localScale = secretaryRestScale;
            if (!fleeing && race.Phase == Stage5RacePhase.AwaitingEncounter && race.RoomNumber == 2) DanceIdol();
            else if (!fleeing && race.Phase == Stage5RacePhase.AwaitingEncounter && race.RoomNumber == 1)
            {
                secretary.sprite = race.RoomNumber == 1 ? cast.secretaryTripBack : cast.secretaryKickBack;
                if (race.RoomNumber == 1) TripSecretary(8 + (int)(flow.Session.ElapsedSeconds * 2) % 2);
                secretary.flipX = false;
                secretary.enabled = true;
                Place(secretary, AmbushX, floorY - (race.RoomNumber == 1 && tripFrames != null ? 0 : secretaryFootInset));
                if (race.RoomNumber == 1) ShowWhistle();
            }
            else if (!fleeing) secretary.enabled = false;
            float dx = Door.position.x - scene.player.position.x;
            if (race.Phase == Stage5RacePhase.AwaitingEncounter && scene.player.position.x >= TriggerX)
            {
                if (race.RoomNumber == 2) { StartParcelChase(); return; }
                if (race.RoomNumber == 3) { StartKickChase(); return; }
                if (flow.RecordStudioEncounter(token, race.RoomNumber))
                {
                    if (run.hud != null && run.hud.ordersPanel.activeSelf) run.hud.CloseOrders();
                    eventStart = flow.Session.ElapsedSeconds;
                    eventFrame = Time.frameCount; presses = 0;
                    decided = false;
                    kickImpactTime = -1; kickCounterHit = false;
                    encounterOrigin = scene.player.position.x;
                    LockMovement(true); GameAudio.Play(SoundCue.TimeWarning);
                    UpdateEncounter();
                }
                return;
            }
            if (run.hud != null && run.hud.ordersPanel.activeSelf) { panel.Hide(); return; }
            string label = "제" + race.RoomNumber + "대기실";
            bool canDeliver = AtDoor && race.Phase == Stage5RacePhase.AwaitingDelivery;
            string direction = dx >= 0 ? label + "로 이동   ▶" : "◀   " + label + "로 이동";
            if (race.CompletedRooms > 0 && race.Phase == Stage5RacePhase.AwaitingEncounter)
                direction = "배달 완료!   " + direction;
            panel.Navigation(canDeliver ? "[F]  " + label + "에 배달하기" : direction, canDeliver);
            if (Keyboard.current?.fKey.wasPressedThisFrame == true) OpenDoor();
        }

        /// <summary>문 앞 F/공용 버튼에서 호출한다. 현재 대기실의 방해가 끝나고 실제 문 반경에 있을 때만 VIP 응대를 연다.</summary>
        public void OpenDoor()
        {
            if (race == null || !flow.CanAcceptActions || GuestOpen || Time.frameCount == resolvedFrame ||
                race.Phase != Stage5RacePhase.AwaitingDelivery || !AtDoor ||
                run.hud != null && run.hud.ordersPanel.activeSelf) return;
            guest = StudioFirstPersonHandOff.Open(canvas, run, race.RoomNumber);
            if (GuestOpen) { LockMovement(true); panel.Hide(); }
        }

        void UpdateEncounter()
        {
            int room = race.RoomNumber;
            float age = Mathf.Max(0, (float)(flow.Session.ElapsedSeconds - eventStart));
            var key = Keyboard.current;
            bool fresh = Time.frameCount != eventFrame && Time.frameCount != lastPressFrame && key != null;
            bool pressed = fresh && key.fKey.wasPressedThisFrame;
            if (pressed) lastPressFrame = Time.frameCount;
            if (room != 3 || !kickCounterHit) secretary.enabled = true;
            if (room == 2)
            {
                UpdateParcelEncounter(age, key?.fKey.isPressed == true);
                return;
            }
            if (room == 3) { UpdateKickEncounter(age, pressed); return; }

            if (decided) { PlayOutcome(room); return; }
            bool trip = room == 1;
            secretary.flipX = !trip;
            if (age < RevealSeconds)
            {
                float reveal = age / RevealSeconds;
                secretary.sprite = reveal < .34f ? (trip ? cast.secretaryTripBack : cast.secretaryKickBack) : SecretaryIdle(room);
                if (trip) TripSecretary(reveal < .72f ? 9 : 10);
                Place(secretary,AmbushX,floorY-secretaryFootInset);
                if (trip && reveal < .72f) ShowWhistle();
                if (trip) MoveCourier(Mathf.Lerp(encounterOrigin, TripApproachStartX,reveal), age*8);
                panel.Hide();
                return;
            }
            float inputAge = age - RevealSeconds;
            float marker, approach;
            int lap = 1;
            bool expired;
            if (trip)
            {
                float sweep = TripFirstSweep;
                float time = inputAge;
                while (lap < TripLaps && time >= 2*sweep)
                {
                    time -= 2*sweep;
                    lap++;
                    sweep -= TripAcceleration;
                }
                expired = time >= 2*sweep;
                marker = Mathf.PingPong(Mathf.Min(time/sweep,2),1);
                float duration = TripLaps*(2*TripFirstSweep-(TripLaps-1)*TripAcceleration);
                approach = Mathf.Clamp01(inputAge/duration);
                MoveCourier(Mathf.Lerp(TripApproachStartX,TripContactRootX-worldHeight*.08f,approach), 4+inputAge*3);
                secretary.sprite = cast.secretaryTrip;
                TripSecretary(11);
                Place(secretary,AmbushX,floorY-secretaryFootInset);
            }
            else
            {
                marker = Mathf.Clamp01(inputAge/KickDuration);
                expired = inputAge >= KickDuration;
                approach = Mathf.SmoothStep(0,1,marker);
                if (marker < .54f)
                    secretary.sprite = Mathf.FloorToInt(inputAge * 8) % 2 == 0 ? cast.secretaryRun1 : cast.secretaryRun2;
                else secretary.sprite = cast.secretaryKick;
                float hop = marker < .54f ? Mathf.Abs(Mathf.Sin(marker*22))*.07f :
                    Mathf.Sin(Mathf.InverseLerp(.54f,1,marker)*Mathf.PI)*.46f;
                Place(secretary,Mathf.Lerp(AmbushX,encounterOrigin-.42f,approach),floorY-secretaryFootInset+hop*worldHeight);
            }
            float start = trip ? .53f : .62f, end = trip ? .72f : .83f;
            bool ready = marker >= start && marker <= end;
            panel.Encounter(room,marker,0,0,start,end,ready,lap);
            if (hallCamera != null)
            {
                var cuePoint = new Vector3(scene.player.position.x, floorY + worldHeight * 1.24f, scene.player.position.z);
                panel.ShowActionKey(hallCamera.WorldToViewportPoint(cuePoint), trip, ready);
            }
            if (!expired && !pressed) return;
            decided = true;
            evaded = pressed && !expired && ready;
            decisionTime = flow.Session.ElapsedSeconds;
            decisionX = scene.playerBody.position.x;
            tripContactX = TripContactRootX;
            tripApproachSeconds = Mathf.Max(.12f, Mathf.Abs(tripContactX - decisionX) / (worldHeight * 2.2f));
            attackX = secretary.bounds.center.x;
            attackHeight = secretary.bounds.min.y - (floorY - secretaryFootInset);
            PlayOutcome(room);
        }

        void MoveCourier(float x, float stride)
        {
            var pos = scene.playerBody.position;
            pos.x = x;
            scene.playerBody.position = pos;
            CourierStride = stride;
        }

        void PlayOutcome(int room)
        {
            float age = (float)(flow.Session.ElapsedSeconds-decisionTime);
            bool trip = room == 1;
            if (trip && !evaded)
            {
                // 실패 입력 직후에는 계속 발까지 접근한다. 두 신발이 닿은 순간부터만 낙법 시계를 시작한다.
                panel.Hide();
                if (age < tripApproachSeconds)
                {
                    faceplant.enabled = false;
                    MoveCourier(Mathf.Lerp(decisionX, tripContactX, age / tripApproachSeconds), 4 + age * 8);
                    return;
                }
                float fallAge = age - tripApproachSeconds;
                float fall = Mathf.Clamp01(fallAge / TripFallSeconds);
                MoveCourier(Mathf.Lerp(tripContactX, tripContactX + worldHeight * .52f, Mathf.SmoothStep(0, 1, fall)), 0);
                TripFallPose(fallAge);
                if (fall >= 1) FinishEncounter(false);
                return;
            }
            float p = Mathf.Clamp01(age / (evaded ? .85f : .46f));
            float step = Mathf.SmoothStep(0,1,p);
            float landing = trip ? AmbushX+(evaded ? 1.05f : -.25f) : encounterOrigin+(evaded ? 1.12f : .32f);
            MoveCourier(Mathf.Lerp(decisionX,landing,step),3+p*3);
            if (evaded) CourierLift = worldHeight*(trip ? .92f : .25f)*Mathf.Sin(p*Mathf.PI);
            if (!trip)
            {
                secretary.sprite = cast.secretaryKick;
                Place(secretary, Mathf.Lerp(attackX, encounterOrigin + .66f, p),
                    floorY - secretaryFootInset + attackHeight * (1 - p) + worldHeight * .22f * Mathf.Sin(p * Mathf.PI));
            }
            panel.Hide();
            if (p >= 1) FinishEncounter(evaded);
        }

        void ResetPose()
        {
            faceplant.enabled = false;
            TipPlayer(0);
            CourierLift=0; CourierSquash=0; CourierStride=-1;
            if (teeth != null) foreach (var tooth in teeth) tooth.enabled=false;
        }

        void FinishEncounter(bool success)
        {
            if (!flow.ResolveStudioEncounter(token, race.RoomNumber, success)) return;
            bag.transform.localScale = parcelRestScale;
            bag.transform.localRotation = Quaternion.identity;
            resolvedFrame = Time.frameCount;
            CourierStride = -1; CourierLift = 0;
            GameAudio.Play(success ? SoundCue.TutorialStep : SoundCue.Rejected);
            if (!(race.RoomNumber == 3 && success && kickCounterHit)) StartSecretaryExit();
            if (race.Phase == Stage5RacePhase.Recovering) UpdateFall();
        }

        void UpdateFall()
        {
            float recovery = (float)(race.IsCrawling ? Stage5DeliveryRace.TripRecoverySeconds : Stage5DeliveryRace.RecoverySeconds);
            float p = 1 - Mathf.Clamp01((float)(race.RecoverySecondsRemaining / recovery));
            if (race.IsCrawling)
            {
                // 철푸덕 엎드린 뒤 손을 짚고 무릎을 당겨 네 발 자세를 준비한다. 가방·앞니는 날리지 않는다.
                TripFallPose(TripFallSeconds + (float)(Stage5DeliveryRace.TripRecoverySeconds - race.RecoverySecondsRemaining));
                bag.enabled = false;
                previousCrawlX = scene.player.position.x;
                panel.Hide();
                return;
            }
            faceplant.sprite = cast.courierFaceplant;
            // 천천히 앞으로 쏠리고, 얼굴이 바닥에 닿는 박자에만 눌렸다가 튕긴다.
            float tilt = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.28f,p)) *
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,.96f,p)));
            TipPlayer(tilt);
            float impact = Mathf.InverseLerp(.27f,.44f,p);
            CourierSquash = Mathf.Sin(impact*Mathf.PI);
            CourierLift = Mathf.Sin(Mathf.InverseLerp(.35f,.50f,p)*Mathf.PI)*worldHeight*.12f;
            bool atImpact = p >= .27f && p < .66f;
            if (atImpact && !faceplant.enabled) GameAudio.Play(SoundCue.TrayPlace);
            faceplant.enabled = atImpact;
            if (atImpact)
            {
                faceplant.transform.localScale = Vector3.Scale(fallScale,
                    new Vector3(1 + .08f * CourierSquash, 1 - .18f * CourierSquash, 1));
                Place(faceplant, scene.player.position.x + worldHeight * .45f, floorY + CourierLift);
            }
            DrawTeeth(p);
            bag.enabled = true;
            float slide = Mathf.Sin(Mathf.Clamp01(p * 3) * Mathf.PI * .5f);
            float retrieve = Mathf.SmoothStep(0, 1, Mathf.Clamp01((p - .58f) / .42f));
            Place(bag, scene.player.position.x - worldHeight * .70f * slide * (1 - retrieve),
                floorY + worldHeight * (.12f * Mathf.Sin(Mathf.Clamp01(p * 3) * Mathf.PI) + .32f * retrieve));
            panel.Hide();
        }

        void DrawTeeth(float fall)
        {
            if (fall < .27f || fall > .66f)
            {
                if (teeth != null) foreach (var tooth in teeth) tooth.enabled=false;
                return;
            }
            if (teeth == null)
            {
                toothTexture = new Texture2D(6,7,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
                string[] shape = { ".o..o.", ".woow.", ".wiii.", "owiiio", "owwwio", "owwwwo", ".oooo." };
                var colors = new Color32[42];
                for (int y=0;y<7;y++) for (int x=0;x<6;x++)
                    colors[y*6+x] = shape[y][x] switch {
                        'o' => new Color32(87,55,48,255), 'w' => new Color32(255,249,221,255),
                        'i' => new Color32(219,200,166,255), _ => new Color32(0,0,0,0) };
                toothTexture.SetPixels32(colors); toothTexture.Apply();
                toothSprite=Sprite.Create(toothTexture,new Rect(0,0,6,7),Vector2.one*.5f,16);
                teeth=new[] { Actor("앞니 1",toothSprite,worldHeight*.10f), Actor("앞니 2",toothSprite,worldHeight*.09f) };
                foreach (var tooth in teeth) tooth.sortingOrder = faceplant.sortingOrder + 1;
            }
            float time = Mathf.InverseLerp(.27f,.66f,fall);
            for (int i=0;i<teeth.Length;i++)
            {
                var tooth=teeth[i];
                tooth.enabled=true;
                tooth.transform.rotation=Quaternion.Euler(0,0,(i==0?285:-210)*time);
                Place(tooth,scene.player.position.x+worldHeight*(.83f+time*(i==0?.62f:.98f)),
                    floorY+worldHeight*(.10f+4*time*(1-time)*(i==0?.46f:.32f)));
            }
        }

        void TipPlayer(float factor)
        {
            if (factor == 0 && !tipped) return;
            // 배달원 Collider가 아닌 표시 자식만 눕힌다.
            if (playerArt.transform != scene.player)
                playerArt.transform.localRotation = playerRest * Quaternion.Euler(0, 0, -94 * factor);
            tipped = factor > 0;
        }

        static void Place(SpriteRenderer actor, float x, float feet)
        {
            var p = actor.transform.position;
            actor.transform.position = new Vector3(x + p.x - actor.bounds.center.x,
                feet + p.y - actor.bounds.min.y, p.z);
        }

        void LockMovement(bool value)
        {
            if (value == movementLocked) return;
            movementLocked = value;
            if (value)
            {
                movementEnabled = scene.playerMovement.enabled;
                scene.playerMovement.enabled = false;
                scene.playerBody.linearVelocity = Vector2.zero;
                if (scene.playerAnimator != null)
                {
                    scene.playerAnimator.SetBool("isWalking", false);
                    scene.playerAnimator.SetFloat("SpeedY", 0);
                }
            }
            else scene.playerMovement.enabled = movementEnabled;
        }

        float RoomSpacing() => Mathf.Min(Mathf.Abs(doors[1].position.x - doors[0].position.x),
            Mathf.Abs(doors[2].position.x - doors[1].position.x));

        void KeepPlayerInCurrentSection()
        {
            var position = scene.playerBody.position;
            float left = focusedRoom == 1 ? follow.map.bounds.min.x + .35f :
                doors[focusedRoom - 2].position.x - scene.doorInteractionRadius;
            float right = Door.position.x + scene.doorInteractionRadius;
            float x = Mathf.Clamp(position.x, left, right);
            if (Mathf.Approximately(x, position.x)) return;
            position.x = x;
            scene.playerBody.position = position;
            scene.playerBody.linearVelocity = new Vector2(0, scene.playerBody.linearVelocity.y);
        }

        void LateUpdate()
        {
            if (race == null || race.IsFinished || GuestOpen) return;
            SetCamera(false);
        }

        void SetCamera(bool snap)
        {
            if (hallCamera == null || !hallCamera.orthographic) return;
            float spacing = RoomSpacing();
            float halfWidth = Mathf.Min(4.9f, spacing * .81f);
            bool cinematic = race.Phase == Stage5RacePhase.Encounter || race.Phase == Stage5RacePhase.Recovering;
            if (focusedRoom == 3 && kickCounterHit) cinematic = false;
            float blend = snap ? 1 : 1-Mathf.Exp(-7*Time.deltaTime);
            zoom = Mathf.Lerp(zoom,cinematic ? 1 : 0,blend);
            halfWidth = Mathf.Lerp(halfWidth, 2.45f,zoom);
            hallCamera.orthographicSize = halfWidth / Mathf.Max(.5f, hallCamera.aspect);
            var position = hallCamera.transform.position;
            float doorX = doors[focusedRoom - 1].position.x;
            // 다음 문 앞에 카메라가 먼저 가버리지 않도록 실제 이동을 따라가면서 한 문의 구간만 보여 준다.
            var bounds = follow.map.bounds;
            // 첫 배달을 마칠 때까지 첫 문이 화면 오른쪽 끝이다. 이후에는 걸은 거리만큼 다음 구간을 펼친다.
            float rightEdge = Mathf.Min(bounds.max.x, doorX + halfWidth * .58f);
            float x = Mathf.Clamp(scene.player.position.x + halfWidth * .35f,
                bounds.min.x + halfWidth, Mathf.Max(bounds.min.x + halfWidth, rightEdge - halfWidth));
            if (zoom > .001f)
            {
                float focus = (scene.player.position.x + secretary.transform.position.x)*.5f;
                if (fleeing || !secretary.enabled) focus = scene.player.position.x + worldHeight * .5f;
                if (race.Phase == Stage5RacePhase.Recovering) focus=scene.player.position.x+worldHeight*.5f;
                else if (cinematic && focusedRoom == 3 && !decided)
                {
                    // 비서를 먼저 잡고, 입력 표시 전에는 오른쪽 사장 게이지 안쪽에 두 인물을 담는다.
                    float age = (float)(flow.Session.ElapsedSeconds - eventStart);
                    float revealPair = Mathf.InverseLerp(.08f, RevealSeconds * .82f, age);
                    focus = Mathf.Lerp(secretary.transform.position.x, focus + halfWidth * .10f, revealPair);
                }
                x=Mathf.Lerp(x,Mathf.Clamp(focus,bounds.min.x+halfWidth,bounds.max.x-halfWidth),zoom);
            }
            position.y = Mathf.Clamp(Mathf.Lerp(.55f,floorY+worldHeight*.32f,zoom), bounds.min.y + hallCamera.orthographicSize, bounds.max.y - hallCamera.orthographicSize);
            position.x = snap ? x : Mathf.Lerp(position.x, x, 1 - Mathf.Exp(-6 * Time.deltaTime));
            hallCamera.transform.position = position;
        }

        void OnDestroy()
        {
            if (kickFrames != null) foreach (var frame in kickFrames) if (frame != null) Destroy(frame);
            if (idolFrames != null) foreach (var frame in idolFrames) if (frame != null) Destroy(frame);
            if (tripFrames != null) foreach (var frame in tripFrames) if (frame != null) Destroy(frame);
            if (courierGroundFrames != null) foreach (var frame in courierGroundFrames) if (frame != null) Destroy(frame);
            if (fleeFrames != null) foreach (var frame in fleeFrames) if (frame != null) Destroy(frame);
            if (sweatSprites != null) foreach (var frame in sweatSprites) if (frame != null) Destroy(frame);
            if (courierGroundMaterial != null) Destroy(courierGroundMaterial);
            if (whistleSprites != null) foreach (var frame in whistleSprites) if (frame != null) Destroy(frame);
            if (playerArt != null) TipPlayer(0);
            if (movementLocked && scene != null && scene.playerMovement != null) LockMovement(false);
            if (toothSprite != null) Destroy(toothSprite);
            if (toothTexture != null) Destroy(toothTexture);
            panel?.Dispose();
        }
    }
}
