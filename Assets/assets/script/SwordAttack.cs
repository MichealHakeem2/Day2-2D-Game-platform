using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class SwordAttack : MonoBehaviour
{
    public Transform pivot;
    public Transform sword;
    public Transform attackPoint;
    public SpriteRenderer swordRenderer;

    public int damage = 1;
    public float attackRange = 0.6f;
    public float swingTime = 0.16f;
    public float cooldown = 0.35f;
    public float swordDistance = 0.55f;
    public float swordScale = 3.2f;
    public float pointDistance = 0.75f;
    public float restAngle = 25f;
    public float startAngle = 65f;
    public float endAngle = -45f;

    public int SwingCount = 0;

    PlayerMovement movement;
    int facing = 1;
    float nextAttackTime;
    float swingTimer;
    bool isSwinging;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
    }

    void Start()
    {
        PlaceSword();
    }

    void Update()
    {
        if (movement != null && movement.Facing != facing)
        {
            facing = movement.Facing;
            isSwinging = false;
            PlaceSword();
        }

        if (swordRenderer != null)
        {
            if (movement != null && !movement.enabled)
                swordRenderer.enabled = false;
            else
                swordRenderer.enabled = true;
        }

        if (isSwinging)
        {
            swingTimer = swingTimer + Time.deltaTime;
            float progress = Mathf.Clamp01(swingTimer / swingTime);
            float angle = Mathf.Lerp(startAngle, endAngle, progress);

            if (pivot != null)
                pivot.localRotation = Quaternion.Euler(0f, 0f, angle * facing);

            if (progress >= 1f)
            {
                isSwinging = false;
                PlaceSword();
            }
        }

        if (Mouse.current == null)
            return;

        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (Time.time < nextAttackTime)
            return;

        if (movement != null && (!movement.enabled || movement.IsKnockedBack))
            return;

        Swing();
    }

    void PlaceSword()
    {
        if (pivot != null)
            pivot.localRotation = Quaternion.Euler(0f, 0f, restAngle * facing);

        if (sword != null)
        {
            sword.localPosition = new Vector3(facing * swordDistance, 0f, 0f);
            sword.localScale = new Vector3(facing * swordScale, swordScale, 1f);
        }

        if (attackPoint != null)
            attackPoint.localPosition = new Vector3(facing * pointDistance, 0f, 0f);
    }

    void Swing()
    {
        nextAttackTime = Time.time + cooldown;
        swingTimer = 0f;
        isSwinging = true;
        SwingCount = SwingCount + 1;
        HitEnemies();
    }

    void HitEnemies()
    {
        if (attackPoint == null)
            return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange);
        List<enemy> hitEnemies = new List<enemy>();

        foreach (Collider2D hit in hits)
        {
            enemy target = hit.GetComponentInParent<enemy>();

            if (target == null || hitEnemies.Contains(target))
                continue;

            hitEnemies.Add(target);
            Vector2 direction = target.transform.position - transform.position;
            target.TakeDamage(damage, direction);
        }
    }
}
