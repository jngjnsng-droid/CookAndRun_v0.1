using System.Collections.Generic;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookAndRun.Stage5
{
    /// <summary>5번 프론트: 실제 상대 주방의 직원·심판, 직접 목격 F 안내와 플레이어 추적 말풍선만 표시한다.
    /// 진행/제재 타이머는 Session에서 읽고 상태 변경은 Flow로 요청한다. 기존 씬·프리팹은 수정하지 않는다.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class Stage5KitchenFoulPresentation : MonoBehaviour
    {
        /// <summary>5번 직원 표시 담당의 기준 키 배율. 기존 마른 체형의 종횡 비율과 발 위치를 유지한 채 전체 크기만 키운다.</summary>
        public const float EmployeeVisualScale = 1.35f;
        SpriteRenderer kitchen, boss;
        PlayerMovement player;
        Stage5RivalCooking cooking;
        Actor employee, referee;
        Canvas overlay;
        RectTransform overlayRect;
        Text prompt, speech, penalty;
        Image promptPanel, speechPanel;
        AudioSource voice;
        double speechEndsAt;
        float referenceHeight, feet;
        Vector3 reportRefereeTarget;
        int incident = -1, runId;
        bool voicePaused;
        readonly List<Sprite> uiSprites = new List<Sprite>();
        /// <summary>검증/프론트 읽기: 현재 메인 시야와 플레이어 위치로 직접 신고할 수 있는지 여부. 모니터만 보이면 false다.</summary>
        public bool CanReport { get; private set; }
        /// <summary>검증/프론트 읽기: 실제 월드 직원 표시자. 데이터 변경에 사용하지 않는다.</summary>
        public SpriteRenderer Employee => employee?.renderer;
        /// <summary>검증/프론트 읽기: 실제 월드 심판 표시자. 데이터 변경에 사용하지 않는다.</summary>
        public SpriteRenderer Referee => referee?.renderer;
        /// <summary>검증/프론트 읽기: 신고 대사 표시자. 플레이어가 움직이면 같은 머리 위치를 계속 추적한다.</summary>
        public Text ReportSpeech => speech;

        /// <summary>5번 주방 설치 담당이 실제 오른쪽 맵·사장·주인공·기존 사장 동작·발 Y·기준 키(월드 단위)를 한 번 연결한다.
        /// 누락 에셋은 오류로 알리고 해당 표시를 숨긴다. 진행·주문·재화는 변경하지 않는다.</summary>
        public void Initialize(SpriteRenderer rightKitchen, SpriteRenderer rival, PlayerMovement chef,
            Stage5RivalCooking rivalCooking, float floor, float actorHeight)
        {
            kitchen = rightKitchen; boss = rival; player = chef; cooking = rivalCooking; feet = floor;
            referenceHeight = actorHeight;
            reportRefereeTarget = new Vector3(boss.transform.position.x + referenceHeight * .65f, feet, 0);
            runId = GameplayLoadingBridge.BusinessFlow.Session.RunId;
            employee = new Actor(transform, "Stage5 Rival Employee", Resources.Load<Texture2D>("Stage5/Fouls/Employee"), 6, 3, actorHeight * EmployeeVisualScale, kitchen, worldSize: true);
            referee = new Actor(transform, "Stage5 Referee", Resources.Load<Texture2D>("Stage5/Fouls/Referee"), 4, 2, actorHeight, kitchen);
            BuildOverlay();
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 0;
            voice.clip = CookAndRun.Audio.GameAudio.ReactionClip(CookAndRun.Audio.NpcVoice.Male, false); voice.volume = .9f;
            CookAndRun.Audio.SettingsAudioRouting.Register(voice);
        }
        void BuildOverlay()
        {
            var root = new GameObject("Stage5 Foul Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            overlay = root.GetComponent<Canvas>(); overlay.renderMode = RenderMode.ScreenSpaceOverlay; overlay.sortingOrder = 75;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            overlayRect = (RectTransform)root.transform;
            prompt = Label("Stage5 Report Prompt", new Vector2(310, 64), out promptPanel);
            prompt.text = "[F] 눌러 신고하기"; promptPanel.color = new Color(.17f, .10f, .06f, .95f); prompt.color = new Color(1, .91f, .63f);
            speech = Label("Stage5 Report Speech", new Vector2(390, 100), out speechPanel);
            speech.text = "여기 부정행위해요!!";
            var texture = Resources.Load<CookAndRun.Opening.TutorialOpeningSettings>("TutorialOpeningSettings")?.speechBubble;
            if (texture != null)
            {
                var bubble = Sprite.Create(texture, new Rect(35, 110, texture.width - 70, texture.height - 250), Vector2.one * .5f, 100);
                uiSprites.Add(bubble); speechPanel.sprite = bubble;
            }
            penalty = Label("Stage5 Penalty Remaining", new Vector2(280, 64), out var penaltyPanel);
            penaltyPanel.color = new Color(.17f, .10f, .06f, .95f); penalty.color = new Color(1, .86f, .20f);
            HideLabels();
        }
        Text Label(string name, Vector2 size, out Image panel)
        {
            panel = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(overlay.transform, false); panel.raycastTarget = false;
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(.5f, .5f); panel.rectTransform.sizeDelta = size;
            var label = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>(); label.transform.SetParent(panel.transform, false);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(16, 10); label.rectTransform.offsetMax = new Vector2(-16, -10);
            label.font = DeliveryReadableStyle.GameFont; label.fontSize = 28; label.alignment = TextAnchor.MiddleCenter;
            label.color = DeliveryReadableStyle.Ink; label.raycastTarget = false; return label;
        }
        void HideLabels()
        {
            if (promptPanel != null) promptPanel.gameObject.SetActive(false);
            if (speechPanel != null) speechPanel.gameObject.SetActive(false);
            if (penalty != null) penalty.transform.parent.gameObject.SetActive(false);
        }
        void Update()
        {
            var flow = GameplayLoadingBridge.ExistingBusinessFlow;
            var state = flow?.Session.KitchenFoul;
            CanReport = state != null && flow.Session.RunId == runId && flow.CanAcceptActions && !flow.IsClockSuspended &&
                !flow.IsSystemMenuOpen && !flow.IsSwitchingScene && IsDirectWitness(state);
            if (flow != null) flow.SetStage5KitchenWitness(this, runId, state?.IncidentId ?? -1, CanReport);
            if (CanReport && Keyboard.current?.fKey.wasPressedThisFrame == true) TryReport();
        }
        /// <summary>5번 F 입력 담당/자동화가 Update의 직접 목격 검사 뒤 한 번 호출한다. 첫 신고 수락만 true다.
        /// 오래된 회차·도움 종료·직접 시야 없음·중복이면 false이며 말풍선/음성을 재생하지 않는다.</summary>
        public bool TryReport()
        {
            var flow = GameplayLoadingBridge.ExistingBusinessFlow;
            var state = flow?.Session.KitchenFoul;
            if (state == null || !CanReport || !IsDirectWitness(state)) return false;
            float entrance = kitchen.bounds.max.x + referenceHeight;
            float speed = Mathf.Max(1, player.runSpeed * .9f) * 1.1f;
            // 사장도 접근 중 움직이므로 도착 위치를 미리 구한다. 고정 2초 보간의 급가속/추격 흔들림을 없앤다.
            float low = 0, high = (entrance - kitchen.bounds.min.x + referenceHeight) / speed;
            for (int i = 0; i < 24; i++)
            {
                float time = (low + high) * .5f;
                float target = cooking.RefereeMeetingX(flow.Session.RivalElapsedSeconds + time, flow.Session.RivalCookingSeconds) + referenceHeight * .65f;
                if (entrance - target > speed * time) low = time; else high = time;
            }
            double approach = Mathf.Max(.01f, high);
            if (!flow.TryReportStage5KitchenFoul(this, runId, state.IncidentId, approach)) return false;
            reportRefereeTarget = new Vector3(entrance - speed * (float)approach, feet, 0);
            speechEndsAt = flow.Session.ElapsedSeconds + Mathf.Max(2.8f, voice.clip != null ? voice.clip.length : 0);
            if (voice.clip != null) voice.Play();
            player.SetMovementBlocked(this, voice.isPlaying);
            CanReport = false; return true;
        }
        bool IsDirectWitness(Stage5KitchenFoulState state)
        {
            if (!state.IsHelping || employee?.renderer == null || !employee.renderer.enabled || player == null ||
                player.transform.position.x < kitchen.bounds.min.x + kitchen.bounds.size.x * .015f) return false;
            var camera = Camera.main;
            return camera != null && Seen(camera, employee.renderer.bounds);
        }
        static bool Seen(Camera camera, Bounds bounds)
        {
            var top = camera.WorldToViewportPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            var bottom = camera.WorldToViewportPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            return top.z > 0 && top.x > .03f && top.x < .97f && top.y > .08f && bottom.y < .98f;
        }
        void LateUpdate()
        {
            if (employee == null || referee == null || player == null) return;
            var flow = GameplayLoadingBridge.ExistingBusinessFlow; var state = flow?.Session.KitchenFoul;
            if (state == null || flow.Session.RunId != runId || flow.Session.State != SessionState.Playing)
            {
                employee.Hide(); referee.Hide(); HideLabels();
                if (voice != null) voice.Stop();
                voicePaused = false; player.SetMovementBlocked(this, false); return;
            }
            RenderActors(state);
            bool active = flow.CanAcceptActions && !flow.IsClockSuspended && !flow.IsSystemMenuOpen && !flow.IsSwitchingScene;
            if (voice.isPlaying && !active) { voice.Pause(); voicePaused = true; }
            else if (voicePaused && active) { voice.UnPause(); voicePaused = false; }
            player.SetMovementBlocked(this, voice.isPlaying || voicePaused);
            promptPanel.gameObject.SetActive(active && CanReport);
            speechPanel.gameObject.SetActive(active && flow.Session.ElapsedSeconds < speechEndsAt);
            penalty.transform.parent.gameObject.SetActive(active && state.IsPenalized && Seen(Camera.main, boss.bounds));
            if (promptPanel.gameObject.activeSelf) Follow(promptPanel.rectTransform, player.transform.position + Vector3.up * (referenceHeight + .35f));
            if (speechPanel.gameObject.activeSelf) Follow(speechPanel.rectTransform, player.transform.position + Vector3.up * (referenceHeight + .55f));
            if (penalty.transform.parent.gameObject.activeSelf)
            {
                penalty.text = "옐로카드 · " + Mathf.CeilToInt((float)state.SecondsRemaining) + "초 정지";
                Follow((RectTransform)penalty.transform.parent, boss.transform.position + Vector3.up * (referenceHeight * 1.45f));
            }
        }
        void Follow(RectTransform label, Vector3 world)
        {
            var camera = Camera.main; if (camera == null) return;
            var screen = camera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screen, null, out var point);
            var area = overlayRect.rect;
            point.x = Mathf.Clamp(point.x, area.xMin + label.sizeDelta.x * .5f + 8, area.xMax - label.sizeDelta.x * .5f - 140);
            point.y = Mathf.Clamp(point.y, area.yMin + label.sizeDelta.y * .5f + 8, area.yMax - label.sizeDelta.y * .5f - 8);
            label.anchoredPosition = point;
        }
        void RenderActors(Stage5KitchenFoulState state)
        {
            incident = state.IncidentId;
            if (state.IsPenalized)
                reportRefereeTarget = new Vector3(boss.transform.position.x + referenceHeight * .65f, feet, 0);
            float age = (float)state.PhaseElapsed;
            float entrance = kitchen.bounds.max.x + referenceHeight;
            float workX = cooking.HelperPosition(age, out bool working);
            if (state.ReportAccepted)
            {
                // 신고 즉시 도주한다. 카드가 표시되어도 도주를 처음부터 재생하거나 직원을 다시 나타나게 하지 않는다.
                float from = cooking.HelperPosition(state.HelperPoseSeconds, out _);
                float exit = kitchen.bounds.max.x + referenceHeight * EmployeeVisualScale;
                float x = Mathf.Min(exit, from + (float)state.ReportElapsedSeconds * Mathf.Max(1, player.runSpeed * 1.35f));
                employee.Place(new Vector3(x, feet, 0), true, false, (float)state.ReportElapsedSeconds, 6, running: true);
                if (x >= exit) employee.Hide();
            }
            else switch (state.Phase)
            {
                case Stage5KitchenFoulPhase.Entering:
                    workX = Mathf.Lerp(entrance, cooking.HelperPosition(0, out _), Mathf.SmoothStep(0, 1, age / (float)Stage5KitchenFoulState.EntranceSeconds));
                    employee.Place(new Vector3(workX, feet, 0), true, false, age, 6); break;
                case Stage5KitchenFoulPhase.Helping:
                    employee.Place(new Vector3(workX, feet, 0), !working, working, age, 6); break;
                case Stage5KitchenFoulPhase.Leaving:
                    workX = Mathf.Lerp(cooking.HelperPosition(state.HelperPoseSeconds, out _), entrance,
                        Mathf.SmoothStep(0, 1, age / (float)Stage5KitchenFoulState.ExitSeconds));
                    employee.Place(new Vector3(workX, feet, 0), true, false, age, 6); break;
                default: employee.Hide(); break;
            }
            if (state.Phase == Stage5KitchenFoulPhase.RefereeApproaching)
            {
                float x = Mathf.Lerp(entrance, reportRefereeTarget.x,
                    age / (float)state.RefereeApproachSeconds);
                referee.Place(new Vector3(x, feet, 0), true, false, age, 4, running: true);
            }
            else if (state.IsPenalized)
            {
                referee.Place(reportRefereeTarget, false, false, age, 4, age < .25f ? 6 : 7);
                // 카드 정지 포즈도 사장 쪽(왼쪽)을 향한다. 이동 여부와 무관하게 매 프레임 복원한다.
                referee.renderer.flipX = reportRefereeTarget.x > boss.transform.position.x;
            }
            else if (state.Phase == Stage5KitchenFoulPhase.Leaving && state.ReportAccepted)
                referee.Place(new Vector3(Mathf.Lerp(reportRefereeTarget.x, entrance,
                    age / (float)Stage5KitchenFoulState.ExitSeconds), feet, 0), true, false, age, 4, running: true);
            else referee.Hide();
        }
        void OnDisable()
        {
            GameplayLoadingBridge.ExistingBusinessFlow?.SetStage5KitchenWitness(this, runId, incident, false);
            CanReport = false; HideLabels(); if (voice != null) voice.Stop();
            voicePaused = false; if (player != null) player.SetMovementBlocked(this, false);
        }
        void OnDestroy()
        {
            employee?.Dispose(); referee?.Dispose(); foreach (var sprite in uiSprites) if (sprite != null) Destroy(sprite);
        }

        sealed class Actor
        {
            internal readonly SpriteRenderer renderer;
            readonly Sprite[] frames;
            readonly int columns, rows;
            readonly float height;
            readonly bool worldSize;
            Vector3 previous;
            float distance;
            bool facingLeft;
            internal Actor(Transform parent, string name, Texture2D sheet, int columns, int rows, float height, SpriteRenderer map, bool worldSize = false)
            {
                this.columns = columns; this.rows = rows; this.height = height; this.worldSize = worldSize;
                renderer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>(); renderer.transform.SetParent(parent, false);
                renderer.sortingLayerID = map.sortingLayerID; renderer.sortingOrder = 16; renderer.enabled = false;
                if (sheet == null) { Debug.LogError(name + ": 스프라이트 시트 누락"); return; }
                frames = new Sprite[columns * rows];
                var bounds = new Rect[frames.Length];
                var headCenters = new float[columns];
                float runHeight = 0;
                var pixels = sheet.GetPixels32(); int width = sheet.width / columns, cellHeight = sheet.height / rows;
                for (int i = 0; i < frames.Length; i++)
                {
                    int x = i % columns * width, y = (rows - 1 - i / columns) * cellHeight;
                    int left = width, right = -1, bottom = cellHeight, top = -1;
                    for (int py = 0; py < cellHeight; py++) for (int px = 0; px < width; px++)
                        if (pixels[(y + py) * sheet.width + x + px].a >= 64)
                        { left = Mathf.Min(left, px); right = Mathf.Max(right, px); bottom = Mathf.Min(bottom, py); top = Mathf.Max(top, py); }
                    var rect = right < left ? new Rect(x, y, width, cellHeight) : new Rect(x + left, y + bottom, right - left + 1, top - bottom + 1);
                    bounds[i] = rect;
                    if (rows == 2 && i < columns)
                    {
                        // 심판의 공중/착지 포즈를 발끝마다 재정렬하면 머리가 튄다. 머리 높이와 중심으로 달리기만 정렬한다.
                        runHeight = Mathf.Max(runHeight, rect.height);
                        int headLeft = int.MaxValue, headRight = -1;
                        for (int py = Mathf.CeilToInt(rect.yMax - rect.height * .35f); py < rect.yMax; py++)
                        for (int px = (int)rect.xMin; px < rect.xMax; px++)
                            if (pixels[py * sheet.width + px].a >= 64)
                            { headLeft = Mathf.Min(headLeft, px); headRight = Mathf.Max(headRight, px); }
                        headCenters[i] = headRight >= headLeft ? (headLeft + headRight + 1) * .5f : rect.center.x;
                    }
                }
                for (int i = 0; i < frames.Length; i++)
                {
                    var rect = bounds[i];
                    var pivot = rows == 2 && i < columns
                        ? new Vector2((headCenters[i] - rect.xMin) / rect.width, (rect.height - runHeight) / rect.height)
                        : new Vector2(.5f, 0);
                    frames[i] = Sprite.Create(sheet, rect, pivot, 100, 0, SpriteMeshType.FullRect);
                    frames[i].name = name + " Frame " + i;
                }
            }
            internal void Hide() { renderer.enabled = false; }
            internal void Place(Vector3 position, bool moving, bool working, float time, int count, int pose = -1, bool running = false)
            {
                if (frames == null) return;
                float dx = position.x - previous.x;
                if (renderer.enabled && moving) distance += Mathf.Abs(dx);
                if (Mathf.Abs(dx) > .0001f) facingLeft = dx < 0;
                bool left = facingLeft;
                float stride = height * (running ? 1.3f : .42f);
                int frame = pose >= 0 ? pose : rows == 3 ? moving ? (left ? 2 : 1) * columns + (int)(distance / stride * count) % count
                    : working ? (int)(time * 3) % columns : 0 : moving ? (int)(distance / stride * count) % count : 4;
                renderer.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)]; renderer.enabled = true;
                renderer.flipX = rows == 2 && moving && left;
                float scale = height / frames[0].bounds.size.y;
                var inherited = worldSize && renderer.transform.parent != null ? renderer.transform.parent.lossyScale : Vector3.one;
                renderer.transform.localScale = new Vector3(scale / Mathf.Max(.0001f, Mathf.Abs(inherited.x)),
                    scale / Mathf.Max(.0001f, Mathf.Abs(inherited.y)), scale);
                renderer.transform.position = position;
                previous = position;
            }
            internal void Dispose() { if (frames != null) foreach (var sprite in frames) if (sprite != null) Object.Destroy(sprite); }
        }
    }
}
