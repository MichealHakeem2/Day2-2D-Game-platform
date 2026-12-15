using UnityEngine;

public class PitZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerScore playerScore = other.GetComponentInParent<PlayerScore>();
        if (playerScore != null)
            playerScore.FallInPit();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        PlayerScore playerScore = other.GetComponentInParent<PlayerScore>();
        if (playerScore != null)
            playerScore.FallInPit();
    }
}
