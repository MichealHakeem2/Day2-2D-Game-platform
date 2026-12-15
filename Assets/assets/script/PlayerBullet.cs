using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    public float lifeTime = 2.5f;
    public int damage = 1;

    Rigidbody2D body;
    Vector2 direction = Vector2.right;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        if (body != null && body.linearVelocity.sqrMagnitude > 0.01f)
            direction = body.linearVelocity.normalized;
        Destroy(gameObject, lifeTime);
    }

    public void SetDirection(Vector2 newDirection)
    {
        direction = newDirection;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || other.isTrigger)
            return;

        if (other.CompareTag("Player"))
            return;

        if (other.GetComponentInParent<PlayerScore>() != null)
            return;

        enemy target = other.GetComponentInParent<enemy>();
        if (target != null)
        {
            Vector2 hitDirection = direction;
            if (body != null && body.linearVelocity.sqrMagnitude > 0.01f)
                hitDirection = body.linearVelocity.normalized;
            target.TakeDamage(damage, hitDirection);
        }

        Destroy(gameObject);
    }
}
