using UnityEngine;
using System.Collections.Generic;
using PathFinding;

public class Grid : FiniteGraph<GridCell, CellConnection, GridConnections>
{
    protected float xMin, xMax, zMin, zMax;
    protected float gridHeight;
    protected float sizeOfCell;
    protected int numCells;
    protected int numRows;
    protected int numColumns;

    public int NumRows => numRows;
    public int NumColumns => numColumns;
    public float CellSize => sizeOfCell;

public Grid(float minX, float minZ, int numRows, int numColumns, float cellSize,
            float obstacleProbability, float height = 0f) : base()
{
    this.numRows = numRows;
    this.numColumns = numColumns;
    this.sizeOfCell = cellSize;
    this.gridHeight = height;
    numCells = numRows * numColumns;

    xMin = minX;
    zMin = minZ;
    xMax = xMin + numColumns * cellSize;
    zMax = zMin + numRows * cellSize;

    // Single pass, row by row. Only already-created cells are looked at.
    for (int r = 0; r < numRows; r++)
    {
        for (int c = 0; c < numColumns; c++)
        {
            GridCell cell = new GridCell(r * numColumns + c, r, c,
                                         xMin + c * cellSize, zMin + r * cellSize,
                                         cellSize, height);
            if (Random.Range(0f, 1f) <= obstacleProbability)
                cell.SetOccupied();

            nodes.Add(cell);
            connections.Add(new GridConnections());   // keeps id == index (empty for obstacles)

            if (cell.IsOccupied) continue;            // obstacles create no connections

            GridCell left    = c > 0           ? GetCell(r, c - 1)     : null;
            GridCell top     = r > 0           ? GetCell(r - 1, c)     : null;
            GridCell topLeft = (r > 0 && c > 0) ? GetCell(r - 1, c - 1) : null;

            bool leftFree    = left    != null && !left.IsOccupied;
            bool topFree     = top     != null && !top.IsOccupied;
            bool topLeftFree = topLeft != null && !topLeft.IsOccupied;

            // Cardinal links
            if (leftFree) Connect(cell, left);
            if (topFree)  Connect(cell, top);

            // Diagonal current <-> topLeft (corners: left and top must be free)
            if (topLeftFree && leftFree && topFree)
                Connect(cell, topLeft);

            // Anti-diagonal left <-> top (corners: current and topLeft must be free)
            if (leftFree && topFree && topLeftFree)
                Connect(left, top);
        }
    }
}

// Adds the edge in both directions
void Connect(GridCell a, GridCell b)
{
    connections[a.getId()].Add(new CellConnection(a, b));
    connections[b.getId()].Add(new CellConnection(b, a));
}

    public bool InBounds(int row, int col)
    {
        return row >= 0 && row < numRows && col >= 0 && col < numColumns;
    }

    public GridCell GetCell(int row, int col)
    {
        return nodes[row * numColumns + col];
    }

    // Returns null if the position is outside the grid
    public GridCell GetCell(Vector3 worldPos)
    {
        int col = Mathf.FloorToInt((worldPos.x - xMin) / sizeOfCell);
        int row = Mathf.FloorToInt((worldPos.z - zMin) / sizeOfCell);
        if (!InBounds(row, col)) return null;
        return GetCell(row, col);
    }

    // Random free cell (null if the grid is fully blocked)
    public GridCell GetRandomFreeCell()
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            GridCell c = nodes[Random.Range(0, numCells)];
            if (!c.IsOccupied) return c;
        }
        // Fallback: collect free cells
        List<GridCell> free = nodes.FindAll(n => !n.IsOccupied);
        return free.Count > 0 ? free[Random.Range(0, free.Count)] : null;
    }
}