
using UnityEngine;
using System.Collections.Generic;

public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 4f;
    public float runSpeed = 5.6f;
    [Tooltip("주방과 모든 배달 씬은 달리기를 허용한다.")]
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

    /// <summary>이동/발소리 담당 읽기: 배달 카메라 배율에 따른 월드 이동 보정값(무단위).
    /// 매 물리 프레임 읽으며 주방은 1이다. 카메라가 없거나 원근 카메라이면 1로 유지한다.
    /// 주방의 5.1 기준 시야와 좁은 화면 보정을 사용하여 같은 화면 거리/초로 이동한다.</summary>
    public float MovementSpeedScale
    {
        get
        {
            if (!CookAndRun.Progression.GameplayLoadingBridge.IsDeliveryScene(gameObject.scene.name)) return 1f;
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
    private CookAndRun.Delivery.CourierRunPresentation runPresentation;

    private float moveX;
    private float runCycle;
    private bool usesRunCycle;
    private static readonly int RunCycleParameter = Animator.StringToHash("RunCycle");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        if (animator != null)
            foreach (var parameter in animator.parameters)
                if (parameter.nameHash == RunCycleParameter) usesRunCycle = true;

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
        if (!TryGetComponent(out runPresentation))
            runPresentation=gameObject.AddComponent<CookAndRun.Delivery.CourierRunPresentation>();
        runPresentation.SetMovementSpeed(runSpeed);
    }

    private void Update()
    {
        if (IsMovementBlocked || (CookAndRun.Progression.GameplayLoadingBridge.IsTutorialMode && gameObject.scene.name == "Kitchen" &&
             CookAndRun.Progression.GameplayLoadingBridge.GuideStep == CookAndRun.Progression.TutorialGuideStep.ReadOrder) ||
            CookAndRun.Delivery.Stage1HUD.ReadingChefDialogue ||
            CookAndRun.Cooking.BurgerAssemblyOverlay.BlocksKitchenInput ||
            CookAndRun.Progression.GameplayLoadingBridge.IsLoading ||
            CookAndRun.Progression.GameplayLoadingBridge.IsSystemMenuOpen)
        {
            moveX = 0f;
            runCycle = 0f;
            if (animator != null) { animator.SetBool("isWalking", false); animator.SetFloat("SpeedY", 0f); }
            return;
        }
        // 좌우 이동 입력
        moveX = Input.GetAxisRaw("Horizontal");

        bool isMoving = Mathf.Abs(moveX) > 0.01f;
        bool isRunning = allowRunning && isMoving &&
                         Input.GetKey(KeyCode.LeftShift);

        currentSpeed = isRunning ? runSpeed : walkSpeed;
        runPresentation.SetMovementSpeed(currentSpeed);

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
            if (usesRunCycle)
            {
                // 결승처럼 달리기 6컷을 이동 5유닛에 한 번 재생한다.
                runCycle = isRunning ? Mathf.Repeat(runCycle + Mathf.Abs(moveX) * runSpeed * Time.deltaTime / 5f, 1f) : 0f;
                animator.SetFloat(RunCycleParameter, RunFrameTime(runCycle));
            }

            animator.SetFloat(
                "SpeedY",
                !isMoving ? 0f : (isRunning ? 1f : 0.5f)
            );
        }
    }

    /// <summary>검증/표시 담당 읽기: 달리기 진행도(0~1, 이동 5유닛에 1바퀴)를 Animator RunCycle 값(0~1, 컷 k는 k/6~(k+1)/6)으로 바꾼다.
    /// 5번 Stage5CostumeMotion과 같은 정순(0→5), 이동 5유닛당 한 바퀴를 사용한다.
    /// 기존 스테이지 의상은 유지하고 팔·다리의 진행 방향과 박자를 결승에 맞춘다. 이동·판정은 변경하지 않는다.</summary>
    public static float RunFrameTime(float runProgress) => Mathf.Repeat(runProgress, 1f);

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (IsMovementBlocked || CookAndRun.Delivery.Stage1HUD.ReadingChefDialogue ||
            CookAndRun.Cooking.BurgerAssemblyOverlay.BlocksKitchenInput ||
            CookAndRun.Progression.GameplayLoadingBridge.IsLoading ||
            CookAndRun.Progression.GameplayLoadingBridge.IsSystemMenuOpen)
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
