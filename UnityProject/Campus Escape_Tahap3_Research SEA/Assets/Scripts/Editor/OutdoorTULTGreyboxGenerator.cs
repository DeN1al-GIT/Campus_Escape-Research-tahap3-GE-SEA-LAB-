#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class OutdoorTULTGreyboxGenerator
{
    [MenuItem("Campus Escape/Generate Outdoor TULT Greybox")]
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
        TileBase tileDoor = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_LiftStairs.asset");
        TileBase tileEntry = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_Entry.asset");
        TileBase tileEscape = AssetDatabase.LoadAssetAtPath<TileBase>(basePath + "Tile_Escape.asset");

        if (!tileFloor || !tileWall || !tileObstacle || !tileDoor || !tileEntry || !tileEscape)
        {
            Debug.LogError("Ada file Tile .asset yang belum ketemu di Assets/Tiles/Greybox/!");
            return;
        }

        floorMap.ClearAllTiles();
        wallMap.ClearAllTiles();
        obstacleMap.ClearAllTiles();

        int minX = -28, maxX = 28, minY = -21, maxY = 21;

        // 1. Lantai luar & tembok batas keliling map
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);
                floorMap.SetTile(pos, tileFloor);

                if (x == minX || x == maxX || y == minY || y == maxY)
                    wallMap.SetTile(pos, tileWall);
            }
        }

        // 2. Siluet Gedung TULT (pusat -7, 5, radius 9.4)
        for (int y = -6; y <= 16; y++)
        {
            for (int x = -18; x <= 4; x++)
            {
                float r = Mathf.Sqrt((x + 7f) * (x + 7f) + (y - 5f) * (y - 5f));
                if (r <= 9.4f)
                    wallMap.SetTile(new Vector3Int(x, y, 0), tileWall);
            }
        }

        // Pintu Masuk/Keluar Gedung TULT (Biru)
        for (int x = -9; x <= -5; x++)
        {
            wallMap.SetTile(new Vector3Int(x, -4, 0), null);
            wallMap.SetTile(new Vector3Int(x, -5, 0), null);
            floorMap.SetTile(new Vector3Int(x, -4, 0), tileDoor);
        }

        // 3. Gedung sekitar (kanan TULT, timur atas, kiri-bawah dekat Celah)
        FillRect(wallMap, tileWall, 7, 12, 3, 17);
        FillRect(wallMap, tileWall, 17, 27, -3, 20);
        FillRect(wallMap, tileWall, -21, -17, -13, -5);

        // 4. Area Asrama 1 & 2 (Selatan) dengan lekukan teras depan + celah lorong
        FillRect(wallMap, tileWall, -17, -7, -20, -17);
        wallMap.SetTile(new Vector3Int(-12, -17, 0), null);
        wallMap.SetTile(new Vector3Int(-13, -17, 0), null);

        FillRect(wallMap, tileWall, -3, 7, -20, -17);
        wallMap.SetTile(new Vector3Int(1, -17, 0), null);
        wallMap.SetTile(new Vector3Int(2, -17, 0), null);

        obstacleMap.SetTile(new Vector3Int(-18, -16, 0), tileObstacle);
        obstacleMap.SetTile(new Vector3Int(-5, -18, 0), tileObstacle);
        obstacleMap.SetTile(new Vector3Int(-5, -19, 0), tileObstacle);

        // 5. Parkiran Mobil depan TULT (Obstacles rapi + halaman depan TULT lega)
        FillRect(obstacleMap, tileObstacle, -14, -13, -12, -11);
        FillRect(obstacleMap, tileObstacle, -14, -13, -9, -8);

        FillRect(obstacleMap, tileObstacle, -3, -2, -13, -12);
        FillRect(obstacleMap, tileObstacle, -3, -2, -10, -9);
        FillRect(obstacleMap, tileObstacle, 1, 2, -13, -12);
        FillRect(obstacleMap, tileObstacle, 1, 2, -10, -9);
        FillRect(obstacleMap, tileObstacle, 5, 6, -13, -12);
        FillRect(obstacleMap, tileObstacle, 5, 6, -10, -9);

        // 6. Pos Satpam di persimpangan dekat pintu masuk Parkiran Motor
        FillRect(wallMap, tileWall, 14, 16, -12, -10);
        wallMap.SetTile(new Vector3Int(15, -10, 0), null);
        obstacleMap.SetTile(new Vector3Int(15, -10, 0), tileObstacle);

        // 7. Area Parkiran Motor (Kanan Bawah — terbuka dengan deretan obstacle motor)
        for (int x = 18; x <= 26; x++)
            wallMap.SetTile(new Vector3Int(x, -10, 0), tileWall);

        int[] motorRows = { -13, -16, -19 };
        foreach (int my in motorRows)
        {
            FillRect(obstacleMap, tileObstacle, 17, 20, my, my);
            FillRect(obstacleMap, tileObstacle, 22, 25, my, my);
        }

        // 8. Dua Entry Point (Merah)
        for (int x = 9; x <= 12; x++)
            floorMap.SetTile(new Vector3Int(x, -20, 0), tileEntry);
        for (int x = 13; x <= 15; x++)
            floorMap.SetTile(new Vector3Int(x, 1, 0), tileEntry);

        // 9. Tiga Escape Point (Kuning: Gate I, Gate V, Celah)
        for (int y = -9; y <= -5; y++)
            floorMap.SetTile(new Vector3Int(27, y, 0), tileEscape);
        for (int x = -9; x <= -5; x++)
            floorMap.SetTile(new Vector3Int(x, 20, 0), tileEscape);
        for (int y = -16; y <= -14; y++)
            floorMap.SetTile(new Vector3Int(-27, y, 0), tileEscape);

        floorMap.RefreshAllTiles();
        wallMap.RefreshAllTiles();
        obstacleMap.RefreshAllTiles();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log("Greybox Outdoor TULT (Revisi) berhasil di-generate!");
    }

    private static void FillRect(Tilemap map, TileBase tile, int x0, int x1, int y0, int y1)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                map.SetTile(new Vector3Int(x, y, 0), tile);
    }
}
#endif
