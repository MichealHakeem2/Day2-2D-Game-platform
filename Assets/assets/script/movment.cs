using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 10f;
    public float acceleration = 30f;
    public float deceleration = 40f;
    public float health = 100f;

    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.45f, 0.12f);

    public float climbSpeed = 3.5f;

    public GameObject bulletPrefab;
    public float bulletSpeed = 15f;
    public float fireRate = 0.25f;

    public float minX = -17f;
    public float maxX = 48.2f;

    public Camera cam;
    public Vector2 cameraOffset = new Vector2(0f, 0.6f);
    public float cameraSmoothTime = 0.18f;
    public float cameraMinX = -17.2f;
    public float cameraMaxX = 48.6f;

    public Animator animator;

    public int ShootCount = 0;
    public int KnockbackCount = 0;
    public int LadderAttachCount = 0;
    public Vector2 LastKnockbackVelocity;
    public float LastClimbVelocity;

    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    Vector3 cameraVelocity;

    float horizontal;
    float verticalInput;
    float nextFireTime;
    float knockbackTimer;
    float ladderCooldown;
    bool isGrounded;
    bool onLadder;
    bool shootQueued;
    bool jumpQueued;
    int facing = 1;

    public bool IsOnLadder
    {
        get { return onLadder; }
    }

    public bool IsKnockedBack
    {
        get { return knockbackTimer > 0f; }
    }

    public int Facing
    {
        get { return facing; }
    }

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
        if (ladderCooldown > 0f)
            ladderCooldown = ladderCooldown - Time.deltaTime;

        ReadInput();

        if (!IsKnockedBack)
            HandleShooting();

        isGrounded = !onLadder && CheckGrounded();
        UpdateAnimator();
    }

    void FixedUpdate()
    {
        if (knockbackTimer > 0f)
        {
            knockbackTimer = knockbackTimer - Time.fixedDeltaTime;
            return;
        }

        if (onLadder)
        {
            jumpQueued = false;
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(horizontal * speed * 0.55f, verticalInput * climbSpeed);
            LastClimbVelocity = rb.linearVelocity.y;
            ClampToBounds();
            return;
        }

        if (rb.gravityScale != 1f)
            rb.gravityScale = 1f;

        bool grounded = CheckGrounded();
        isGrounded = grounded;

        float targetSpeed = horizontal * speed;
        float rate = deceleration;

        if (Mathf.Abs(targetSpeed) > 0.01f)
            rate = acceleration;

        if (grounded || Mathf.Abs(horizontal) > 0.01f)
        {
            float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
        }

        if (jumpQueued && grounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isGrounded = false;
        }

        jumpQueued = false;
        ClampToBounds();
    }

    void ClampToBounds()
    {
        Vector3 position = rb.position;

        if (position.x < minX)
            position.x = minX;

        if (position.x > maxX)
            position.x = maxX;

        rb.position = position;
    }

    void ReadInput()
    {
        horizontal = 0f;
        verticalInput = 0f;
        shootQueued = false;

        if (IsKnockedBack)
            return;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                horizontal = horizontal - 1f;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                horizontal = horizontal + 1f;

            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                verticalInput = verticalInput + 1f;

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                verticalInput = verticalInput - 1f;

            if (onLadder)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                    JumpOffLadder();
            }
            else
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                    jumpQueued = true;
            }

            if (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.jKey.wasPressedThisFrame)
                shootQueued = true;
        }

        if (Gamepad.current != null && !onLadder && Gamepad.current.buttonSouth.wasPressedThisFrame)
            jumpQueued = true;

        if (horizontal < 0f)
            SetFacing(-1);
        else if (horizontal > 0f)
            SetFacing(1);
    }

    void SetFacing(int direction)
    {
        facing = 1;

        if (direction < 0)
            facing = -1;

        if (spriteRenderer != null)
            spriteRenderer.flipX = facing < 0;
    }

    void JumpOffLadder()
    {
        onLadder = false;
        ladderCooldown = 0.5f;
        rb.gravityScale = 1f;
        rb.linearVelocity = new Vector2(horizontal * speed, jumpForce);
        jumpQueued = false;
    }

    public void SetLadder(bool value)
    {
        if (value && ladderCooldown > 0f)
            return;

        if (value == onLadder)
            return;

        onLadder = value;

        if (onLadder)
        {
            jumpQueued = false;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            LadderAttachCount = LadderAttachCount + 1;
        }
        else
        {
            rb.gravityScale = 1f;

            if (rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
    }

    public void ApplyKnockback(Vector2 velocity, float lockTime)
    {
        onLadder = false;
        rb.gravityScale = 1f;
        knockbackTimer = lockTime;

        if (knockbackTimer < 0.01f)
            knockbackTimer = 0.01f;

        KnockbackCount = KnockbackCount + 1;
        LastKnockbackVelocity = velocity;
        horizontal = 0f;
        verticalInput = 0f;
        jumpQueued = false;
        rb.linearVelocity = velocity;
    }

    void HandleShooting()
    {
        if (!shootQueued || Time.time < nextFireTime)
            return;

        nextFireTime = Time.time + fireRate;

        if (bulletPrefab == null)
            return;

        Vector3 spawnPosition = transform.position + new Vector3(facing * 0.5f, 0.05f, 0f);
        GameObject bullet = Instantiate(bulletPrefab, spawnPosition, Quaternion.identity);
        Rigidbody2D bulletRb = bullet.GetComponent<Rigidbody2D>();

        if (bulletRb != null)
            bulletRb.linearVelocity = new Vector2(facing * bulletSpeed, 0f);

        PlayerBullet playerBullet = bullet.GetComponent<PlayerBullet>();

        if (playerBullet != null)
            playerBullet.SetDirection(new Vector2(facing, 0f));

        Collider2D bulletCollider = bullet.GetComponent<Collider2D>();
        Collider2D playerCollider = GetComponent<Collider2D>();

        if (bulletCollider != null && playerCollider != null)
            Physics2D.IgnoreCollision(bulletCollider, playerCollider);

        ShootCount = ShootCount + 1;
    }

    bool CheckGrounded()
    {
        Vector2 center = (Vector2)transform.position + new Vector2(0f, -0.5f);

        if (groundCheck != null)
            center = groundCheck.position;

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, groundCheckSize, 0f);

        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.isTrigger)
                continue;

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

        if (onLadder)
        {
            animator.SetFloat("Speed", 1f);
            animator.SetBool("IsGrounded", true);
            animator.SetFloat("VerticalSpeed", 0f);
            return;
        }

        animator.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
        animator.SetBool("IsGrounded", isGrounded);
        animator.SetFloat("VerticalSpeed", rb.linearVelocity.y);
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

        target = ClampCamera(target);
        cam.transform.position = Vector3.SmoothDamp(cam.transform.position, target, ref cameraVelocity, cameraSmoothTime);
    }

    void SnapCameraToPlayer()
    {
        if (cam == null)
            return;

        Vector3 target = new Vector3(
            transform.position.x + cameraOffset.x,
            transform.position.y + cameraOffset.y,
            cam.transform.position.z
        );

        cam.transform.position = ClampCamera(target);
    }

    Vector3 ClampCamera(Vector3 target)
    {
        if (cam == null)
            return target;

        float halfHeight = 5f;

        if (cam.orthographic)
            halfHeight = cam.orthographicSize;

        float halfWidth = halfHeight * Mathf.Max(1f, cam.aspect);

        if (cameraMaxX - cameraMinX <= halfWidth * 2f)
            target.x = (cameraMinX + cameraMaxX) * 0.5f;
        else
            target.x = Mathf.Clamp(target.x, cameraMinX + halfWidth, cameraMaxX - halfWidth);

        return target;
    }
}
