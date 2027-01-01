using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SatpamVision))]
public class SatpamFSM : MonoBehaviour
{
    public enum FSMState { Patrol, Chase, Investigate, Alert }

    [Header("Movement")]
    public float patrolSpeed = 2.4f;
    public float chaseSpeed = 3.6f;
    public float alertDuration = 2.0f;
    public float maxInvestigateSearchTime = 6.0f;
    public Transform[] waypoints;
    public bool useBTInHybridMode = false;

    [Header("Runtime Info (Read-Only)")]
    public FSMState currentState = FSMState.Patrol;
    public float totalStuckTime = 0f;
    public int stuckCount = 0;
    public float firstDetectionTime = -1f;

    public bool HasChasedPlayer { get; private set; }

    private Rigidbody2D rb;
    private SatpamVision vision;
    private SpriteRenderer sr;
    private int wpIndex = 0;
    private float alertTimer = 0f;
    private float investigateSearchTimer = 0f;

    private Vector2 lastCheckPos;
    private float stuckTimer = 0f;
    private bool wasStuck = false;

    private float SpeedMult => GameManager.Instance != null ? GameManager.Instance.CurrentSpeedMultiplier : 1f;
    private float SearchMult => GameManager.Instance != null ? GameManager.Instance.CurrentSearchMultiplier : 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        vision = GetComponent<SatpamVision>();
        sr = GetComponent<SpriteRenderer>();
        lastCheckPos = transform.position;
    }

    private void Start()
    {
        AIMode mode = GameManager.Instance != null ? GameManager.Instance.currentAIMode : AIMode.Hybrid_Demo;
        enabled = (mode == AIMode.All_FSM) || (mode == AIMode.Hybrid_Demo && !useBTInHybridMode);
        if (enabled)
        {
            wpIndex = FindNearestWaypoint();
            UpdateColor();
        }
    }

    private int FindNearestWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return 0;
        int nearest = 0;
        float minDist = float.MaxValue;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            float d = Vector2.Distance(transform.position, waypoints[i].position);
            if (d < minDist) { minDist = d; nearest = i; }
        }
        return nearest;
    }

    private void FixedUpdate()
    {
        if (vision.IsStartled)
        {
            rb.linearVelocity = Vector2.zero;
            vision.facingDirection = vision.StartleLookDir;
            if (sr != null) sr.color = Color.cyan;
            TrackStuckMetric(false);
            return;
        }

        Vector2 moveDir = Vector2.zero;
        float speed = 0f;

        switch (currentState)
        {
            case FSMState.Patrol:
                UpdateColor();
                if (vision.CanSeePlayer)
                {
                    EnterChase();
                    break;
                }
                if (vision.HasLastKnownPos)
                {
                    EnterInvestigate();
                    break;
                }
                if (waypoints != null && waypoints.Length > 0)
                {
                    Vector2 target = waypoints[wpIndex].position;
                    Vector2 diff = target - rb.position;
                    if (diff.magnitude < 0.4f)
                    {
                        wpIndex = (wpIndex + 1) % waypoints.Length;
                    }
                    else
                    {
                        moveDir = diff.normalized;
                        speed = patrolSpeed * SpeedMult;
                    }
                }
                break;

            case FSMState.Chase:
                if (!vision.CanSeePlayer)
                {
                    currentState = FSMState.Alert;
                    alertTimer = alertDuration * SearchMult;
                    vision.HasLastKnownPos = false;
                    UpdateColor();
                    break;
                }
                if (vision.PlayerTransform != null)
                {
                    moveDir = ((Vector2)vision.PlayerTransform.position - rb.position).normalized;
                    speed = chaseSpeed * SpeedMult;
                }
                break;

            case FSMState.Investigate:
                UpdateColor();
                if (vision.CanSeePlayer)
                {
                    EnterChase();
                    break;
                }
                investigateSearchTimer -= Time.fixedDeltaTime;
                Vector2 toSuspicious = vision.LastKnownPlayerPos - rb.position;
                if (toSuspicious.magnitude <= 0.65f || investigateSearchTimer <= 0f)
                {
                    vision.HasLastKnownPos = false;
                    currentState = FSMState.Alert;
                    alertTimer = alertDuration * SearchMult;
                    UpdateColor();
                    break;
                }
                moveDir = toSuspicious.normalized;
                speed = patrolSpeed * 1.15f * SpeedMult;
                break;

            case FSMState.Alert:
                if (vision.CanSeePlayer)
                {
                    EnterChase();
                    break;
                }
                if (vision.HasLastKnownPos)
                {
                    EnterInvestigate();
                    break;
                }
                vision.facingDirection = Quaternion.Euler(0, 0, 120f * Time.fixedDeltaTime) * vision.facingDirection;
                alertTimer -= Time.fixedDeltaTime;
                if (alertTimer <= 0f)
                {
                    if (HasChasedPlayer)
                    {
                        HasChasedPlayer = false;
                        if (GameManager.Instance != null)
                            GameManager.Instance.TriggerHighAlert("Satpam");
                    }
                    currentState = FSMState.Patrol;
                    UpdateColor();
                }
                break;
        }

        rb.linearVelocity = moveDir * speed;
        if (moveDir.sqrMagnitude > 0.01f)
            vision.facingDirection = moveDir;

        TrackStuckMetric(speed > 0.1f);
    }

    private void EnterChase()
    {
        if (currentState != FSMState.Chase && GameManager.Instance != null)
            GameManager.Instance.RegisterOutdoorDetection();

        currentState = FSMState.Chase;
        HasChasedPlayer = true;
        if (firstDetectionTime < 0f)
            firstDetectionTime = Time.timeSinceLevelLoad;
        UpdateColor();
    }

    private void EnterInvestigate()
    {
        currentState = FSMState.Investigate;
        investigateSearchTimer = maxInvestigateSearchTime * SearchMult;
        UpdateColor();
    }

    private void UpdateColor()
    {
        if (sr == null) return;
        sr.color = currentState switch
        {
            FSMState.Patrol => new Color(1f, 0.45f, 0.25f), // Oranye
            FSMState.Chase => Color.red,                    // Merah menyala
            FSMState.Investigate => Color.yellow,           // Kuning
            FSMState.Alert => Color.yellow,                 // Kuning
            _ => Color.white
        };
    }

    private void TrackStuckMetric(bool wantsToMove)
    {
        if (!wantsToMove)
        {
            stuckTimer = 0f;
            wasStuck = false;
            lastCheckPos = rb.position;
            return;
        }

        float moved = Vector2.Distance(rb.position, lastCheckPos);
        if (moved < 0.03f)
        {
            stuckTimer += Time.fixedDeltaTime;
            if (stuckTimer >= 0.5f)
            {
                totalStuckTime += Time.fixedDeltaTime;
                if (!wasStuck)
                {
                    stuckCount++;
                    wasStuck = true;
                }
            }
        }
        else
        {
            stuckTimer = 0f;
            wasStuck = false;
            lastCheckPos = rb.position;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!enabled) return;
        if (vision != null && vision.IsInGracePeriod) return;

        if (collision.gameObject.GetComponent<PlayerController>() != null)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.TriggerCaught();
            else
                Debug.Log("[CAUGHT] Ketangkap Satpam!");
        }
    }

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        Gizmos.color = gameObject.name.Contains("Dalam") ? Color.green : Color.yellow;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null || waypoints[(i + 1) % waypoints.Length] == null) continue;
            Gizmos.DrawLine(waypoints[i].position, waypoints[(i + 1) % waypoints.Length].position);
        }
    }
}
