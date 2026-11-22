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
        const float TimingDuration = 2.1f, TugDuration = 3f, KickDuration = 1.8f;
        const int TugPresses = 6;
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
        SpriteRenderer secretary, bag, playerArt;
        Quaternion playerRest;
        bool movementEnabled, movementLocked, tipped;
        int token, presses, eventFrame, resolvedFrame, focusedRoom;
        float worldHeight, floorY, secretaryFootInset;
        double eventStart, exitUntil;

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
            // 공동 사용 중인 아파트에는 문이 다섯 개이고 스튜디오 전용 씬에는 세 개다.
            int first = scene.doors.Length >= 5 ? 1 : 0;
            doors = new[] { scene.doors[first], scene.doors[first + 1], scene.doors[first + 2] };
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
            if (scene.doors.Length >= 5)
                for (int slot = 0; slot < scene.doors.Length; slot++)
                {
                    var sign = GameObject.Find((101 + slot) + "호 표시");
                    if (sign != null) sign.SetActive(false);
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
            bag = Actor("떨어진 배달 가방", scene.view.art.Food("bag"), worldHeight * .44f);
            for (int i = 0; i < doors.Length; i++) MakeSign(doors[i], i + 1);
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

        static void MakeSign(Transform door, int room)
        {
            var go = new GameObject("제" + room + "대기실 표지", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(door, false);
            go.transform.localPosition = new Vector3(0, 1.98f, 0);
            go.transform.localScale = Vector3.one * .006f;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(155, 35);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.GetComponent<Canvas>().sortingOrder = 35;
            var background = go.AddComponent<Image>();
            background.color = new Color32(54, 39, 30, 255);
            var text = new GameObject("대기실명", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(go.transform, false);
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.font = DeliveryReadableStyle.GameFont;
            text.fontSize = 23; text.color = new Color32(255, 225, 161, 255);
            text.alignment = TextAnchor.MiddleCenter; text.text = "제" + room + "대기실";
            text.raycastTarget = background.raycastTarget = false;
        }

        void Update()
        {
            if (race == null) return;
            if (run.Ended || race.IsFinished || flow.Session.RunId != token)
            {
                panel.Hide(); secretary.enabled = bag.enabled = false; TipPlayer(0); LockMovement(true);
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
            TipPlayer(0); bag.enabled = false;
            if (secretary.enabled && flow.Session.ElapsedSeconds < exitUntil)
            {
                float travel = 1 - Mathf.Clamp01((float)(exitUntil - flow.Session.ElapsedSeconds) / .45f);
                Place(secretary, scene.player.position.x + .55f + 2 * travel, floorY - secretaryFootInset);
            }
            else secretary.enabled = false;
            float dx = Door.position.x - scene.player.position.x;
            if (race.Phase == Stage5RacePhase.AwaitingEncounter && dx <= Mathf.Min(1.55f, RoomSpacing() * .30f))
            {
                if (flow.RecordStudioEncounter(token, race.RoomNumber))
                {
                    if (run.hud != null && run.hud.ordersPanel.activeSelf) run.hud.CloseOrders();
                    eventStart = flow.Session.ElapsedSeconds;
                    eventFrame = Time.frameCount; presses = 0;
                    LockMovement(true); GameAudio.Play(SoundCue.TimeWarning);
                    UpdateEncounter();
                }
                return;
            }
            if (run.hud != null && run.hud.ordersPanel.activeSelf) { panel.Hide(); return; }
            string label = "제" + race.RoomNumber + "대기실";
            bool canDeliver = AtDoor && race.Phase == Stage5RacePhase.AwaitingDelivery;
            panel.Navigation(canDeliver ? "[F]  " + label + "에 배달하기" :
                dx >= 0 ? label + "   ▶" : "◀   " + label, canDeliver);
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
            float duration = room == 1 ? TimingDuration : room == 2 ? TugDuration : KickDuration;
            float t = Mathf.Clamp01(age / duration);
            var key = Keyboard.current;
            bool fresh = Time.frameCount != eventFrame && key != null;
            bool pressed = fresh && (room == 3 ? key.spaceKey.wasPressedThisFrame : key.fKey.wasPressedThisFrame);
            bool inWindow = room == 1 ? t >= .48f && t <= .82f : t >= .54f;
            secretary.enabled = true;
            if (room == 1 && t > .25f) secretary.sprite = cast?.secretaryTrip;
            else if (room == 3 && t > .46f) secretary.sprite = cast?.secretaryKick;
            else secretary.sprite = SecretaryIdle(room);
            // 뒤에서 달려오는 세 번째 원화의 발끝은 원본에서 왼쪽을 향한다.
            secretary.flipX = room == 3;
            float x = scene.player.position.x;
            float side = room == 3 ? -1 : 1;
            float distance = Mathf.Lerp(2.3f, .48f, Mathf.Clamp01(t * (room == 3 ? 1.35f : 4)));
            float jump = room == 3 ? Mathf.Sin(Mathf.Clamp01((t - .46f) * 2.4f) * Mathf.PI) * worldHeight * .45f : 0;
            Place(secretary, x + side * distance, floorY - secretaryFootInset + jump);
            bag.enabled = room == 2;
            if (bag.enabled) Place(bag, x + .28f + Mathf.Sin(age * 20) * .08f, floorY + worldHeight * .32f);
            if (room == 2 && pressed && t < 1) presses++;
            panel.Encounter(room, t, presses, TugPresses, inWindow);
            if (t >= 1) FinishEncounter(false);
            else if (room == 2) { if (presses >= TugPresses) FinishEncounter(true); }
            else if (pressed) FinishEncounter(inWindow);
        }

        void FinishEncounter(bool success)
        {
            if (!flow.ResolveStudioEncounter(token, race.RoomNumber, success)) return;
            resolvedFrame = Time.frameCount;
            GameAudio.Play(success ? SoundCue.TutorialStep : SoundCue.Rejected);
            secretary.sprite = SecretaryIdle(race.RoomNumber);
            secretary.flipX = true;
            exitUntil = flow.Session.ElapsedSeconds + .45;
            if (race.Phase == Stage5RacePhase.Recovering) UpdateFall();
        }

        void UpdateFall()
        {
            float p = 1 - Mathf.Clamp01((float)(race.RecoverySecondsRemaining / Stage5DeliveryRace.RecoverySeconds));
            float tilt = Mathf.Min(Mathf.Clamp01(p * 7), Mathf.Clamp01((1 - p) * 3));
            TipPlayer(tilt);
            secretary.enabled = p < .27f;
            if (secretary.enabled) Place(secretary, scene.player.position.x + .55f + p * 7, floorY - secretaryFootInset);
            bag.enabled = true;
            float slide = Mathf.Sin(Mathf.Clamp01(p * 3) * Mathf.PI * .5f);
            float retrieve = Mathf.SmoothStep(0, 1, Mathf.Clamp01((p - .58f) / .42f));
            Place(bag, scene.player.position.x + 1.05f * slide * (1 - retrieve),
                floorY + worldHeight * (.12f * Mathf.Sin(Mathf.Clamp01(p * 3) * Mathf.PI) + .32f * retrieve));
            panel.Recovery(p, race.RecoverySecondsRemaining);
        }

        void TipPlayer(float factor)
        {
            if (factor == 0 && !tipped) return;
            // 배달원 Collider가 아닌 표시 자식만 눕힌다.
            if (playerArt.transform != scene.player)
                playerArt.transform.localRotation = playerRest * Quaternion.Euler(0, 0, -64 * factor);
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
            float left = focusedRoom == 1 ? doors[0].position.x - RoomSpacing() * .87f :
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
            hallCamera.orthographicSize = halfWidth / Mathf.Max(.5f, hallCamera.aspect);
            var position = hallCamera.transform.position;
            float doorX = doors[focusedRoom - 1].position.x;
            // 다음 문 앞에 카메라가 먼저 가버리지 않도록 실제 이동을 따라가면서 한 문의 구간만 보여 준다.
            float x = Mathf.Clamp(scene.player.position.x + spacing * .14f, doorX - spacing * .50f, doorX + spacing * .10f);
            if (follow != null && follow.map != null && follow.map.bounds.size.x >= 2 * halfWidth)
                x = Mathf.Clamp(x, follow.map.bounds.min.x + halfWidth, follow.map.bounds.max.x - halfWidth);
            position.x = snap ? x : Mathf.Lerp(position.x, x, 1 - Mathf.Exp(-6 * Time.deltaTime));
            hallCamera.transform.position = position;
        }

        void OnDestroy()
        {
            if (playerArt != null) TipPlayer(0);
            if (movementLocked && scene != null && scene.playerMovement != null) LockMovement(false);
            panel?.Dispose();
        }
    }
}
