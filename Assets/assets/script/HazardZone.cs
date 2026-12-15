using UnityEngine;

public class HazardZone : MonoBehaviour
{
    public int damage = 1;
    public float interval = 1f;

    float nextDamageTime;

    void OnTriggerEnter2D(Collider2D other)
    {
        TryDamage(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (Time.time < nextDamageTime)
            return;
        TryDamage(other);
    }

    void TryDamage(Collider2D other)
    {
        PlayerScore playerScore = other.GetComponentInParent<PlayerScore>();
        if (playerScore == null || playerScore.IsDead)
            return;

        nextDamageTime = Time.time + interval;
        playerScore.TakeDamage(damage, transform.position, true);
    }
}
