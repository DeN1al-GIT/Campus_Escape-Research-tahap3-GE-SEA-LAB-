#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class TransitionSetupHelper
{
    [MenuItem("Campus Escape/Setup Scene Transitions (Active Scene)")]
    public static void SetupActiveScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string sceneName = scene.name;

        GameObject oldRoot = GameObject.Find("Transitions");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject root = new GameObject("Transitions");

        if (sceneName == "Outdoor_TULT")
        {
            CreateTrigger(root.transform, "Door_To_Lt1", new Vector2(-7f, -4f), new Vector2(4.5f, 1.2f), "TULT_LT1", "from_outdoor");
            CreateSpawn(root.transform, "Spawn_From_Lt1", new Vector2(-7f, -6.5f), "from_lt1");
        }
        else if (sceneName == "TULT_LT1")
        {
            CreateTrigger(root.transform, "Exit_To_Outdoor", new Vector2(2f, -18f), new Vector2(3f, 1.2f), "Outdoor_TULT", "from_lt1");
            CreateSpawn(root.transform, "Spawn_From_Outdoor", new Vector2(-2.5f, -16f), "from_outdoor");

            CreateTrigger(root.transform, "Lift_Top_To_Lt14", new Vector2(0f, 3.3f), new Vector2(6f, 1f), "TULT_LT14", "from_lt1_lift");
            CreateTrigger(root.transform, "Lift_Bottom_To_Lt14", new Vector2(0f, -2.7f), new Vector2(6f, 1f), "TULT_LT14", "from_lt1_lift");
            CreateSpawn(root.transform, "Spawn_From_Lt14_Lift", new Vector2(-3.5f, 0.5f), "from_lt14_lift");

            CreateTrigger(root.transform, "Stairs_Right_To_Lt14", new Vector2(16.5f, 0.5f), new Vector2(2.5f, 5f), "TULT_LT14", "from_lt1_right");
            CreateSpawn(root.transform, "Spawn_From_Lt14_Right", new Vector2(13f, 0.5f), "from_lt14_right");

            CreateTrigger(root.transform, "Stairs_Left_To_Lt14", new Vector2(-16f, 0.5f), new Vector2(2.5f, 5f), "TULT_LT14", "from_lt1_left");
            CreateSpawn(root.transform, "Spawn_From_Lt14_Left", new Vector2(-12.5f, 0.5f), "from_lt14_left");
        }
        else if (sceneName == "TULT_LT14")
        {
            CreateTrigger(root.transform, "Lift_Top_To_Lt1", new Vector2(0f, 3.3f), new Vector2(6f, 1f), "TULT_LT1", "from_lt14_lift");
            CreateTrigger(root.transform, "Lift_Bottom_To_Lt1", new Vector2(0f, -2.7f), new Vector2(6f, 1f), "TULT_LT1", "from_lt14_lift");
            CreateSpawn(root.transform, "Spawn_From_Lt1_Lift", new Vector2(0f, 0.5f), "from_lt1_lift");

            CreateTrigger(root.transform, "Stairs_Right_To_Lt1", new Vector2(16.5f, 0.5f), new Vector2(2.5f, 5f), "TULT_LT1", "from_lt14_right");
            CreateSpawn(root.transform, "Spawn_From_Lt1_Right", new Vector2(13f, 0.5f), "from_lt1_right");

            CreateTrigger(root.transform, "Stairs_Left_To_Lt1", new Vector2(-16f, 0.5f), new Vector2(2.5f, 5f), "TULT_LT1", "from_lt14_left");
            CreateSpawn(root.transform, "Spawn_From_Lt1_Left", new Vector2(-12.5f, 0.5f), "from_lt1_left");
        }
        else
        {
            Debug.LogError($"Scene '{sceneName}' tidak dikenali. Pastikan namanya Outdoor_TULT, TULT_LT1, atau TULT_LT14!");
            Object.DestroyImmediate(root);
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Transitions & SpawnPoints untuk '{sceneName}' berhasil dipasang!");
    }

    private static void CreateTrigger(Transform parent, string name, Vector2 pos, Vector2 size, string targetScene, string spawnID)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;

        SceneTransitionTrigger trigger = go.AddComponent<SceneTransitionTrigger>();
        trigger.targetSceneName = targetScene;
        trigger.targetSpawnID = spawnID;
    }

    private static void CreateSpawn(Transform parent, string name, Vector2 pos, string spawnID)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;

        SpawnPoint sp = go.AddComponent<SpawnPoint>();
        sp.spawnID = spawnID;
    }
}
#endif
