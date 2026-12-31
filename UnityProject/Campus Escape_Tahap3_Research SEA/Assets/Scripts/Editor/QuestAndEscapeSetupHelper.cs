#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class QuestAndEscapeSetupHelper
{
    [MenuItem("Campus Escape/Setup Quest & Escape (Active Scene)")]
    public static void Setup()
    {
        var scene = EditorSceneManager.GetActiveScene();

        if (scene.name == "TULT_LT14")
        {
            GameObject oldItem = GameObject.Find("MainQuestItem");
            if (oldItem != null) Object.DestroyImmediate(oldItem);

            GameObject item = new GameObject("MainQuestItem");
            item.transform.position = new Vector2(1.5f, -6.5f);
            item.transform.localScale = new Vector3(0.7f, 0.7f, 1f);

            SpriteRenderer sr = item.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Tiles/Greybox/Square_Base.png");
            sr.color = new Color(1f, 0.85f, 0f, 1f); // Emas menyala
            sr.sortingOrder = 4;

            CircleCollider2D col = item.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.6f;

            item.AddComponent<QuestItem>();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("MainQuestItem berhasil dipasang di Lab bawah TULT_LT14!");
        }
        else if (scene.name == "Outdoor_TULT")
        {
            GameObject oldRoot = GameObject.Find("EscapeZones");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);

            GameObject root = new GameObject("EscapeZones");
            CreateEscape(root.transform, "Escape_GateI", new Vector2(27.5f, -7f), new Vector2(1.5f, 5f), "Gate I");
            CreateEscape(root.transform, "Escape_GateV", new Vector2(-7f, 20.5f), new Vector2(5f, 1.5f), "Gate V");
            CreateEscape(root.transform, "Escape_Celah", new Vector2(-27.5f, -15f), new Vector2(1.5f, 3.5f), "Celah");

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("3 EscapeZones (Gate I, Gate V, Celah) berhasil dipasang di Outdoor_TULT!");
        }
        else
        {
            Debug.LogWarning("Jalankan menu ini di scene TULT_LT14 (untuk barang quest) atau Outdoor_TULT (untuk Escape Zones).");
        }
    }

    private static void CreateEscape(Transform parent, string name, Vector2 pos, Vector2 size, string label)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;

        EscapeZone ez = go.AddComponent<EscapeZone>();
        ez.escapeName = label;
    }
}
#endif
