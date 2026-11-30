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
        const float TugDuration = 2.5f, KickDuration = 1.65f;
        const float RevealSeconds = .58f, TripFirstSweep = .94f, TripAcceleration = .12f;
        const int TripLaps = 3;
        const int TugPresses = 8;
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
        Vector3 fallScale;
        Quaternion playerRest;
        bool movementEnabled, movementLocked, tipped;
        int token, presses, eventFrame, resolvedFrame, focusedRoom;
        float worldHeight, floorY, secretaryFootInset;
        double eventStart, exitUntil, decisionTime;
        float encounterOrigin, decisionX, attackX, attackHeight, zoom;
        bool decided, evaded;
        float exitOrigin;
        Sprite toothSprite;
        Texture2D toothTexture;
        SpriteRenderer[] teeth;
        /// <summary>결승 의상 표시자가 LateUpdate에서 읽는 달리기 프레임 위치. 음수이면 일반 이동 포즈를 사용한다.</summary>
        public float CourierStride { get; private set; } = -1;
        /// <summary>의상 표시 전용 점프 높이(월드 단위). 물리 바닥과 문 판정은 따로 유지한다.</summary>
        public float CourierLift { get; private set; }
        /// <summary>의상 표시 전용 착지 압축률(0~1). 낙법의 충격이 지난 뒤 0으로 복원된다.</summary>
        public float CourierSquash { get; private set; }

        /// <summary>결승 의상 담당이 매 프레임 읽는다. 전용 충돌 포즈가 보이는 동안 일반 의상 렌더링을 쉰다.</summary>
        public bool ShowingFaceplant => faceplant != null && faceplant.enabled;

        float AmbushX => race.RoomNumber == 1 ? Door.position.x - 6.25f : doors[1].position.x + 6.5f;
        float TriggerX => race.RoomNumber == 1 ? AmbushX - 2.7f :
            race.RoomNumber == 3 ? AmbushX + 2.45f : Door.position.x - 1.55f;

        bool AtDoor => Mathf.Abs(scene.player.position.x - Door.position.x) <= scene.doorInteractionRadius;
        Transform Door => doors[race.RoomNumber - 1];
        bool GuestOpen => guest != null && guest.IsOpen;

        /// <summary>공용 HUD에서 주문/이동 버튼 표시를 결정할 때 읽는다. 비서 방해, 회복 및 VIP 응대 도중 true다.</summary>
        public bool IsBusy => GuestOpen || race != null &&
            (race.Phase == Stage5RacePhase.Encounter || race.Phase == Stage5RacePhase.Recovering);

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
            panel = new StudioEncounterPanel(canvas, scene.view.assetPack?.prompt?.normal);
            var display = scene.player.GetComponent<DeliveryCharacterPresentation>();
            playerArt = display != null && display.display != null ? display.display : scene.player.GetComponent<SpriteRenderer>();
            playerRest = playerArt.transform.localRotation;
            worldHeight = Mathf.Max(.7f, playerArt.bounds.size.y * .83f);
            floorY = playerArt.bounds.min.y + playerArt.bounds.size.y * .12f;
            cast = StudioCast.Load();
            // 384px 셀에서 서 있는 비서의 신체는 248px이고 신발 아래에 4px 투명 여백이 있다.
            // 공중 자세도 같은 픽셀 배율을 써서 웅크린 만큼만 작아 보이게 한다.
            var idle = SecretaryIdle(race.RoomNumber);
            float secretaryPixel = worldHeight * .93f / 248;
            secretaryFootInset = 4 * secretaryPixel;
            secretary = Actor("경쟁사 비서", idle, idle != null ? idle.rect.height * secretaryPixel : worldHeight);
            // 복도에서 겹쳐 지나가거나 방해받는 동안에도 주인공이 NPC 앞에 표시된다.
            secretary.sortingOrder = playerArt.sortingOrder - 1;
            bag = Actor("떨어진 배달 가방", scene.view.art.Food("bag"), worldHeight * .44f);
            faceplant = Actor("얼굴부터 착지", cast.courierFaceplant, worldHeight * .55f);
            fallScale = faceplant.transform.localScale;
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

        void Update()
        {
            if (race == null) return;
            if (run.Ended || race.IsFinished || flow.Session.RunId != token)
            {
                panel.Hide(); secretary.enabled = bag.enabled = false; ResetPose(); LockMovement(true);
                return;
            }
            if (!flow.Session.CanAcceptActions || flow.IsSystemMenuOpen || flow.IsSwitchingScene ||
                flow.IsClockSuspended || GameplayLoadingBridge.IsTransitionActive)
            {
                panel.Hide(); return;
            }
            if (GuestOpen)
            {
                panel.Hide(); LockMovement(true); secretary.enabled = bag.enabled = false; return;
            }
            focusedRoom = race.RoomNumber;
            LockMovement(IsBusy);
            if (race.Phase == Stage5RacePhase.Encounter) { UpdateEncounter(); return; }
            if (race.Phase == Stage5RacePhase.Recovering) { UpdateFall(); return; }
            KeepPlayerInCurrentSection();
            ResetPose(); bag.enabled = false;
            if (race.Phase == Stage5RacePhase.AwaitingEncounter && race.RoomNumber != 2)
            {
                secretary.sprite = race.RoomNumber == 1 ? cast.secretaryTripBack : cast.secretaryKickBack;
                secretary.flipX = false;
                secretary.enabled = true;
                Place(secretary, AmbushX, floorY - secretaryFootInset);
            }
            else if (secretary.enabled && flow.Session.ElapsedSeconds < exitUntil)
            {
                float travel = 1 - Mathf.Clamp01((float)(exitUntil - flow.Session.ElapsedSeconds) / .45f);
                Place(secretary, exitOrigin + 2 * travel, floorY - secretaryFootInset);
            }
            else secretary.enabled = false;
            float dx = Door.position.x - scene.player.position.x;
            if (race.Phase == Stage5RacePhase.AwaitingEncounter && scene.player.position.x >= TriggerX)
            {
                if (flow.RecordStudioEncounter(token, race.RoomNumber))
                {
                    if (run.hud != null && run.hud.ordersPanel.activeSelf) run.hud.CloseOrders();
                    eventStart = flow.Session.ElapsedSeconds;
                    eventFrame = Time.frameCount; presses = 0;
                    decided = false;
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
            bool pressed = fresh && (room == 3 ? key.spaceKey.wasPressedThisFrame : key.fKey.wasPressedThisFrame);
            if (pressed) lastPressFrame = Time.frameCount;
            secretary.enabled = true;
            if (room == 2)
            {
                secretary.sprite = SecretaryIdle(room);
                secretary.flipX = false;
                float t = Mathf.Clamp01(age / TugDuration);
                Place(secretary, encounterOrigin + Mathf.Lerp(2.3f,.48f,Mathf.Clamp01(t*4)), floorY-secretaryFootInset);
                bag.enabled = true;
                Place(bag, encounterOrigin+.28f+Mathf.Sin(age*20)*.08f, floorY+worldHeight*.32f);
                if (pressed && t < 1) presses++;
                panel.Encounter(room,t,presses,TugPresses,0,1,false);
                if (t >= 1 || presses >= TugPresses) FinishEncounter(presses >= TugPresses);
                return;
            }

            if (decided) { PlayOutcome(room); return; }
            bool trip = room == 1;
            secretary.flipX = !trip;
            if (age < RevealSeconds)
            {
                float reveal = age / RevealSeconds;
                secretary.sprite = reveal < .34f ? (trip ? cast.secretaryTripBack : cast.secretaryKickBack) : SecretaryIdle(room);
                Place(secretary,AmbushX,floorY-secretaryFootInset);
                if (trip) MoveCourier(Mathf.Lerp(encounterOrigin, AmbushX-1.8f,reveal), age*8);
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
                MoveCourier(Mathf.Lerp(AmbushX-1.8f,AmbushX-.70f,approach), 4+inputAge*3);
                secretary.sprite = cast.secretaryTrip;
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
            resolvedFrame = Time.frameCount;
            CourierStride = -1; CourierLift = 0;
            GameAudio.Play(success ? SoundCue.TutorialStep : SoundCue.Rejected);
            secretary.sprite = SecretaryIdle(race.RoomNumber);
            secretary.flipX = true;
            exitOrigin = secretary.transform.position.x;
            exitUntil = flow.Session.ElapsedSeconds + .45;
            if (race.Phase == Stage5RacePhase.Recovering) UpdateFall();
        }

        void UpdateFall()
        {
            float p = 1 - Mathf.Clamp01((float)(race.RecoverySecondsRemaining / Stage5DeliveryRace.RecoverySeconds));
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
            secretary.enabled = p < .27f;
            if (secretary.enabled) Place(secretary, exitOrigin + p * 7, floorY - secretaryFootInset);
            bag.enabled = true;
            float slide = Mathf.Sin(Mathf.Clamp01(p * 3) * Mathf.PI * .5f);
            float retrieve = Mathf.SmoothStep(0, 1, Mathf.Clamp01((p - .58f) / .42f));
            Place(bag, scene.player.position.x - worldHeight * .70f * slide * (1 - retrieve),
                floorY + worldHeight * (.12f * Mathf.Sin(Mathf.Clamp01(p * 3) * Mathf.PI) + .32f * retrieve));
            panel.Recovery(p, race.RecoverySecondsRemaining);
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
            bool cinematic = focusedRoom != 2 && (race.Phase == Stage5RacePhase.Encounter || race.Phase == Stage5RacePhase.Recovering);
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
            if (playerArt != null) TipPlayer(0);
            if (movementLocked && scene != null && scene.playerMovement != null) LockMovement(false);
            if (toothSprite != null) Destroy(toothSprite);
            if (toothTexture != null) Destroy(toothTexture);
            panel?.Dispose();
        }
    }
}
