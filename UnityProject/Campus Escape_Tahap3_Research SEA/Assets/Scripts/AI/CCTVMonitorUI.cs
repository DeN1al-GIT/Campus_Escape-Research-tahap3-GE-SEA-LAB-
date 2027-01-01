using System.Collections.Generic;
using UnityEngine;

public enum CCTVAnimState
{
    Hidden,
    Idle,
    SpitCoffee,
    WalkieTalkie
}

public class CCTVMonitorUI : MonoBehaviour
{
    public static CCTVMonitorUI Instance { get; private set; }

    [Header("Optional Art Slots (Untuk Step 6.2 Visual Polish)")]
    public Texture2D idleTexture;
    public Texture2D spitCoffeeTexture;
    public Texture2D walkieTalkieTexture;

    [Header("Cutscene Timing")]
    public float spitCoffeeDuration = 0.85f;
    public float walkieTalkieDuration = 1.35f;

    public CCTVAnimState CurrentState { get; private set; } = CCTVAnimState.Hidden;

    private readonly HashSet<CCTVCamera> camerasInRange = new HashSet<CCTVCamera>();
    private float stateTimer = 0f;
    private bool isAlertSequenceActive = false;

    private System.Action onWalkieTalkieStarted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static CCTVMonitorUI GetOrCreate()
    {
        if (Instance != null) return Instance;
        CCTVMonitorUI existing = FindFirstObjectByType<CCTVMonitorUI>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("CCTVMonitorUI");
        Instance = go.AddComponent<CCTVMonitorUI>();
        return Instance;
    }

    public void SetCameraInRange(CCTVCamera cam, bool inRange)
    {
        if (cam == null) return;
        if (inRange) camerasInRange.Add(cam);
        else camerasInRange.Remove(cam);

        if (!isAlertSequenceActive)
        {
            CurrentState = camerasInRange.Count > 0 ? CCTVAnimState.Idle : CCTVAnimState.Hidden;
        }
    }

    public void TriggerSpottedSequence(System.Action onRadioBroadcast)
    {
        if (isAlertSequenceActive) return;

        isAlertSequenceActive = true;
        onWalkieTalkieStarted = onRadioBroadcast;
        CurrentState = CCTVAnimState.SpitCoffee;
        stateTimer = spitCoffeeDuration;
    }

    private void Update()
    {
        if (!isAlertSequenceActive) return;

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            if (CurrentState == CCTVAnimState.SpitCoffee)
            {
                CurrentState = CCTVAnimState.WalkieTalkie;
                stateTimer = walkieTalkieDuration;
                onWalkieTalkieStarted?.Invoke();
                onWalkieTalkieStarted = null;
            }
            else if (CurrentState == CCTVAnimState.WalkieTalkie)
            {
                isAlertSequenceActive = false;
                CurrentState = camerasInRange.Count > 0 ? CCTVAnimState.Idle : CCTVAnimState.Hidden;
            }
        }
    }

    private void OnGUI()
    {
        if (CurrentState == CCTVAnimState.Hidden || Time.timeScale <= 0f) return;

        float scale = Mathf.Clamp(Screen.height / 1080f, 0.85f, 2.5f);
        float margin = 20f * scale;
        float boxW = 300f * scale;
        float boxH = 190f * scale;
        float x = Screen.width - boxW - margin;
        float y = margin;

        Color bgTint;
        string headerText;
        string captionText;
        Texture2D activeTex;

        switch (CurrentState)
        {
            case CCTVAnimState.SpitCoffee:
                bgTint = new Color(1f, 0.35f, 0.2f, 0.95f);
                headerText = "RUANG CCTV - KAGET!";
                captionText = "*PFFFT!!* (Nyembur Kopi)\n\"Woy ada penyusup!!\"";
                activeTex = spitCoffeeTexture;
                break;

            case CCTVAnimState.WalkieTalkie:
                bgTint = new Color(1f, 0.75f, 0.15f, 0.95f);
                headerText = "RUANG CCTV - RADIO";
                captionText = "*KZZZT* \"Halo tim patroli,\ncek lokasi CCTV sekarang!\"";
                activeTex = walkieTalkieTexture;
                break;

            default: // Idle
                bgTint = new Color(0.15f, 0.25f, 0.3f, 0.9f);
                headerText = "RUANG CCTV - LIVE";
                captionText = "*Sruput kopi...*\n\"Aman, nggak ada apa-apa.\"";
                activeTex = idleTexture;
                break;
        }

        Color prevColor = GUI.backgroundColor;
        GUI.backgroundColor = bgTint;

        GUIStyle panelStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = Mathf.RoundToInt(18f * scale),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter,
            padding = new RectOffset(
                Mathf.RoundToInt(10f * scale),
                Mathf.RoundToInt(10f * scale),
                Mathf.RoundToInt(8f * scale),
                Mathf.RoundToInt(8f * scale)
            )
        };
        panelStyle.normal.textColor = Color.white;

        GUI.Box(new Rect(x, y, boxW, boxH), headerText, panelStyle);

        if (activeTex != null)
        {
            Rect imgRect = new Rect(x + 14f * scale, y + 38f * scale, boxW - 28f * scale, boxH - 94f * scale);
            GUI.DrawTexture(imgRect, activeTex, ScaleMode.ScaleToFit);
        }

        GUIStyle capStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(17f * scale),
            fontStyle = CurrentState == CCTVAnimState.Idle ? FontStyle.Normal : FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        capStyle.normal.textColor = Color.white;

        float capY = activeTex != null ? y + boxH - 54f * scale : y + 48f * scale;
        float capH = activeTex != null ? 48f * scale : boxH - 58f * scale;
        GUI.Label(new Rect(x + 10f * scale, capY, boxW - 20f * scale, capH), captionText, capStyle);

        GUI.backgroundColor = prevColor;
    }
}
