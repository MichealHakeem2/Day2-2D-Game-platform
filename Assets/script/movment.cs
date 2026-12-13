
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 5f;
    public float acceleration = 30f;
    public float health = 100f;

    private Rigidbody2D rb;
    private float horizontal;
    private bool jumpPressed;
    private bool isGrounded;
    GameObject GameObject;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        GameObject = new GameObject("Player");
        GameObject.AddComponent<Rigidbody2D>();
        GameObject.AddComponent<CircleCollider2D>();
        GameObject.transform.position = new Vector2(0f, 0f);

    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        horizontal = 0f;

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
            horizontal = -1f;

        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
            horizontal = 1f;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            jumpPressed = true;
    }

    void FixedUpdate()
    {
        Debug.Log(jumpForce);

        // Accelerate towards the target speed instead of forcing it every frame.
        // When there is no input the velocity is left alone so the floor material
        // decides how quickly the player slows down (ice slides, mud grips).
        if (horizontal != 0f)
        {
            rb.linearVelocity = new Vector2(
                Mathf.MoveTowards(
                    rb.linearVelocity.x,
                    horizontal * speed,
                    acceleration * Time.fixedDeltaTime
                ),
                rb.linearVelocity.y
            );
        }

        if (jumpPressed && isGrounded)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );

            isGrounded = false;
        }

        jumpPressed = false;
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isGrounded = true;
                return;
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        isGrounded = false;
    }
}
