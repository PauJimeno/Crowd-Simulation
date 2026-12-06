using UnityEngine;
using System.Collections.Generic;

namespace PathFinding
{
    public class ARA_Star<TNode, TConnection, TNodeConnection, TGraph, THeuristic>
        : A_Star<TNode, TConnection, TNodeConnection, TGraph, THeuristic>
        where TNode : Node
        where TConnection : Connection<TNode>
        where TNodeConnection : NodeConnections<TNode, TConnection>
        where TGraph : Graph<TNode, TConnection, TNodeConnection>
        where THeuristic : Heuristic<TNode>
    {
        public class IterationInfo
        {
            public float epsilon;
            public float pathCost;
            public int pathLength;
            public int expanded;     // nodes expanded in this iteration
            public float timeMs;     // time of this iteration
        }

        public float initialEpsilon;
        public float epsilonStep;
        public List<IterationInfo> iterations = new List<IterationInfo>();
        public bool provedOptimal { get; private set; }   // true if it reached epsilon = 1

        public ARA_Star(int maxNodes, float maxTime, int maxDepth,
                        float initialEpsilon = 3f, float epsilonStep = 0.5f)
            : base(maxNodes, maxTime, maxDepth)
        {
            this.initialEpsilon = initialEpsilon;
            this.epsilonStep = epsilonStep;
        }

        public override List<TNode> findpath(TGraph graph, TNode start, TNode end,
                                             THeuristic heuristic, ref int found)
        {
            visitedNodes.Clear();
            openNodes.Clear();
            iterations.Clear();
            provedOptimal = false;
            found = -1;

            List<TNode> bestPath = new List<TNode>();
            if (start == null || end == null) return bestPath;

            var records = new Dictionary<int, NodeRecord>();
            var closed = new HashSet<int>();            // CLOSED of the current iteration
            var incons = new HashSet<NodeRecord>();     // INCONS of the current iteration
            var open = new SortedSet<NodeRecord>(Comparer<NodeRecord>.Create((a, b) =>
            {
                int c = a.estimatedTotalCost.CompareTo(b.estimatedTotalCost);
                return c != 0 ? c : a.node.getId().CompareTo(b.node.getId());
            }));

            float eps = Mathf.Max(1f, initialEpsilon);

            NodeRecord startRec = new NodeRecord
            {
                node = start, connection = null, costSoFar = 0f,
                estimatedTotalCost = eps * heuristic.estimateCost(start),
                category = NodeRecordCategory.OPEN, depth = 0
            };
            records[start.getId()] = startRec;
            open.Add(startRec);

            NodeRecord goalRec = heuristic.goalReached(start) ? startRec : null;

            System.Diagnostics.Stopwatch total = System.Diagnostics.Stopwatch.StartNew();
            int totalExpanded = 0;
            bool aborted = false;

            while (true)
            {
                // ---------- ImprovePath ----------
                var iter = new IterationInfo { epsilon = eps };
                System.Diagnostics.Stopwatch it = System.Diagnostics.Stopwatch.StartNew();
                visitedNodes.Clear();

                while (open.Count > 0 &&
                       (goalRec == null || goalRec.costSoFar > open.Min.estimatedTotalCost))
                {
                    if ((maxNodes > 0 && totalExpanded >= maxNodes) ||
                        (maxTime > 0f && total.Elapsed.TotalSeconds > maxTime))
                    {
                        aborted = true;
                        break;
                    }

                    NodeRecord cur = open.Min;
                    open.Remove(cur);
                    cur.category = NodeRecordCategory.CLOSED;
                    closed.Add(cur.node.getId());
                    visitedNodes.Add(cur.node);
                    iter.expanded++;
                    totalExpanded++;

                    TNodeConnection conns = graph.getConnections(cur.node);
                    for (int i = 0; i < conns.Count(); i++)
                    {
                        TConnection conn = conns.ElementAt(i);
                        TNode to = conn.getToNode();
                        int id = to.getId();
                        float cost = cur.costSoFar + conn.getCost();

                        if (!records.TryGetValue(id, out NodeRecord rec))
                        {
                            rec = new NodeRecord
                            {
                                node = to, connection = cur, costSoFar = cost,
                                estimatedTotalCost = cost + eps * heuristic.estimateCost(to),
                                category = NodeRecordCategory.OPEN, depth = cur.depth + 1
                            };
                            records[id] = rec;
                            open.Add(rec);
                            if (heuristic.goalReached(to)) goalRec = rec;
                        }
                        else if (cost < rec.costSoFar)
                        {
                            // remove from OPEN BEFORE changing its key
                            if (rec.category == NodeRecordCategory.OPEN) open.Remove(rec);

                            rec.costSoFar = cost;
                            rec.connection = cur;
                            rec.depth = cur.depth + 1;

                            if (closed.Contains(id))
                            {
                                rec.category = NodeRecordCategory.CLOSED;
                                incons.Add(rec);               // wait for the next iteration
                            }
                            else
                            {
                                rec.estimatedTotalCost = cost + eps * heuristic.estimateCost(to);
                                rec.category = NodeRecordCategory.OPEN;
                                open.Add(rec);
                            }
                        }
                    }
                }

                if (aborted) break;                       // keep the last complete solution
                if (goalRec == null) { found = -1; break; }   // goal unreachable

                // ---------- Publish this solution ----------
                bestPath = BuildPathFrom(goalRec);
                iter.pathCost = goalRec.costSoFar;
                iter.pathLength = bestPath.Count;
                iter.timeMs = (float)it.Elapsed.TotalMilliseconds;
                iterations.Add(iter);

                if (eps <= 1f) { provedOptimal = true; break; }

                // ---------- Decrease epsilon and prepare the next iteration ----------
                eps = Mathf.Max(1f, eps - epsilonStep);

                var pending = new List<NodeRecord>(open);
                pending.AddRange(incons);
                open.Clear();
                incons.Clear();
                closed.Clear();
                foreach (NodeRecord r in pending)
                {
                    r.estimatedTotalCost = r.costSoFar + eps * heuristic.estimateCost(r.node);
                    r.category = NodeRecordCategory.OPEN;
                    open.Add(r);
                }
            }

            foreach (NodeRecord r in open) openNodes.Add(r.node);

            if (bestPath.Count > 0) found = 1;            // a path exists (see provedOptimal)
            else if (goalRec == null && !aborted) found = -1;
            else found = 0;                               // limit hit before any solution
            return bestPath;
        }

        List<TNode> BuildPathFrom(NodeRecord last)
        {
            List<TNode> path = new List<TNode>();
            for (NodeRecord r = last; r != null; r = r.connection) path.Add(r.node);
            path.Reverse();
            return path;
        }
    }
}