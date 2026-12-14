using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Side-scrolling player: A/D or arrow keys to move, Space (or gamepad south)
/// to jump. Ground detection uses a small box under the feet so the player can
/// never jump twice in mid-air. Includes coyote time and a jump input buffer.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 5f;
    public float jumpForce = 10f;
    public float acceleration = 30f;
    public float deceleration = 40f;
    public float health = 100f;

    [Header("Ground detection")]
    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.45f, 0.12f);

    [Header("Jump feel")]
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.1f;

    [Header("Camera")]
    public Camera cam;
    public Vector2 cameraOffset = new Vector2(0f, 0.6f);
    [Min(0f)] public float cameraSmoothTime = 0.18f;

    [Header("Animation")]
    public Animator animator;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");

    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    Vector3 cameraVelocity;

    float horizontal;
    float coyoteCounter;
    float jumpBufferCounter;
    bool isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (animator == null)
            animator = GetComponent<Animator>();
    }

    void Start()
    {
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (cam == null)
            cam = Camera.main;

        SnapCameraToPlayer();
    }

    void Update()
    {
        ReadInput();
        isGrounded = CheckGrounded();
        UpdateAnimator();
    }

    void FixedUpdate()
    {
        // Horizontal movement: accelerate toward the target speed, and decelerate
        // when there is no input. Air control uses the same values.
        float targetSpeed = horizontal * speed;
        float rate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;

        rb.linearVelocity = new Vector2(
            Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime),
            rb.linearVelocity.y
        );

        bool grounded = CheckGrounded();
        isGrounded = grounded;

        if (grounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.fixedDeltaTime;

        if (jumpBufferCounter > 0f)
            jumpBufferCounter -= Time.fixedDeltaTime;

        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            isGrounded = false;
        }
    }

    void ReadInput()
    {
        horizontal = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                horizontal -= 1f;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                horizontal += 1f;

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
                jumpBufferCounter = jumpBufferTime;
        }

        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
            jumpBufferCounter = jumpBufferTime;

        if (horizontal < 0f)
            spriteRenderer.flipX = true;
        else if (horizontal > 0f)
            spriteRenderer.flipX = false;
    }

    bool CheckGrounded()
    {
        Vector2 center = groundCheck != null
            ? (Vector2)groundCheck.position
            : (Vector2)transform.position + new Vector2(0f, -0.5f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, groundCheckSize, 0f);

        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.isTrigger)
                continue;

            // Ignore the player's own colliders.
            if (hit.transform == transform || hit.attachedRigidbody == rb)
                continue;

            return true;
        }

        return false;
    }

    void UpdateAnimator()
    {
        if (animator == null)
            return;

        animator.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
        animator.SetBool(GroundedHash, isGrounded);
        animator.SetFloat(VerticalSpeedHash, rb.linearVelocity.y);
    }

    void LateUpdate()
    {
        if (cam == null)
            return;

        Vector3 target = new Vector3(
            transform.position.x + cameraOffset.x,
            transform.position.y + cameraOffset.y,
            cam.transform.position.z
        );

        cam.transform.position = Vector3.SmoothDamp(
            cam.transform.position,
            target,
            ref cameraVelocity,
            cameraSmoothTime
        );
    }

    void SnapCameraToPlayer()
    {
        if (cam == null)
            return;

        cam.transform.position = new Vector3(
            transform.position.x + cameraOffset.x,
            transform.position.y + cameraOffset.y,
            cam.transform.position.z
        );
    }
}
