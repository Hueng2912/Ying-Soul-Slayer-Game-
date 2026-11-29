using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public float attackRange = 1.8f;
    public float attackCooldown = 1.3f;
    public int damage = 100;
    public float turnSpeed = 8f;

    [Header("References")]
    public Transform target;

    private PlayerHealth playerHealth;
    private EnemyModelAnimator modelAnimator;
    private float cooldownTimer;

    void Start()
    {
        modelAnimator = GetComponent<EnemyModelAnimator>();
        FindPlayerIfNeeded();
    }

    void FindPlayerIfNeeded()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        if (target != null && playerHealth == null)
            playerHealth = target.GetComponentInParent<PlayerHealth>();
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (target == null || playerHealth == null)
            FindPlayerIfNeeded();

        if (target == null || playerHealth == null || playerHealth.CurrentHealth <= 0)
            return;

        Vector3 toPlayer = target.position - transform.position;
        Vector3 flatDirection = new Vector3(toPlayer.x, 0f, toPlayer.z);
        float horizontalDistance = flatDirection.magnitude;

        if (flatDirection.sqrMagnitude > 0.001f &&
            horizontalDistance <= attackRange + 0.5f)
        {
            Quaternion lookRotation = Quaternion.LookRotation(flatDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                lookRotation,
                turnSpeed * Time.deltaTime
            );
        }

        // Ignore the vertical gap between character pivots; the player pivot
        // may be at the feet while the enemy pivot is at its center.
        if (horizontalDistance <= attackRange && cooldownTimer <= 0f)
        {
            playerHealth.TakeDamage(damage, transform.position);
            if (modelAnimator != null)
                modelAnimator.PlayAttackAnimation();
            cooldownTimer = attackCooldown;
        }
    }
}
