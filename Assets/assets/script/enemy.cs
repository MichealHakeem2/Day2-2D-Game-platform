using System.Collections;
using UnityEngine;

public class enemy : MonoBehaviour
{
    public float speed = 2f;
    public Transform pointA;
    public Transform pointB;
    public Transform currentTarget;
    public float chaseRange = 4.5f;
    public float chaseSpeed = 2.6f;

    public int maxHealth = 3;
    public float knockbackForce = 7f;
    public float knockbackTime = 0.22f;
    public float hurtFlashTime = 0.15f;

    public int contactDamage = 1;

    public int CurrentHealth;
    public int KnockbackCount;
    public Vector2 LastKnockbackVelocity;

    Rigidbody2D body;
    SpriteRenderer spriteRenderer;
    Collider2D bodyCollider;
    PlayerScore targetScore;
    Transform targetPlayer;
    bool isDead;
    float knockbackTimer;
    Vector2 knockbackVelocity;
    Coroutine flashRoutine;

    public bool IsDead
    {
        get { return isDead; }
    }

    public bool IsKnockedBack
    {
        get { return knockbackTimer > 0f; }
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        bodyCollider = GetComponent<Collider2D>();
    }

    void Start()
    {
        if (body != null)
            body.freezeRotation = true;

        CurrentHealth = maxHealth;
        isDead = false;

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        if (pointA != null)
            currentTarget = pointA;
        else
            currentTarget = pointB;
    }

    void Update()
    {
        if (targetPlayer != null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            targetPlayer = player.transform;
            targetScore = player.GetComponent<PlayerScore>();
        }
    }

    void FixedUpdate()
    {
        if (isDead || body == null)
            return;

        if (knockbackTimer > 0f)
        {
            knockbackTimer = knockbackTimer - Time.fixedDeltaTime;
            body.linearVelocity = new Vector2(knockbackVelocity.x, body.linearVelocity.y);

            if (knockbackTimer <= 0f)
                knockbackVelocity = Vector2.zero;

            return;
        }

        float horizontalVelocity = 0f;
        bool chasing = false;

        if (targetPlayer != null && (targetScore == null || !targetScore.IsDead))
        {
            Vector2 delta = (Vector2)targetPlayer.position - (Vector2)transform.position;
            float distance = delta.magnitude;

            if (distance <= chaseRange && Mathf.Abs(delta.x) > 0.15f)
            {
                if (delta.x < 0f)
                    horizontalVelocity = -chaseSpeed;
                else
                    horizontalVelocity = chaseSpeed;

                chasing = true;
            }
        }

        if (!chasing)
        {
            if (currentTarget == null)
            {
                if (pointA != null)
                    currentTarget = pointA;
                else
                    currentTarget = pointB;

                if (currentTarget == null)
                {
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    return;
                }
            }

            float deltaX = currentTarget.position.x - transform.position.x;

            if (Mathf.Abs(deltaX) < 0.08f)
            {
                if (currentTarget == pointA)
                    currentTarget = pointB;
                else
                    currentTarget = pointA;

                if (currentTarget == null)
                {
                    if (pointA != null)
                        currentTarget = pointA;
                    else
                        currentTarget = pointB;
                }
            }
            else
            {
                if (deltaX < 0f)
                    horizontalVelocity = -speed;
                else
                    horizontalVelocity = speed;
            }
        }

        body.linearVelocity = new Vector2(horizontalVelocity, body.linearVelocity.y);

        if (spriteRenderer != null && Mathf.Abs(horizontalVelocity) > 0.01f)
            spriteRenderer.flipX = horizontalVelocity < 0f;
    }

    public void TakeDamage(int amount)
    {
        Vector2 direction = Vector2.right;

        if (targetPlayer != null)
            direction = (Vector2)transform.position - (Vector2)targetPlayer.position;

        TakeDamage(amount, direction);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (isDead || amount <= 0)
            return;

        CurrentHealth = CurrentHealth - amount;

        if (CurrentHealth < 0)
            CurrentHealth = 0;

        Debug.Log("Enemy health: " + CurrentHealth + "/" + maxHealth);

        if (CurrentHealth <= 0)
        {
            Die();
            return;
        }

        if (hitDirection.sqrMagnitude < 0.0001f)
            hitDirection = Vector2.right;

        knockbackVelocity = new Vector2(hitDirection.normalized.x * knockbackForce, 0f);

        if (Mathf.Abs(knockbackVelocity.x) < 0.01f)
            knockbackVelocity.x = knockbackForce;

        LastKnockbackVelocity = knockbackVelocity;
        knockbackTimer = knockbackTime;
        KnockbackCount = KnockbackCount + 1;

        if (body != null)
            body.linearVelocity = new Vector2(knockbackVelocity.x, 3f);

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(HurtFlash());
    }

    IEnumerator HurtFlash()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);

        yield return new WaitForSeconds(hurtFlashTime);

        if (spriteRenderer != null && !isDead)
            spriteRenderer.color = Color.white;

        flashRoutine = null;
    }

    void Die()
    {
        if (isDead)
            return;

        isDead = true;
        CurrentHealth = 0;
        Debug.Log("Enemy defeated");

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (bodyCollider != null)
            bodyCollider.enabled = false;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        Destroy(gameObject);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandlePlayerCollision(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        HandlePlayerCollision(collision);
    }

    void HandlePlayerCollision(Collision2D collision)
    {
        if (isDead || collision.collider == null || !collision.collider.CompareTag("Player"))
            return;

        PlayerScore playerScore = collision.gameObject.GetComponent<PlayerScore>();

        if (playerScore == null)
            return;

        Rigidbody2D playerBody = collision.gameObject.GetComponent<Rigidbody2D>();
        bool jumpedOnEnemy = false;

        if (playerBody != null && playerBody.linearVelocity.y < -0.5f && collision.transform.position.y > transform.position.y + 0.3f)
            jumpedOnEnemy = true;

        if (jumpedOnEnemy)
        {
            playerScore.AddScore(10);
            playerBody.linearVelocity = new Vector2(playerBody.linearVelocity.x, 8f);
            TakeDamage(CurrentHealth, Vector2.up);
        }
        else
        {
            playerScore.TakeDamage(contactDamage, transform.position);
        }
    }
}
