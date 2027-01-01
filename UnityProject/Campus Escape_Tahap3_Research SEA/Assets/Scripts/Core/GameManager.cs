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

public enum EndingType
{
    None,
    Ending1_StandardWin,
    Ending2_TrueBuronWin,
    Ending3_CaughtBasement,
    Ending4_SecretRestartFail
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

    [Header("Game State & Objectives (Step D)")]
    public bool hasQuestItem = false;
    public bool hasSideQuestItem = false;
    public int restartCount = 0;
    public int maxRestartsBeforeSecretFail = 3;

    public bool isGameWon = false;
    public bool isGameOver = false;
    public EndingType currentEnding = EndingType.None;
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
            if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
                restartPressed = true;
#else
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton0))
                restartPressed = true;
#endif
            if (restartPressed) HandleRestartInput();
        }
    }

    private void HandleRestartInput()
    {
        if (currentEnding == EndingType.Ending3_CaughtBasement)
        {
            restartCount++;
            if (restartCount > maxRestartsBeforeSecretFail)
            {
                TriggerSecretRestartFail();
                return;
            }
            RestartGame(resetRestartCounter: false);
        }
        else
        {
            // Dari Ending 1, Ending 2, atau Ending 4 -> mulai baru & reset counter
            RestartGame(resetRestartCounter: true);
        }
    }

    public void TriggerHighAlert(string source = "Satpam")
    {
        if (isHighAlert) return;
        isHighAlert = true;
        ShowTempMessage($"[HIGH ALERT] Berhasil kabur dari {source}! Satpam seluruh TULT kini lebih waspada!", 4f);
    }

    // Dibiarkan kosong agar tidak perlu edit ulang SatpamFSM, SatpamBT, dan CCTVCamera
    public void RegisterOutdoorDetection() { }

    public void TransitionToScene(string sceneName, string spawnID)
    {
        if (!isHighAlert && IsAnySatpamChasing())
            TriggerHighAlert("Satpam");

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
        ShowTempMessage("Main Quest selesai! Kabur ke Gate I / Gate V / Celah (atau cari USB 8GB)!", 4f);
    }

    public void CollectSideQuestItem()
    {
        hasSideQuestItem = true;
        ShowTempMessage("Side Quest didapat: USB 8GB mencurigakan bertuliskan 'DOKSLI'!", 4f);
    }

    public void TriggerWin(string escapeName)
    {
        if (isGameWon || isGameOver) return;
        isGameWon = true;
        winEscapeName = escapeName;
        currentEnding = hasSideQuestItem ? EndingType.Ending2_TrueBuronWin : EndingType.Ending1_StandardWin;
        Time.timeScale = 0f;

        if (logger != null)
            logger.LogSessionEnd(currentAIMode, "Win", escapeName, currentEnding.ToString(), hasSideQuestItem, restartCount);
    }

    public void TriggerCaught()
    {
        if (isGameWon || isGameOver) return;
        isGameOver = true;
        currentEnding = EndingType.Ending3_CaughtBasement;
        Time.timeScale = 0f;

        if (logger != null)
            logger.LogSessionEnd(currentAIMode, "Caught", "None", currentEnding.ToString(), hasSideQuestItem, restartCount);
    }

    public void TriggerSecretRestartFail()
    {
        isGameOver = true;
        isGameWon = false;
        currentEnding = EndingType.Ending4_SecretRestartFail;
        Time.timeScale = 0f;

        if (logger != null)
            logger.LogSessionEnd(currentAIMode, "SecretFail", "RestartLimit", currentEnding.ToString(), hasSideQuestItem, restartCount);
    }

    public void ShowTempMessage(string msg, float duration = 3f)
    {
        tempMessage = msg;
        tempMessageTimer = duration;
        Debug.Log(msg);
    }

    public void RestartGame(bool resetRestartCounter = false)
    {
        Time.timeScale = 1f;
        if (resetRestartCounter) restartCount = 0;

        isHighAlert = false;
        hasQuestItem = false;
        hasSideQuestItem = false;
        isGameWon = false;
        isGameOver = false;
        currentEnding = EndingType.None;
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
            fontSize = Mathf.RoundToInt(20f * scale),
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true,
            padding = new RectOffset(padH, padH, padV, padV)
        };
        boxStyle.normal.textColor = Color.white;

        float margin = 20f * scale;
        float hudWidth = Mathf.Min(Screen.width - margin * 2f, 860f * scale);
        float hudHeight = 82f * scale;

        string mainObj = hasQuestItem
            ? "Main: Barang didapat! Kabur ke Gate I / Gate V / Celah!"
            : "Main: Masuk TULT & ambil barang di Lab Lantai 14";

        string sideObj = hasSideQuestItem
            ? "Side (Opsional): USB 8GB 'DOKSLI' didapat!"
            : "Side (Opsional): Cari USB 8GB tersembunyi di TULT";

        string alertTag = isHighAlert ? " [HIGH ALERT]" : "";
        string retryTag = restartCount > 0 ? $" [Ulang: {restartCount}/{maxRestartsBeforeSecretFail}]" : "";
        GUI.Box(new Rect(margin, margin, hudWidth, hudHeight), $"[{currentAIMode}]{alertTag}{retryTag} {mainObj}\n{sideObj}", boxStyle);

        float nextY = margin + hudHeight + (10f * scale);

        if (isHighAlert && !isGameWon && !isGameOver)
        {
            GUIStyle highAlertBadge = new GUIStyle(boxStyle);
            highAlertBadge.fontStyle = FontStyle.Bold;
            highAlertBadge.normal.textColor = new Color(1f, 0.35f, 0.35f);
            GUI.Box(new Rect(margin, nextY, 360f * scale, 44f * scale), "STATUS: WASPADA TINGGI", highAlertBadge);
            nextY += 54f * scale;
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
                fontSize = Mathf.RoundToInt(24f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                padding = new RectOffset(padH * 2, padH * 2, padV * 2, padV * 2)
            };

            string bannerText;
            switch (currentEnding)
            {
                case EndingType.Ending1_StandardWin:
                    bannerStyle.normal.textColor = new Color(0.35f, 1f, 0.45f);
                    bannerText = $"ENDING 1: TUJUAN UTAMA (ESCAPED - {winEscapeName})\n\n" +
                                 "Barang berhasil diambil, dan diserahkan ke customer! Lu dapet bayaran yang gede dan usahalu mulai terkenal di kalangan mahasiswa.\n\n" +
                                 "Tekan [R / A] untuk main lagi";
                    break;

                case EndingType.Ending2_TrueBuronWin:
                    bannerStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);
                    bannerText = $"ENDING 2: ARTEFAK KAMPUS (ESCAPED - {winEscapeName})\n\n" +
                                 "LU dibayar & makin terkenal, tapi USB 8GB 'DOKSLI' yang lu ambil ternyata artefak kampus!\n" +
                                 "Sekarang lu jadi buron... seseorang, lu penasaran knpa USB itu artefak, dan lu pun buka isi dari USB tersebut.\n\n" +
                                 "Tekan [R / A] untuk main lagi";
                    break;

                case EndingType.Ending4_SecretRestartFail:
                    bannerStyle.normal.textColor = new Color(1f, 0.55f, 0.25f);
                    bannerText = "ENDING 4 (SECRET): Sisyphus \n\n" +
                                 "LU ketauan lebih dari 3 kali, terpaksa lu harus ngabarin customer kalau lu gagal.\n" +
                                 "Lu ga di bayar, dan lu gagal buat nama lu terkenal di moment ini.\n\n" +
                                 "Tekan [R / A] untuk mulai dari awal";
                    break;

                default: // Ending 3: Caught
                    bannerStyle.normal.textColor = new Color(1f, 0.35f, 0.35f);
                    bannerText = "ENDING 3: NASIB.... \n\n" +
                                 "Lu ditangkap satpam! Lu diinterogasi di basement TULT sama satpam, dan lu terpaksa jujur,\n" +
                                 "dan lu dihukum push-up 5 seri + jalan jongkok sampai keluar area kampus.\n\n" +
                                 $"Tekan [R / A] untuk ulang ({restartCount}/{maxRestartsBeforeSecretFail})";
                    break;
            }

            float bannerW = Mathf.Min(Screen.width - 60f, 920f * scale);
            float bannerH = 260f * scale;
            float bx = (Screen.width - bannerW) * 0.5f;
            float by = (Screen.height - bannerH) * 0.5f;

            GUI.Box(new Rect(bx, by, bannerW, bannerH), bannerText, bannerStyle);
        }
    }
}
