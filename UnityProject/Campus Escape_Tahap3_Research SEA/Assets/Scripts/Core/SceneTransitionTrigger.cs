using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(BoxCollider2D))]
public class SceneTransitionTrigger : MonoBehaviour
{
    public string targetSceneName;
    public string targetSpawnID;

    [Header("Interaction")]
    public bool requireInteractKey = true;
    [Tooltip("Kosongkan untuk teks otomatis sesuai nama scene tujuan")]
    public string customPrompt = "";

    private bool playerInRange = false;

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void Update()
    {
        if (!playerInRange || !requireInteractKey) return;
        if (Time.timeScale <= 0f) return;

        bool interactPressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            interactPressed = true;

        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
            interactPressed = true;
#else
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton0))
            interactPressed = true;
#endif

        if (interactPressed)
            TriggerTransition();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (!requireInteractKey)
        {
            TriggerTransition();
            return;
        }

        playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
    }

    private void TriggerTransition()
    {
        playerInRange = false;
        if (GameManager.Instance != null)
            GameManager.Instance.TransitionToScene(targetSceneName, targetSpawnID);
        else
            SceneManager.LoadScene(targetSceneName);
    }

    private string GetPromptText()
    {
        if (!string.IsNullOrEmpty(customPrompt))
            return customPrompt;

        switch (targetSceneName)
        {
            case "TULT_LT1":
                return "Tekan [E / A] untuk ke TULT Lantai 1";
            case "TULT_LT14":
                return "Tekan [E / A] untuk naik ke TULT Lantai 14";
            case "Outdoor_TULT":
                return "Tekan [E / A] untuk keluar ke Outdoor TULT";
            default:
                return $"Tekan [E / A] untuk ke {targetSceneName}";
        }
    }

    private void OnGUI()
    {
        if (!playerInRange || !requireInteractKey || Time.timeScale <= 0f) return;

        float scale = Mathf.Clamp(Screen.height / 1080f, 0.85f, 2.5f);
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = Mathf.RoundToInt(24f * scale),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(
                Mathf.RoundToInt(16f * scale),
                Mathf.RoundToInt(16f * scale),
                Mathf.RoundToInt(10f * scale),
                Mathf.RoundToInt(10f * scale)
            )
        };
        style.normal.textColor = new Color(0.75f, 0.95f, 1f);

        float boxW = Mathf.Min(Screen.width - 40f, 560f * scale);
        float boxH = 54f * scale;
        float x = (Screen.width - boxW) * 0.5f;
        float y = Screen.height - boxH - (50f * scale);

        GUI.Box(new Rect(x, y, boxW, boxH), GetPromptText(), style);
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col == null) return;
        Gizmos.color = new Color(0f, 0.6f, 1f, 0.35f);
        Gizmos.DrawCube(transform.position + (Vector3)col.offset, col.size);
    }
}
