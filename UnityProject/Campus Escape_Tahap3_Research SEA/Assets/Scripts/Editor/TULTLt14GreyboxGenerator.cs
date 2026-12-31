#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class TULTLt14GreyboxGenerator
{
    [MenuItem("Campus Escape/Generate TULT Lt14 Greybox")]
    public static void Generate()
    {
        Tilemap floorMap = GameObject.Find("Floor")?.GetComponent<Tilemap>();
        Tilemap wallMap = GameObject.Find("Walls")?.GetComponent<Tilemap>();
        Tilemap obstacleMap = GameObject.Find("Obstacles")?.GetComponent<Tilemap>();

        if (floorMap == null || wallMap == null || obstacleMap == null)
        {
            Debug.LogError("Pastikan di Hierarchy ada Tilemap bernama 'Floor', 'Walls', dan 'Obstacles'!");
            return;
        }

        string basePath = "Assets/Tiles/Greybox/";
        TileBase tileFloor = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_Floor.asset");
        TileBase tileWall = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_Wall.asset");
        TileBase tileObstacle = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_Obstacle.asset");
        TileBase tileLift = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_LiftStairs.asset");
        TileBase tileQuest = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_Entry.asset");

        if (!tileFloor || !tileWall || !tileObstacle || !tileLift || !tileQuest)
        {
            Debug.LogError("Ada file Tile .asset yang belum ketemu di Assets/Tiles/Greybox/!");
            return;
        }

        floorMap.ClearAllTiles();
        wallMap.ClearAllTiles();
        obstacleMap.ClearAllTiles();

        // 1. Lantai lingkaran & tembok luar (R = 19, sejajar persis dengan Lt 1)
        for (int y = -20; y <= 20; y++)
        {
            for (int x = -20; x <= 20; x++)
            {
                float r = Mathf.Sqrt(x * x + y * y);
                Vector3Int pos = new Vector3Int(x, y, 0);
                if (r <= 18.4f)
                    floorMap.SetTile(pos, tileFloor);
                else if (r <= 19.6f)
                    wallMap.SetTile(pos, tileWall);
            }
        }

        // 2. Outer Ring: Deretan ruang Class (Utara: 14..164, Selatan: -166..-12)
        float[] northClasses = { 14f, 39f, 64f, 89f, 114f, 139f, 164f };
        for (int i = 0; i < northClasses.Length; i++)
            DrawRadialWall(wallMap, tileWall, northClasses[i], 13.5f, 18.8f);
        for (int i = 0; i < northClasses.Length - 1; i++)
        {
            float mid = (northClasses[i] + northClasses[i + 1]) * 0.5f;
            DrawArcWall(wallMap, tileWall, 13.5f, northClasses[i], northClasses[i + 1], mid, 10f);
        }

        float[] southClasses = { -166f, -140f, -114f, -88f, -62f, -37f, -12f };
        for (int i = 0; i < southClasses.Length; i++)
            DrawRadialWall(wallMap, tileWall, southClasses[i], 13.5f, 18.8f);
        for (int i = 0; i < southClasses.Length - 1; i++)
        {
            float mid = (southClasses[i] + southClasses[i + 1]) * 0.5f;
            DrawArcWall(wallMap, tileWall, 13.5f, southClasses[i], southClasses[i + 1], mid, 10f);
        }

        // 3. Lift & Tangga Darurat (Kanan) + Lift Barang & Tangga Darurat (Kiri)
        for (int y = -2; y <= 3; y++)
        {
            for (int x = 15; x <= 17; x++)
                if (floorMap.HasTile(new Vector3Int(x, y, 0)))
                    floorMap.SetTile(new Vector3Int(x, y, 0), tileLift);

            for (int x = -17; x <= -15; x++)
                if (floorMap.HasTile(new Vector3Int(x, y, 0)))
                    floorMap.SetTile(new Vector3Int(x, y, 0), tileLift);
        }

        // 4. Core Lift Tengah (Blok Atas & Bawah 1-4)
        for (int x = -4; x <= 4; x++)
        {
            wallMap.SetTile(new Vector3Int(x, 4, 0), tileWall);
            wallMap.SetTile(new Vector3Int(x, -4, 0), tileWall);
        }
        wallMap.SetTile(new Vector3Int(-4, 3, 0), tileWall);
        wallMap.SetTile(new Vector3Int(4, 3, 0), tileWall);
        wallMap.SetTile(new Vector3Int(-4, -3, 0), tileWall);
        wallMap.SetTile(new Vector3Int(4, -3, 0), tileWall);

        for (int x = -3; x <= 3; x++)
        {
            floorMap.SetTile(new Vector3Int(x, 3, 0), tileLift);
            floorMap.SetTile(new Vector3Int(x, -3, 0), tileLift);
        }

        // 5. Inner Ring: Deretan Lab melengkung di atas & bawah core Lift
        // Lab Atas (y = 5..8, x = -6..6 dibagi 3 ruang lab)
        for (int x = -6; x <= 6; x++)
        {
            if (x != -4 && x != 0 && x != 4) // bukaan pintu tiap lab
                wallMap.SetTile(new Vector3Int(x, 8, 0), tileWall);
        }
        for (int y = 4; y <= 8; y++)
        {
            wallMap.SetTile(new Vector3Int(-6, y, 0), tileWall);
            wallMap.SetTile(new Vector3Int(-2, y, 0), tileWall);
            wallMap.SetTile(new Vector3Int(2, y, 0), tileWall);
            wallMap.SetTile(new Vector3Int(6, y, 0), tileWall);
        }
        // Lebarin sedikit punggung lift kiri-kanan ke lab
        wallMap.SetTile(new Vector3Int(-5, 4, 0), tileWall);
        wallMap.SetTile(new Vector3Int(5, 4, 0), tileWall);

        // Lab Bawah (y = -8..-5, x = -6..6 dibagi 3 ruang lab)
        for (int x = -6; x <= 6; x++)
        {
            if (x != -4 && x != 0 && x != 4) // bukaan pintu tiap lab
                wallMap.SetTile(new Vector3Int(x, -8, 0), tileWall);
        }
        for (int y = -8; y <= -4; y++)
        {
            wallMap.SetTile(new Vector3Int(-6, y, 0), tileWall);
            wallMap.SetTile(new Vector3Int(-2, y, 0), tileWall);
            wallMap.SetTile(new Vector3Int(2, y, 0), tileWall);
            wallMap.SetTile(new Vector3Int(6, y, 0), tileWall);
        }
        wallMap.SetTile(new Vector3Int(-5, -4, 0), tileWall);
        wallMap.SetTile(new Vector3Int(5, -4, 0), tileWall);

        // 6. Penanda Barang Main Quest ("Barangnya disini" - Lab bawah tengah)
        floorMap.SetTile(new Vector3Int(0, -6, 0), tileQuest);
        floorMap.SetTile(new Vector3Int(0, -5, 0), tileQuest);

        // 7. Beberapa obstacle meja lab/kelas buat cover stealth
        Vector3Int[] obstacles =
        {
            new Vector3Int(-4, 6, 0), new Vector3Int(4, 6, 0),
            new Vector3Int(-4, -6, 0), new Vector3Int(4, -6, 0),
            new Vector3Int(0, 15, 0), new Vector3Int(0, -15, 0)
        };
        foreach (var pos in obstacles)
            obstacleMap.SetTile(pos, tileObstacle);

        floorMap.RefreshAllTiles();
        wallMap.RefreshAllTiles();
        obstacleMap.RefreshAllTiles();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log("Greybox TULT Lantai 14 berhasil di-generate!");
    }

    private static void DrawRadialWall(Tilemap map, TileBase tile, float angleDeg, float rIn, float rOut)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        for (int i = 0; i <= 40; i++)
        {
            float r = Mathf.Lerp(rIn, rOut, i / 40f);
            int x = Mathf.RoundToInt(r * Mathf.Cos(rad));
            int y = Mathf.RoundToInt(r * Mathf.Sin(rad));
            map.SetTile(new Vector3Int(x, y, 0), tile);
        }
    }

    private static void DrawArcWall(Tilemap map, TileBase tile, float r, float deg1, float deg2, float gapCenter, float gapWidth)
    {
        for (int i = 0; i <= 120; i++)
        {
            float deg = Mathf.Lerp(deg1, deg2, i / 120f);
            if (Mathf.Abs(deg - gapCenter) < gapWidth * 0.5f) continue;
            float rad = deg * Mathf.Deg2Rad;
            int x = Mathf.RoundToInt(r * Mathf.Cos(rad));
            int y = Mathf.RoundToInt(r * Mathf.Sin(rad));
            map.SetTile(new Vector3Int(x, y, 0), tile);
        }
    }
}
#endif
