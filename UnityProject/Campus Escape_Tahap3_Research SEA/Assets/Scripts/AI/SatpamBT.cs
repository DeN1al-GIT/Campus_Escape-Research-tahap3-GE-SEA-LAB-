using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SatpamVision))]
public class SatpamBT : MonoBehaviour
{
    private enum NodeStatus { Success, Failure, Running }

    private abstract class BTNode
    {
        public abstract NodeStatus Evaluate();
    }

    private class BTSelector : BTNode
    {
        private readonly List<BTNode> children;
        public BTSelector(List<BTNode> children) => this.children = children;

        public override NodeStatus Evaluate()
        {
            foreach (var child in children)
            {
                NodeStatus status = child.Evaluate();
                if (status != NodeStatus.Failure) return status;
            }
            return NodeStatus.Failure;
        }
    }

    private class BTSequence : BTNode
    {
        private readonly List<BTNode> children;
        public BTSequence(List<BTNode> children) => this.children = children;

        public override NodeStatus Evaluate()
        {
            foreach (var child in children)
            {
                NodeStatus status = child.Evaluate();
                if (status != NodeStatus.Success) return status;
            }
            return NodeStatus.Success;
        }
    }

    private class BTCondition : BTNode
    {
        private readonly Func<bool> predicate;
        public BTCondition(Func<bool> predicate) => this.predicate = predicate;
        public override NodeStatus Evaluate() => predicate() ? NodeStatus.Success : NodeStatus.Failure;
    }

    private class BTAction : BTNode
    {
        private readonly Func<NodeStatus> action;
        public BTAction(Func<NodeStatus> action) => this.action = action;
        public override NodeStatus Evaluate() => action();
    }

    [Header("Movement (Identik dengan FSM agar Riset Fair)")]
    public float patrolSpeed = 2.4f;
    public float chaseSpeed = 3.6f;
    public float investigateDuration = 2.5f;
    public float maxInvestigateSearchTime = 6.0f;
    public float pathRefreshInterval = 0.25f;
    public Transform[] waypoints;

    [Header("Hybrid Mode Setting")]
    public bool useBTInHybridMode = false;

    [Header("Runtime Info (Read-Only)")]
    public string currentBehavior = "Patrol";
    public float totalStuckTime = 0f;
    public int stuckCount = 0;
    public float firstDetectionTime = -1f;

    public bool HasChasedPlayer { get; private set; }

    private Rigidbody2D rb;
    private SatpamVision vision;
    private SpriteRenderer sr;
    private BTNode rootNode;

    private List<Vector2> currentPath = new List<Vector2>();
    private int pathIdx = 0;
    private float pathTimer = 0f;
    private Vector2 lastGoal;
    private int wpIndex = 0;
    private float investigateTimer = 0f;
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

        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null) col.radius = 0.32f;

        vision = GetComponent<SatpamVision>();
        sr = GetComponent<SpriteRenderer>();
        lastCheckPos = transform.position;

        BuildBehaviorTree();
    }

    private void Start()
    {
        AIMode mode = GameManager.Instance != null ? GameManager.Instance.currentAIMode : AIMode.Hybrid_Demo;
        bool shouldEnable = (mode == AIMode.All_BT_AStar) || (mode == AIMode.Hybrid_Demo && useBTInHybridMode);
        enabled = shouldEnable;
        if (enabled)
        {
            SatpamFSM fsm = GetComponent<SatpamFSM>();
            if (fsm != null) fsm.enabled = false;

            wpIndex = FindNearestWaypoint();
            UpdateColor("Patrol");
            if (GridAStar.Instance == null)
                Debug.LogError("[SatpamBT] GridAStar belum dipasang di GameObject 'Grid' pada scene ini!");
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

    private void BuildBehaviorTree()
    {
        BTSequence chaseSeq = new BTSequence(new List<BTNode>
        {
            new BTCondition(() => vision.CanSeePlayer && vision.PlayerTransform != null),
            new BTAction(ActionChase)
        });

        BTSequence investigateSeq = new BTSequence(new List<BTNode>
        {
            new BTCondition(() => vision.HasLastKnownPos),
            new BTAction(ActionInvestigate)
        });

        BTAction patrolAct = new BTAction(ActionPatrol);

        rootNode = new BTSelector(new List<BTNode> { chaseSeq, investigateSeq, patrolAct });
    }

    private void FixedUpdate()
    {
        if (vision.IsStartled)
        {
            rb.linearVelocity = Vector2.zero;
            vision.facingDirection = vision.StartleLookDir;
            currentBehavior = "Startled";
            UpdateColor("Startled");
            TrackStuckMetric(false);
            return;
        }

        pathTimer -= Time.fixedDeltaTime;
        rootNode.Evaluate();
    }

    private NodeStatus ActionChase()
    {
        if (currentBehavior != "Chase" && GameManager.Instance != null)
            GameManager.Instance.RegisterOutdoorDetection();

        if (firstDetectionTime < 0f)
            firstDetectionTime = Time.timeSinceLevelLoad;

        HasChasedPlayer = true;
        currentBehavior = "Chase";
        investigateTimer = investigateDuration * SearchMult;
        investigateSearchTimer = maxInvestigateSearchTime * SearchMult;
        UpdateColor("Chase");

        FollowAStarTo(vision.PlayerTransform.position, chaseSpeed * SpeedMult);
        return NodeStatus.Running;
    }

    private NodeStatus ActionInvestigate()
    {
        if (currentBehavior != "Investigate")
        {
            investigateTimer = investigateDuration * SearchMult;
            investigateSearchTimer = maxInvestigateSearchTime * SearchMult;
            currentPath.Clear();
            pathTimer = 0f;
        }

        currentBehavior = "Investigate";
        UpdateColor("Investigate");

        investigateSearchTimer -= Time.fixedDeltaTime;
        if (investigateSearchTimer <= 0f)
        {
            vision.HasLastKnownPos = false;
            currentPath.Clear();
            return NodeStatus.Success;
        }

        float dist = Vector2.Distance(rb.position, vision.LastKnownPlayerPos);
        if (dist > 0.65f)
        {
            FollowAStarTo(vision.LastKnownPlayerPos, patrolSpeed * 1.15f * SpeedMult);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            vision.facingDirection = Quaternion.Euler(0, 0, 140f * Time.fixedDeltaTime) * vision.facingDirection;
            investigateTimer -= Time.fixedDeltaTime;
            TrackStuckMetric(false);

            if (investigateTimer <= 0f)
            {
                vision.HasLastKnownPos = false;
                currentPath.Clear();
                return NodeStatus.Success;
            }
        }
        return NodeStatus.Running;
    }

    private NodeStatus ActionPatrol()
    {
        if (HasChasedPlayer)
        {
            HasChasedPlayer = false;
            if (GameManager.Instance != null)
                GameManager.Instance.TriggerHighAlert("Satpam");
        }

        currentBehavior = "Patrol";
        UpdateColor("Patrol");

        if (waypoints == null || waypoints.Length == 0)
        {
            rb.linearVelocity = Vector2.zero;
            TrackStuckMetric(false);
            return NodeStatus.Failure;
        }

        Vector2 target = waypoints[wpIndex].position;
        if (Vector2.Distance(rb.position, target) < 0.7f)
        {
            wpIndex = (wpIndex + 1) % waypoints.Length;
            currentPath.Clear();
            pathTimer = 0f;
            target = waypoints[wpIndex].position;
        }

        FollowAStarTo(target, patrolSpeed * SpeedMult);
        return NodeStatus.Running;
    }

    private void FollowAStarTo(Vector2 goal, float speed)
    {
        bool goalMoved = Vector2.Distance(goal, lastGoal) > 0.5f;
        bool needPath = currentPath == null || currentPath.Count == 0 || pathIdx >= currentPath.Count;

        if (GridAStar.Instance != null && (needPath || (goalMoved && pathTimer <= 0f)))
        {
            var newPath = GridAStar.Instance.FindPath(rb.position, goal);
            if (newPath != null && newPath.Count > 0)
            {
                currentPath = newPath;
                pathIdx = newPath.Count > 1 ? 1 : 0;
                lastGoal = goal;
            }
            pathTimer = pathRefreshInterval;
        }

        Vector2 moveTarget = goal;
        if (currentPath != null && pathIdx < currentPath.Count)
        {
            moveTarget = currentPath[pathIdx];
            if (Vector2.Distance(rb.position, moveTarget) < 0.3f)
            {
                pathIdx++;
                if (pathIdx < currentPath.Count)
                    moveTarget = currentPath[pathIdx];
            }
        }

        Vector2 dir = (moveTarget - rb.position).normalized;
        rb.linearVelocity = dir * speed;
        if (dir.sqrMagnitude > 0.01f)
            vision.facingDirection = dir;

        TrackStuckMetric(speed > 0.1f);
    }

    private void UpdateColor(string state)
    {
        if (sr == null) return;
        sr.color = state switch
        {
            "Patrol" => new Color(0.6f, 0.35f, 0.85f), // Ungu (BT + A*)
            "Chase" => Color.red,                      // Merah menyala
            "Investigate" => Color.yellow,             // Kuning
            "Startled" => Color.cyan,                  // Cyan (kaget sepersekian detik)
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

        if (Vector2.Distance(rb.position, lastCheckPos) < 0.03f)
        {
            stuckTimer += Time.fixedDeltaTime;
            if (stuckTimer >= 0.5f)
            {
                totalStuckTime += Time.fixedDeltaTime;
                if (!wasStuck) { stuckCount++; wasStuck = true; }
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
                Debug.Log("[CAUGHT] Ketangkap Satpam BT+A*!");
        }
    }

    private void OnDrawGizmos()
    {
        if (!enabled || currentPath == null || currentPath.Count < 2) return;
        Gizmos.color = Color.cyan;
        for (int i = pathIdx; i < currentPath.Count - 1; i++)
            Gizmos.DrawLine(currentPath[i], currentPath[i + 1]);
    }
}
