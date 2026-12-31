using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class EscapeZone : MonoBehaviour
{
    public string escapeName = "Gate I";

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || GameManager.Instance == null) return;

        if (GameManager.Instance.hasQuestItem)
            GameManager.Instance.TriggerWin(escapeName);
        else
            GameManager.Instance.ShowTempMessage("Ambil barang di TULT Lantai 14 dulu!");
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col == null) return;
        Gizmos.color = new Color(1f, 0.85f, 0f, 0.4f);
        Gizmos.DrawCube(transform.position + (Vector3)col.offset, col.size);
    }
}
