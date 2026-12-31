using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    public string spawnID;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}
