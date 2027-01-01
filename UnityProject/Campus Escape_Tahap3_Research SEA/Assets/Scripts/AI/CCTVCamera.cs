using UnityEngine;

public class CCTVCamera : MonoBehaviour
{
    [Header("Detection & Range")]
    [Tooltip("Jarak player agar mini-cutscene ruang CCTV (Idle) muncul di pojok kanan atas")]
    public float activationRange = 11f;
    public float viewDistance = 6.5f;
    [Range(15f, 120f)] public float viewAngle = 55f;
    public float alertCooldown = 6f;

    [Header("Auto Sweep (Gerak Kiri-Kanan)")]
    public Vector2 baseDirection = Vector2.down;
    public float sweepAngle = 45f;
    public float sweepSpeed = 1.1f;

    [Header("Visual Cone")]
    public int coneSegments = 24;
    public Color idleConeColor = new Color(0.2f, 0.9f, 1f, 0.22f);
    public Color alertConeColor = new Color(1f, 0.15f, 0.15f, 0.35f);

    private Transform playerTransform;
    private Vector2 currentFacing = Vector2.down;
    private float cooldownTimer = 0f;
    private bool isSpotting = false;

    private Mesh coneMesh;
    private MeshRenderer coneRenderer;

    private void Awake()
    {
        currentFacing = baseDirection.sqrMagnitude > 0.01f ? baseDirection.normalized : Vector2.down;
        CreateConeVisual();
    }

    private void OnDisable()
    {
        if (CCTVMonitorUI.Instance != null)
            CCTVMonitorUI.Instance.SetCameraInRange(this, false);
    }

    private void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (playerTransform == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
        }

        Vector2 baseDir = baseDirection.sqrMagnitude > 0.01f ? baseDirection.normalized : Vector2.down;
        float offsetAngle = Mathf.Sin(Time.time * sweepSpeed) * sweepAngle;
        currentFacing = (Quaternion.Euler(0, 0, offsetAngle) * baseDir).normalized;

        bool inRange = playerTransform != null &&
                       Vector2.Distance(transform.position, playerTransform.position) <= activationRange;
        CCTVMonitorUI.GetOrCreate().SetCameraInRange(this, inRange);

        isSpotting = false;
        if (Time.timeSinceLevelLoad >= 1.8f && CheckLineOfSight())
        {
            isSpotting = true;
            if (cooldownTimer <= 0f)
            {
                cooldownTimer = alertCooldown;
                Vector2 spottedPos = playerTransform.position;

                if (GameManager.Instance != null)
                    GameManager.Instance.RegisterOutdoorDetection();

                CCTVMonitorUI.GetOrCreate().TriggerSpottedSequence(() =>
                {
                    BroadcastToSatpam(spottedPos);
                });
            }
        }

        UpdateConeMesh();
    }

    private void BroadcastToSatpam(Vector2 spottedPos)
    {
        SatpamVision[] allSatpam = FindObjectsByType<SatpamVision>(FindObjectsSortMode.None);
        foreach (SatpamVision satpam in allSatpam)
        {
            satpam.ReceiveCCTVAlert(spottedPos);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowTempMessage("Terekam CCTV! Satpam patroli dipanggil ke lokasimu!", 3.5f);
        }
    }

    private bool CheckLineOfSight()
    {
        if (playerTransform == null) return false;

        Vector2 origin = transform.position;
        Vector2 toPlayer = (Vector2)playerTransform.position - origin;
        float dist = toPlayer.magnitude;

        if (dist > viewDistance) return false;

        Vector2 dir = toPlayer.normalized;
        if (Vector2.Angle(currentFacing, dir) > viewAngle * 0.5f) return false;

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

    private void CreateConeVisual()
    {
        GameObject coneObj = new GameObject("CCTVConeVisual");
        coneObj.transform.SetParent(transform, false);

        MeshFilter mf = coneObj.AddComponent<MeshFilter>();
        coneRenderer = coneObj.AddComponent<MeshRenderer>();

        coneMesh = new Mesh();
        mf.mesh = coneMesh;

        Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        coneRenderer.material = new Material(sh);
        coneRenderer.sortingOrder = 3;
    }

    private void UpdateConeMesh()
    {
        if (coneMesh == null || coneRenderer == null) return;

        coneRenderer.material.color = isSpotting ? alertConeColor : idleConeColor;

        int vertCount = coneSegments + 2;
        Vector3[] verts = new Vector3[vertCount];
        int[] tris = new int[coneSegments * 3];

        verts[0] = Vector3.zero;
        float halfAngle = viewAngle * 0.5f;
        float step = viewAngle / coneSegments;
        Vector2 origin = transform.position;

        for (int i = 0; i <= coneSegments; i++)
        {
            float angle = -halfAngle + (step * i);
            Vector2 dir = (Quaternion.Euler(0, 0, angle) * currentFacing).normalized;
            float hitDist = viewDistance;

            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, viewDistance);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.collider.gameObject == gameObject) continue;
                if (hit.collider.GetComponent<PlayerController>() != null) continue;

                hitDist = hit.distance;
                break;
            }

            verts[i + 1] = (Vector3)(dir * hitDist);

            if (i < coneSegments)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
        }

        coneMesh.Clear();
        coneMesh.vertices = verts;
        coneMesh.triangles = tris;
        coneMesh.RecalculateBounds();
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position;
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.4f);
        Gizmos.DrawWireSphere(origin, activationRange);

        Vector2 dir = baseDirection.sqrMagnitude > 0.01f ? baseDirection.normalized : Vector2.down;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, origin + (Vector3)(dir * viewDistance));
    }
}
