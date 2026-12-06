using System.Collections.Generic;
using UnityEngine;

public class PathManager : MonoBehaviour
{
    public float waypointRadius = 0.3f;     // distance at which a waypoint counts as reached
    public int maxGoalAttempts = 10;        // tries to find a reachable random goal

    readonly List<GridCell> path = new List<GridCell>();
    int index;

    public bool HasPath => index < path.Count;
    public Vector3 CurrentWaypoint => path[index].Center;
    public Vector3 Goal => path.Count > 0 ? path[path.Count - 1].Center : transform.position;
    public float replanInterval = 2f;          // seconds, 0 = never re-plan
    [HideInInspector] public float nextReplanTime;
    GridCell goalCell;

    void Awake()
    {
        AssignNewGoal();
        ScheduleReplan();
    }

    // Advance to the next waypoint (HasPath becomes false after the last one)
    public void NextWaypoint() { index++; }

    // Picks a random reachable goal and computes the path from the agent's current cell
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
        // random factor staggers agents so they don't all re-plan on the same tick
        nextReplanTime = Time.time + replanInterval * Random.Range(0.8f, 1.2f);
    }

    // Same goal, new route from the current cell (uses the current densities).
    // If no route is found, the old one is kept.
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