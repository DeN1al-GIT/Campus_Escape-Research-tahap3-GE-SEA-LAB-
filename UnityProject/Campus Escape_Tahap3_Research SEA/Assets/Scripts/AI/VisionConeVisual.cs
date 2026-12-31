using UnityEngine;

[RequireComponent(typeof(SatpamVision))]
public class VisionConeVisual : MonoBehaviour
{
    [Header("Visual Settings")]
    [Range(12, 90)] public int rayCount = 48;
    public int sortingOrder = 3;

    public Color patrolColor = new Color(1f, 0.92f, 0.2f, 0.22f);
    public Color alertColor = new Color(1f, 0.55f, 0.1f, 0.30f);
    public Color chaseColor = new Color(1f, 0.15f, 0.15f, 0.36f);

    private SatpamVision vision;
    private Mesh coneMesh;
    private Material coneMat;
    private MeshRenderer meshRenderer;

    private Vector3[] vertices;
    private int[] triangles;

    private void Awake()
    {
        vision = GetComponent<SatpamVision>();

        GameObject coneObj = new GameObject("VisionConeMesh");
        coneObj.transform.SetParent(transform, false);
        coneObj.transform.localPosition = Vector3.zero;
        coneObj.transform.localRotation = Quaternion.identity;
        coneObj.transform.localScale = Vector3.one;

        MeshFilter mf = coneObj.AddComponent<MeshFilter>();
        meshRenderer = coneObj.AddComponent<MeshRenderer>();

        coneMesh = new Mesh { name = "SatpamVisionCone" };
        coneMesh.MarkDynamic();
        mf.mesh = coneMesh;

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        coneMat = new Material(shader);
        coneMat.color = patrolColor;
        meshRenderer.material = coneMat;
        meshRenderer.sortingLayerName = "Default";
        meshRenderer.sortingOrder = sortingOrder;

        AllocateBuffers();
    }

    private void AllocateBuffers()
    {
        vertices = new Vector3[rayCount + 2];
        triangles = new int[rayCount * 3];

        for (int i = 0; i < rayCount; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }
    }

    private void LateUpdate()
    {
        if (vision == null || coneMesh == null) return;

        if (vertices == null || vertices.Length != rayCount + 2)
            AllocateBuffers();

        Vector2 origin = transform.position;
        Vector2 fwd = vision.facingDirection.sqrMagnitude > 0.001f
            ? vision.facingDirection.normalized
            : Vector2.down;

        float baseAngle = Mathf.Atan2(fwd.y, fwd.x) * Mathf.Rad2Deg;
        float halfAngle = vision.viewAngle * 0.5f;
        float angleStep = vision.viewAngle / rayCount;
        float dist = vision.viewDistance;

        vertices[0] = Vector3.zero;

        for (int i = 0; i <= rayCount; i++)
        {
            float currentAngle = baseAngle + halfAngle - (angleStep * i);
            float rad = currentAngle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            float hitDist = dist;
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, dist);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.collider.gameObject == gameObject) continue;
                if (hit.collider.GetComponent<PlayerController>() != null) continue;
                if (hit.collider.GetComponent<SatpamVision>() != null) continue;

                hitDist = hit.distance;
                break;
            }

            Vector3 worldPoint = (Vector3)(origin + dir * hitDist);
            vertices[i + 1] = transform.InverseTransformPoint(worldPoint);
        }

        coneMesh.Clear();
        coneMesh.vertices = vertices;
        coneMesh.triangles = triangles;
        coneMesh.RecalculateBounds();

        Color targetColor = patrolColor;
        if (vision.CanSeePlayer)
            targetColor = chaseColor;
        else if (vision.HasLastKnownPos)
            targetColor = alertColor;

        if (coneMat != null)
            coneMat.color = targetColor;
    }

    private void OnDestroy()
    {
        if (coneMesh != null) Destroy(coneMesh);
        if (coneMat != null) Destroy(coneMat);
    }
}
