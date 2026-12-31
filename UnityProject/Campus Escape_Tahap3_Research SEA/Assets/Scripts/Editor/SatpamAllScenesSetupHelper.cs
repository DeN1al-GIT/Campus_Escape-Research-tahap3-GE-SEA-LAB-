#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class SatpamAllScenesSetupHelper
{
    [MenuItem("Campus Escape/Setup Satpam & A* (Lt14 / Outdoor)")]
    public static void Setup()
    {
        var scene = EditorSceneManager.GetActiveScene();

        // Pastikan GridAStar terpasang di Grid
        GameObject gridObj = GameObject.Find("Grid");
        if (gridObj != null && gridObj.GetComponent<GridAStar>() == null)
            gridObj.AddComponent<GridAStar>();

        GameObject oldRoot = GameObject.Find("Satpam_Group");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject root = new GameObject("Satpam_Group");

        if (scene.name == "TULT_LT14")
        {
            // Satpam 1: Patroli koridor luar melingkar
            Vector2[] ringWps = new Vector2[12];
            for (int i = 0; i < 12; i++)
            {
                float rad = (90f - 30f * i) * Mathf.Deg2Rad;
                ringWps[i] = new Vector2(Mathf.Cos(rad) * 10.8f, Mathf.Sin(rad) * 10.8f);
            }
            CreateSatpam(root.transform, "Satpam_Lt14_Koridor", ringWps, false);

            // Satpam 2: Penjaga sekitar Lab bawah (dekat Main Quest)
            Vector2[] labWps =
            {
                new Vector2(-9f, -9.5f),
                new Vector2(0f, -10.5f),
                new Vector2(9f, -9.5f),
                new Vector2(9f, -2f),
                new Vector2(9f, -9.5f),
                new Vector2(0f, -10.5f)
            };
            CreateSatpam(root.transform, "Satpam_Lt14_Lab", labWps, true);
        }
        else if (scene.name == "Outdoor_TULT")
        {
            // Satpam 1: Patroli Pos Satpam, Parkiran Motor, & jalan Gate I
            Vector2[] posWps =
            {
                new Vector2(12f, -7.5f),
                new Vector2(21f, -7.5f),
                new Vector2(25f, -7.5f),
                new Vector2(17.5f, -11.5f),
                new Vector2(12f, -14.5f)
            };
            CreateSatpam(root.transform, "Satpam_PosSatpam", posWps, false);

            // Satpam 2: Patroli Parkiran Mobil depan TULT & Area Asrama
            Vector2[] parkirWps =
            {
                new Vector2(-11f, -6.5f),
                new Vector2(8.5f, -6.5f),
                new Vector2(8.5f, -15f),
                new Vector2(-15.5f, -15f),
                new Vector2(-15.5f, -6.5f)
            };
            CreateSatpam(root.transform, "Satpam_ParkiranMobil", parkirWps, true);
        }
        else
        {
            Debug.LogWarning("Jalankan menu ini di scene TULT_LT14 atau Outdoor_TULT!");
            Object.DestroyImmediate(root);
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Satpam & GridAStar untuk '{scene.name}' berhasil dipasang!");
    }

    private static void CreateSatpam(Transform parent, string name, Vector2[] points, bool useBTInHybrid)
    {
        GameObject wpParent = new GameObject(name + "_Waypoints");
        wpParent.transform.SetParent(parent);

        Transform[] wps = new Transform[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            GameObject wp = new GameObject($"WP_{i}");
            wp.transform.SetParent(wpParent.transform);
            wp.transform.position = points[i];
            wps[i] = wp.transform;
        }

        GameObject satpam = new GameObject(name);
        satpam.transform.SetParent(parent);
        satpam.transform.position = points[0];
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
        col.radius = 0.32f;

        satpam.AddComponent<SatpamVision>();

        SatpamFSM fsm = satpam.AddComponent<SatpamFSM>();
        fsm.waypoints = wps;
        fsm.useBTInHybridMode = useBTInHybrid;

        SatpamBT bt = satpam.AddComponent<SatpamBT>();
        bt.waypoints = wps;
        bt.useBTInHybridMode = useBTInHybrid;
    }
}
#endif
