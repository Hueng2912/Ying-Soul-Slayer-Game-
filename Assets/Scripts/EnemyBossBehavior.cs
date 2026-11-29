using System.Collections;
using UnityEngine;

/// <summary>Extra wave-boss abilities; ordinary enemy behavior remains unchanged.</summary>
[RequireComponent(typeof(CharacterController))]
public class EnemyBossBehavior : MonoBehaviour
{
    public bool finalBoss;
    public EnemyWaveManager waveManager;
    public Transform player;

    [Header("Wave 5 summon")]
    public int summonCount = 2;
    public float summonDelay = 3f;

    [Header("Wave 10 dash")]
    public float dashTriggerDistance = 24f;
    public float dashCooldown = 5f;
    public float dashSpeed = 24f;
    public float dashDuration = 0.65f;
    [Tooltip("How quickly the final boss turns into its dash direction.")]
    public float dashTurnSpeed = 1080f;
    [Tooltip("Seconds used to ease the dash in and out.")]
    public float dashEaseTime = 0.12f;
    public int dashDamage = 250;

    private CharacterController controller;
    private EnemyWander wander;
    private EnemyModelAnimator modelAnimator;
    private CharacterController playerController;
    private PlayerHealth playerHealth;
    private bool isDashing;
    private bool hasSummoned;
    private float dashCooldownTimer = 2f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        wander = GetComponent<EnemyWander>();
        modelAnimator = GetComponent<EnemyModelAnimator>();
    }

    void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player != null)
        {
            playerHealth = player.GetComponentInParent<PlayerHealth>();
            playerController = player.GetComponent<CharacterController>();
        }

        if (!finalBoss)
            Invoke(nameof(SummonMinions), summonDelay);
    }

    void Update()
    {
        if (!finalBoss || player == null || playerHealth == null || playerHealth.CurrentHealth <= 0)
            return;

        dashCooldownTimer -= Time.deltaTime;
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (!isDashing && dashCooldownTimer <= 0f &&
            toPlayer.sqrMagnitude <= dashTriggerDistance * dashTriggerDistance)
        {
            StartCoroutine(DashThroughPlayer(toPlayer.normalized));
        }
    }

    void SummonMinions()
    {
        if (hasSummoned || waveManager == null || !gameObject.activeInHierarchy)
            return;

        hasSummoned = true;
        waveManager.SummonEnemies(summonCount);
    }

    IEnumerator DashThroughPlayer(Vector3 direction)
    {
        if (controller == null || !controller.enabled)
            yield break;

        isDashing = true;
        dashCooldownTimer = dashCooldown;
        if (modelAnimator != null)
            modelAnimator.PlayAttackAnimation();
        bool wanderWasEnabled = wander != null && wander.enabled;
        if (wander != null)
            wander.enabled = false;

        if (playerController != null && playerController.enabled)
            Physics.IgnoreCollision(controller, playerController, true);

        if (direction.sqrMagnitude < 0.001f)
            direction = transform.forward;
        direction.y = 0f;
        direction.Normalize();
        bool damagedPlayerThisDash = false;
        float elapsed = 0f;
        while (elapsed < dashDuration && controller != null && controller.enabled)
        {
            // Turn and accelerate smoothly so the dash reads clearly while still
            // covering enough ground to pass through the Player.
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, dashTurnSpeed * Time.deltaTime);
            float easeIn = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, dashEaseTime));
            float timeLeft = dashDuration - elapsed;
            float easeOut = Mathf.Clamp01(timeLeft / Mathf.Max(0.01f, dashEaseTime));
            float speedBlend = Mathf.SmoothStep(0f, 1f, Mathf.Min(easeIn, easeOut));
            Vector3 previousPosition = transform.position;
            controller.Move(transform.forward * (dashSpeed * speedBlend * Time.deltaTime));
            Vector3 currentPosition = transform.position;

            if (!damagedPlayerThisDash && player != null && playerHealth != null &&
                DistanceToSegmentXZ(player.position, previousPosition, currentPosition) <=
                controller.radius * transform.lossyScale.x +
                (playerController != null
                    ? playerController.radius * playerController.transform.lossyScale.x
                    : 0.5f))
            {
                playerHealth.TakeDamage(dashDamage, transform.position);
                damagedPlayerThisDash = true;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (controller != null && playerController != null)
            Physics.IgnoreCollision(controller, playerController, false);
        if (wander != null)
            wander.enabled = wanderWasEnabled;
        isDashing = false;
    }

    static float DistanceToSegmentXZ(Vector3 point, Vector3 start, Vector3 end)
    {
        point.y = 0f;
        start.y = 0f;
        end.y = 0f;
        Vector3 segment = end - start;
        float lengthSquared = segment.sqrMagnitude;
        float t = lengthSquared > 0.0001f
            ? Mathf.Clamp01(Vector3.Dot(point - start, segment) / lengthSquared)
            : 0f;
        return Vector3.Distance(point, start + segment * t);
    }

    void OnDisable()
    {
        if (isDashing && controller != null && playerController != null)
            Physics.IgnoreCollision(controller, playerController, false);
        if (wander != null)
            wander.enabled = true;
        isDashing = false;
    }
}
