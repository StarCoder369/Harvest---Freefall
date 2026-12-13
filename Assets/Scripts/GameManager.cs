using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Shop, Boss, Won, Lost, Paused }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Scene references")]
    public PlayerController player;
    public PlayerCombat combat;
    public PlayerConsumables consumables;
    public LevelGenerator level;
    public SpikeWall wall;
    public CameraTarget cameraTarget;
    public CinemachineCamera vcam;
    public HudUI hud;
    public ShopUI shop;
    public EndScreenUI endScreen;
    public SceneLoader sceneLoader;
    public string mainMenuSceneName = "MainMenu";

    [Header("Prefabs")]
    public GameObject bossPrefab;
    public BossArena arenaPrefab;

    [Header("Run settings")]
    public int totalSections = 5;
    public float shopOpenDelay = 1f;
    public float wallResetDistance = 35f;
    public float bossSpawnDelay = 2f;
    public float bossCameraZoomTime = 1.5f;

    [Header("Score")]
    public float parTime = 900f; // seconds. Finish faster than this for the bonus points
    public int pointsPerKill = 100;
    public float pointsPerSecondUnderPar = 5f;

    public GameState state;
    public float gameplayTime;
    public int kills;

    GameState stateBeforePause;
    Checkpoint activeCheckpoint;
    BossArena arena;
    bool finished;
    float baseZoom;

    public int Section
    {
        get
        {
            return level.section;
        }
    }

    public float MetersToNext
    {
        get
        {
            return state == GameState.Boss ? 0f : level.MetersToCheckpoint(player.rb.position.y);
        }
    }

    public float MetersToBoss
    {
        get
        {
            if (state == GameState.Boss)
            {
                return 0f;
            }

            return MetersToNext + Mathf.Max(0, totalSections - Section) * level.EstimatedSectionDepth;
        }
    }

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        Enemy.Killed += OnEnemyKilled;

        if (player != null)
        {
            player.Died += OnPlayerDied;
        }
    }

    void OnDisable()
    {
        Enemy.Killed -= OnEnemyKilled;

        if (player != null)
        {
            player.Died -= OnPlayerDied;
        }
    }

    void Start()
    {
        state = GameState.Playing;
        wall.player = player.transform;
        wall.playerController = player;
        wall.running = true;
        baseZoom = vcam.Lens.OrthographicSize;
        shop.Close();
    }

    void Update()
    {
        Keyboard k = Keyboard.current;

        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            if (state == GameState.Playing || state == GameState.Boss)
            {
                Pause(true);
            }
            else if (state == GameState.Paused)
            {
                Pause(false);
            }
        }

        if (state == GameState.Playing || state == GameState.Boss)
        {
            gameplayTime += Time.unscaledDeltaTime;
        }
    }

    // ---------- Checkpoint / shop ----------

    public void OnCheckpointReached(Checkpoint cp)
    {
        if (state != GameState.Playing)
        {
            return;
        }

        activeCheckpoint = cp;
        StartCoroutine(ShopRoutine());
    }

    IEnumerator ShopRoutine()
    {
        wall.running = false;
        yield return new WaitForSeconds(shopOpenDelay);

        if (state != GameState.Playing)
        {
            yield break;
        }

        state = GameState.Shop;
        SetPlayerActive(false);
        TimeManager.Instance.SetPaused(true);
        shop.Open(Section, totalSections);
    }

    // Hooked to the shop's Continue button
    public void FinishShop()
    {
        if (state != GameState.Shop)
        {
            return;
        }

        shop.Close();
        TimeManager.Instance.SetPaused(false);
        state = GameState.Playing;
        combat.RefreshFromInventory();
        SetPlayerActive(true);

        ClearHostiles();

        // teleport everything so the checkpoint sits at y = 0 again (keeps coordinates small)
        Vector3 shift = new Vector3(0f, -activeCheckpoint.transform.position.y, 0f);
        ShiftEverything(shift);

        if (Section >= totalSections)
        {
            StartBoss();
        }
        else
        {
            level.ResumeAfterCheckpoint();
            wall.SetTipY(player.rb.position.y + wallResetDistance);
            wall.running = true;
        }

        activeCheckpoint.Open();
    }

    void ShiftEverything(Vector3 shift)
    {
        player.transform.position += shift;
        player.rb.position = player.transform.position;
        level.ShiftWorld(shift);
        wall.transform.position += shift;
        cameraTarget.transform.position += shift;

        Transform follow = vcam.Follow != null ? vcam.Follow : cameraTarget.transform;
        vcam.OnTargetObjectWarped(follow, shift);

        Physics2D.SyncTransforms();
    }

    void ClearHostiles()
    {
        foreach (Enemy e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
        {
            PoolManager.Instance.Despawn(e.gameObject);
        }

        foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
        {
            PoolManager.Instance.Despawn(p.gameObject);
        }

        foreach (ThrownCore c in FindObjectsByType<ThrownCore>(FindObjectsSortMode.None))
        {
            PoolManager.Instance.Despawn(c.gameObject);
        }
    }

    // ---------- Boss ----------

    void StartBoss()
    {
        state = GameState.Boss;
        wall.running = false;
        wall.gameObject.SetActive(false);

        arena = level.BeginBoss(arenaPrefab);
        cameraTarget.LockTo(arena.cameraPoint.position);

        StartCoroutine(ZoomRoutine(arena.cameraSize));
        StartCoroutine(SpawnBossRoutine());
    }

    IEnumerator ZoomRoutine(float target)
    {
        float from = vcam.Lens.OrthographicSize;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(bossCameraZoomTime, 0.01f);
            LensSettings lens = vcam.Lens;
            lens.OrthographicSize = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t));
            vcam.Lens = lens;
            yield return null;
        }
    }

    IEnumerator SpawnBossRoutine()
    {
        yield return new WaitForSeconds(bossSpawnDelay);

        GameObject obj = PoolManager.Instance.Spawn(bossPrefab, arena.bossSpawn.position, Quaternion.identity);
        Enemy boss = obj.GetComponent<Enemy>();
        hud.ShowBoss(obj.GetComponent<Damageable>(), boss.Data.displayName);
        GameFeel.Impact(0f, 1.5f);
    }

    // ---------- Kills, win, lose ----------

    void OnEnemyKilled(Enemy e)
    {
        if (!e.suicided)
        {
            kills++;
        }

        if (e.Data != null && e.Data.isBoss)
        {
            StartCoroutine(WinRoutine());
        }
    }

    public int ComputeScore()
    {
        float timeBonus = Mathf.Max(0f, parTime - gameplayTime) * pointsPerSecondUnderPar;
        return Mathf.RoundToInt(kills * pointsPerKill + timeBonus);
    }

    IEnumerator WinRoutine()
    {
        if (finished)
        {
            yield break;
        }

        finished = true;
        state = GameState.Won;

        TimeManager.Instance.SetSlow(0.25f);
        yield return new WaitForSecondsRealtime(1.8f);
        TimeManager.Instance.ClearSlow();

        SetPlayerActive(false);

        int score = ComputeScore();
        int best = PlayerPrefs.GetInt("best_score", 0);
        bool newBest = score > best;

        if (newBest)
        {
            PlayerPrefs.SetInt("best_score", score);
            PlayerPrefs.Save();
            best = score;
        }

        TimeManager.Instance.SetPaused(true);
        endScreen.ShowWin(gameplayTime, kills, score, best, newBest);
    }

    void OnPlayerDied()
    {
        if (finished)
        {
            return;
        }

        finished = true;
        state = GameState.Lost;
        StartCoroutine(LoseRoutine());
    }

    IEnumerator LoseRoutine()
    {
        wall.running = false;
        TimeManager.Instance.SetSlow(0.2f);
        yield return new WaitForSecondsRealtime(1.2f);
        TimeManager.Instance.ClearSlow();

        SetPlayerActive(false);
        TimeManager.Instance.SetPaused(true);
        endScreen.ShowLose(gameplayTime, kills, Section, totalSections);
    }

    // ---------- Pause / restart ----------

    void Pause(bool on)
    {
        if (on)
        {
            stateBeforePause = state;
            state = GameState.Paused;
            SetPlayerActive(false);
            TimeManager.Instance.SetPaused(true);
        }
        else
        {
            state = stateBeforePause;
            SetPlayerActive(true);
            TimeManager.Instance.SetPaused(false);
        }

        endScreen.ShowPause(on);
    }

    public void Resume()
    {
        if (state == GameState.Paused)
        {
            Pause(false);
        }
    }

    public void Restart()
    {
        TimeManager.Instance.SetPaused(false);
        TimeManager.Instance.ClearSlow();
        Time.timeScale = 1f;
        sceneLoader.LoadSceneWithName(SceneManager.GetActiveScene().name);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void MainMenu()
    {
        TimeManager.Instance.SetPaused(false);
        TimeManager.Instance.ClearSlow();
        Time.timeScale = 1f;
        sceneLoader.LoadSceneWithName(mainMenuSceneName);
    }

    void SetPlayerActive(bool on)
    {
        if (!on)
        {
            combat.CancelAction();
        }

        player.enabled = on;
        combat.enabled = on;

        if (consumables != null)
        {
            consumables.enabled = on;
        }
    }
}
