
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 5f;
    public float runSpeed = 10f;
    [Tooltip("학교 복도 씬은 걷기만 허용한다. 주방/다른 배달 씬은 기존 달리기를 유지한다.")]
    public bool allowRunning = true;

    /// <summary>이동/발소리 담당 읽기: 5번 배달 카메라 배율에 따른 월드 이동 보정값(무단위).
    /// 매 물리 프레임 읽으며 다른 씬은 1이다. 카메라가 없거나 원근 카메라이면 1로 유지한다.
    /// 주방의 5.1 기준 시야와 좁은 화면 보정을 사용하여 같은 화면 거리/초로 이동한다.</summary>
    public float MovementSpeedScale
    {
        get
        {
            if (gameObject.scene.name != "Stage5_Delivery") return 1f;
            var view = Camera.main;
            if (view == null || !view.orthographic) return 1f;
            float kitchenSize = 5.1f * Mathf.Max(1f, (16f / 9f) / Mathf.Max(.001f, view.aspect));
            return view.orthographicSize / kitchenSize;
        }
    }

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
        if (scene == "Stage5_Kitchen" || scene == "Stage5_Delivery")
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
            (CookAndRun.Progression.GameFlowController.Instance != null &&
            CookAndRun.Progression.GameFlowController.Instance.IsLoading) ||
            ((gameObject.scene.name == "Stage5_Kitchen" || gameObject.scene.name == "Stage5_Delivery") &&
             CookAndRun.Progression.GameplayLoadingBridge.IsSystemMenuOpen))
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
            (CookAndRun.Progression.GameFlowController.Instance != null &&
            CookAndRun.Progression.GameFlowController.Instance.IsLoading) ||
            ((gameObject.scene.name == "Stage5_Kitchen" || gameObject.scene.name == "Stage5_Delivery") &&
             CookAndRun.Progression.GameplayLoadingBridge.IsSystemMenuOpen))
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(
            moveX * currentSpeed * MovementSpeedScale,
            rb.linearVelocity.y
        );
    }
}
