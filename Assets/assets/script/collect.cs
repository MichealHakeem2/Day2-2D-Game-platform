using UnityEngine;

public class collect : MonoBehaviour
{
    public int points = 1;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlayerScore playerScore = other.GetComponent<PlayerScore>();
        if (playerScore == null)
            return;

        playerScore.AddScore(points);
        Debug.Log("Collected item");
        Destroy(gameObject);
    }
}
