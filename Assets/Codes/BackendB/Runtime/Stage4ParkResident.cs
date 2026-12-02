using System.Collections.Generic;
using UnityEngine;

namespace CookAndRun.Delivery
{
    [RequireComponent(typeof(SpriteRenderer))]
    internal sealed class Stage4ParkResident : MonoBehaviour
    {
        [SerializeField] string recipientId;
        [SerializeField] Sprite[] idleFrames;

        SpriteRenderer body;
        Sprite handoffPose;
        readonly Dictionary<Sprite, Sprite> normalizedPoses = new Dictionary<Sprite, Sprite>();
        static readonly List<Stage4ParkResident> residents = new List<Stage4ParkResident>();
        readonly HashSet<Stage4ParkResident> passingContacts = new HashSet<Stage4ParkResident>();
        Stage1DeliveryController delivery;
        SpriteRenderer map;
        System.Random wander;
        Vector3 home, restingScale;
        float destinationX, pauseRemaining, stepDistance, breathAge, currentSpeed;
        float walkSpeed = 3;
        const float WalkSpeedRatio = .5f;
        const float WalkAcceleration = 5f;
        const float EncounterSeconds = 2f;
        static readonly int[] WalkingCycle = { 1, 0, 1, 2 };
        float encounterRemaining;
        int departureDirection;
        bool speedConfigured;
        bool walking, facesLeft, reserved;

        internal string RecipientId => recipientId;
        // 프론트 표시: 기준 포즈의 색·명암을 고정한다. 서로 다르게 그려진 프레임을 순환해 색감이 깜빡이지 않게 한다.
        internal Sprite IdleSprite => idleFrames != null && idleFrames.Length > 0
            ? idleFrames[0] : body.sprite;
        internal Sprite Pose(int index) => idleFrames != null && index >= 0 && index < idleFrames.Length ? idleFrames[index] : IdleSprite;
        // 입은 닫은 채 가끔 눈만 깜빡인다. 색 보정이나 말하는 표정의 반복은 하지 않는다.
        internal Sprite ConversationSprite(float age)
        {
            float cycle = age % 4.7f;
            return Pose(cycle > 4.48f ? 2 : 0);
        }

        void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            home = transform.position;
            restingScale = transform.localScale;
            wander = new System.Random(GetInstanceID());
            pauseRemaining = Range(.5f, 1.8f);
            ApplyPose();
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)wander.NextDouble());

        void OnEnable() { if (!residents.Contains(this)) residents.Add(this); }
        void OnDisable() {
            residents.Remove(this);
            foreach (var resident in residents) if (resident != null) resident.passingContacts.Remove(this);
            passingContacts.Clear();
        }

        bool TryWalkBounds(out float left, out float right)
        {
            if (map == null && Camera.main != null) map = Camera.main.GetComponent<Stage1CameraFollow>()?.map;
            left = right = transform.position.x;
            if (map == null) return false;
            float margin = IdleSprite.bounds.extents.x * restingScale.x + .15f;
            left = map.bounds.min.x + margin;
            right = map.bounds.max.x - margin;
            return right > left;
        }

        float EncounterHalfWidth => IdleSprite.bounds.extents.x * restingScale.x * .75f;

        void DetectEncounter()
        {
            foreach (var other in residents) {
                if (other == null || other == this || other.gameObject.scene != gameObject.scene) continue;
                float separation = Mathf.Abs(transform.position.x - other.transform.position.x);
                float overlap = EncounterHalfWidth + other.EncounterHalfWidth;
                if (separation > overlap + .2f) {
                    passingContacts.Remove(other);
                    other.passingContacts.Remove(this);
                    continue;
                }
                if (passingContacts.Contains(other) || separation > overlap ||
                    Mathf.Abs(transform.position.y - other.transform.position.y) > .3f ||
                    other.reserved || other.handoffPose != null || other.encounterRemaining > 0) continue;
                bool onLeft = transform.position.x < other.transform.position.x ||
                    Mathf.Approximately(transform.position.x, other.transform.position.x) && GetInstanceID() < other.GetInstanceID();
                passingContacts.Add(other);
                other.passingContacts.Add(this);
                BeginEncounter(onLeft ? -1 : 1);
                other.BeginEncounter(onLeft ? 1 : -1);
                break;
            }
        }

        void BeginEncounter(int direction)
        {
            StopWalking();
            departureDirection = direction;
            encounterRemaining = EncounterSeconds;
        }

        void DepartEncounter()
        {
            if (!TryWalkBounds(out float left, out float right)) return;
            destinationX = Mathf.Clamp(transform.position.x + departureDirection * Range(4f, 8f), left, right);
            facesLeft = departureDirection < 0;
            walking = true;
            pauseRemaining = 0;
            stepDistance = currentSpeed = 0;
        }

        // 표시 전용: 사칭 배달원의 손 접점이 정해진 동안에는 주민 위치를 유지한다.
        internal void ReserveHandoff(bool value) {
            if (reserved == value) return;
            reserved = value;
            if (value) StopWalking();
        }

        void StopWalking()
        {
            walking = false;
            currentSpeed = 0;
            pauseRemaining = Range(1.2f, 2.8f);
            body.sprite = handoffPose != null ? NormalizePose(handoffPose) : IdleSprite;
        }

        void Update()
        {
            if (delivery == null) delivery = FindFirstObjectByType<Stage1DeliveryController>();
            if (delivery == null || delivery.Player == null || Time.deltaTime <= 0) return;
            if (!speedConfigured && delivery.playerMovement != null) {
                var field = delivery.playerMovement.GetType().GetField("walkSpeed");
                if (field != null) walkSpeed = Mathf.Max(.1f, (float)field.GetValue(delivery.playerMovement) * WalkSpeedRatio);
                speedConfigured = true;
            }
            var playerBody = delivery.Player.GetComponent<SpriteRenderer>();
            if (playerBody != null) {
                body.sortingLayerID = playerBody.sortingLayerID;
                body.sortingOrder = playerBody.sortingOrder - 1;
            }
            bool talking = delivery.firstPerson != null && delivery.firstPerson.IsOpen;
            breathAge += Time.deltaTime;
            if (talking || reserved || handoffPose != null) {
                if (walking) StopWalking();
                body.flipX = false;
                if (talking && handoffPose == null) body.flipX = delivery.Player.position.x < transform.position.x;
                transform.localScale = restingScale;
                if (handoffPose == null) {
                    body.sprite = ConversationSprite(breathAge);
                    float breath = Mathf.Sin(breathAge * 2.1f);
                    transform.localScale = Vector3.Scale(restingScale, new Vector3(1 - breath * .002f, 1 + breath * .004f, 1));
                }
                return;
            }
            if (encounterRemaining <= 0) DetectEncounter();
            if (encounterRemaining > 0) {
                encounterRemaining = Mathf.Max(0, encounterRemaining - Time.deltaTime);
                body.sprite = ConversationSprite(breathAge);
                body.flipX = departureDirection < 0;
                transform.localScale = restingScale;
                if (encounterRemaining > 0) return;
                DepartEncounter();
            }
            if (!walking) {
                // 같은 원화를 미세하게 호흡시켜 대기 중 색/명암이 바뀌지 않는다. 발은 움직이지 않는다.
                float breath = Mathf.Sin(breathAge * 2.1f);
                body.sprite = ConversationSprite(breathAge);
                transform.localScale = Vector3.Scale(restingScale, new Vector3(1 - breath * .002f, 1 + breath * .004f, 1));
                pauseRemaining -= Time.deltaTime;
                if (pauseRemaining > 0 || idleFrames.Length < 20) return;
                if (!TryWalkBounds(out float left, out float right)) return;
                destinationX = Range(left, right);
                // 맵 전역을 걷되 겹친 주민과는 잠시 쉬었다가 서로 반대 방향으로 헤어진다.
                if (Mathf.Abs(destinationX - transform.position.x) < Mathf.Min(4, (right - left) * .3f))
                    destinationX = transform.position.x > (left + right) * .5f
                        ? Range(left, Mathf.Lerp(left, right, .35f)) : Range(Mathf.Lerp(left, right, .65f), right);
                facesLeft = destinationX < transform.position.x;
                walking = true;
                stepDistance = 0;
                currentSpeed = 0;
            }
            transform.localScale = restingScale;
            float remaining = Mathf.Abs(destinationX - transform.position.x);
            float desiredSpeed = Mathf.Min(walkSpeed, Mathf.Sqrt(2 * WalkAcceleration * remaining));
            currentSpeed = Mathf.MoveTowards(currentSpeed, desiredSpeed, WalkAcceleration * Time.deltaTime);
            float x = Mathf.MoveTowards(transform.position.x, destinationX, currentSpeed * Time.deltaTime);
            stepDistance += Mathf.Abs(x - transform.position.x);
            transform.position = new Vector3(x, home.y, home.z);
            body.flipX = false;
            // 이동 거리와 발걸음을 맞추고 중복된 큰 보폭 원화를 빼 촐싹거리는 전환을 줄인다.
            body.sprite = NormalizePose(Pose((facesLeft ? 10 : 5) + WalkingCycle[(int)(stepDistance / .36f) % WalkingCycle.Length]));
            if (Mathf.Abs(x - destinationX) < .001f) {
                StopWalking();
                body.flipX = facesLeft;
            }
        }

        internal void SetHandoffPose(Sprite pose)
        {
            if (handoffPose == pose) return;
            handoffPose = pose;
            ApplyPose();
        }

        void ApplyPose()
        {
            body.sprite = handoffPose != null ? NormalizePose(handoffPose) : IdleSprite;
        }

        Sprite NormalizePose(Sprite pose)
        {
            if (IdleSprite == null || IdleSprite.bounds.size.y <= 0) return pose;
            if (normalizedPoses.TryGetValue(pose, out var cached)) return cached;
            // 전달 포즈로 바뀌어도 주인공에 맞춘 대기 포즈의 키·발 피벗을 유지한다. 진행/봉투 상태는 변경하지 않는다.
            var sprite = Sprite.Create(pose.texture, pose.rect, pose.pivot / pose.rect.size,
                pose.rect.height / IdleSprite.bounds.size.y, 0, SpriteMeshType.FullRect);
            sprite.name = pose.name;
            normalizedPoses.Add(pose, sprite);
            return sprite;
        }

        void OnDestroy()
        {
            foreach (var sprite in normalizedPoses.Values) if (sprite != null) Destroy(sprite);
            normalizedPoses.Clear();
        }
    }
}
