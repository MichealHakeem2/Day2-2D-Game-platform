using UnityEngine;

public class CarMovement : MonoBehaviour
{
    public float speed = 5f;
    public int direction = 1;

    SpriteRenderer sprite;

    void Awake()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        Collider2D[] myColliders = GetComponentsInChildren<Collider2D>();

        CarMovement[] cars = FindObjectsByType<CarMovement>(FindObjectsSortMode.None);

        foreach (CarMovement car in cars)
        {
            if (car == this)
                continue;

            Collider2D[] otherColliders = car.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D a in myColliders)
            {
                foreach (Collider2D b in otherColliders)
                {
                    Physics2D.IgnoreCollision(a, b);
                }
            }
        }
    }

    public void SetDirection(int newDirection)
    {
        direction = newDirection;

        if (sprite != null)
        {
            sprite.flipX = direction == -1;
        }
    }

    void Update()
    {
        transform.Translate(Vector3.right * direction * speed * Time.deltaTime);
    }
}