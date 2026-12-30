#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class TultLt1GreyboxGenerator
{
    [MenuItem("Campus Escape/Generate TULT Lt1 Greybox")]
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
        TileBase tileEntry = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_Entry.asset");
        TileBase tileEscape = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_Escape.asset");

        if (!tileFloor || !tileWall || !tileObstacle || !tileLift || !tileEntry || !tileEscape)
        {
            Debug.LogError("Ada file Tile .asset yang belum ketemu di Assets/Tiles/Greybox/. Cek nama 6 tile-nya!");
            return;
        }

        floorMap.ClearAllTiles();
        wallMap.ClearAllTiles();
        obstacleMap.ClearAllTiles();

        // 1. Lantai lingkaran & tembok luar (R = 19)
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

        // 2. Sekat radial ruangan outer ring
        float[] radialAngles = { -12f, 14f, 65f, 112f, 138f, 164f, -166f, -122f, -60f, -38f };
        foreach (float ang in radialAngles)
            DrawRadialWall(wallMap, tileWall, ang, 13.5f, 18.8f);

        // 3. Dinding dalam ruangan + bukaan pintu
        DrawArcWall(wallMap, tileWall, 13.5f, 112f, 138f, 125f, 12f);    // LAA 1
        DrawArcWall(wallMap, tileWall, 13.5f, 138f, 164f, 151f, 12f);    // LAA 2
        DrawArcWall(wallMap, tileWall, 13.5f, -166f, -122f, -144f, 14f); // Coffee Shop
        DrawArcWall(wallMap, tileWall, 13.5f, -60f, -38f, -49f, 12f);    // Bank
        DrawArcWall(wallMap, tileWall, 13.5f, -38f, -12f, -25f, 14f);    // Canteen
        DrawArcWall(wallMap, tileWall, 13.5f, 65f, 112f, 88f, 24f);      // Open Library

        // 4. Lift & Tangga Darurat (Kanan) + Lift Barang & Tangga Darurat (Kiri)
        for (int y = -2; y <= 3; y++)
        {
            for (int x = 15; x <= 17; x++)
                if (floorMap.HasTile(new Vector3Int(x, y, 0)))
                    floorMap.SetTile(new Vector3Int(x, y, 0), tileLift);

            for (int x = -17; x <= -15; x++)
                if (floorMap.HasTile(new Vector3Int(x, y, 0)))
                    floorMap.SetTile(new Vector3Int(x, y, 0), tileLift);
        }

        // 5. Entrance (Merah) & Exit (Kuning) di Selatan
        for (int x = -4; x <= -2; x++)
        {
            wallMap.SetTile(new Vector3Int(x, -19, 0), null);
            floorMap.SetTile(new Vector3Int(x, -19, 0), tileFloor);
            floorMap.SetTile(new Vector3Int(x, -18, 0), tileEntry);
        }
        for (int x = 1; x <= 3; x++)
        {
            wallMap.SetTile(new Vector3Int(x, -19, 0), null);
            floorMap.SetTile(new Vector3Int(x, -19, 0), tileFloor);
            floorMap.SetTile(new Vector3Int(x, -18, 0), tileEscape);
        }
        wallMap.SetTile(new Vector3Int(0, -18, 0), tileWall);
        wallMap.SetTile(new Vector3Int(0, -17, 0), tileWall);
        obstacleMap.SetTile(new Vector3Int(0, -16, 0), tileObstacle);

        // 6. Core Lift Tengah (Blok Atas & Bawah 1-4)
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

        // 7. Chair di tengah + Gate Lift kiri-kanan + Cover Obstacles
        for (int x = -2; x <= 2; x++)
            obstacleMap.SetTile(new Vector3Int(x, 0, 0), tileObstacle);

        Vector3Int[] obstacles =
        {
            new Vector3Int(-5, 2, 0), new Vector3Int(-5, -2, 0),
            new Vector3Int(5, 2, 0),  new Vector3Int(5, -2, 0),
            new Vector3Int(10, 11, 0), new Vector3Int(11, 11, 0),
            new Vector3Int(12, 7, 0),  new Vector3Int(13, 7, 0),
            new Vector3Int(-11, -10, 0), new Vector3Int(-12, -10, 0),
            new Vector3Int(11, -8, 0), new Vector3Int(12, -8, 0)
        };
        foreach (var pos in obstacles)
            obstacleMap.SetTile(pos, tileObstacle);

        floorMap.RefreshAllTiles();
        wallMap.RefreshAllTiles();
        obstacleMap.RefreshAllTiles();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log("Greybox TULT Lantai 1 berhasil di-generate!");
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
