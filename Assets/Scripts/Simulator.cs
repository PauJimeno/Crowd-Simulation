using System.Collections.Generic;
using UnityEngine;

public class Simulator : MonoBehaviour
{
    static Simulator _instance;
    public static Simulator Instance => _instance;
    public static Simulator GetInstance()
    {
        if (_instance == null)
        {
            GameObject go = new GameObject("Simulator");
            _instance = go.AddComponent<Simulator>();
        }
        return _instance;
    }

    [Header("Steering")]
    [SerializeField] bool doSeek = false;
    [SerializeField] bool doAvoidObstacles = true;
    [SerializeField] bool doAvoidAgents = false;
    [SerializeField] float seekWeight = 1f;
    [SerializeField] float obstacleWeight = 0.7f;
    [SerializeField] float agentWeight = 0.5f;
    [SerializeField] float lookAhead = 1.5f;
    [SerializeField] float cellRadiusScale = 1.1f;

    [Header("Corners")]
    [SerializeField, Range(0.1f, 1f)] float minCornerSpeed = 0.35f;  // speed factor at a U-turn
    [SerializeField] float slowRadius = 2f;                          // start slowing this close to a corner

    [Header("Path following")]
    [SerializeField] bool doFollowPath = true;
    [SerializeField] float followWeight = 1f;
    [SerializeField] float predictTime = 0.25f;   // seconds of prediction
    [SerializeField] float pathRadius = 0.5f;     // free deviation around the route
    [SerializeField] float pathAhead = 1.2f;      // metres ahead on the route to aim at

    readonly List<Agent> agents = new List<Agent>();
    readonly List<Agent> pendingRemoval = new List<Agent>();
    bool updating;

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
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
        if (GridManager.Instance == null) return;
        Grid grid = GridManager.Instance.grid;
        float cellSize = grid.CellSize;

        updating = true;

        for (int i = 0; i < agents.Count; i++)
        {
            Agent a = agents[i];
            PathManager path = a.Path;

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

            // Make sure there's a route
            if (!path.HasPath && !path.AssignNewGoal()) { a.velocity = Vector3.zero; continue; }

            Vector3 pos = a.transform.position;
            Vector3 toWp = Steering.Flat(path.CurrentWaypoint - pos);
            Vector3 seg = Steering.Flat(path.CurrentWaypoint - path.PreviousWaypoint);
            float dist = toWp.magnitude;

            bool reached = dist <= Mathf.Max(path.waypointRadius, a.maxSpeed * dt);
            bool passed = dist < cellSize && Vector3.Dot(toWp, seg) < 0f;   // crossed the waypoint
            if (reached || passed)
            {
                path.NextWaypoint();
                if (!path.HasPath && !path.AssignNewGoal()) { a.velocity = Vector3.zero; continue; }
                toWp = Steering.Flat(path.CurrentWaypoint - pos);
                dist = toWp.magnitude;
            }
            Vector3 goalDir = toWp.normalized;

            // Slow down before a sharp turn (1 = straight on, -1 = U-turn)
            float speedFactor = 1f;
            if (path.TryGetNextWaypoint(out Vector3 next))
            {
                Vector3 nextDir = Steering.Flat(next - path.CurrentWaypoint).normalized;
                float turn = (Vector3.Dot(goalDir, nextDir) + 1f) * 0.5f;     // 0..1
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
                float u = Mathf.Clamp01(avoid.magnitude / a.maxForce);         // threat urgency 0..1
                avoid -= Mathf.Min(0f, Vector3.Dot(avoid, goalDir)) * goalDir; // never push against the goal
                force = force * (1f - u) + obstacleWeight * avoid;             // seek fades as threat nears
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
}