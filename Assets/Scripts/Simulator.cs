using System.Collections.Generic;
using UnityEngine;

public class Simulator : MonoBehaviour
{
    static Simulator _instance;
    public static Simulator Instance => _instance;
    public static Simulator GetInstance()
    {
        if (_instance == null)
            Debug.LogError("No Simulator found in the current scene!");

        return _instance;
    }

    [Header("Mode")]
    [Tooltip("Off: agents just move straight to the waypoint (exercise 3). On: steering forces (exercise 4).")]
    [SerializeField] bool useSteering = true;

    [Header("Steering")]
    [SerializeField] bool doSeek = false;
    [SerializeField] bool doFollowPath = true;
    [SerializeField] bool doAvoidObstacles = true;
    [SerializeField] bool doAvoidAgents = false;
    [SerializeField] float seekWeight = 1f;
    [SerializeField] float followWeight = 1f;
    [SerializeField] float obstacleWeight = 0.7f;
    [SerializeField] float agentWeight = 1f;
    [SerializeField] float lookAhead = 2f;
    [SerializeField] float cellRadiusScale = 0.9f;

    [Header("Path following")]
    [SerializeField] float predictTime = 0.25f;
    [SerializeField] float pathRadius = 0.5f;
    [SerializeField] float pathAhead = 1.2f;

    [Header("Corners")]
    [SerializeField, Range(0.1f, 1f)] float minCornerSpeed = 0.35f;
    [SerializeField] float slowRadius = 2f;

    // Scene limits for plane mode (set by CrowdGenerator)
    float xMin = -10f, xMax = 10f, zMin = -10f, zMax = 10f;

    readonly List<Agent> agents = new List<Agent>();
    readonly List<Agent> pendingRemoval = new List<Agent>();
    bool updating;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    // ---------- Scene limits (plane mode) ----------
    public void SetBounds(float xMin, float xMax, float zMin, float zMax)
    {
        this.xMin = xMin; this.xMax = xMax; this.zMin = zMin; this.zMax = zMax;
    }

    public Vector3 RandomPoint(float y)
    {
        return new Vector3(Random.Range(xMin, xMax), y, Random.Range(zMin, zMax));
    }

    // ---------- Agent management (O(1) add / remove) ----------
    public void AddAgent(Agent a)
    {
        a.simIndex = agents.Count;
        agents.Add(a);
    }

    public void RemoveAgent(Agent a)
    {
        if (updating) { pendingRemoval.Add(a); return; }
        RemoveNow(a);
    }

    void RemoveNow(Agent a)
    {
        int i = a.simIndex;
        if (i < 0) return;
        int last = agents.Count - 1;
        agents[i] = agents[last];
        agents[i].simIndex = i;
        agents.RemoveAt(last);
        if (a.cell != null) { a.cell.agentCount--; a.cell = null; }
        a.simIndex = -1;
    }

    // ---------- Simulation ----------
    void FixedUpdate()
    {
        UpdateSimulation(Time.fixedDeltaTime);
    }

    void UpdateSimulation(float dt)
    {
        GridManager gm = GridManager.Instance;
        bool useGrid = gm != null;
        Grid grid = useGrid ? gm.grid : null;
        float cellSize = useGrid ? grid.CellSize : 1f;

        updating = true;

        for (int i = 0; i < agents.Count; i++)
        {
            Agent a = agents[i];
            PathManager path = a.Path;

            // No grid in the scene: exercise 2 behaviour (random points, no pathfinding)
            if (!useGrid) { PlaneStep(a, path, dt); continue; }

            // Keep per-cell agent counts up to date
            GridCell now = grid.GetCell(a.transform.position);
            if (now != a.cell)
            {
                if (a.cell != null) a.cell.agentCount--;
                if (now != null) now.agentCount++;
                a.cell = now;
            }

            // Periodic re-planning
            if (path.replanInterval > 0f && Time.time >= path.nextReplanTime)
            {
                path.Replan();
                path.ScheduleReplan();
            }

            if (!path.HasPath && !path.AssignNewGoal()) { a.velocity = Vector3.zero; continue; }

            Vector3 pos = a.transform.position;
            Vector3 toWp = Steering.Flat(path.CurrentWaypoint - pos);
            Vector3 seg = Steering.Flat(path.CurrentWaypoint - path.PreviousWaypoint);
            float dist = toWp.magnitude;

            bool reached = dist <= Mathf.Max(path.waypointRadius, a.maxSpeed * dt);
            bool passed = dist < cellSize && Vector3.Dot(toWp, seg) < 0f;
            if (reached || passed)
            {
                path.NextWaypoint();
                if (!path.HasPath && !path.AssignNewGoal()) { a.velocity = Vector3.zero; continue; }
                toWp = Steering.Flat(path.CurrentWaypoint - pos);
                dist = toWp.magnitude;
            }
            Vector3 goalDir = toWp.normalized;

            // Exercise 3: no steering, go straight to the waypoint
            if (!useSteering)
            {
                a.velocity = goalDir * a.maxSpeed;
                continue;
            }

            // Slow down before a sharp turn
            float speedFactor = 1f;
            if (path.TryGetNextWaypoint(out Vector3 next))
            {
                Vector3 nextDir = Steering.Flat(next - path.CurrentWaypoint).normalized;
                float turn = (Vector3.Dot(goalDir, nextDir) + 1f) * 0.5f;
                float cornerSpeed = Mathf.Lerp(minCornerSpeed, 1f, turn);
                speedFactor = Mathf.Lerp(cornerSpeed, 1f, Mathf.Clamp01(dist / slowRadius));
            }

            Vector3 heading = Steering.Flat(a.velocity);
            heading = heading.sqrMagnitude < 0.01f ? goalDir : heading.normalized;

            // ---- Forces ----
            Vector3 force = Vector3.zero;
            if (doSeek)
                force += seekWeight * Steering.Seek(a, path.CurrentWaypoint, speedFactor);
            if (doFollowPath)
                force += followWeight * Steering.FollowPath(a, path, predictTime, pathRadius, pathAhead, speedFactor);

            if (doAvoidObstacles)
            {
                Vector3 avoid = Steering.AvoidObstacles(a, grid, heading, goalDir,
                                                        Mathf.Min(lookAhead, dist), cellRadiusScale);
                float u = Mathf.Clamp01(avoid.magnitude / a.maxForce);
                avoid -= Mathf.Min(0f, Vector3.Dot(avoid, goalDir)) * goalDir;
                force = force * (1f - u) + obstacleWeight * avoid;
            }

            if (doAvoidAgents)
                force += agentWeight * Steering.AvoidAgents(a, agents, heading, goalDir, lookAhead);

            force = Steering.Truncate(force, a.maxForce);
            a.velocity += force / a.Mass * dt;
            a.velocity = Steering.Truncate(a.velocity, a.maxSpeed);
            a.velocity.y = 0f;
        }

        updating = false;

        foreach (Agent a in pendingRemoval) RemoveNow(a);
        pendingRemoval.Clear();
    }

    // Exercise 2: go to a random point, pick a new one when reached
    void PlaneStep(Agent a, PathManager path, float dt)
    {
        Vector3 toGoal = Steering.Flat(path.Goal - a.transform.position);
        float threshold = Mathf.Max(path.goalRadius, a.maxSpeed * dt);   // avoids overshooting
        if (toGoal.magnitude <= threshold)
        {
            path.AssignNewGoal();
            toGoal = Steering.Flat(path.Goal - a.transform.position);
        }
        a.velocity = toGoal.normalized * a.maxSpeed;
    }
}