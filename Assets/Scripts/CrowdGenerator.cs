using System.Collections.Generic;
using UnityEngine;

public class CrowdGenerator : MonoBehaviour
{
    [SerializeField] Agent agentPrefab;
    [SerializeField] GridManager gridManager;
    [SerializeField, Min(1)] int agentCount = 50;
    [SerializeField] int maxAttemptsPerAgent = 30;

    readonly List<Agent> agents = new List<Agent>();

    void Start()
    {
        Generate();
    }

    void Generate()
    {
        Grid grid = gridManager.grid;
        float cellSize = grid.CellSize;
        float groundY = gridManager.FloorY;

        CapsuleCollider cap = agentPrefab.GetComponent<CapsuleCollider>();
        float halfHeight = cap.height * 0.5f * agentPrefab.transform.localScale.y;

        // Room left inside a cell around the agent's body
        float jitter = Mathf.Max(0f, cellSize * 0.5f - agentPrefab.radius);
        float minDist = 2f * agentPrefab.radius;

        for (int i = 0; i < agentCount; i++)
        {
            if (!TryGetFreePosition(grid, jitter, minDist, out Vector3 p))
            {
                Debug.LogWarning($"Only placed {agents.Count} of {agentCount} agents (no free space).");
                break;
            }

            Vector3 pos = new Vector3(p.x, groundY + halfHeight, p.z);
            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            Agent newAgent = Instantiate(agentPrefab, pos, rot, transform);
            newAgent.name = "Agent_" + i;
            agents.Add(newAgent);
            Simulator.GetInstance().AddAgent(newAgent);
        }
    }

    bool TryGetFreePosition(Grid grid, float jitter, float minDist, out Vector3 result)
    {
        for (int attempt = 0; attempt < maxAttemptsPerAgent; attempt++)
        {
            GridCell cell = grid.GetRandomFreeCell();
            if (cell == null) break;

            Vector3 p = cell.Center + new Vector3(Random.Range(-jitter, jitter), 0f,
                                                  Random.Range(-jitter, jitter));
            bool free = true;
            foreach (Agent a in agents)
            {
                float dx = a.transform.position.x - p.x;
                float dz = a.transform.position.z - p.z;
                if (dx * dx + dz * dz < minDist * minDist) { free = false; break; }
            }
            if (free) { result = p; return true; }
        }
        result = default;
        return false;
    }
}