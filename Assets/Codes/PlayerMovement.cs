
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 4f;
    public float runSpeed = 5.6f;
    [Tooltip("주방과 모든 배달 씬은 달리기를 허용한다.")]
    public bool allowRunning = true;

    private float currentSpeed;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    private float moveX;
    private float lastMoveX;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        string scene = gameObject.scene.name;
        if (CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(scene) ||
            CookAndRun.Progression.GameplayLoadingBridge.IsDeliveryScene(scene))
        {
            var speeds = CookAndRun.Progression.GameplayLoadingBridge.GameplayMovementSpeeds(scene);
            walkSpeed = speeds.x;
            runSpeed = speeds.y;
            allowRunning = true;
        }
        currentSpeed = walkSpeed;
        if (!TryGetComponent<PlayerMotionFeedback>(out _)) gameObject.AddComponent<PlayerMotionFeedback>();
    }

    private void Update()
    {
        if (CookAndRun.Cooking.BurgerAssemblyOverlay.BlocksKitchenInput ||
            CookAndRun.Progression.GameplayLoadingBridge.IsLoading ||
            CookAndRun.Progression.GameplayLoadingBridge.IsSystemMenuOpen)
        {
            moveX = 0f;
            if (animator != null) { animator.SetBool("isWalking", false); animator.SetFloat("SpeedY", 0f); }
            return;
        }
        // 좌우 이동 입력
        moveX = Input.GetAxisRaw("Horizontal");

        bool isMoving = Mathf.Abs(moveX) > 0.01f;
        bool isRunning = allowRunning && isMoving &&
                         Input.GetKey(KeyCode.LeftShift);

        currentSpeed = isRunning ? runSpeed : walkSpeed;

        // 방향 전환
        if (moveX > 0f)
        {
            if (spriteRenderer != null)
                spriteRenderer.flipX = false;
        }
        else if (moveX < 0f)
        {
            if (spriteRenderer != null)
                spriteRenderer.flipX = true;
        }

        // 애니메이션
        if (animator != null)
        {
            animator.SetBool("isWalking", isMoving);

            animator.SetFloat(
                "SpeedY",
                !isMoving ? 0f : (isRunning ? 1f : 0.5f)
            );
        }

        if (isMoving)
            lastMoveX = moveX;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (CookAndRun.Cooking.BurgerAssemblyOverlay.BlocksKitchenInput ||
            CookAndRun.Progression.GameplayLoadingBridge.IsLoading ||
            CookAndRun.Progression.GameplayLoadingBridge.IsSystemMenuOpen)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(
            moveX * currentSpeed,
            rb.linearVelocity.y
        );
    }
}
