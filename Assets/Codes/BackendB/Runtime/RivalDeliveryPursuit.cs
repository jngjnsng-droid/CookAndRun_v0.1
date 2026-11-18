using System;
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
        Sprite[] running;
        Sprite bound;
        Material material;
        RectTransform prompt;
        Text label;
        ContactFilter2D obstacles;
        float height, distanceTravelled, ground, tiedRemaining, escapeGrace;
        int attempt;
        bool facingLeft, spawned;
        bool Current => Flow.Instance != null && run != null && !run.Ended && !Flow.Instance.IsEndingPending &&
            Flow.Instance.Session.RunId == attempt && Flow.Instance.Session.State == SessionState.Playing;
        bool CanAdvance => Current && Time.timeScale > 0 && delivery.CanUseRivalInteraction &&
            !GameplayLoadingBridge.IsSystemMenuOpen && !GameplayLoadingBridge.IsTransitionActive;

        internal static RivalDeliveryPursuit Connect(Stage1DeliveryController owner, Stage1Run run, SpriteRenderer map)
        {
            var data = Resources.Load<RivalPursuitSettings>("Stage4Sabotage/DeliveryPursuit");
            if (map == null || run.IsTutorial || run.practiceMode || data == null ||
                Array.IndexOf(data.stages, run.StageNumber) < 0 || data.escapeAtlas == null || data.boundTexture == null) return null;
            var rival = owner.gameObject.AddComponent<RivalDeliveryPursuit>();
            rival.Initialize(owner, run, map, data);
            return rival;
        }

        void Initialize(Stage1DeliveryController owner, Stage1Run currentRun, SpriteRenderer background, RivalPursuitSettings data)
        {
            delivery = owner; run = currentRun; map = background; settings = data;
            cameraView = Camera.main; attempt = run.AttemptToken;
            var body = delivery.Player.GetComponent<SpriteRenderer>();
            height = body != null ? body.bounds.size.y * .88f : 1.15f;
            ground = body != null ? body.bounds.min.y + body.bounds.size.y * .12f : delivery.Player.position.y;
            var actorObject = new GameObject("DeliveryRivalEmployee");
            actorObject.transform.SetParent(transform, false);
            actor = actorObject.AddComponent<SpriteRenderer>();
            actor.sortingLayerID = body != null ? body.sortingLayerID : map.sortingLayerID;
            actor.sortingOrder = body != null ? body.sortingOrder + 1 : map.sortingOrder + 2;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            material = new Material(shader);
            actor.sharedMaterial = material;
            actor.enabled = false;
            obstacles.SetLayerMask(Physics2D.GetLayerCollisionMask(delivery.Player.gameObject.layer));
            obstacles.useTriggers = false;
            running = new Sprite[6];
            for (int i = 0; i < running.Length; i++)
                running[i] = Sprite.Create(data.escapeAtlas, new Rect(i * 256, data.escapeAtlas.height - 300, 256, 300),
                    new Vector2(.5f, 11f / 300f), 100, 0, SpriteMeshType.FullRect);
            bound = Sprite.Create(data.boundTexture, new Rect(210, 279, 564, 1069),
                new Vector2(.5f, 3f / 1069f), 100, 0, SpriteMeshType.FullRect);
            BuildPrompt();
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
            prompt.sizeDelta = new Vector2(128, 34);
            var text = new GameObject("Label", typeof(RectTransform), typeof(Text));
            text.transform.SetParent(panel.transform, false);
            var rect = (RectTransform)text.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            label = text.GetComponent<Text>();
            DeliveryReadableStyle.TextStyle(label, 17, true);
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            DeliveryReadableStyle.FramePanel(panel);
            panel.SetActive(false);
        }

        internal bool TryCapture()
        {
            if (!CanCapture()) return false;
            tiedRemaining = Mathf.Max(.2f, settings.boundSeconds);
            ShowPose(bound, 10.63f, false);
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Click);
            return true;
        }

        bool CanCapture()
        {
            if (!CanAdvance || !spawned || delivery.CanStartInteraction || tiedRemaining > 0 || escapeGrace > 0) return false;
            float dx = delivery.Player.position.x - actor.transform.position.x;
            return Mathf.Abs(dx) <= settings.catchDistance && Mathf.Abs(delivery.Player.position.y - ground) <= height &&
                Clearance(actor.transform.position.x, dx) >= Mathf.Abs(dx) - .04f;
        }

        void Update()
        {
            if (!Current)
            {
                actor.enabled = false;
                prompt.gameObject.SetActive(false);
                tiedRemaining = 0;
                spawned = false;
                return;
            }
            if (!CanAdvance)
            {
                actor.enabled = spawned && !delivery.IsModalOpen;
                prompt.gameObject.SetActive(false);
                return;
            }
            if (!spawned) Spawn();
            if (tiedRemaining > 0)
            {
                tiedRemaining = Mathf.Max(0, tiedRemaining - Time.deltaTime);
                if (tiedRemaining == 0) escapeGrace = settings.recaptureDelay;
            }
            if (tiedRemaining > 0)
            {
                ShowPose(bound, 10.63f, false);
                return;
            }
            escapeGrace = Mathf.Max(0, escapeGrace - Time.deltaTime);
            float x = actor.transform.position.x;
            float direction = x < delivery.Player.position.x ? -1 : 1;
            float step = Mathf.Min(settings.fleeSpeed * Time.deltaTime, height * .45f) * direction;
            float destination = BoundX(x + step);
            float moved = Mathf.Sign(step) * Clearance(x, destination - x);
            actor.transform.position = new Vector3(x + moved, ground, 0);
            if (Mathf.Abs(moved) > .0001f) facingLeft = direction < 0;
            distanceTravelled += Mathf.Abs(moved);
            ShowPose(running[Mathf.FloorToInt(distanceTravelled * 9) % running.Length], 2.62f, facingLeft);
        }

        void Spawn()
        {
            float x = delivery.Player.position.x;
            float right = BoundX(x + settings.spawnDistance) - x, left = BoundX(x - settings.spawnDistance) - x;
            float goRight = Clearance(x, right), goLeft = Clearance(x, left);
            actor.transform.position = new Vector3(x + (goRight >= goLeft ? goRight : -goLeft), ground, 0);
            spawned = true;
        }

        float BoundX(float x) => Mathf.Clamp(x, map.bounds.min.x + height * .38f, map.bounds.max.x - height * .38f);

        float Clearance(float x, float offset)
        {
            float distance = Mathf.Abs(offset);
            if (distance < .0001f) return 0;
            // 플레이어와 같은 충돌 레이어를 사용한다. 발 아래 바닥과 트리거는 수평 이동을 가로막지 않는다.
            Vector2 halfBody = new Vector2(height * .30f, height * .72f);
            Vector2 center = new Vector2(x, ground + height * .44f);
            int hitCount = Physics2D.BoxCast(center, halfBody, 0, offset < 0 ? Vector2.left : Vector2.right, obstacles, hits, distance);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(delivery.Player)) continue;
                distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - .025f));
            }
            return distance;
        }

        void ShowPose(Sprite sprite, float artHeight, bool flip)
        {
            actor.sprite = sprite;
            actor.flipX = flip;
            actor.transform.localScale = Vector3.one * (height / artHeight);
            actor.enabled = true;
        }

        void LateUpdate()
        {
            if (prompt == null || cameraView == null || !CanAdvance || (!CanCapture() && tiedRemaining <= 0))
            {
                if (prompt != null) prompt.gameObject.SetActive(false);
                return;
            }
            Vector3 screen = cameraView.WorldToScreenPoint(actor.transform.position + Vector3.up * height * 1.13f);
            Rect viewport = cameraView.pixelRect;
            bool visible = viewport.Contains(screen);
            prompt.gameObject.SetActive(visible);
            if (!visible) return;
            prompt.anchoredPosition = new Vector2(Mathf.Clamp(screen.x, viewport.xMin + 65, viewport.xMax - 65),
                Mathf.Clamp(screen.y, viewport.yMin + 18, viewport.yMax - 18));
            label.text = tiedRemaining > 0 ? "포박 " + Mathf.CeilToInt(tiedRemaining) + "초" : "F  잡기";
        }

        void OnDisable()
        {
            if (actor != null) actor.enabled = false;
            if (prompt != null) prompt.gameObject.SetActive(false);
            tiedRemaining = escapeGrace = 0;
            spawned = false;
        }

        void OnDestroy()
        {
            if (running != null) foreach (var sprite in running) Destroy(sprite);
            if (bound != null) Destroy(bound);
            if (material != null) Destroy(material);
            if (actor != null) Destroy(actor.gameObject);
            if (prompt != null) Destroy(prompt.parent.gameObject);
        }
    }
}
