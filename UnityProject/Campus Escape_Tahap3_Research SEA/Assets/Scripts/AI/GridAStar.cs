using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridAStar : MonoBehaviour
{
    public static GridAStar Instance { get; private set; }

    [Header("Debug")]
    public bool showGridGizmos = false;

    private Tilemap floorMap;
    private Tilemap wallMap;
    private Tilemap obstacleMap;

    private bool[,] walkable;
    private int originX, originY, width, height;

    private class Node
    {
        public int x, y;
        public int g, h;
        public int F => g + h;
        public Node parent;
    }

    private void Awake()
    {
        Instance = this;
        BuildGrid();
    }

    public void BuildGrid()
    {
        floorMap = GameObject.Find("Floor")?.GetComponent<Tilemap>();
        wallMap = GameObject.Find("Walls")?.GetComponent<Tilemap>();
        obstacleMap = GameObject.Find("Obstacles")?.GetComponent<Tilemap>();

        if (floorMap == null)
        {
            Debug.LogError("[GridAStar] Tilemap 'Floor' tidak ditemukan!");
            return;
        }

        floorMap.CompressBounds();
        BoundsInt b = floorMap.cellBounds;
        originX = b.xMin;
        originY = b.yMin;
        width = b.size.x;
        height = b.size.y;

        walkable = new bool[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int cell = new Vector3Int(originX + x, originY + y, 0);
                bool hasFloor = floorMap.HasTile(cell);
                bool hasWall = wallMap != null && wallMap.HasTile(cell);
                bool hasObs = obstacleMap != null && obstacleMap.HasTile(cell);
                walkable[x, y] = hasFloor && !hasWall && !hasObs;
            }
        }
    }

    public List<Vector2> FindPath(Vector2 startWorld, Vector2 goalWorld)
    {
        if (walkable == null || floorMap == null) return null;

        Vector3Int startCell = floorMap.WorldToCell(startWorld);
        Vector3Int goalCell = floorMap.WorldToCell(goalWorld);

        int sx = startCell.x - originX;
        int sy = startCell.y - originY;
        int gx = goalCell.x - originX;
        int gy = goalCell.y - originY;

        if (!TrySnapWalkable(ref sx, ref sy) || !TrySnapWalkable(ref gx, ref gy))
            return null;

        List<Node> openList = new List<Node>();
        bool[,] closed = new bool[width, height];
        Node[,] allNodes = new Node[width, height];

        Node startNode = new Node { x = sx, y = sy, g = 0, h = Heuristic(sx, sy, gx, gy) };
        openList.Add(startNode);
        allNodes[sx, sy] = startNode;

        int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        int[] dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        while (openList.Count > 0)
        {
            // Ambil node dengan nilai F terkecil
            int bestIdx = 0;
            for (int i = 1; i < openList.Count; i++)
            {
                if (openList[i].F < openList[bestIdx].F ||
                   (openList[i].F == openList[bestIdx].F && openList[i].h < openList[bestIdx].h))
                    bestIdx = i;
            }

            Node current = openList[bestIdx];
            openList.RemoveAt(bestIdx);
            closed[current.x, current.y] = true;

            if (current.x == gx && current.y == gy)
                return RetracePath(current);

            for (int i = 0; i < 8; i++)
            {
                int nx = current.x + dx[i];
                int ny = current.y + dy[i];

                if (!IsWalkable(nx, ny) || closed[nx, ny]) continue;

                // Anti corner-cutting untuk gerak diagonal
                if (dx[i] != 0 && dy[i] != 0)
                {
                    if (!IsWalkable(current.x + dx[i], current.y) || !IsWalkable(current.x, current.y + dy[i]))
                        continue;
                }

                int moveCost = (dx[i] != 0 && dy[i] != 0) ? 14 : 10;
                int newG = current.g + moveCost;

                Node neighbor = allNodes[nx, ny];
                if (neighbor == null)
                {
                    neighbor = new Node
                    {
                        x = nx,
                        y = ny,
                        g = newG,
                        h = Heuristic(nx, ny, gx, gy),
                        parent = current
                    };
                    allNodes[nx, ny] = neighbor;
                    openList.Add(neighbor);
                }
                else if (newG < neighbor.g)
                {
                    neighbor.g = newG;
                    neighbor.parent = current;
                }
            }
        }

        return null;
    }

    private List<Vector2> RetracePath(Node endNode)
    {
        List<Vector2> path = new List<Vector2>();
        Node curr = endNode;
        while (curr != null)
        {
            Vector3Int cell = new Vector3Int(originX + curr.x, originY + curr.y, 0);
            path.Add(floorMap.GetCellCenterWorld(cell));
            curr = curr.parent;
        }
        path.Reverse();
        return path;
    }

    private bool IsWalkable(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height && walkable[x, y];
    }

    private bool TrySnapWalkable(ref int x, ref int y)
    {
        x = Mathf.Clamp(x, 0, width - 1);
        y = Mathf.Clamp(y, 0, height - 1);
        if (walkable[x, y]) return true;

        for (int r = 1; r <= 3; r++)
        {
            for (int ox = -r; ox <= r; ox++)
            {
                for (int oy = -r; oy <= r; oy++)
                {
                    if (IsWalkable(x + ox, y + oy))
                    {
                        x += ox;
                        y += oy;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private int Heuristic(int x1, int y1, int x2, int y2)
    {
        int distX = Mathf.Abs(x1 - x2);
        int distY = Mathf.Abs(y1 - y2);
        return 14 * Mathf.Min(distX, distY) + 10 * Mathf.Abs(distX - distY);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGridGizmos || walkable == null || floorMap == null) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 center = floorMap.GetCellCenterWorld(new Vector3Int(originX + x, originY + y, 0));
                Gizmos.color = walkable[x, y] ? new Color(0f, 1f, 0f, 0.25f) : new Color(1f, 0f, 0f, 0.35f);
                Gizmos.DrawCube(center, Vector3.one * 0.85f);
            }
        }
    }
}
