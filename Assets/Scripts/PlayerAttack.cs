using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack")]
    public float range = 4f;
    public float sphereRadius = 0.3f;
    public float attackCooldown = 0.45f;
    public int damage = 100;
    public int strengthIncreasePerRoll = 50;
    public float knockbackForce = 8f;

    [Header("Level 3 Skill: Q Strong Attack")]
    public int strongAttackDamage = 350;
    public float strongAttackRange = 5.5f;
    public float strongAttackRadius = 0.55f;
    public float strongAttackCooldown = 2.5f;
    public float strongAttackKnockback = 14f;

    [Header("Ultimate: Rider Kick")]
    [Tooltip("Hold R for this long, then click Left Mouse to launch the Rider Kick.")]
    public float ultimateChargeTime = 2f;
    public float ultimateJumpHeight = 14f;
    public float ultimateDiveSpeed = 38f;
    public float ultimateImpactRadius = 6f;
    public int ultimateDamage = 1200;
    public float ultimateKnockback = 22f;
    public float ultimateCooldown = 12f;

    [Header("References")]
    public Camera attackCamera;

    private float cooldownTimer;
    private float strongCooldownTimer;
    private float ultimateCharge;
    private float ultimateCooldownTimer;
    private int playerLevel = 1;
    private int strengthBonus;
    private bool ultimateReady;
    private bool ultimateInProgress;
    private PlayerMovement playerMovement;

    public int NormalAttackDamage => CurrentNormalDamage();
    public bool UltimateReady => ultimateReady;
    public float UltimateChargeRatio => ultimateReady
        ? 1f
        : (ultimateChargeTime > 0f ? Mathf.Clamp01(ultimateCharge / ultimateChargeTime) : 0f);

    void Awake()
    {
        if (attackCamera == null)
            attackCamera = Camera.main;
        playerMovement = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;
        strongCooldownTimer -= Time.deltaTime;
        ultimateCooldownTimer = Mathf.Max(0f, ultimateCooldownTimer - Time.deltaTime);

        Keyboard keyboard = Keyboard.current;
        if (playerLevel >= 7 && !ultimateReady && !ultimateInProgress && ultimateCooldownTimer <= 0f &&
            keyboard != null && keyboard.rKey.isPressed)
        {
            ultimateCharge = Mathf.Min(ultimateChargeTime, ultimateCharge + Time.deltaTime);
            if (ultimateCharge >= ultimateChargeTime)
                ultimateReady = true;
        }
        else if (!ultimateReady && !ultimateInProgress &&
                 (keyboard == null || !keyboard.rKey.isPressed))
        {
            ultimateCharge = 0f;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (ultimateReady && !ultimateInProgress)
                StartCoroutine(PerformUltimate());
            else if (cooldownTimer <= 0f)
                Attack(range, sphereRadius, CurrentNormalDamage(), knockbackForce, attackCooldown, false);
        }

        if (playerLevel >= 3 && Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame && strongCooldownTimer <= 0f)
        {
            Attack(
                strongAttackRange,
                strongAttackRadius,
                strongAttackDamage + strengthBonus,
                strongAttackKnockback,
                strongAttackCooldown,
                true
            );
        }
    }

    IEnumerator PerformUltimate()
    {
        if (playerMovement == null)
            yield break;

        ultimateReady = false;
        ultimateInProgress = true;
        ultimateCharge = 0f;
        ultimateCooldownTimer = ultimateCooldown;
        playerMovement.LaunchUltimateJump(ultimateJumpHeight);

        float elapsed = 0f;
        while (!playerMovement.IsDescending && elapsed < 3f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        playerMovement.BeginUltimateDive(ultimateDiveSpeed);
        elapsed = 0f;
        while (!playerMovement.IsGrounded && elapsed < 4f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        DoUltimateImpact();
        ultimateInProgress = false;
    }

    void DoUltimateImpact()
    {
        Vector3 impactCenter = transform.position + Vector3.up * 0.8f;
        Collider[] hits = Physics.OverlapSphere(impactCenter, ultimateImpactRadius,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        HashSet<EnemyHealth> damagedEnemies = new HashSet<EnemyHealth>();

        foreach (Collider hit in hits)
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy != null && damagedEnemies.Add(enemy))
                enemy.TakeDamage(ultimateDamage + strengthBonus, impactCenter, ultimateKnockback);
        }
    }

    void OnGUI()
    {
        if (playerLevel < 7)
            return;
        if (ultimateInProgress)
            return;

        bool charging = ultimateCharge > 0f || ultimateReady;
        if (!charging && ultimateCooldownTimer <= 0f)
            return;

        const float width = 230f;
        const float height = 22f;
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height - 88f;

        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        float progress = ultimateReady ? 1f : Mathf.Clamp01(ultimateCharge / ultimateChargeTime);
        GUI.color = ultimateReady ? new Color(1f, 0.35f, 0.05f, 1f) : new Color(0.8f, 0.18f, 0.08f, 1f);
        GUI.DrawTexture(new Rect(x + 2f, y + 2f, (width - 4f) * progress, height - 4f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        string label = ultimateReady ? "RIDER KICK READY - CLICK LMB" :
            charging ? $"CHARGING ULTIMATE {progress * 100f:0}% - HOLD R" :
            $"ULTIMATE COOLDOWN {ultimateCooldownTimer:0.0}s";
        GUI.Label(new Rect(x, y - 22f, width, 20f), label,
            new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
    }

    int CurrentNormalDamage()
    {
        return damage + strengthBonus;
    }

    void Attack(float attackRange, float attackRadius, int attackDamage,
        float attackKnockback, float cooldown, bool strongAttack)
    {
        if (attackCamera == null)
            return;

        if (strongAttack)
            strongCooldownTimer = cooldown;
        else
            cooldownTimer = cooldown;

        Vector3 origin = attackCamera.transform.position;
        Vector3 direction = attackCamera.transform.forward;

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            attackRadius,
            direction,
            attackRange,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;

            // Ignore the player and any colliders attached to the player.
            if (hitTransform == transform || hitTransform.IsChildOf(transform))
                continue;

            EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
            {
                enemy.TakeDamage(attackDamage, origin, attackKnockback);
                break;
            }

            // A wall or other solid object blocks the attack.
            break;
        }
    }

    public void SetPlayerLevel(int level)
    {
        playerLevel = Mathf.Clamp(level, 1, 7);
    }

    public int AddRandomStrengthBonus()
    {
        int amount = Mathf.Max(1, strengthIncreasePerRoll);
        strengthBonus += amount;
        return amount;
    }
}
