using UnityEngine;
using System.Collections.Generic;

namespace PathFinding
{
    public class A_Star<TNode, TConnection, TNodeConnection, TGraph, THeuristic>
        : PathFinder<TNode, TConnection, TNodeConnection, TGraph, THeuristic>
        where TNode : Node
        where TConnection : Connection<TNode>
        where TNodeConnection : NodeConnections<TNode, TConnection>
        where TGraph : Graph<TNode, TConnection, TNodeConnection>
        where THeuristic : Heuristic<TNode>
    {
        protected List<TNode> visitedNodes;   // CLOSED nodes, in expansion order
        protected List<TNode> openNodes;      // OPEN nodes when the search ended (for debug)
        protected NodeRecord currentBest;     // closest node to the goal found so far

        // Search limits (<= 0 means unlimited)
        protected int maxNodes;
        protected float maxTime;              // seconds
        protected int maxDepth;

        protected enum NodeRecordCategory { OPEN, CLOSED, UNVISITED };

        protected class NodeRecord
        {
            public NodeRecord() { }

            public TNode node;
            public NodeRecord connection;      // parent record
            public float costSoFar;            // g
            public float estimatedTotalCost;   // f = g + h
            public NodeRecordCategory category;
            public int depth;
        };

        public A_Star(int maxNodes, float maxTime, int maxDepth) : base()
        {
            visitedNodes = new List<TNode>();
            openNodes = new List<TNode>();
            this.maxNodes = maxNodes;
            this.maxTime = maxTime;
            this.maxDepth = maxDepth;
        }

        public virtual List<TNode> getVisitedNodes() { return visitedNodes; }
        public virtual List<TNode> getOpenNodes() { return openNodes; }

        public override List<TNode> findpath(TGraph graph, TNode start, TNode end,
                                             THeuristic heuristic, ref int found)
        {
            List<TNode> path = new List<TNode>();
            visitedNodes.Clear();
            openNodes.Clear();
            found = -1;
            if (start == null || end == null) return path;

            // All records created so far, by node id
            Dictionary<int, NodeRecord> records = new Dictionary<int, NodeRecord>();

            // OPEN: ordered by f, ties broken by id (SortedSet needs a strict order)
            SortedSet<NodeRecord> open = new SortedSet<NodeRecord>(
                Comparer<NodeRecord>.Create((a, b) =>
                {
                    int c = a.estimatedTotalCost.CompareTo(b.estimatedTotalCost);
                    return c != 0 ? c : a.node.getId().CompareTo(b.node.getId());
                }));

            NodeRecord startRec = new NodeRecord
            {
                node = start,
                connection = null,
                costSoFar = 0f,
                estimatedTotalCost = heuristic.estimateCost(start),
                category = NodeRecordCategory.OPEN,
                depth = 0
            };
            records[start.getId()] = startRec;
            open.Add(startRec);
            currentBest = startRec;
            float bestH = startRec.estimatedTotalCost;

            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();

            while (open.Count > 0)
            {
                NodeRecord current = open.Min;

                // Goal test when the node is taken out of OPEN (guarantees optimality)
                if (heuristic.goalReached(current.node))
                {
                    found = 1;
                    FillOpenList(open);
                    return BuildPath(current);
                }

                open.Remove(current);
                current.category = NodeRecordCategory.CLOSED;
                visitedNodes.Add(current.node);

                float h = heuristic.estimateCost(current.node);
                if (h < bestH) { bestH = h; currentBest = current; }

                // Limits: stop and return the partial path to the closest node
                if ((maxNodes > 0 && visitedNodes.Count >= maxNodes) ||
                    (maxTime > 0f && timer.Elapsed.TotalSeconds > maxTime))
                {
                    found = 0;
                    FillOpenList(open);
                    return BuildPath(currentBest);
                }

                if (maxDepth > 0 && current.depth >= maxDepth) continue;

                TNodeConnection conns = graph.getConnections(current.node);
                for (int i = 0; i < conns.Count(); i++)
                {
                    TConnection conn = conns.ElementAt(i);
                    TNode toNode = conn.getToNode();
                    float cost = current.costSoFar + conn.getCost();

                    if (!records.TryGetValue(toNode.getId(), out NodeRecord rec))
                    {
                        rec = new NodeRecord
                        {
                            node = toNode,
                            connection = current,
                            costSoFar = cost,
                            estimatedTotalCost = cost + heuristic.estimateCost(toNode),
                            category = NodeRecordCategory.OPEN,
                            depth = current.depth + 1
                        };
                        records[toNode.getId()] = rec;
                        open.Add(rec);
                    }
                    else if (cost < rec.costSoFar)
                    {
                        // Better path found (in OPEN or CLOSED): update and (re)open.
                        // Remove from OPEN BEFORE changing the key.
                        if (rec.category == NodeRecordCategory.OPEN) open.Remove(rec);

                        rec.costSoFar = cost;
                        rec.estimatedTotalCost = cost + heuristic.estimateCost(toNode);
                        rec.connection = current;
                        rec.depth = current.depth + 1;
                        rec.category = NodeRecordCategory.OPEN;
                        open.Add(rec);
                    }
                }
            }

            // OPEN is empty: goal unreachable
            found = -1;
            return path;
        }

        List<TNode> BuildPath(NodeRecord last)
        {
            List<TNode> path = new List<TNode>();
            for (NodeRecord r = last; r != null; r = r.connection)
                path.Add(r.node);
            path.Reverse();   // start -> goal
            return path;
        }

        void FillOpenList(SortedSet<NodeRecord> open)
        {
            foreach (NodeRecord r in open) openNodes.Add(r.node);
        }
    };
}