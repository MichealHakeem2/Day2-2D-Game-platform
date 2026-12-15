using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerScore : MonoBehaviour
{
    public int score = 0;
    public int lives = 5;
    public int maxHealth = 5;
    public float invincibilityTime = 1f;

    public float knockbackForce = 8f;
    public float knockbackUp = 4.5f;
    public float knockbackLockTime = 0.22f;

    public PlayerMovement movement;
    public Rigidbody2D body;
    public SpriteRenderer spriteRenderer;
    public Transform spawnPoint;
    public float fallLimitY = -14f;

    public float LastDamageTime = -10f;
    public int DamageTakenCount;
    public int FallCount;

    bool isDead;
    float nextDamageTime;
    Vector3 startPosition;
    Coroutine flashRoutine;

    public bool IsDead
    {
        get { return isDead; }
    }

    public bool IsInvincible
    {
        get { return Time.time < nextDamageTime; }
    }

    public int CurrentHealth
    {
        get { return lives; }
    }

    void Awake()
    {
        if (movement == null)
            movement = GetComponent<PlayerMovement>();

        if (body == null)
            body = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        startPosition = transform.position;
        nextDamageTime = 0f;

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;
    }

    void Update()
    {
        if (isDead)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }

            return;
        }

        if (transform.position.y < fallLimitY)
            FallInPit();
    }

    public void TakeDamage()
    {
        TakeDamage(1, transform.position + Vector3.down, false);
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, transform.position + Vector3.down, false);
    }

    public void TakeDamage(int amount, Vector2 sourcePosition)
    {
        TakeDamage(amount, sourcePosition, true);
    }

    public void TakeDamage(int amount, Vector2 sourcePosition, bool applyKnockback)
    {
        if (isDead || amount <= 0 || Time.time < nextDamageTime)
            return;

        nextDamageTime = Time.time + invincibilityTime;
        LastDamageTime = Time.time;
        DamageTakenCount = DamageTakenCount + 1;
        lives = lives - amount;

        if (lives < 0)
            lives = 0;

        Debug.Log("Player health: " + lives + "/" + maxHealth);

        if (lives <= 0)
        {
            GameOver();
            return;
        }

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(HurtFlash());

        if (applyKnockback && movement != null)
        {
            float directionX = Mathf.Sign(transform.position.x - sourcePosition.x);

            if (Mathf.Abs(transform.position.x - sourcePosition.x) < 0.01f)
            {
                directionX = -1f;

                if (movement.Facing < 0)
                    directionX = 1f;
            }

            Vector2 velocity = new Vector2(directionX * knockbackForce, knockbackUp);
            movement.ApplyKnockback(velocity, knockbackLockTime);
        }
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0)
            return;

        lives = lives + amount;

        if (lives > maxHealth)
            lives = maxHealth;

        Debug.Log("Player healed. Health: " + lives + "/" + maxHealth);
    }

    public void FallInPit()
    {
        if (isDead)
            return;

        FallCount = FallCount + 1;

        if (movement != null)
            movement.SetLadder(false);

        if (body != null)
        {
            body.gravityScale = 1f;
            body.linearVelocity = Vector2.zero;
        }

        Vector3 target = startPosition;

        if (spawnPoint != null)
            target = spawnPoint.position;

        transform.position = target;

        if (body != null)
            body.position = target;

        Debug.Log("Player fell into a pit and respawned");
        TakeDamage(1, target + Vector3.down * 3f, true);
    }

    public void AddScore(int points)
    {
        score = score + points;
        Debug.Log("Score: " + score);
    }

    IEnumerator HurtFlash()
    {
        if (spriteRenderer == null)
        {
            flashRoutine = null;
            yield break;
        }

        spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);
        yield return new WaitForSeconds(0.12f);

        while (Time.time < nextDamageTime && !isDead)
        {
            spriteRenderer.color = new Color(1f, 1f, 1f, 0.4f);
            yield return new WaitForSeconds(0.07f);
            spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.07f);
        }

        spriteRenderer.color = Color.white;
        flashRoutine = null;
    }

    public void GameOver()
    {
        if (isDead)
            return;

        isDead = true;
        lives = 0;
        Debug.Log("Game Over");

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        if (movement != null)
            movement.enabled = false;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }
    }
}
