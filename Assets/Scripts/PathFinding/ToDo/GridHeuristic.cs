using UnityEngine;
using PathFinding;

public class GridHeuristic : Heuristic<GridCell>
{
    public GridHeuristic(GridCell goal) : base(goal)
    {
        goalNode = goal;
    }

    public override float estimateCost(GridCell fromNode)
    {
        float dx = Mathf.Abs(fromNode.Center.x - goalNode.Center.x);
        float dz = Mathf.Abs(fromNode.Center.z - goalNode.Center.z);
        float min = Mathf.Min(dx, dz);
        float max = Mathf.Max(dx, dz);
        // diagonal steps cost sqrt(2) * cellSize, straight steps cost cellSize
        return (Mathf.Sqrt(2f) - 1f) * min + max;
        // Euclidean alternative: return Mathf.Sqrt(dx * dx + dz * dz);
    }

    public override bool goalReached(GridCell node)
    {
        return node.getId() == goalNode.getId();
    }
}