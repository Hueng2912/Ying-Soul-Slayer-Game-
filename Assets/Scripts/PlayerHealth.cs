using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 1000;
    public float hitFlashDuration = 0.25f;
    [Range(0f, 1f)] public float screenFlashAlpha = 0.25f;
    public float knockbackForce = 6f;
    public float hitInvulnerability = 0.5f;
    [Header("Level 6 E Heal")]
    [Range(1, 100)] public int healSkillPercent = 25;
    public float healSkillCooldown = 20f;

    public int CurrentHealth { get; private set; }

    private float invulnerabilityTimer;
    private float screenFlashTimer;
    private float healSkillCooldownTimer;
    private DamageFlash damageFlash;
    private PlayerMovement playerMovement;
    private PlayerProgression playerProgression;
    private bool isDead;
    private GUIStyle overlayTitleStyle;
    private GUIStyle overlayButtonStyle;

    public float HealSkillCooldownRemaining => Mathf.Max(0f, healSkillCooldownTimer);
    public bool HealSkillUnlocked => playerProgression != null && playerProgression.CurrentLevel >= 6;

    void Awake()
    {
        Time.timeScale = 1f;
        CurrentHealth = maxHealth;
        damageFlash = GetComponent<DamageFlash>();
        playerMovement = GetComponent<PlayerMovement>();
        playerProgression = GetComponent<PlayerProgression>();
    }

    void Update()
    {
        if (isDead) return;
        if (invulnerabilityTimer > 0f)
            invulnerabilityTimer -= Time.deltaTime;

        if (screenFlashTimer > 0f)
            screenFlashTimer -= Time.deltaTime;

        if (healSkillCooldownTimer > 0f)
            healSkillCooldownTimer = Mathf.Max(0f, healSkillCooldownTimer - Time.deltaTime);

        if (HealSkillUnlocked && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            UseHealSkill();
    }

    void OnGUI()
    {
        if (isDead)
        {
            DrawDeathScreen();
            return;
        }
        DrawHealthBar();

        if (screenFlashTimer <= 0f || hitFlashDuration <= 0f)
            return;

        float fade = Mathf.Clamp01(screenFlashTimer / hitFlashDuration);
        GUI.color = new Color(1f, 0f, 0f, screenFlashAlpha * fade);
        GUI.DrawTexture(
            new Rect(0f, 0f, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );
        GUI.color = Color.white;
    }

    void DrawHealthBar()
    {
        const float width = 240f;
        const float height = 22f;
        Rect barRect = new Rect(20f, 20f, width, height);

        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.DrawTexture(barRect, Texture2D.whiteTexture);

        float healthRatio = maxHealth > 0
            ? (float)CurrentHealth / maxHealth
            : 0f;

        GUI.color = new Color(0.15f, 0.85f, 0.25f, 1f);
        GUI.DrawTexture(
            new Rect(barRect.x + 2f, barRect.y + 2f,
                (width - 4f) * healthRatio, height - 4f),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;
        GUI.Label(
            new Rect(barRect.x, barRect.y + height + 2f, width, 20f),
            $"PLAYER  {CurrentHealth} / {maxHealth}"
        );
    }

    public void TakeDamage(int amount, Vector3 sourcePosition)
    {
        if (CurrentHealth <= 0 || invulnerabilityTimer > 0f)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        invulnerabilityTimer = hitInvulnerability;
        screenFlashTimer = hitFlashDuration;

        if (damageFlash != null)
            damageFlash.Flash(Color.red, hitFlashDuration);

        if (playerMovement != null)
            playerMovement.ApplyKnockback(sourcePosition, knockbackForce);

        if (CurrentHealth == 0)
        {
            isDead = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void DrawDeathScreen()
    {
        GUI.color = new Color(0.02f, 0.015f, 0.025f, 0.88f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        if (overlayTitleStyle == null)
            overlayTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        if (overlayButtonStyle == null)
            overlayButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
        GUI.color = new Color(1f, 0.22f, 0.24f, 1f);
        GUI.Label(new Rect(0, Screen.height * 0.30f, Screen.width, 64), "YOU DIED", overlayTitleStyle);
        GUI.color = Color.white;
        float buttonWidth = 220f;
        float x = (Screen.width - buttonWidth) * 0.5f;
        float y = Screen.height * 0.52f;
        if (GUI.Button(new Rect(x, y, buttonWidth, 48), "RETRY", overlayButtonStyle))
            LoadScene("Gameplay");
        if (GUI.Button(new Rect(x, y + 62f, buttonWidth, 48), "HOME", overlayButtonStyle))
            LoadScene("HomePage");
    }

    static void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(sceneName);
    }

    public void IncreaseMaxHealth(int amount, bool restoreAddedHealth = true)
    {
        if (amount <= 0)
            return;

        maxHealth += amount;

        if (restoreAddedHealth)
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }

    public bool UseHealSkill()
    {
        if (!HealSkillUnlocked || CurrentHealth <= 0 || CurrentHealth >= maxHealth ||
            healSkillCooldownTimer > 0f)
            return false;

        if (HealPercent(healSkillPercent) <= 0)
            return false;
        healSkillCooldownTimer = healSkillCooldown;

        return true;
    }

    public int HealPercent(int percent)
    {
        if (percent <= 0 || CurrentHealth <= 0 || CurrentHealth >= maxHealth)
            return 0;

        int previousHealth = CurrentHealth;
        int healAmount = Mathf.Max(1, Mathf.CeilToInt(maxHealth * (percent / 100f)));
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + healAmount);

        if (damageFlash != null)
            damageFlash.Flash(new Color(0.2f, 1f, 0.35f, 1f), 0.3f);

        return CurrentHealth - previousHealth;
    }
}
