
using UnityEngine;

public class CarSpawner : MonoBehaviour
{
    public GameObject carPrefab;
    public Transform spawnPoint;
    public float spawnInterval = 5f;
    public int direction = 1;

    private float timer;

    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= spawnInterval)
        {
            GameObject car = Instantiate(carPrefab, spawnPoint.position, Quaternion.identity);

            CarMovement movement = car.GetComponent<CarMovement>();

            movement.direction = direction;

            timer = 0f;
        }
    }
}
