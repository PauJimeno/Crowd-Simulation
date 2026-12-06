using UnityEngine;
using PathFinding;

public class CellConnection : Connection<GridCell>
{
    // 0 = ignore density. Set once by GridManager.
    public static float densityWeight = 0f;

    public CellConnection(GridCell from, GridCell to) : base(from, to)
    {
        setCost(Vector3.Distance(from.Center, to.Center));   // static base cost
    }

    // Base cost, multiplied by how crowded the destination cell is
    public override float getCost()
    {
        return cost * (1f + densityWeight * toNode.agentCount);
    }
}