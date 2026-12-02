
using UnityEngine;
using System.Collections.Generic;

public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 5f;
    public float runSpeed = 10f;
    [Tooltip("학교 복도 씬은 걷기만 허용한다. 주방/다른 배달 씬은 기존 달리기를 유지한다.")]
    public bool allowRunning = true;
    readonly HashSet<Object> movementBlockers = new HashSet<Object>();
    /// <summary>연출/검증 담당 읽기: 이동을 막는 연출이 하나라도 남으면 true다. 파괴된 소유자는 자동 해제한다.</summary>
    public bool IsMovementBlocked
    {
        get { movementBlockers.RemoveWhere(owner => owner == null); return movementBlockers.Count > 0; }
    }
    /// <summary>연출 담당은 시작 시 자신의 owner와 true, 종료/OnDisable 시 같은 owner와 false를 전달한다.
    /// true는 좌우 속도·이동 입력·걷기 자세를 즉시 정지한다. false는 이 소유자의 제한만 해제하며 다른 연출 제한은 유지한다.
    /// 인자는 소유 객체와 차단 여부(단위 없음), 반환값은 없다. null 소유자는 무시하며 세션 시간/진행은 변경하지 않는다.</summary>
    public void SetMovementBlocked(Object owner, bool blocked)
    {
        if (owner == null) return;
        if (blocked)
        {
            movementBlockers.Add(owner);
            moveX = 0;
            if (rb != null) rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            if (animator != null) { animator.SetBool("isWalking", false); animator.SetFloat("SpeedY", 0); }
        }
        else movementBlockers.Remove(owner);
    }

    /// <summary>이동/발소리 담당 읽기: 5번 배달 카메라 배율에 따른 월드 이동 보정값(무단위).
    /// 매 물리 프레임 읽으며 다른 씬은 1이다. 카메라가 없거나 원근 카메라이면 1로 유지한다.
    /// 주방의 5.1 기준 시야와 좁은 화면 보정을 사용하여 같은 화면 거리/초로 이동한다.</summary>
    public float MovementSpeedScale
    {
        get
        {
            if (!CookAndRun.Progression.GameplayLoadingBridge.IsStage5DeliveryScene(gameObject.scene.name)) return 1f;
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
        if (scene == "Stage5_Kitchen" || CookAndRun.Progression.GameplayLoadingBridge.IsStage5DeliveryScene(scene))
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
        if (IsMovementBlocked || CookAndRun.Cooking.BurgerAssemblyOverlay.BlocksKitchenInput ||
            (CookAndRun.Progression.GameFlowController.Instance != null &&
            CookAndRun.Progression.GameFlowController.Instance.IsLoading) ||
            ((gameObject.scene.name == "Stage5_Kitchen" || CookAndRun.Progression.GameplayLoadingBridge.IsStage5DeliveryScene(gameObject.scene.name)) &&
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

        if (IsMovementBlocked || CookAndRun.Cooking.BurgerAssemblyOverlay.BlocksKitchenInput ||
            (CookAndRun.Progression.GameFlowController.Instance != null &&
            CookAndRun.Progression.GameFlowController.Instance.IsLoading) ||
            ((gameObject.scene.name == "Stage5_Kitchen" || CookAndRun.Progression.GameplayLoadingBridge.IsStage5DeliveryScene(gameObject.scene.name)) &&
             CookAndRun.Progression.GameplayLoadingBridge.IsSystemMenuOpen))
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(
            moveX * (CookAndRun.Progression.GameplayLoadingBridge.IsStage5DeliveryScene(gameObject.scene.name) &&
                CookAndRun.Progression.GameplayLoadingBridge.BusinessFlow?.Session.StudioRace?.IsCrawling == true
                ? walkSpeed * .30f : currentSpeed) * MovementSpeedScale,
            rb.linearVelocity.y
        );
    }
}
