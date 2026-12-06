using UnityEngine;
using PathFinding;

public class GridCell : Node
{
    protected int row, column;
    protected float xMin, xMax, zMin, zMax;
    protected bool occupied;
    protected Vector3 center;

    public int agentCount;   // for the density exercise later

    public GridCell(int i, int row, int column, float xMin, float zMin, float size, float height) : base(i)
    {
        this.row = row;
        this.column = column;
        this.xMin = xMin;
        this.zMin = zMin;
        xMax = xMin + size;
        zMax = zMin + size;
        center = new Vector3(xMin + size * 0.5f, height, zMin + size * 0.5f);
        occupied = false;
    }

    public GridCell(GridCell n) : base(n)
    {
        row = n.row; column = n.column;
        xMin = n.xMin; xMax = n.xMax; zMin = n.zMin; zMax = n.zMax;
        occupied = n.occupied;
        center = n.center;
        agentCount = n.agentCount;
    }

    public void SetOccupied(bool value = true) { occupied = value; }

    public bool IsOccupied => occupied;
    public Vector3 Center => center;
    public int Row => row;
    public int Column => column;
    public float XMin => xMin;
    public float XMax => xMax;
    public float ZMin => zMin;
    public float ZMax => zMax;
}