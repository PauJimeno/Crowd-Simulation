using System.Collections.Generic;
using UnityEngine;

public static class Steering
{
    // steering_force = desired_velocity - velocity
    public static Vector3 Seek(Agent a, Vector3 target, float speedFactor = 1f)
    {
        Vector3 toTarget = Flat(target - a.transform.position);
        Vector3 desired = toTarget.normalized * a.maxSpeed * speedFactor;
        return desired - Flat(a.velocity);
    }

    // Obstacle avoidance against the occupied grid cells (each one a circle).
    // Returns a force already scaled by urgency.
    public static Vector3 AvoidObstacles(Agent a, Grid grid, Vector3 heading, Vector3 goalDir,
                                         float lookAhead, float cellRadiusScale = 1f)
    {
        GridCell me = grid.GetCell(a.transform.position);
        if (me == null) return Vector3.zero;

        Vector3 pos = Flat(a.transform.position);
        float cellR = grid.CellSize * 0.5f * cellRadiusScale;
        int range = Mathf.CeilToInt((lookAhead + cellR) / grid.CellSize) + 1;

        float bestAhead = float.MaxValue;
        Vector3 bestAway = Vector3.zero;

        for (int dr = -range; dr <= range; dr++)
            for (int dc = -range; dc <= range; dc++)
            {
                int r = me.Row + dr, c = me.Column + dc;
                if (!grid.InBounds(r, c)) continue;
                GridCell cell = grid.GetCell(r, c);
                if (!cell.IsOccupied) continue;
                Consider(pos, heading, goalDir, lookAhead, a.radius, cell.Center, cellR,
                         ref bestAhead, ref bestAway);
            }
        return bestAway * a.maxForce;
    }

    // Same test with the other agents as circles (basic version)
    public static Vector3 AvoidAgents(Agent a, List<Agent> agents, Vector3 heading, Vector3 goalDir,
                                      float lookAhead)
    {
        Vector3 pos = Flat(a.transform.position);
        float bestAhead = float.MaxValue;
        Vector3 bestAway = Vector3.zero;

        for (int i = 0; i < agents.Count; i++)
        {
            Agent o = agents[i];
            if (o == a) continue;
            Consider(pos, heading, goalDir, lookAhead, a.radius, o.transform.position, o.radius,
                     ref bestAhead, ref bestAway);
        }
        return bestAway * a.maxForce;
    }

    // Is this circle inside the cylinder in front of the agent? Keep the nearest one.
    // bestAway is stored already scaled by urgency (0..1).
    static void Consider(Vector3 pos, Vector3 fwd, Vector3 goalDir, float lookAhead, float agentR,
                         Vector3 center, float obstacleR,
                         ref float bestAhead, ref Vector3 bestAway)
    {
        Vector3 to = Flat(center) - pos;
        float ahead = Vector3.Dot(to, fwd);
        if (ahead < 0f || ahead - obstacleR > lookAhead) return;

        Vector3 lateral = to - fwd * ahead;
        float lat = lateral.magnitude;
        if (lat > agentR + obstacleR) return;

        if (ahead >= bestAhead) return;
        bestAhead = ahead;

        Vector3 dir;
        if (lat > 0.1f) dir = -lateral / lat;
        else
        {
            // dead centre: step to the side the goal is on
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            dir = Vector3.Dot(right, goalDir) >= 0f ? right : -right;
        }
        float urgency = Mathf.Clamp01(1f - Mathf.Max(0f, ahead - obstacleR) / Mathf.Max(lookAhead, 0.01f));
        bestAway = dir * urgency;
    }

    // Path following: steer along the route, free to deviate inside pathRadius
public static Vector3 FollowPath(Agent a, PathManager p, float predictTime,
                                 float pathRadius, float ahead, float speedFactor = 1f)
    {
        IReadOnlyList<GridCell> pts = p.Waypoints;
        int last = pts.Count - 1;
        if (last < 1) return Vector3.zero;

        int first = Mathf.Clamp(p.CurrentIndex - 1, 0, last - 1);   // segment previous -> current waypoint
        int lastSeg = Mathf.Min(first + 2, last - 1);               // look at a few segments only

        Vector3 pos = Flat(a.transform.position);
        Vector3 predicted = pos + Flat(a.velocity) * predictTime;

        // Closest point of the predicted position on the nearby segments
        int bestSeg = first;
        float bestDist = float.MaxValue;
        Vector3 bestPoint = Flat(pts[first].Center);
        for (int s = first; s <= lastSeg; s++)
        {
            Vector3 A = Flat(pts[s].Center);
            Vector3 B = Flat(pts[s + 1].Center);
            Vector3 ab = B - A;
            float t = Mathf.Clamp01(Vector3.Dot(predicted - A, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            Vector3 q = A + ab * t;
            float d = (predicted - q).magnitude;
            if (d < bestDist) { bestDist = d; bestSeg = s; bestPoint = q; }
        }

        // Target: walk "ahead" metres along the polyline from the projected point
        Vector3 carrot = bestPoint;
        int seg = bestSeg;
        float remaining = ahead;
        while (true)
        {
            Vector3 B = Flat(pts[seg + 1].Center);
            float segLeft = (B - carrot).magnitude;
            if (remaining <= segLeft)
            {
                carrot += (B - carrot).normalized * remaining;
                break;
            }
            remaining -= segLeft;
            carrot = B;
            if (seg + 1 >= last) break;      // end of the path
            seg++;
        }

        // Inside the radius: just move along the path. Outside: pull back toward it.
        Vector3 dirFree = carrot - bestPoint;
        Vector3 dirBack = carrot - pos;
        if (dirFree.sqrMagnitude < 1e-4f) dirFree = dirBack;
        float k = Mathf.Clamp01(bestDist / Mathf.Max(pathRadius, 0.01f));
        Vector3 dir = Vector3.Lerp(dirFree.normalized, dirBack.normalized, k);

        Vector3 desired = dir.normalized * a.maxSpeed * speedFactor;
        return desired - Flat(a.velocity);
    }


    // ---- helpers ----
    public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    public static Vector3 Truncate(Vector3 v, float max)
    {
        float size = Mathf.Min(v.magnitude, max);
        return v.normalized * size;
    }


}