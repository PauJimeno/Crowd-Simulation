using PathFinding;

public class Grid_ARA_Star : ARA_Star<GridCell, CellConnection, GridConnections, Grid, GridHeuristic>
{
    public Grid_ARA_Star(int maxNodes, float maxTime, int maxDepth,
                         float initialEpsilon = 3f, float epsilonStep = 0.5f)
        : base(maxNodes, maxTime, maxDepth, initialEpsilon, epsilonStep) { }
}