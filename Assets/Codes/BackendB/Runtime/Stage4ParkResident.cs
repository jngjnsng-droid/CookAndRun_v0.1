using CookAndRun.Progression;
using UnityEngine;

namespace CookAndRun.Delivery
{
    [RequireComponent(typeof(SpriteRenderer))]
    internal sealed class Stage4ParkResident : MonoBehaviour
    {
        [SerializeField] string recipientId;
        [SerializeField] Sprite[] idleFrames;
        [SerializeField] float idleFramesPerSecond = 6;

        SpriteRenderer body;
        Sprite handoffPose;
        float idleAge;

        internal string RecipientId => recipientId;
        internal Sprite IdleSprite => idleFrames.Length > 0
            ? idleFrames[(int)(idleAge * idleFramesPerSecond) % idleFrames.Length] : body.sprite;

        void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            idleAge = Mathf.Abs(transform.position.x) * .17f;
        }

        void Update()
        {
            if (GameplayLoadingBridge.IsTransitionActive || GameplayLoadingBridge.IsSystemMenuOpen) return;
            idleAge += Time.deltaTime;
            ApplyPose();
        }

        internal void SetHandoffPose(Sprite pose)
        {
            if (handoffPose == pose) return;
            handoffPose = pose;
            ApplyPose();
        }

        void ApplyPose()
        {
            body.sprite = handoffPose != null ? handoffPose : IdleSprite;
        }
    }
}
