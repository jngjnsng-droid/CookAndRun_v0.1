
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

    private float moveX;
    private float runCycle;
    private bool usesRunCycle;
    private float bodyHeight;
    private static readonly int RunCycleParameter = Animator.StringToHash("RunCycle");
    /// <summary>달리기 6컷 한 바퀴 동안 이동하는 거리(캐릭터 키 배수). 본편 주방과 2번 학교 배달의 실측 보폭(약 2.2배)에 맞춘다.
    /// 씬마다 카메라 배율과 캐릭터 배율이 달라도 같은 보폭으로 보이도록 실제 월드 이동 속도와 표시 키로 재생 속도를 계산한다.</summary>
    public const float RunStrideBodyHeights = 2.2f;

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
                runCycle = isRunning ? Mathf.Repeat(runCycle + RunCyclesPerSecond(Mathf.Abs(moveX)) * Time.deltaTime, 1f) : 0f;
                animator.SetFloat(RunCycleParameter, runCycle);
            }

            animator.SetFloat(
                "SpeedY",
                !isMoving ? 0f : (isRunning ? 1f : 0.5f)
            );
        }
    }

    /// <summary>검증 담당 읽기: 입력 세기(0~1)로 달릴 때의 초당 달리기 컷 반복 수. 실제 월드 이동 속도를 캐릭터 키 × 보폭 배수로 나눈다.
    /// 표시 키를 읽을 수 없으면 0을 반환하며 이동 속도·판정은 변경하지 않는다.</summary>
    public float RunCyclesPerSecond(float input)
    {
        float height = DisplayedBodyHeight();
        if (height <= 0f) return 0f;
        return input * runSpeed * MovementSpeedScale / (RunStrideBodyHeights * height);
    }

    // 배달 씬은 자식 표시 Renderer의 균일 배율이 실제 화면 키다. 첫 정지 자세로 한 번 읽어 달리기 컷 크기 변화에 흔들리지 않게 한다.
    private float DisplayedBodyHeight()
    {
        if (bodyHeight > 0f) return bodyHeight;
        var presentation = GetComponent<CookAndRun.Delivery.DeliveryCharacterPresentation>();
        float height = 0f;
        if (presentation != null && presentation.display != null && presentation.display.enabled && presentation.display.sprite != null)
            height = presentation.display.bounds.size.y;
        // 표시 Renderer가 꺼진 연출(결승 의상 등)도 원본 Sprite 크기와 월드 배율로 같은 보폭을 계산한다.
        if (height <= 0.01f && spriteRenderer != null && spriteRenderer.sprite != null)
            height = spriteRenderer.sprite.bounds.size.y * Mathf.Abs(transform.lossyScale.y);
        if (height > 0.01f) bodyHeight = height;
        return bodyHeight;
    }

    private void Start() { DisplayedBodyHeight(); }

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
            moveX * currentSpeed * MovementSpeedScale,
            rb.linearVelocity.y
        );
    }
}
