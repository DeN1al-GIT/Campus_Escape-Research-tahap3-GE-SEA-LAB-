#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class SatpamLt1SetupHelper
{
    [MenuItem("Campus Escape/Setup Satpam Patroli (TULT_LT1)")]
    public static void Setup()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "TULT_LT1")
        {
            Debug.LogError("Buka scene 'TULT_LT1' dulu sebelum menjalankan menu ini!");
            return;
        }

        GameObject oldRoot = GameObject.Find("Satpam_Group");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject root = new GameObject("Satpam_Group");

        // Satpam 1: Ring Dalam (FSM saat Hybrid_Demo)
        CreateRingSatpam(root.transform, "Satpam_RingDalam", 7.8f, 12, 90f, true);

        // Satpam 2: Ring Luar (BT + A* saat Hybrid_Demo, mulai dari 30° biar nggak spawn-camp pintu masuk)
        CreateRingSatpam(root.transform, "Satpam_RingLuar", 10.8f, 12, 30f, false);

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("2 Satpam (FSM + BT&A*) berhasil dipasang di TULT_LT1!");
    }

    private static void CreateRingSatpam(Transform parent, string name, float radius, int count, float startDeg, bool clockwise)
    {
        GameObject wpParent = new GameObject(name + "_Waypoints");
        wpParent.transform.SetParent(parent);

        Transform[] wps = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            float dir = clockwise ? -1f : 1f;
            float rad = (startDeg + dir * (360f / count) * i) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f);

            GameObject wp = new GameObject($"WP_{i}");
            wp.transform.SetParent(wpParent.transform);
            wp.transform.position = pos;
            wps[i] = wp.transform;
        }

        GameObject satpam = new GameObject(name);
        satpam.transform.SetParent(parent);
        satpam.transform.position = wps[0].position;
        satpam.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

        SpriteRenderer sr = satpam.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Tiles/Greybox/Square_Base.png");
        sr.color = new Color(1f, 0.45f, 0.25f);
        sr.sortingOrder = 5;

        Rigidbody2D rb = satpam.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = satpam.AddComponent<CircleCollider2D>();
        col.radius = 0.45f;

        satpam.AddComponent<SatpamVision>();

        bool isOuter = name.Contains("Luar");

        SatpamFSM fsm = satpam.AddComponent<SatpamFSM>();
        fsm.waypoints = wps;
        fsm.useBTInHybridMode = isOuter;

        SatpamBT bt = satpam.AddComponent<SatpamBT>();
        bt.waypoints = wps;
        bt.useBTInHybridMode = isOuter;
    }
}
#endif
