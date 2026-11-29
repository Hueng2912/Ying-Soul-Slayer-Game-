using UnityEngine;

public class PlayerProgression : MonoBehaviour
{
    public int maxLevel = 7;

    public int CurrentLevel { get; private set; } = 1;
    public string LatestUnlock { get; private set; } = "";

    private PlayerAttack playerAttack;
    private PlayerHealth playerHealth;
    private float unlockMessageTimer;
    private bool showSkillPanel;

    void Awake()
    {
        CurrentLevel = 1;
        playerAttack = GetComponent<PlayerAttack>();
        playerHealth = GetComponent<PlayerHealth>();

        if (playerAttack != null)
            playerAttack.SetPlayerLevel(CurrentLevel);
    }

    void Update()
    {
        if (unlockMessageTimer > 0f)
            unlockMessageTimer -= Time.deltaTime;
    }

    public bool LevelUp()
    {
        if (CurrentLevel >= maxLevel)
            return false;

        CurrentLevel++;
        string unlockMessage;

        switch (CurrentLevel)
        {
            case 2:
                unlockMessage = "Level 2 reached!";
                break;
            case 3:
                unlockMessage = "New skill unlocked: Q Strong Attack!";
                break;
            case 4:
                unlockMessage = "Level 4 reached!";
                break;
            case 5:
                unlockMessage = "New skill unlocked: Left Shift Dash!";
                break;
            case 6:
                unlockMessage = "New skill unlocked: E Heal (restores 25% HP)!";
                break;
            case 7:
                unlockMessage = "Ultimate unlocked: Rider Kick! Hold R, then click Left Mouse.";
                break;
            default:
                unlockMessage = "Level up!";
                break;
        }

        if (CurrentLevel == 6)
        {
            LatestUnlock = unlockMessage;
        }
        else if (Random.Range(0, 2) == 0)
        {
            const int healthIncrease = 50;
            if (playerHealth != null)
                playerHealth.IncreaseMaxHealth(healthIncrease, true);
            LatestUnlock = $"{unlockMessage} Random bonus: +{healthIncrease} Max HP.";
        }
        else
        {
            int strengthIncrease = playerAttack != null
                ? playerAttack.AddRandomStrengthBonus()
                : 0;
            LatestUnlock = strengthIncrease > 0
                ? $"{unlockMessage} Random bonus: +{strengthIncrease} attack damage."
                : unlockMessage;
        }

        unlockMessageTimer = 4f;

        if (playerAttack != null)
            playerAttack.SetPlayerLevel(CurrentLevel);

        return true;
    }

    void OnGUI()
    {
        Color oldColor = GUI.color;
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Tab)
        {
            showSkillPanel = !showSkillPanel;
            Event.current.Use();
        }

        const float levelWidth = 180f;
        float levelX = Screen.width - levelWidth - 20f;
        GUI.color = Color.white;
        GUI.Label(
            new Rect(levelX, 20f, levelWidth, 28f),
            $"LEVEL {CurrentLevel} / {maxLevel}",
            MakeLabelStyle(20, FontStyle.Bold, TextAnchor.MiddleRight)
        );

        DrawSkillPanel();

        if (unlockMessageTimer > 0f)
            DrawLevelUpBanner();

        GUI.color = oldColor;
    }

    void DrawSkillPanel()
    {
        const float buttonWidth = 92f;
        const float buttonHeight = 34f;
        float buttonX = Screen.width - buttonWidth - 18f;
        float buttonY = Screen.height - buttonHeight - 20f;

        GUI.color = new Color(0.09f, 0.12f, 0.17f, 0.94f);
        if (GUI.Button(new Rect(buttonX, buttonY, buttonWidth, buttonHeight),
                showSkillPanel ? "SKILLS  ×" : "SKILLS  Tab",
                MakeLabelStyle(12, FontStyle.Bold, TextAnchor.MiddleCenter)))
            showSkillPanel = !showSkillPanel;

        if (!showSkillPanel)
            return;

        const float panelWidth = 230f;
        const float panelHeight = 198f;
        float x = Screen.width - panelWidth - 18f;
        float y = buttonY - panelHeight - 8f;

        GUI.color = new Color(0.025f, 0.035f, 0.055f, 0.88f);
        GUI.DrawTexture(
            new Rect(x, y, panelWidth, panelHeight),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;
        GUI.Label(
            new Rect(x + 9f, y + 3f, panelWidth - 18f, 17f),
            "SKILLS",
            MakeLabelStyle(14, FontStyle.Bold, TextAnchor.MiddleLeft)
        );

        DrawSkillPrompt(
            x + 8f,
            y + 22f,
            "LMB",
            "NORMAL ATTACK",
            $"{(playerAttack != null ? playerAttack.NormalAttackDamage : 100)} DAMAGE",
            true
        );

        DrawSkillPrompt(
            x + 8f,
            y + 56f,
            "Q",
            "STRONG ATTACK",
            CurrentLevel >= 3 ? "UNLOCKED" : "UNLOCKS AT LEVEL 3",
            CurrentLevel >= 3
        );

        DrawSkillPrompt(
            x + 8f,
            y + 90f,
            "L SHIFT",
            "DASH",
            CurrentLevel >= 5 ? "UNLOCKED" : "UNLOCKS AT LEVEL 5",
            CurrentLevel >= 5
        );

        DrawSkillPrompt(
            x + 8f,
            y + 124f,
            "R + LMB",
            "RIDER KICK",
            CurrentLevel < 7
                ? "UNLOCKS AT LEVEL 7"
                : playerAttack != null && playerAttack.UltimateReady
                    ? "READY - CLICK TO USE"
                    : "HOLD R TO CHARGE",
            CurrentLevel >= 7
        );

        DrawSkillPrompt(
            x + 8f,
            y + 158f,
            "E",
            "HEAL 25% HP",
            CurrentLevel < 6
                ? "UNLOCKS AT LEVEL 6"
                : playerHealth == null
                    ? "PLAYER HEALTH MISSING"
                    : playerHealth.HealSkillCooldownRemaining > 0f
                        ? $"COOLDOWN {playerHealth.HealSkillCooldownRemaining:0.0}s"
                        : playerHealth.CurrentHealth >= playerHealth.maxHealth
                            ? "USE WHEN DAMAGED"
                            : "READY TO USE",
            CurrentLevel >= 6
        );
    }

    void DrawSkillPrompt(float x, float y, string key, string skill,
        string status, bool unlocked)
    {
        const float width = 214f;
        const float height = 32f;

        GUI.color = unlocked
            ? new Color(0.12f, 0.15f, 0.19f, 1f)
            : new Color(0.08f, 0.09f, 0.11f, 1f);
        GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);

        GUI.color = unlocked
            ? new Color(0.9f, 0.68f, 0.18f, 1f)
            : new Color(0.35f, 0.37f, 0.4f, 1f);
        GUI.DrawTexture(new Rect(x + 4f, y + 4f, 48f, height - 8f), Texture2D.whiteTexture);
        GUI.color = unlocked ? Color.black : new Color(0.85f, 0.85f, 0.85f, 1f);
        GUI.Label(
            new Rect(x + 4f, y + 4f, 48f, height - 8f),
            key,
            MakeLabelStyle(11, FontStyle.Bold, TextAnchor.MiddleCenter)
        );

        GUI.color = unlocked ? Color.white : new Color(0.62f, 0.64f, 0.67f, 1f);
        GUI.Label(
            new Rect(x + 58f, y + 1f, width - 62f, 15f),
            skill,
            MakeLabelStyle(10, FontStyle.Bold, TextAnchor.MiddleLeft)
        );
        GUI.Label(
            new Rect(x + 58f, y + 15f, width - 62f, 14f),
            status,
            MakeLabelStyle(8, FontStyle.Normal, TextAnchor.MiddleLeft)
        );
    }

    void DrawLevelUpBanner()
    {
        const float width = 540f;
        const float height = 82f;
        float x = (Screen.width - width) * 0.5f;
        float y = 110f;
        float pulse = 0.85f + Mathf.Sin(Time.unscaledTime * 7f) * 0.15f;

        GUI.color = new Color(0.03f, 0.025f, 0.01f, 0.9f);
        GUI.DrawTexture(
            new Rect(x, y, width, height),
            Texture2D.whiteTexture
        );

        GUI.color = new Color(1f, 0.78f, 0.2f, pulse);
        GUI.Label(
            new Rect(x + 12f, y + 4f, width - 24f, 34f),
            "LEVEL UP!",
            MakeLabelStyle(26, FontStyle.Bold, TextAnchor.MiddleCenter)
        );

        GUI.color = Color.white;
        GUI.Label(
            new Rect(x + 12f, y + 40f, width - 24f, 30f),
            $"LEVEL {CurrentLevel}  —  {LatestUnlock}",
            MakeLabelStyle(15, FontStyle.Normal, TextAnchor.MiddleCenter)
        );
    }

    GUIStyle MakeLabelStyle(int fontSize, FontStyle fontStyle, TextAnchor alignment)
    {
        return new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = fontStyle,
            alignment = alignment,
            wordWrap = false
        };
    }
}
