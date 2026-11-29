using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class EnemyWaveManager : MonoBehaviour
{
    [Header("References")]
    public EnemyHealth enemyTemplate;
    public Transform player;
    public PlayerProgression playerProgression;

    [Header("Ten Wave Setup")]
    public int totalWaves = 10;
    public int enemiesInFirstWave = 2;
    public int extraEnemiesPerWave = 1;
    public float spawnInterval = 0.5f;
    public int countdownSeconds = 3;

    [Header("Spawn Area")]
    public float minSpawnDistance = 4f;
    public float maxSpawnDistance = 7f;
    [Min(1)] public int spawnAttempts = 60;

    [Header("Bosses")]
    public int bossWave = 5;
    public int finalBossWave = 10;
    public int bossHealth = 2500;
    public int finalBossHealth = 6500;
    public int bossDamage = 180;
    public int finalBossDamage = 300;
    public float bossScale = 3f;
    public float finalBossScale = 3f;
    public float bossMoveSpeed = 2.2f;
    public float finalBossMoveSpeed = 2.8f;

    public int CurrentWave { get; private set; }
    public int EnemiesAlive { get; private set; }
    public string StatusMessage { get; private set; } = "Preparing the first wave...";
    public int CountdownNumber { get; private set; }
    public bool IsCountingDown { get; private set; }

    private PlayerHealth playerHealth;
    private bool runStarted;
    private bool victory;
    private bool paused;
    private int summonedEnemyIndex = 100;
    private GUIStyle pauseTitleStyle;
    private GUIStyle pauseButtonStyle;

    void Awake()
    {
        Time.timeScale = 1f;
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
            if (playerProgression == null)
                playerProgression = player.GetComponent<PlayerProgression>();
        }

        if (enemyTemplate != null)
            enemyTemplate.gameObject.SetActive(false);
    }

    void Start()
    {
        if (enemyTemplate == null)
        {
            StatusMessage = "Assign the Enemy template in the Inspector.";
            Debug.LogError(StatusMessage, this);
            return;
        }

        if (player == null || playerProgression == null)
        {
            StatusMessage = "Assign the Player and PlayerProgression references.";
            Debug.LogError(StatusMessage, this);
            return;
        }

        if (!runStarted)
        {
            runStarted = true;
            StartCoroutine(RunWaves());
        }
    }

    void Update()
    {
        if (victory || playerHealth == null || playerHealth.CurrentHealth <= 0 ||
            Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        SetPaused(!paused);
    }

    void SetPaused(bool shouldPause)
    {
        paused = shouldPause;
        Time.timeScale = paused ? 0f : 1f;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    IEnumerator RunWaves()
    {
        for (int wave = 1; wave <= totalWaves; wave++)
        {
            CurrentWave = wave;
            int enemiesToSpawn = enemiesInFirstWave +
                                 (wave - 1) * extraEnemiesPerWave;

            IsCountingDown = true;
            for (int count = Mathf.Max(1, countdownSeconds); count > 0; count--)
            {
                CountdownNumber = count;
                StatusMessage = $"Wave {wave} begins in {count}...";
                yield return new WaitForSeconds(1f);

                if (playerHealth != null && playerHealth.CurrentHealth <= 0)
                {
                    IsCountingDown = false;
                    StatusMessage = "Player defeated. Wave stopped.";
                    yield break;
                }
            }

            IsCountingDown = false;
            CountdownNumber = 0;
            StatusMessage = $"Wave {wave}: defeat {enemiesToSpawn} enemy/enemies!";

            for (int i = 0; i < enemiesToSpawn; i++)
            {
                // Keep trying instead of silently counting a failed spawn as a
                // cleared wave. This also gives the Player time to settle onto ground.
                while (!SpawnEnemy(wave, i + 1))
                {
                    StatusMessage = "Finding safe ground near the Player...";
                    if (playerHealth != null && playerHealth.CurrentHealth <= 0)
                        yield break;
                    yield return new WaitForSeconds(0.75f);
                }
                if (spawnInterval > 0f)
                    yield return new WaitForSeconds(spawnInterval);
            }

            if (wave == bossWave || wave == finalBossWave)
            {
                StatusMessage = wave == finalBossWave
                    ? "FINAL BOSS APPROACHING!"
                    : "BOSS APPROACHING!";
                while (!SpawnEnemy(wave, 1, true))
                {
                    if (playerHealth != null && playerHealth.CurrentHealth <= 0)
                        yield break;
                    yield return new WaitForSeconds(0.75f);
                }
            }

            while (EnemiesAlive > 0)
            {
                if (playerHealth != null && playerHealth.CurrentHealth <= 0)
                {
                    StatusMessage = "Player defeated. Wave stopped.";
                    yield break;
                }

                yield return null;
            }

            if (wave < totalWaves)
            {
                int healedAmount = playerHealth != null ? playerHealth.HealPercent(25) : 0;
                bool leveledUp = playerProgression.LevelUp();
                StatusMessage = leveledUp
                    ? $"Wave {wave} cleared! Restored {healedAmount} HP. {playerProgression.LatestUnlock}"
                    : $"Wave {wave} cleared! Restored {healedAmount} HP. Get ready for wave {wave + 1}.";
            }
            else
            {
                int healedAmount = playerHealth != null ? playerHealth.HealPercent(25) : 0;
                StatusMessage = $"All ten waves cleared! Restored {healedAmount} HP. You beat the trial.";
                victory = true;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                yield break;
            }
        }
    }

    bool SpawnEnemy(int wave, int index, bool boss = false)
    {
        bool finalBoss = boss && wave == finalBossWave;
        float scale = boss ? (finalBoss ? finalBossScale : bossScale) : 1f;
        Vector3 spawnPosition = FindSpawnPosition(scale);
        if (float.IsNaN(spawnPosition.x))
        {
            return false;
        }

        EnemyHealth spawnedEnemy = Instantiate(
            enemyTemplate,
            spawnPosition,
            Quaternion.identity
        );

        spawnedEnemy.name = boss
            ? (finalBoss ? "FINAL BOSS - WAVE 10" : "BOSS - WAVE 5")
            : $"Enemy_Wave{wave}_{index}";
        if (boss)
        {
            spawnedEnemy.isBoss = true;
            spawnedEnemy.bossTitle = finalBoss ? "FINAL BOSS - WAVE 10" : "BOSS - WAVE 5";
            spawnedEnemy.SetMaxHealth(finalBoss ? finalBossHealth : bossHealth);
            spawnedEnemy.transform.localScale = enemyTemplate.transform.localScale * scale;

            EnemyAttack attack = spawnedEnemy.GetComponent<EnemyAttack>();
            if (attack != null)
                attack.damage = finalBoss ? finalBossDamage : bossDamage;

            EnemyWander wander = spawnedEnemy.GetComponent<EnemyWander>();
            if (wander != null)
                wander.moveSpeed = finalBoss ? finalBossMoveSpeed : bossMoveSpeed;

            EnemyBossBehavior bossBehavior = spawnedEnemy.gameObject.AddComponent<EnemyBossBehavior>();
            bossBehavior.finalBoss = finalBoss;
            bossBehavior.waveManager = this;
            bossBehavior.player = player;
            if (finalBoss)
                bossBehavior.dashDamage = finalBossDamage;
        }
        spawnedEnemy.Died += HandleEnemyDied;
        EnemiesAlive++;
        spawnedEnemy.gameObject.SetActive(true);
        Debug.Log($"Spawned {spawnedEnemy.name} at {spawnedEnemy.transform.position}.", spawnedEnemy);
        return true;
    }

    public void SummonEnemies(int count)
    {
        if (count > 0 && CurrentWave > 0 && CurrentWave <= totalWaves)
            StartCoroutine(SummonEnemiesRoutine(count));
    }

    IEnumerator SummonEnemiesRoutine(int count)
    {
        for (int i = 0; i < count; i++)
        {
            while (!SpawnEnemy(CurrentWave, summonedEnemyIndex++))
            {
                if (playerHealth != null && playerHealth.CurrentHealth <= 0)
                    yield break;
                yield return new WaitForSeconds(0.5f);
            }
            StatusMessage = $"Boss summoned minion {i + 1} / {count}!";
            yield return new WaitForSeconds(0.25f);
        }
    }

    Vector3 FindSpawnPosition(float enemyScale = 1f)
    {
        Vector3 center = player.position;
        float playerGroundY = FindPlayerGroundY();
        CharacterController controller = enemyTemplate.GetComponent<CharacterController>();
        float radius = (controller != null ? controller.radius : 0.45f) * enemyScale;
        float height = (controller != null ? controller.height : 2f) * enemyScale;

        for (int attempt = 0; attempt < spawnAttempts; attempt++)
        {
            Vector2 direction = Random.insideUnitCircle;
            if (direction.sqrMagnitude < 0.01f) continue;
            direction.Normalize();
            float distance = Random.Range(minSpawnDistance, maxSpawnDistance);
            Vector3 candidate = center + new Vector3(direction.x * distance, 0f, direction.y * distance);
            if (TryFindGround(candidate, playerGroundY, out RaycastHit ground) &&
                HasClearance(ground.point, ground.collider, radius, height))
                return ground.point;
        }

        // Search a tighter ring around the Player before reporting a failed spawn.
        for (int attempt = 0; attempt < 24; attempt++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            Vector3 candidate = center + new Vector3(direction.x * 3f, 0f, direction.y * 3f);
            if (TryFindGround(candidate, playerGroundY, out RaycastHit ground) &&
                HasClearance(ground.point, ground.collider, radius, height))
                return ground.point;
        }

        return new Vector3(float.NaN, float.NaN, float.NaN);
    }

    float FindPlayerGroundY()
    {
        Vector3 origin = player.position + Vector3.up * 2f;
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
        float bestY = player.position.y;
        float bestDistance = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (IsPlayerOrEnemy(hit.collider.transform) || hit.normal.y < 0.55f)
                continue;
            float distance = Mathf.Abs(hit.point.y - player.position.y);
            if (hit.point.y <= player.position.y + 0.25f && distance < bestDistance)
            {
                bestDistance = distance;
                bestY = hit.point.y;
            }
        }
        return bestY;
    }

    bool TryFindGround(Vector3 candidate, float referenceY, out RaycastHit bestHit)
    {
        bestHit = default;
        RaycastHit[] hits = Physics.RaycastAll(candidate + Vector3.up * 30f, Vector3.down,
            60f, ~0, QueryTriggerInteraction.Ignore);
        float bestDelta = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (IsPlayerOrEnemy(hit.collider.transform) || hit.normal.y < 0.55f)
                continue;

            float delta = hit.point.y - referenceY;
            // Only choose street-height surfaces near the Player; this rejects roofs.
            if (delta > 0.35f || delta < -2.5f)
                continue;
            float absDelta = Mathf.Abs(delta);
            if (absDelta < bestDelta)
            {
                bestDelta = absDelta;
                bestHit = hit;
            }
        }
        return bestDelta < float.MaxValue;
    }

    bool HasClearance(Vector3 feet, Collider groundCollider, float radius, float height)
    {
        Vector3 bottom = feet + Vector3.up * (radius + 0.06f);
        Vector3 top = feet + Vector3.up * Mathf.Max(radius + 0.08f, height - radius - 0.04f);
        Collider[] overlaps = Physics.OverlapCapsule(bottom, top, radius * 0.88f,
            ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider overlap in overlaps)
        {
            if (overlap == groundCollider)
                continue;
            if (IsPlayerOrTemplate(overlap.transform))
                continue;
            Vector3 closest = overlap.ClosestPoint((bottom + top) * 0.5f);
            // Ignore road contact, but reject walls, props, and buildings in the body volume.
            if (closest.y <= feet.y + 0.12f)
                continue;
            return false;
        }
        return true;
    }

    bool IsPlayerOrEnemy(Transform target)
    {
        return target == player || target.IsChildOf(player) ||
               target == enemyTemplate.transform || target.IsChildOf(enemyTemplate.transform) ||
               target.GetComponentInParent<EnemyHealth>() != null;
    }

    bool IsPlayerOrTemplate(Transform target)
    {
        return target == player || target.IsChildOf(player) ||
               target == enemyTemplate.transform || target.IsChildOf(enemyTemplate.transform);
    }

    void HandleEnemyDied(EnemyHealth enemy)
    {
        enemy.Died -= HandleEnemyDied;
        EnemiesAlive = Mathf.Max(0, EnemiesAlive - 1);

        if (EnemiesAlive == 0 && CurrentWave < totalWaves)
            StatusMessage = $"Wave {CurrentWave} cleared! Preparing next wave...";
        else if (EnemiesAlive == 0 && CurrentWave == totalWaves)
            StatusMessage = "Final enemy defeated!";
    }

    void OnGUI()
    {
        if (victory)
        {
            int oldDepth = GUI.depth;
            GUI.depth = -100;
            DrawVictoryScreen();
            GUI.depth = oldDepth;
            return;
        }
        if (paused)
        {
            DrawPauseScreen();
            return;
        }
        if (CurrentWave <= 0)
            return;

        const float width = 440f;
        float x = (Screen.width - width) * 0.5f;

        GUI.color = Color.white;
        GUI.Label(
            new Rect(x, 18f, width, 25f),
            $"WAVE {CurrentWave} / {totalWaves}     ENEMIES: {EnemiesAlive}"
        );
        GUI.Label(new Rect(x, 42f, width, 30f), StatusMessage);

        if (IsCountingDown)
        {
            const float panelWidth = 220f;
            const float panelHeight = 130f;
            float panelX = (Screen.width - panelWidth) * 0.5f;
            float panelY = (Screen.height - panelHeight) * 0.5f;

            GUI.color = new Color(0.02f, 0.025f, 0.04f, 0.82f);
            GUI.DrawTexture(
                new Rect(panelX, panelY, panelWidth, panelHeight),
                Texture2D.whiteTexture
            );

            GUI.color = new Color(1f, 0.82f, 0.25f, 1f);
            GUI.Label(
                new Rect(panelX, panelY + 8f, panelWidth, 28f),
                $"WAVE {CurrentWave} STARTING",
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                }
            );

            GUI.color = Color.white;
            GUI.Label(
                new Rect(panelX, panelY + 37f, panelWidth, 80f),
                CountdownNumber.ToString(),
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 64,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                }
            );
        }

        GUI.color = Color.white;
    }

    void DrawPauseScreen()
    {
        GUI.color = new Color(0.015f, 0.02f, 0.035f, 0.9f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        if (pauseTitleStyle == null)
            pauseTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 48,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        if (pauseButtonStyle == null)
            pauseButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold
            };

        GUI.color = Color.white;
        GUI.Label(new Rect(0, Screen.height * 0.28f, Screen.width, 72f), "PAUSED", pauseTitleStyle);

        const float buttonWidth = 220f;
        float x = (Screen.width - buttonWidth) * 0.5f;
        float y = Screen.height * 0.48f;
        if (GUI.Button(new Rect(x, y, buttonWidth, 50f), "RESUME", pauseButtonStyle))
            SetPaused(false);
        if (GUI.Button(new Rect(x, y + 62f, buttonWidth, 50f), "HOME", pauseButtonStyle))
            LoadHomePage();
        GUI.Label(new Rect(0, y + 132f, Screen.width, 30f), "Press ESC to resume",
            new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter });
    }

    void DrawVictoryScreen()
    {
        GUI.color = new Color(0.015f, 0.02f, 0.035f, 0.9f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.78f, 0.2f, 1f);
        GUI.Label(new Rect(0, Screen.height * 0.28f, Screen.width, 80f), "VICTORY!",
            new GUIStyle(GUI.skin.label)
            {
                fontSize = 52,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            });
        GUI.color = Color.white;
        GUI.Label(new Rect(0, Screen.height * 0.40f, Screen.width, 36f),
            "You defeated all 10 waves and both bosses.",
            new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter });

        const float buttonWidth = 220f;
        float x = (Screen.width - buttonWidth) * 0.5f;
        float y = Screen.height * 0.53f;
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold
        };
        if (GUI.Button(new Rect(x, y, buttonWidth, 50f), "TRY AGAIN", buttonStyle))
            ReloadGameplay();
        if (GUI.Button(new Rect(x, y + 64f, buttonWidth, 50f), "HOME", buttonStyle))
            LoadHomePage();
        GUI.color = Color.white;
    }

    static void LoadHomePage()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("HomePage");
    }

    static void ReloadGameplay()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("Gameplay");
    }
}
