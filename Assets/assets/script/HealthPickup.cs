using UnityEngine;

public class HealthPickup : MonoBehaviour
{
    public int healAmount = 2;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlayerScore playerScore = other.GetComponent<PlayerScore>();
        if (playerScore == null)
            return;

        playerScore.Heal(healAmount);
        Debug.Log("Collected health pickup");
        Destroy(gameObject);
    }
}
