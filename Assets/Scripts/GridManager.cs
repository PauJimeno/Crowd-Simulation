using UnityEngine;
using System.Collections.Generic;
using PathFinding;

public class GridManager : MonoBehaviour
{
    [SerializeField, Min(1)] int numRows = 20;
    [SerializeField, Min(1)] int numColumns = 20;
    [SerializeField, Min(0.1f)] float cellSize = 1f;
    [SerializeField, Range(0f, 1f)] float obstacleProbability = 0.2f;

    [SerializeField] Transform planeSurface;
    [SerializeField] GameObject obstaclePrefab;
    [SerializeField, Min(0.1f)] float obstacleHeight = 1f;

    [SerializeField] bool debug = true;

    [Header("Density")]
    [SerializeField, Min(0f)] float densityWeight = 0.5f;

    [Header("Pathfinding test")]
    [SerializeField] int maxNodes = 0;       // 0 = unlimited
    [SerializeField] float maxTime = 0f;     // seconds, 0 = unlimited
    [SerializeField] int maxDepth = 0;       // 0 = unlimited
    [SerializeField] bool useARA = true;
    [SerializeField, Min(1f)] float initialEpsilon = 3f;
    [SerializeField, Min(0.01f)] float epsilonStep = 0.5f;

    [Header("Agent planner")]
    [SerializeField] bool agentsUseARA = false;

    public Grid grid { get; private set; }

    float floorY;
    GameObject obstaclesRoot;

    // Attributes needed to test path finding (ARA* and A*)
    A_Star<GridCell, CellConnection, GridConnections, Grid, GridHeuristic> astar;
    List<GridCell> testPath = new List<GridCell>();
    GridCell testStart, testGoal;

    // Public attributes and function so each agenbt can call find path from here.
    public static GridManager Instance { get; private set; }
    public float FloorY => floorY;
    A_Star<GridCell, CellConnection, GridConnections, Grid, GridHeuristic> planner;

    public List<GridCell> FindPath(GridCell start, GridCell goal, out int found)
    {
        found = -1;
        GridHeuristic h = new GridHeuristic(goal);
        return planner.findpath(grid, start, goal, h, ref found);
    }

    [ContextMenu("Find Random Path")]
    void FindRandomPath()
    {
        testStart = grid.GetRandomFreeCell();
        testGoal = grid.GetRandomFreeCell();
        if (testStart == null || testGoal == null) return;

        if (useARA) astar = new Grid_ARA_Star(maxNodes, maxTime, maxDepth, initialEpsilon, epsilonStep);
        else        astar = new Grid_A_Star(maxNodes, maxTime, maxDepth);

        int found = -1;
        GridHeuristic h = new GridHeuristic(testGoal);

        float t = Time.realtimeSinceStartup;
        testPath = astar.findpath(grid, testStart, testGoal, h, ref found);
        Debug.Log($"found={found}, path={testPath.Count} cells, " +
                $"{(Time.realtimeSinceStartup - t) * 1000f:F2} ms");

        if (astar is Grid_ARA_Star ara)
        {
            foreach (var it in ara.iterations)
                Debug.Log($"eps={it.epsilon:F2}  cost={it.pathCost:F2}  len={it.pathLength}  " +
                        $"expanded={it.expanded}  {it.timeMs:F2} ms");
            Debug.Log($"optimal proven: {ara.provedOptimal}");
        }
        else
        {
            Debug.Log($"expanded={astar.getVisitedNodes().Count}");
        }
    }

    void Awake()
    {
        Instance = this;
        CellConnection.densityWeight = densityWeight;

        // Floor height: top of the plane's collider (read before resizing; Y doesn't change)
        floorY = planeSurface.GetComponent<Collider>().bounds.max.y;

        float width = numColumns * cellSize;   // along X
        float depth = numRows * cellSize;      // along Z

        // Grid centered on this object's position
        float minX = transform.position.x - width * 0.5f;
        float minZ = transform.position.z - depth * 0.5f;

        // Resize the floor (a cube) to match the grid
        Vector3 s = planeSurface.localScale;
        planeSurface.localScale = new Vector3(width, s.y, depth);
        planeSurface.position = new Vector3(transform.position.x, planeSurface.position.y, transform.position.z);

        grid = new Grid(minX, minZ, numRows, numColumns, cellSize, obstacleProbability, floorY);
        planner = agentsUseARA ? (A_Star<GridCell, CellConnection, GridConnections, Grid, GridHeuristic>)
                          new Grid_ARA_Star(0, 0.002f, 0, 3f, 0.5f)
                        : new Grid_A_Star(0, 0f, 0); // Path finding algorithm Agents will use

        SpawnObstacles();
    }

    void SpawnObstacles()
    {
        if (obstaclesRoot != null) Destroy(obstaclesRoot);
        obstaclesRoot = new GameObject("Obstacles");
        obstaclesRoot.transform.SetParent(transform);

        for (int i = 0; i < grid.getNumNodes(); i++)
        {
            GridCell cell = grid.getNode(i);
            if (!cell.IsOccupied) continue;

            Vector3 pos = cell.Center;
            pos.y = floorY + obstacleHeight * 0.5f;   // sit on the floor (cube pivot is its middle)

            GameObject obstacle = Instantiate(obstaclePrefab, pos, Quaternion.identity, obstaclesRoot.transform);
            obstacle.transform.localScale = new Vector3(cellSize, obstacleHeight, cellSize);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P)) FindRandomPath();          // new random start/goal
        if (Input.GetKeyDown(KeyCode.O)) { useARA = !useARA; Debug.Log("ARA*: " + useARA); }
    }

    void OnDrawGizmos()
    {
        if (!debug || grid == null) return;

        for (int i = 0; i < grid.getNumNodes(); i++)
        {
            GridCell cell = grid.getNode(i);
            Gizmos.color = cell.IsOccupied ? Color.red
             : Color.Lerp(Color.green, Color.yellow, cell.agentCount / 3f);
            Gizmos.DrawWireCube(cell.Center + Vector3.up * 0.02f, new Vector3(cellSize, 0f, cellSize));
            if (!cell.IsOccupied && cell.agentCount > 0)
                Gizmos.DrawCube(cell.Center + Vector3.up * 0.02f,
                                new Vector3(cellSize, 0f, cellSize) * Mathf.Clamp01(cell.agentCount / 4f));
        }
        if (astar != null)
        {
            Gizmos.color = new Color(0.3f, 0.3f, 1f, 0.6f);          // CLOSED
            foreach (GridCell c in astar.getVisitedNodes())
                Gizmos.DrawCube(c.Center + Vector3.up * 0.03f, new Vector3(cellSize, 0f, cellSize) * 0.8f);

            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.6f);          // OPEN
            foreach (GridCell c in astar.getOpenNodes())
                Gizmos.DrawCube(c.Center + Vector3.up * 0.03f, new Vector3(cellSize, 0f, cellSize) * 0.8f);

            Gizmos.color = Color.white;                              // path
            for (int i = 0; i + 1 < testPath.Count; i++)
                Gizmos.DrawLine(testPath[i].Center + Vector3.up * 0.1f, testPath[i + 1].Center + Vector3.up * 0.1f);
        }
    }
}