using UnityEngine;

public class LadderZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
        if (movement != null)
            movement.SetLadder(true);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
        if (movement != null)
            movement.SetLadder(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
        if (movement != null)
            movement.SetLadder(false);
    }
}
