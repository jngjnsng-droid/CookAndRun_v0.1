using UnityEngine;
using CookAndRun.Progression;

public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 5f;
    public float runSpeed = 10f;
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
        currentSpeed = walkSpeed;
    }

    private void Update()
    {
        var flow = GameFlowController.Instance;
        if (flow != null && !flow.CanAcceptActions)
        {
            moveX = 0f;
            if (animator != null)
            {
                animator.SetBool("isWalking", false);
                animator.SetFloat("SpeedY", 0f);
            }
            return;
        }

        moveX = Input.GetAxisRaw("Horizontal");
        bool isMoving = Mathf.Abs(moveX) > 0.01f;
        bool isRunning = isMoving && Input.GetKey(KeyCode.LeftShift);
        currentSpeed = isRunning ? runSpeed : walkSpeed;

        if (moveX > 0f)
        {
            if (spriteRenderer != null) spriteRenderer.flipX = false;
            if (lastMoveX < 0f && animator != null) animator.Play("Player_Walk", -1, 0f);
        }
        else if (moveX < 0f)
        {
            if (spriteRenderer != null) spriteRenderer.flipX = true;
            if (lastMoveX > 0f && animator != null) animator.Play("Player_Walk", -1, 0f);
        }

        if (animator != null)
        {
            animator.SetBool("isWalking", isMoving);
            animator.SetFloat("SpeedY", !isMoving ? 0f : (isRunning ? 1f : 0.5f));
        }
        if (isMoving) lastMoveX = moveX;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        var flow = GameFlowController.Instance;
        bool canMove = flow == null || flow.CanAcceptActions;
        rb.linearVelocity = new Vector2(canMove ? moveX * currentSpeed : 0f, rb.linearVelocity.y);
    }
}
