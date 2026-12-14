
using UnityEngine;
using UnityEngine.InputSystem;

public class CoinSpawner : MonoBehaviour
{
    public GameObject coinPrefab;
    public Camera cam;

    void Update()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector3 mousePos = Mouse.current.position.ReadValue();
            mousePos.z = -cam.transform.position.z;

            Vector3 worldPos = cam.ScreenToWorldPoint(mousePos);
            worldPos.y -= 0.4f;
            worldPos.z = 0;

            Instantiate(coinPrefab, worldPos, Quaternion.identity);
        }
    }
}
