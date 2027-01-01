using UnityEngine;

public class SatpamVision : MonoBehaviour
{
    [Header("Vision Settings (Identik untuk FSM & BT+A*)")]
    public float viewDistance = 7.5f;
    [Range(10f, 180f)] public float viewAngle = 90f;

    [Header("Spawn Safety & Proximity Startle")]
    public float spawnGracePeriod = 1.8f;
    public float proximityRadius = 1.45f;
    public float sneakProximityRadius = 0.65f;
    public float startleDuration = 0.35f;
    public float proximityCooldown = 2.5f;

    [Header("MGS Alert Mark (!)")]
    public float alertMarkDuration = 2.0f;

    public bool CanSeePlayer { get; private set; }
    public Vector2 LastKnownPlayerPos { get; private set; }
    public bool HasLastKnownPos { get; set; }
    public Transform PlayerTransform { get; private set; }

    public bool IsInGracePeriod => Time.timeSinceLevelLoad < spawnGracePeriod;
    public bool IsStartled => startleTimer > 0f;
    public Vector2 StartleLookDir { get; private set; }

    [HideInInspector] public Vector2 facingDirection = Vector2.down;

    private PlayerController playerController;
    private float startleTimer = 0f;
    private float proximityCooldownTimer = 0f;
    private float alertMarkTimer = 0f;

    private void Awake()
    {
        if (GetComponent<VisionConeVisual>() == null)
            gameObject.AddComponent<VisionConeVisual>();
    }

    private void Update()
    {
        if (startleTimer > 0f) startleTimer -= Time.deltaTime;
        if (proximityCooldownTimer > 0f) proximityCooldownTimer -= Time.deltaTime;
        if (alertMarkTimer > 0f) alertMarkTimer -= Time.deltaTime;

        if (PlayerTransform == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
            if (playerController != null) PlayerTransform = playerController.transform;
        }

        if (IsInGracePeriod)
        {
            CanSeePlayer = false;
            return;
        }

        CanSeePlayer = CheckLineOfSight();
        if (CanSeePlayer && PlayerTransform != null)
        {
            LastKnownPlayerPos = PlayerTransform.position;
            HasLastKnownPos = true;
            return;
        }

        if (!IsStartled && proximityCooldownTimer <= 0f && CheckProximitySense())
        {
            TriggerStartle(PlayerTransform.position);
        }
    }

    public void TriggerStartle(Vector2 suspiciousPos)
    {
        LastKnownPlayerPos = suspiciousPos;
        HasLastKnownPos = true;
        startleTimer = startleDuration;
        proximityCooldownTimer = proximityCooldown;
        alertMarkTimer = alertMarkDuration * 0.6f;

        Vector2 dir = suspiciousPos - (Vector2)transform.position;
        StartleLookDir = dir.sqrMagnitude > 0.001f ? dir.normalized : facingDirection;
    }

    public void ReceiveCCTVAlert(Vector2 spottedPos)
    {
        LastKnownPlayerPos = spottedPos;
        HasLastKnownPos = true;
        alertMarkTimer = alertMarkDuration;
    }

    private bool CheckLineOfSight()
    {
        if (PlayerTransform == null) return false;

        Vector2 origin = transform.position;
        Vector2 toPlayer = (Vector2)PlayerTransform.position - origin;
        float dist = toPlayer.magnitude;

        if (dist > viewDistance) return false;

        Vector2 dir = toPlayer.normalized;
        float angle = Vector2.Angle(facingDirection, dir);
        if (angle > viewAngle * 0.5f) return false;

        return HasClearRayToPlayer(origin, dir, dist);
    }

    private bool CheckProximitySense()
    {
        if (PlayerTransform == null) return false;

        float activeRadius = (playerController != null && playerController.IsSneaking)
            ? sneakProximityRadius
            : proximityRadius;

        Vector2 origin = transform.position;
        Vector2 toPlayer = (Vector2)PlayerTransform.position - origin;
        float dist = toPlayer.magnitude;

        if (dist > activeRadius) return false;

        return HasClearRayToPlayer(origin, toPlayer.normalized, dist);
    }

    private bool HasClearRayToPlayer(Vector2 origin, Vector2 dir, float dist)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, dist);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.gameObject == gameObject) continue;

            if (hit.collider.GetComponent<PlayerController>() != null)
                return true;

            return false;
        }

        return false;
    }

    private void OnGUI()
    {
        if (alertMarkTimer <= 0f || Time.timeScale <= 0f || Camera.main == null) return;

        Vector3 worldPos = transform.position + new Vector3(0f, 0.95f, 0f);
        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
        if (screenPos.z < 0f) return;

        float scale = Mathf.Clamp(Screen.height / 1080f, 0.85f, 2.5f);
        GUIStyle markStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(42f * scale),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        markStyle.normal.textColor = new Color(1f, 0.15f, 0.15f);

        float size = 60f * scale;
        float guiX = screenPos.x - size * 0.5f;
        float guiY = (Screen.height - screenPos.y) - size * 0.5f;

        GUI.Label(new Rect(guiX, guiY, size, size), "!", markStyle);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position;
        Vector2 fwd = facingDirection.sqrMagnitude > 0.01f ? facingDirection.normalized : Vector2.down;

        Gizmos.color = CanSeePlayer ? Color.red : Color.yellow;
        float half = viewAngle * 0.5f;
        Vector3 leftDir = Quaternion.Euler(0, 0, half) * fwd;
        Vector3 rightDir = Quaternion.Euler(0, 0, -half) * fwd;

        Gizmos.DrawLine(origin, origin + leftDir * viewDistance);
        Gizmos.DrawLine(origin, origin + rightDir * viewDistance);
        Gizmos.DrawWireSphere(origin, viewDistance);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(origin, proximityRadius);
    }
}
