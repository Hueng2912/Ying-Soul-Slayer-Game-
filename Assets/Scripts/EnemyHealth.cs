using UnityEngine;
using System;
using System.Collections.Generic;

[RequireComponent(typeof(CapsuleCollider))]
public class EnemyHealth : MonoBehaviour
{
    private static readonly HashSet<EnemyHealth> activeEnemies = new HashSet<EnemyHealth>();

    public static EnemyHealth[] GetActiveEnemies()
    {
        activeEnemies.RemoveWhere(enemy => enemy == null || !enemy.gameObject.activeInHierarchy);
        EnemyHealth[] result = new EnemyHealth[activeEnemies.Count];
        activeEnemies.CopyTo(result);
        return result;
    }

    public int maxHealth = 500;
    public bool isBoss;
    public string bossTitle = "BOSS";
    public float hitFlashDuration = 1f;
    public float gravity = -25f;
    public float knockbackGroundCheckDistance = 20f;

    public int CurrentHealth { get; private set; }
    public event Action<EnemyHealth> Died;

    private CharacterController controller;
    private DamageFlash damageFlash;
    private Vector3 knockbackVelocity;
    private float verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        damageFlash = GetComponent<DamageFlash>();
        CurrentHealth = maxHealth;
    }

    void OnEnable()
    {
        activeEnemies.Add(this);
    }

    void OnDisable()
    {
        activeEnemies.Remove(this);
    }

    void Update()
    {
        if (controller == null || !controller.enabled)
            return;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 planarKnockback = new Vector3(
            knockbackVelocity.x,
            0f,
            knockbackVelocity.z
        );

        if (planarKnockback.sqrMagnitude > 0.001f &&
            !HasGroundInKnockbackDirection(planarKnockback.normalized))
        {
            knockbackVelocity = Vector3.zero;
        }

        controller.Move(
            (knockbackVelocity + Vector3.up * verticalVelocity) * Time.deltaTime
        );

        knockbackVelocity = Vector3.MoveTowards(
            knockbackVelocity,
            Vector3.zero,
            12f * Time.deltaTime
        );
    }

    void OnGUI()
    {
        if (CurrentHealth <= 0)
            return;

        Camera viewCamera = Camera.main;
        if (viewCamera == null)
            return;

        Vector3 worldPosition = transform.position + Vector3.up * (isBoss ? 3.2f : 2.2f);
        Vector3 screenPosition = viewCamera.WorldToScreenPoint(worldPosition);

        if (screenPosition.z <= 0f)
            return;

        float width = isBoss ? 190f : 90f;
        const float height = 10f;
        float x = screenPosition.x - width * 0.5f;
        float y = Screen.height - screenPosition.y;
        Rect barRect = new Rect(x, y, width, height);

        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.DrawTexture(barRect, Texture2D.whiteTexture);

        float healthRatio = maxHealth > 0
            ? (float)CurrentHealth / maxHealth
            : 0f;

        GUI.color = new Color(0.9f, 0.12f, 0.12f, 1f);
        GUI.DrawTexture(
            new Rect(x + 1f, y + 1f, (width - 2f) * healthRatio, height - 2f),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;
        if (isBoss)
        {
            GUIStyle bossStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 16
            };
            bossStyle.normal.textColor = new Color(1f, 0.48f, 0.12f, 1f);
            GUI.Label(new Rect(x - 20f, y - 24f, width + 40f, 22f), bossTitle, bossStyle);
        }
        GUI.Label(
            new Rect(x - 10f, y - 20f, width + 20f, 20f),
            $"{CurrentHealth} / {maxHealth}"
        );
    }

    public void TakeDamage(int amount, Vector3 sourcePosition, float knockbackForce)
    {
        if (CurrentHealth <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);

        if (damageFlash != null)
            damageFlash.Flash(Color.red, hitFlashDuration);

        Vector3 direction = transform.position - sourcePosition;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            direction = -transform.forward;

        knockbackVelocity = direction.normalized * knockbackForce;

        if (CurrentHealth == 0)
        {
            Died?.Invoke(this);
            gameObject.SetActive(false);
        }
    }

    public void SetMaxHealth(int value)
    {
        maxHealth = Mathf.Max(1, value);
        CurrentHealth = maxHealth;
    }

    bool HasGroundInKnockbackDirection(Vector3 direction)
    {
        Bounds bounds = controller.bounds;
        Vector3 origin = new Vector3(
            transform.position.x,
            bounds.max.y + 0.1f,
            transform.position.z
        ) + direction * (controller.radius + 0.4f);

        return Physics.Raycast(
            origin,
            Vector3.down,
            knockbackGroundCheckDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );
    }
}
