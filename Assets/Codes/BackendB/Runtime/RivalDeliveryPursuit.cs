using System;
using System.Linq;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.UI;
using Flow = CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Delivery
{
    /// <summary>배달 월드에서 한 직원의 도주·포박 표시와 F 수락을 관리한다. 주문·봉투·정산은 변경하지 않는다.</summary>
    internal sealed class RivalDeliveryPursuit : MonoBehaviour
    {
        readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        RivalPursuitSettings settings;
        Stage1DeliveryController delivery;
        Stage1Run run;
        Camera cameraView;
        SpriteRenderer actor;
        SpriteRenderer map;
        SpriteRenderer playerBody;
        SpriteRenderer doorstepBag;
        Stage4ParkResident doorstepResident;
        Sprite residentReach, residentHold;
        Vector3 courierHand, residentHand;
        float doorstepX;
        Material material;
        RectTransform prompt, chaseHint;
        Text label, chaseHintLabel;
        Image countdownTrack, countdownFill;
        ContactFilter2D obstacles;
        const float HintHeight = 56f;
        const int HintFontSize = 23;
        const float FirstPersonGaugeInset = 16f;
        static readonly Vector2 HintTextPadding = new Vector2(14, 10);
        static readonly Vector2 CatchPromptSize = new Vector2(156, 34);
        static readonly Color32 ApproachGold = new Color32(255, 188, 54, 255);
        static readonly Color32 ApproachRed = new Color32(204, 64, 35, 255);
        const float ReachAt = .28f;
        const float HandoffAt = .78f;
        const float CourierReleaseUntil = 1.02f;
        const float ResidentHoldUntil = 1.37f;
        const float BoundFramesPerSecond = 8f;
        const float ReturnSpeed = 7.2f;
        float height, distanceTravelled, ground;
        Func<double,double,double,double> clipToTerrain;
        int attempt;
        bool facingLeft, spawned;
        NeighborhoodTugState Chase => Flow.Instance.Session.Stage4CourierChase;
        bool IsChasing => Chase.Phase == ThiefEncounterPhase.Chasing;
        bool IsBound => run.RivalBoundPosition.HasValue;
        bool IsReturning => run.RivalReturnX.HasValue;
        bool Current => Flow.Instance != null && run != null && !run.Ended && !Flow.Instance.IsEndingPending &&
            Flow.Instance.Session.RunId == attempt && Flow.Instance.Session.State == SessionState.Playing;
        bool AwaitingCapture => Flow.Instance.Session.Stage4AwaitingCourierCapture;
        internal bool RequiresCapture => Current && !IsBound && (IsChasing || AwaitingCapture);
        bool CanTick => Current && Flow.Instance.CanAcceptActions && Time.timeScale > 0 &&
            !GameplayLoadingBridge.IsSystemMenuOpen && !GameplayLoadingBridge.IsTransitionActive;
        bool CanAdvance => CanTick && delivery.playerMovement.isActiveAndEnabled && !delivery.IsModalOpen;

        internal static RivalDeliveryPursuit Connect(Stage1DeliveryController owner, Stage1Run run, SpriteRenderer map)
        {
            var data = Resources.Load<RivalPursuitSettings>("Stage4Sabotage/DeliveryPursuit");
            if (map == null || run.StageNumber != 4 || owner.gameObject.scene.name != "Stage4_Delivery" ||
                data == null || Array.IndexOf(data.stages, run.StageNumber) < 0 ||
                !HasFrames(data.boundFrames) || !HasFrames(data.deliveryFrames) || data.deliveryFrames.Length < 4 ||
                !HasFrames(data.handoffFrames) || data.handoffFrames.Length != 4 || !HasFrames(data.runningFrames)) return null;

            int stop = run.RivalDeliveryStop >= 0 ? run.RivalDeliveryStop : Array.IndexOf(run.stageData.addresses, "12");
            var recipient = ResidentAt(owner, stop);
            if (recipient == null) return null;

            var rival = owner.gameObject.AddComponent<RivalDeliveryPursuit>();
            rival.Initialize(owner, run, map, data, stop, recipient);
            return rival;
        }

        static Stage4ParkResident ResidentAt(Stage1DeliveryController owner, int stop)
        {
            if (stop < 0 || stop >= owner.customers.Length || stop >= owner.doorBags.Length ||
                owner.customers[stop] == null || owner.doorBags[stop] == null || owner.doorBags[stop].sprite == null)
                return null;
            return owner.customers[stop].GetComponent<Stage4ParkResident>();
        }

        static bool HasFrames(Sprite[] frames) => frames != null && frames.Length > 0 && frames.All(frame => frame != null);

        void Initialize(Stage1DeliveryController owner, Stage1Run currentRun, SpriteRenderer background,
            RivalPursuitSettings data, int stop, Stage4ParkResident recipient)
        {
            delivery = owner; run = currentRun; map = background; settings = data;
            cameraView = Camera.main; attempt = run.AttemptToken;
            playerBody = delivery.Player.GetComponent<SpriteRenderer>();
            height = playerBody != null ? playerBody.bounds.size.y * .88f : 1.15f;
            clipToTerrain = ClipToTerrain;
            SetDoorstep(stop, recipient);
            var actorObject = new GameObject("DeliveryRivalEmployee");
            actorObject.transform.SetParent(transform, false);
            actor = actorObject.AddComponent<SpriteRenderer>();
            actor.sortingLayerID = playerBody != null ? playerBody.sortingLayerID : map.sortingLayerID;
            actor.sortingOrder = playerBody != null ? playerBody.sortingOrder + 1 : map.sortingOrder + 2;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            material = new Material(shader);
            actor.sharedMaterial = material;
            actor.enabled = false;
            obstacles.SetLayerMask(Physics2D.GetLayerCollisionMask(delivery.Player.gameObject.layer));
            obstacles.useTriggers = false;

            // 문 앞 봉투에서는 그림만 가져와 연출용 봉투를 만든다.
            var sourceBag = owner.doorBags[stop];
            doorstepBag = new GameObject("RivalDoorstepBag").AddComponent<SpriteRenderer>();
            doorstepBag.transform.SetParent(transform, false);
            doorstepBag.sprite = sourceBag.sprite;
            doorstepBag.sharedMaterial = material;
            doorstepBag.sortingLayerID = actor.sortingLayerID;
            doorstepBag.sortingOrder = Mathf.Min(actor.sortingOrder, recipient.GetComponent<SpriteRenderer>().sortingOrder) - 1;
            float bagScale = height * .30f / doorstepBag.sprite.bounds.size.y;
            doorstepBag.transform.localScale = Vector3.one * bagScale;
            doorstepBag.enabled = false;
            BuildPrompt();
        }

        void SetDoorstep(int stop, Stage4ParkResident recipient)
        {
            if (doorstepResident != null && doorstepResident != recipient) doorstepResident.ReserveHandoff(false);
            run.RivalDeliveryStop = stop;
            doorstepResident = recipient;
            recipient.ReserveHandoff(true);
            ground = recipient.transform.position.y;
            var art = Array.Find(settings.residentHandoffs, entry => entry.residentId == recipient.RecipientId);
            residentReach = recipient.Pose(15);
            residentHold = recipient.Pose(16);
            var grip = art.hold != null ? art.grip : new Vector2(-.70f, .99f);
            if (recipient.RecipientId == "stage4-sky-beanie-man" && residentHold == null)
            {
                residentReach = settings.handoffFrames[2];
                residentHold = settings.handoffFrames[3];
            }
            residentHand = recipient.transform.TransformPoint(new Vector3(0, recipient.IdleSprite.bounds.size.y * .31f, 0));
            doorstepX = BoundX(recipient.transform.TransformPoint(grip).x - height * .275f);
            courierHand = new Vector3(doorstepX + height * .275f, ground + height * .44f, 0);
            if (doorstepBag != null)
            {
                doorstepBag.sprite = delivery.doorBags[stop].sprite;
                doorstepBag.sortingOrder = Mathf.Min(actor.sortingOrder, recipient.GetComponent<SpriteRenderer>().sortingOrder) - 1;
            }
        }

        void SelectNearestDoorstep(Vector2 location)
        {
            int nearest = run.RivalDeliveryStop;
            Stage4ParkResident recipient = doorstepResident;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < delivery.customers.Length; i++)
            {
                var candidate = ResidentAt(delivery, i);
                if (candidate == null) continue;
                float candidateDistance = ((Vector2)candidate.transform.position - location).sqrMagnitude;
                if (candidateDistance >= distance) continue;
                distance = candidateDistance;
                nearest = i;
                recipient = candidate;
            }
            SetDoorstep(nearest, recipient);
        }

        void BuildPrompt()
        {
            var canvasObject = new GameObject("RivalCatchPrompt", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 37;
            var panel = new GameObject("CatchHint", typeof(RectTransform));
            panel.transform.SetParent(canvas.transform, false);
            prompt = (RectTransform)panel.transform;
            prompt.anchorMin = prompt.anchorMax = Vector2.zero;
            label = BuildHintLabel(prompt);

            countdownTrack = new GameObject("CountdownTrack", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var track = countdownTrack.rectTransform;
            track.SetParent(prompt, false);
            track.anchorMin = new Vector2(0, .5f);
            track.anchorMax = new Vector2(1, .5f);
            track.offsetMin = new Vector2(86, -9);
            track.offsetMax = new Vector2(-14, 9);
            countdownTrack.color = new Color32(93, 53, 25, 255);
            countdownTrack.raycastTarget = false;

            countdownFill = new GameObject("RemainingCountdown", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var fill = countdownFill.rectTransform;
            fill.SetParent(track, false);
            fill.anchorMin = new Vector2(.03f, .16f);
            fill.anchorMax = new Vector2(.97f, .84f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            countdownFill.raycastTarget = false;

            DeliveryReadableStyle.FramePanel(panel);
            panel.SetActive(false);
        }

        internal bool TryCapture()
        {
            if (!CanCapture() || !Flow.Instance.TryBindStage4Courier(attempt)) return false;
            run.RivalBoundPosition = new Vector2(actor.transform.position.x, ground);
            run.RivalBoundElapsed = 0;
            SetCountdownFill(1);
            ShowBoundPose();
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Click);
            Flow.Instance.TryClearStage4();
            return true;
        }

        internal bool CanCapture()
        {
            if (!CanAdvance || !delivery.CanUseRivalInteraction || !spawned || !IsChasing || IsBound || Chase.IsJumping) return false;
            bool overlaps = playerBody != null && playerBody.bounds.Intersects(actor.bounds);
            return IsPlayerReachable(settings.catchDistance, overlaps);
        }

        bool IsPlayerReachable(float distance, bool overlaps = false)
        {
            Vector3 player = delivery.Player.position;
            float x = actor.transform.position.x;
            float dx = player.x - x;
            return (overlaps || (Mathf.Abs(dx) <= distance && Mathf.Abs(player.y - ground) <= height)) &&
                Clearance(x, dx) >= Mathf.Abs(dx) - .04f;
        }

        void Update()
        {
            if (!Current)
            {
                HideActorAndBag();
                spawned = false;
                return;
            }
            bool playWorld = CanAdvance;
            if (playWorld && !spawned)
            {
                Spawn();
                ShowDoorstepBag(true);
                return;
            }

            if (spawned && CanTick && IsBound) UpdateBound(Time.deltaTime);
            else if (spawned && CanTick && IsReturning) ReturnToDoorstep(Time.deltaTime);
            else if (playWorld && IsChasing)
            {
                Flee(Time.deltaTime);
                ShowDoorstepBag(true);
            }
            else if (spawned && CanTick && !IsChasing && (playWorld || run.RivalDeliveryAttemptStarted))
                UpdateDeliveryAttempt(Time.deltaTime, playWorld);

            if (!playWorld)
            {
                bool show = spawned && !delivery.IsModalOpen;
                actor.enabled = show;
                ShowDoorstepBag(show);
            }
        }

        void UpdateDeliveryAttempt(float delta, bool canApproach)
        {
            if (!run.RivalDeliveryAttemptStarted)
            {
                if (ActorOnScreen()) BeginDeliveryAttempt();
                return;
            }

            if (canApproach && IsPlayerReachable(settings.approachDistance) && Flow.Instance.TryBeginStage4CourierChase(attempt,
                actor.transform.position.x, delivery.Player.position.x, map.bounds.min.x + .5f, map.bounds.max.x - .5f))
            {
                facingLeft = Chase.EscapeDirection < 0;
                ShowPose(settings.runningFrames[0], facingLeft);
                ShowDoorstepBag(true);
                return;
            }

            run.RivalApproachElapsed = Mathf.Min(Flow.Stage4RivalDeliverySeconds, run.RivalApproachElapsed + delta);
            if (run.RivalApproachElapsed >= Flow.Stage4RivalDeliverySeconds)
            {
                Flow.Instance.ReportStage4RivalTimeout(attempt);
                return;
            }

            if (run.RivalApproachElapsed >= HandoffAt) run.RivalBagHandedOff = true;
            ShowDoorstepPose();
            ShowDoorstepBag(canApproach);
        }

        void BeginDeliveryAttempt()
        {
            run.RivalApproachElapsed = 0;
            run.RivalBagHandedOff = false;
            run.RivalDeliveryAttemptStarted = true;
            SetCountdownFill(1);
            ShowDoorstepPose();
            ShowDoorstepBag(true);
        }

        void UpdateBound(float delta)
        {
            run.RivalBoundElapsed = Mathf.Min(settings.boundSeconds, run.RivalBoundElapsed + delta);
            if (run.RivalBoundElapsed < settings.boundSeconds || !Flow.Instance.TryEndStage4CourierChase(attempt))
            {
                ShowBoundPose();
                return;
            }

            StartReturnToDoorstep(run.RivalBoundPosition.Value);
        }

        void StartReturnToDoorstep(Vector2 position)
        {
            ShowDoorstepBag(false);
            SelectNearestDoorstep(position);
            run.RivalReturnX = position.x;
            run.RivalBoundPosition = null;
            run.RivalDeliveryAttemptStarted = false;
            run.RivalSeparationElapsed = 0;
            distanceTravelled = 0;
            ReturnToDoorstep(0);
        }

        void ReturnToDoorstep(float delta)
        {
            float x = run.RivalReturnX.Value;
            float target = Mathf.MoveTowards(x, doorstepX, ReturnSpeed * delta);
            float next = (float)ClipToTerrain(x, target, 0);
            if (Mathf.Abs(doorstepX - next) <= .001f)
            {
                actor.transform.position = new Vector3(doorstepX, ground, 0);
                run.RivalReturnX = null;
                BeginDeliveryAttempt();
                return;
            }

            run.RivalReturnX = next;
            ShowRunningPose(next, Mathf.Abs(next - x), doorstepX < x);
        }

        bool ActorOnScreen()
        {
            if (cameraView == null) return false;
            Vector3 min = cameraView.WorldToViewportPoint(actor.bounds.min);
            Vector3 max = cameraView.WorldToViewportPoint(actor.bounds.max);
            return min.z > 0 && max.x > 0 && min.x < 1 && max.y > 0 && min.y < 1;
        }

        void ShowDoorstepPose()
        {
            float elapsed = run.RivalApproachElapsed;
            Sprite pose = elapsed < ReachAt ? settings.deliveryFrames[0] :
                elapsed < HandoffAt ? settings.handoffFrames[0] :
                elapsed < CourierReleaseUntil ? settings.handoffFrames[1] : settings.deliveryFrames[3];
            ShowPose(pose, false);
        }

        void ShowDoorstepBag(bool visible)
        {
            visible &= !IsReturning;
            float elapsed = run.RivalApproachElapsed;
            bool chasing = IsChasing;
            bool holding = run.RivalBagHandedOff && !IsBound &&
                (chasing ? elapsed < ResidentHoldUntil && Chase.PhaseSeconds < .45 : elapsed < ResidentHoldUntil);
            bool offering = !chasing && !run.RivalBagHandedOff && elapsed >= ReachAt;
            doorstepResident.ReserveHandoff(visible && (holding || offering));
            doorstepResident.SetHandoffPose(visible && (holding || offering)
                ? (holding ? residentHold : residentReach) : null);

            // 수령 뒤에는 두 손과 봉투가 함께 그려진 원화를 표시한다. 별도 봉투를 중복으로 겹치지 않는다.
            doorstepBag.enabled = visible && offering;
            if (!visible || !(holding || offering)) return;

            // 손이 맞닿는 프레임에 같은 봉투의 부모만 바꾼다.
            var holder = holding ? doorstepResident.transform : actor.transform;
            if (doorstepBag.transform.parent != holder)
                doorstepBag.transform.SetParent(holder, true);
            float reach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ReachAt, HandoffAt, elapsed));
            Vector3 center = holding ? residentHand : Vector3.Lerp(courierHand, residentHand, reach);
            doorstepBag.transform.position = center - doorstepBag.transform.TransformVector(doorstepBag.sprite.bounds.center);
        }

        void Flee(float delta)
        {
            double previous = Chase.ThiefX;
            float playerX = delivery.Player.position.x;
            Flow.Instance.TickStage4CourierChase(attempt, delta, playerX, clipToTerrain);
            float rivalX = (float)Chase.ThiefX;
            ShowRunningPose(rivalX, (float)Math.Abs(Chase.ThiefX - previous),
                Chase.EscapeDirection < 0, (float)Chase.JumpHeight);

            // 접근 반경보다 바깥에서만 추격을 끊어 바로 재발동하는 일을 막는다.
            float separationDistance = Mathf.Max(settings.loseChaseDistance, settings.approachDistance + .5f);
            run.RivalSeparationElapsed = Mathf.Abs(playerX - rivalX) >= separationDistance
                ? Mathf.Min(settings.loseChaseSeconds, run.RivalSeparationElapsed + delta)
                : 0f;
            if (run.RivalSeparationElapsed >= settings.loseChaseSeconds && !Chase.IsJumping &&
                Flow.Instance.TryEndStage4CourierChase(attempt, expectedBound: false))
                StartReturnToDoorstep(new Vector2(rivalX, ground));
        }

        void ShowRunningPose(float x, float distance, bool left, float elevation = 0)
        {
            distanceTravelled += distance;
            facingLeft = left;
            actor.transform.position = new Vector3(x, ground, 0);
            var frames = settings.runningFrames;
            ShowPose(frames[Mathf.FloorToInt(distanceTravelled / .55f) % frames.Length], left, elevation);
        }

        void ShowBoundPose()
        {
            var frames = settings.boundFrames;
            ShowPose(frames[Mathf.FloorToInt(run.RivalBoundElapsed * BoundFramesPerSecond) % frames.Length], facingLeft);
        }

        void Spawn()
        {
            spawned = true;
            facingLeft = Chase.EscapeDirection < 0;
            if (run.RivalBoundPosition is Vector2 boundPosition)
            {
                ground = boundPosition.y;
                actor.transform.position = boundPosition;
                ShowBoundPose();
                return;
            }
            if (run.RivalReturnX is float returningX)
            {
                ShowRunningPose(returningX, 0, doorstepX < returningX);
                return;
            }

            float x = IsChasing ? (float)Chase.ThiefX : doorstepX;
            actor.transform.position = new Vector3(x, ground, 0);
            if (IsChasing)
                ShowPose(settings.runningFrames[0], facingLeft, (float)Chase.JumpHeight);
            else
                ShowDoorstepPose();
        }

        float BoundX(float x) => Mathf.Clamp(x, map.bounds.min.x + height * .38f, map.bounds.max.x - height * .38f);

        double ClipToTerrain(double from, double target, double elevation)
            => from + Math.Sign(target - from) * Clearance((float)from, (float)(target - from), (float)elevation);

        float Clearance(float x, float offset, float elevation = 0)
        {
            float distance = Mathf.Abs(offset);
            if (distance < .0001f) return 0;
            // 플레이어와 같은 충돌 레이어를 사용한다. 발 아래 바닥과 트리거는 수평 이동을 가로막지 않는다.
            Vector2 bodySize = new Vector2(height * .30f, height * .72f);
            Vector2 center = new Vector2(x, ground + elevation + height * .44f);
            int hitCount = Physics2D.BoxCast(center, bodySize, 0, offset < 0 ? Vector2.left : Vector2.right, obstacles, hits, distance);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(delivery.Player) || Mathf.Abs(hit.normal.x) < .5f) continue;
                distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - .025f));
            }
            return distance;
        }

        void ShowPose(Sprite sprite, bool flip, float elevation = 0)
        {
            actor.sprite = sprite;
            actor.flipX = flip;
            actor.transform.localScale = Vector3.one * (height * sprite.pixelsPerUnit / sprite.rect.height);
            Vector3 position = actor.transform.position;
            position.y = ground + elevation + height * (sprite.pivot.y / sprite.rect.height);
            actor.transform.position = position;
            actor.enabled = true;
        }

        RectTransform BuildChaseHint(RectTransform timer)
        {
            var panel = new GameObject("RivalChaseHint", typeof(RectTransform));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(timer, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -2);
            rect.sizeDelta = new Vector2(340, HintHeight);
            DeliveryReadableStyle.FramePanel(panel);
            chaseHintLabel = BuildHintLabel(rect);
            chaseHintLabel.resizeTextForBestFit = true;
            chaseHintLabel.resizeTextMinSize = 20;
            chaseHintLabel.resizeTextMaxSize = HintFontSize;
            return rect;
        }

        static Text BuildHintLabel(RectTransform panel)
        {
            var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.rectTransform.SetParent(panel, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = HintTextPadding;
            text.rectTransform.offsetMax = -HintTextPadding;
            DeliveryReadableStyle.TextStyle(text, HintFontSize);
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        void RefreshChaseHint()
        {
            var hud = run.hud;
            var timer = hud != null ? hud.TimerRect : null;
            bool awaitingCapture = Current && AwaitingCapture;
            bool show = CanAdvance && !IsBound && (awaitingCapture || !IsReturning) &&
                delivery.CanUseRivalInteraction && DeliveryUiLayout.Visible(timer) && !hud.ordersPanel.activeSelf;
            if (show)
            {
                if (chaseHint == null) chaseHint = BuildChaseHint(timer);
                chaseHintLabel.text = awaitingCapture ? "경쟁사 직원을 잡으세요!" :
                    IsChasing ? "사칭하는 배달원을 잡으세요!" : "사칭하는 배달원에게 접근하세요!";
            }
            if (chaseHint != null) chaseHint.gameObject.SetActive(show);
        }

        void LateUpdate()
        {
            RefreshChaseHint();
            if (prompt == null) return;
            bool bound = IsBound;
            bool showCountdown = !IsChasing || bound;
            if (delivery.firstPerson is { IsParkView: true, IsOpen: true })
            {
                bool showGauge = CanTick && spawned && (bound || !IsChasing && run.RivalDeliveryAttemptStarted);
                prompt.gameObject.SetActive(showGauge);
                if (showGauge)
                {
                    UpdatePromptAppearance(bound, showCountdown: true);
                    PositionFirstPersonGauge();
                }
                return;
            }

            if (cameraView == null || !CanAdvance || !spawned ||
                (showCountdown ? !bound && !run.RivalDeliveryAttemptStarted : !CanCapture()))
            {
                prompt.gameObject.SetActive(false);
                return;
            }
            Vector3 point = cameraView.WorldToViewportPoint(new Vector3(actor.transform.position.x, ground + height * 1.13f, 0));
            bool visible = point.z > 0 && (showCountdown || ActorOnScreen());
            prompt.gameObject.SetActive(visible);
            if (!visible) return;

            UpdatePromptAppearance(bound, showCountdown);
            prompt.pivot = Vector2.one * .5f;
            prompt.localScale = Vector3.one;
            Rect viewport = cameraView.pixelRect;
            float marginX = Mathf.Min(.5f, (prompt.sizeDelta.x * .5f + 1) / viewport.width);
            float marginY = Mathf.Min(.5f, (prompt.sizeDelta.y * .5f + 1) / viewport.height);
            float lift = (prompt.sizeDelta.y - CatchPromptSize.y) * .5f / viewport.height;
            prompt.anchorMin = prompt.anchorMax = new Vector2(Mathf.Clamp(point.x, marginX, 1 - marginX),
                Mathf.Clamp(point.y + lift, marginY, 1 - marginY));
            prompt.anchoredPosition = Vector2.zero;
            if (!showCountdown && run.hud != null && run.hud.ordersPanel.activeInHierarchy)
            {
                var root = (RectTransform)prompt.parent;
                Vector2 center = DeliveryUiLayout.Bounds(prompt, root).center;
                Vector2 position = DeliveryUiLayout.Place(root.rect, prompt.sizeDelta, center,
                    DeliveryUiLayout.HudObstacles(root, prompt));
                prompt.anchoredPosition = position - center;
            }
        }

        void PositionFirstPersonGauge()
        {
            var root = (RectTransform)prompt.parent;
            var orders = run.hud != null ? (RectTransform)run.hud.ordersPanel.transform : null;
            float left = DeliveryUiLayout.Visible(orders)
                ? DeliveryUiLayout.Bounds(orders, root).xMax + 12
                : root.rect.xMin + FirstPersonGaugeInset;
            float width = root.rect.xMax - FirstPersonGaugeInset - left;
            prompt.anchorMin = prompt.anchorMax = prompt.pivot = Vector2.one;
            prompt.anchoredPosition = new Vector2(-FirstPersonGaugeInset, -FirstPersonGaugeInset);
            prompt.localScale = Vector3.one * Mathf.Clamp01(width / prompt.sizeDelta.x);
        }

        void UpdatePromptAppearance(bool bound, bool showCountdown)
        {
            float gaugeLeft = bound ? 110 : 86;
            prompt.sizeDelta = showCountdown ? new Vector2(bound ? 268 : 244, HintHeight) : CatchPromptSize;
            label.fontSize = showCountdown ? HintFontSize : 17;
            label.rectTransform.offsetMin = showCountdown ? HintTextPadding : Vector2.zero;
            label.rectTransform.offsetMax = showCountdown
                ? new Vector2(gaugeLeft - 6 - prompt.sizeDelta.x, -HintTextPadding.y) : Vector2.zero;
            label.text = bound ? "포획됨" : showCountdown ? "접근" : "F로 도둑 잡기";
            countdownTrack.rectTransform.offsetMin = new Vector2(gaugeLeft, -9);
            countdownTrack.gameObject.SetActive(showCountdown);

            if (!showCountdown) return;
            float elapsed = bound ? run.RivalBoundElapsed : run.RivalApproachElapsed;
            float duration = bound ? settings.boundSeconds : Flow.Stage4RivalDeliverySeconds;
            SetCountdownFill(Mathf.Clamp01(1f - elapsed / duration));
        }

        void SetCountdownFill(float remaining)
        {
            countdownFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(.03f, .97f, remaining), .84f);
            countdownFill.color = Color.Lerp(ApproachRed, ApproachGold, remaining);
        }

        void HideActorAndBag()
        {
            if (actor != null) actor.enabled = false;
            if (doorstepBag != null) doorstepBag.enabled = false;
            if (doorstepResident != null) { doorstepResident.SetHandoffPose(null); doorstepResident.ReserveHandoff(false); }
            if (prompt != null) prompt.gameObject.SetActive(false);
            if (chaseHint != null) chaseHint.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            HideActorAndBag();
            spawned = false;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (actor != null) Destroy(actor.gameObject);
            if (doorstepBag != null) Destroy(doorstepBag.gameObject);
            if (prompt != null) Destroy(prompt.parent.gameObject);
            if (chaseHint != null) Destroy(chaseHint.gameObject);
        }
    }
}
