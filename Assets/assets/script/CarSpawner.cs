
using UnityEngine;

public class CarSpawner : MonoBehaviour
{
    public GameObject[] carPrefabs;

    public Transform leftSpawnPoint;
    public Transform rightSpawnPoint;

    public float leftSpawnInterval = 5f;
    public float rightSpawnInterval = 5f;

    float leftTimer;
    float rightTimer;

    void Update()
    {
        leftTimer += Time.deltaTime;
        rightTimer += Time.deltaTime;

        if (leftTimer >= leftSpawnInterval)
        {
            SpawnCar(leftSpawnPoint, 1);
            leftTimer = 0f;
        }

        if (rightTimer >= rightSpawnInterval)
        {
            SpawnCar(rightSpawnPoint, -1);
            rightTimer = 0f;
        }
    }

    void SpawnCar(Transform spawnPoint, int direction)
    {
        if (carPrefabs.Length == 0)
            return;

        int randomCar = Random.Range(0, carPrefabs.Length);

        GameObject car = Instantiate(
            carPrefabs[randomCar],
            spawnPoint.position,
            Quaternion.identity
        );

        CarMovement movement = car.GetComponent<CarMovement>();

        if (movement != null)
        {
            movement.SetDirection(direction);
        }
    }
}
