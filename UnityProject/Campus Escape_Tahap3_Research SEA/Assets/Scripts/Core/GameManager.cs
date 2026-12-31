using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum AIMode
{
    All_FSM,
    All_BT_AStar,
    Hybrid_Demo
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Research Settings")]
    public AIMode currentAIMode = AIMode.Hybrid_Demo;

    [Header("Global Alert Escalation (Step B)")]
    public bool isHighAlert = false;
    public float highAlertSpeedMultiplier = 1.12f;
    public float highAlertSearchDurationMultiplier = 1.4f;

    [Header("Game State")]
    public bool hasQuestItem = false;
    public bool isGameWon = false;
    public bool isGameOver = false;
    public string targetSpawnID = "";

    public float CurrentSpeedMultiplier => isHighAlert ? highAlertSpeedMultiplier : 1f;
    public float CurrentSearchMultiplier => isHighAlert ? highAlertSearchDurationMultiplier : 1f;

    private ResearchLogger logger;
    private string winEscapeName = "";
    private string tempMessage = "";
    private float tempMessageTimer = 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        logger = GetComponent<ResearchLogger>();
        if (logger == null) logger = gameObject.AddComponent<ResearchLogger>();
        logger.StartNewSession();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void Update()
    {
        if (tempMessageTimer > 0f)
            tempMessageTimer -= Time.unscaledDeltaTime;

        if (isGameWon || isGameOver)
        {
            bool restartPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                restartPressed = true;
#else
            if (Input.GetKeyDown(KeyCode.R))
                restartPressed = true;
#endif
            if (restartPressed) RestartGame();
        }
    }

    public void TriggerHighAlert(string source = "Satpam")
    {
        if (isHighAlert) return;
        isHighAlert = true;
        ShowTempMessage($"[HIGH ALERT] Berhasil kabur dari {source}! Satpam seluruh TULT kini lebih waspada!", 4f);
    }

    public void TransitionToScene(string sceneName, string spawnID)
    {
        // Jika player kabur lewat pintu/lift saat sedang dikejar -> aktifkan High Alert
        if (!isHighAlert && IsAnySatpamChasing())
        {
            TriggerHighAlert("Satpam");
        }

        if (logger != null) logger.SnapshotCurrentSceneMetrics();
        targetSpawnID = spawnID;
        SceneManager.LoadScene(sceneName);
    }

    private bool IsAnySatpamChasing()
    {
        foreach (var fsm in FindObjectsByType<SatpamFSM>(FindObjectsSortMode.None))
            if (fsm.enabled && fsm.HasChasedPlayer) return true;

        foreach (var bt in FindObjectsByType<SatpamBT>(FindObjectsSortMode.None))
            if (bt.enabled && bt.HasChasedPlayer) return true;

        return false;
    }

    public void CollectQuestItem()
    {
        hasQuestItem = true;
        ShowTempMessage("Barang berhasil diambil! Kabur ke Gate I / Gate V / Celah!");
    }

    public void TriggerWin(string escapeName)
    {
        if (isGameWon || isGameOver) return;
        isGameWon = true;
        winEscapeName = escapeName;
        Time.timeScale = 0f;
        if (logger != null) logger.LogSessionEnd(currentAIMode, "Win", escapeName);
    }

    public void TriggerCaught()
    {
        if (isGameWon || isGameOver) return;
        isGameOver = true;
        Time.timeScale = 0f;
        if (logger != null) logger.LogSessionEnd(currentAIMode, "Caught", "None");
    }

    public void ShowTempMessage(string msg, float duration = 3f)
    {
        tempMessage = msg;
        tempMessageTimer = duration;
        Debug.Log(msg);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        isHighAlert = false;
        hasQuestItem = false;
        isGameWon = false;
        isGameOver = false;
        targetSpawnID = "";
        tempMessage = "";
        if (logger != null) logger.StartNewSession();
        SceneManager.LoadScene("Outdoor_TULT");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
        if (string.IsNullOrEmpty(targetSpawnID)) return;

        SpawnPoint[] points = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
        foreach (SpawnPoint sp in points)
        {
            if (sp.spawnID == targetSpawnID)
            {
                PlayerController pc = FindFirstObjectByType<PlayerController>();
                if (pc != null)
                {
                    pc.transform.position = sp.transform.position;
                    Rigidbody2D rb = pc.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.position = sp.transform.position;
                }
                return;
            }
        }
    }

    private void OnGUI()
    {
        float scale = Mathf.Clamp(Screen.height / 1080f, 0.85f, 2.5f);
        int padH = Mathf.RoundToInt(16f * scale);
        int padV = Mathf.RoundToInt(10f * scale);

        GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = Mathf.RoundToInt(22f * scale),
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true,
            padding = new RectOffset(padH, padH, padV, padV)
        };
        boxStyle.normal.textColor = Color.white;

        float margin = 20f * scale;
        float hudWidth = Mathf.Min(Screen.width - margin * 2f, 840f * scale);
        float hudHeight = 56f * scale;

        string objectiveText = hasQuestItem
            ? "Objective: Barang didapat! Kabur ke Gate I / Gate V / Celah!"
            : "Objective: Masuk TULT & ambil barang di Lab Lantai 14";

        string alertTag = isHighAlert ? " [HIGH ALERT]" : "";
        GUI.Box(new Rect(margin, margin, hudWidth, hudHeight), $"[{currentAIMode}]{alertTag} {objectiveText}", boxStyle);

        float nextY = margin + hudHeight + (10f * scale);

        if (isHighAlert && !isGameWon && !isGameOver)
        {
            GUIStyle highAlertBadge = new GUIStyle(boxStyle);
            highAlertBadge.fontStyle = FontStyle.Bold;
            highAlertBadge.normal.textColor = new Color(1f, 0.35f, 0.35f);
            GUI.Box(new Rect(margin, nextY, 340f * scale, 46f * scale), "STATUS: WASPADA TINGGI", highAlertBadge);
            nextY += 56f * scale;
        }

        if (tempMessageTimer > 0f && !isGameWon && !isGameOver)
        {
            GUIStyle alertStyle = new GUIStyle(boxStyle);
            alertStyle.normal.textColor = Color.yellow;
            GUI.Box(new Rect(margin, nextY, hudWidth, 50f * scale), tempMessage, alertStyle);
        }

        if (isGameOver || isGameWon)
        {
            GUIStyle bannerStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = Mathf.RoundToInt(34f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                padding = new RectOffset(padH * 2, padH * 2, padV * 2, padV * 2)
            };

            string bannerText;
            if (isGameOver)
            {
                bannerStyle.normal.textColor = new Color(1f, 0.35f, 0.35f);
                bannerText = "KETANGKAP SATPAM!\nTekan [R] untuk ulang";
            }
            else
            {
                bannerStyle.normal.textColor = new Color(0.35f, 1f, 0.45f);
                bannerText = $"ESCAPED lewat {winEscapeName}!\nTekan [R] untuk main lagi";
            }

            float bannerW = Mathf.Min(Screen.width - 60f, 760f * scale);
            float bannerH = 140f * scale;
            float bx = (Screen.width - bannerW) * 0.5f;
            float by = (Screen.height - bannerH) * 0.5f;

            GUI.Box(new Rect(bx, by, bannerW, bannerH), bannerText, bannerStyle);
        }
    }
}
