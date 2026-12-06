using System.Collections.Generic;
using UnityEngine;

public class PathManager : MonoBehaviour
{
    public float waypointRadius = 0.6f;          // about 0.3 x cell size
    public int maxGoalAttempts = 10;
    public float replanInterval = 2f;            // seconds, 0 = never re-plan
    [HideInInspector] public float nextReplanTime;

    public IReadOnlyList<GridCell> Waypoints => path;
    public int CurrentIndex => index;

    readonly List<GridCell> path = new List<GridCell>();
    int index;
    GridCell goalCell;

    public bool HasPath => index < path.Count;
    public Vector3 CurrentWaypoint => path[index].Center;
    public Vector3 PreviousWaypoint => path[Mathf.Max(index - 1, 0)].Center;
    public Vector3 Goal => path.Count > 0 ? path[path.Count - 1].Center : transform.position;

    void Awake()
    {
        AssignNewGoal();
        ScheduleReplan();
    }

    public void NextWaypoint() { index++; }

    // Waypoint after the current one, if any (used to slow down before corners)
    public bool TryGetNextWaypoint(out Vector3 p)
    {
        if (index + 1 < path.Count) { p = path[index + 1].Center; return true; }
        p = default;
        return false;
    }

    public bool AssignNewGoal()
    {
        path.Clear();
        index = 0;

        GridManager gm = GridManager.Instance;
        GridCell start = gm.grid.GetCell(transform.position);
        if (start == null || start.IsOccupied) return false;

        for (int i = 0; i < maxGoalAttempts; i++)
        {
            GridCell goal = gm.grid.GetRandomFreeCell();
            if (goal == null || goal == start) continue;

            List<GridCell> p = gm.FindPath(start, goal, out int found);
            if (found > 0 && p.Count > 1)
            {
                path.AddRange(p);
                index = 1;              // path[0] is the cell the agent is already in
                goalCell = goal;
                return true;
            }
        }
        return false;
    }

    public void ScheduleReplan()
    {
        nextReplanTime = Time.time + replanInterval * Random.Range(0.8f, 1.2f);
    }

    // Same goal, new route from the current cell. Keeps the old route if none is found.
    public bool Replan()
    {
        if (goalCell == null) return false;
        GridManager gm = GridManager.Instance;
        GridCell start = gm.grid.GetCell(transform.position);
        if (start == null || start.IsOccupied || start == goalCell) return false;

        List<GridCell> p = gm.FindPath(start, goalCell, out int found);
        if (found <= 0 || p.Count < 2) return false;

        path.Clear();
        path.AddRange(p);
        index = 1;
        return true;
    }

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || path.Count == 0) return;
        Gizmos.color = Color.yellow;
        Vector3 up = Vector3.up * 0.2f;
        Vector3 prev = transform.position;
        for (int i = index; i < path.Count; i++)
        {
            Gizmos.DrawLine(prev + up, path[i].Center + up);
            prev = path[i].Center;
        }
        Gizmos.DrawWireSphere(Goal + up, 0.3f);
    }
}