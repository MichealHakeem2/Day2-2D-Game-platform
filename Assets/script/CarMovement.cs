
using UnityEngine;

public class CarMovement : MonoBehaviour
{
    public float speed = 5f;
    public int direction = 1;

    public Transform leftWheel;
    public Transform rightWheel;
    public float wheelSpeed = 500f;

    void Update()
    {
        transform.Translate(Vector3.right * direction * speed * Time.deltaTime);

        leftWheel.Rotate(0, 0, -direction * wheelSpeed * Time.deltaTime);
        rightWheel.Rotate(0, 0, -direction * wheelSpeed * Time.deltaTime);
    }
}
