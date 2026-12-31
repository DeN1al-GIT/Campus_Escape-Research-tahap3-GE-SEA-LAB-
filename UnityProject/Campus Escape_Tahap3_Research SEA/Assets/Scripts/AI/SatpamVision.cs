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

    private void Awake()
    {
        if (GetComponent<VisionConeVisual>() == null)
            gameObject.AddComponent<VisionConeVisual>();
    }

    private void Update()
    {
        if (startleTimer > 0f) startleTimer -= Time.deltaTime;
        if (proximityCooldownTimer > 0f) proximityCooldownTimer -= Time.deltaTime;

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

        Vector2 dir = suspiciousPos - (Vector2)transform.position;
        StartleLookDir = dir.sqrMagnitude > 0.001f ? dir.normalized : facingDirection;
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
