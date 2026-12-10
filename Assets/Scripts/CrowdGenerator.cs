using System.Collections.Generic;
using UnityEngine;

public class CrowdGenerator : MonoBehaviour
{
    [SerializeField] Agent agentPrefab;
    [SerializeField] GridManager gridManager;   // leave EMPTY in the plane-only scene (exercise 2)
    [SerializeField] Transform planeSurface;    // used only when Grid Manager is empty
    [SerializeField, Min(1)] int agentCount = 50;
    [SerializeField] int maxAttemptsPerAgent = 30;

    readonly List<Agent> agents = new List<Agent>();

    // plane mode limits
    float xMin, xMax, zMin, zMax;

    void Start()
    {
        Generate();
    }

    void Generate()
    {
        bool useGrid = gridManager != null;
        float groundY;
        float jitter = 0f;

        if (useGrid)
        {
            groundY = gridManager.FloorY;
            jitter = Mathf.Max(0f, gridManager.grid.CellSize * 0.5f - agentPrefab.radius);
        }
        else
        {
            Bounds b = planeSurface.GetComponent<Collider>().bounds;
            float m = agentPrefab.radius;
            xMin = b.min.x + m; xMax = b.max.x - m;
            zMin = b.min.z + m; zMax = b.max.z - m;
            groundY = b.max.y;
            // goals use the same limits (set BEFORE agents are created)
            Simulator.GetInstance().SetBounds(xMin, xMax, zMin, zMax);
        }

        CapsuleCollider cap = agentPrefab.GetComponent<CapsuleCollider>();
        float halfHeight = cap.height * 0.5f * agentPrefab.transform.localScale.y;
        float minDist = 2f * agentPrefab.radius;

        for (int i = 0; i < agentCount; i++)
        {
            if (!TryGetFreePosition(useGrid, jitter, minDist, out Vector3 p))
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

    bool TryGetFreePosition(bool useGrid, float jitter, float minDist, out Vector3 result)
    {
        for (int attempt = 0; attempt < maxAttemptsPerAgent; attempt++)
        {
            Vector3 p;
            if (useGrid)
            {
                GridCell cell = gridManager.grid.GetRandomFreeCell();
                if (cell == null) break;
                p = cell.Center + new Vector3(Random.Range(-jitter, jitter), 0f, Random.Range(-jitter, jitter));
            }
            else
            {
                p = new Vector3(Random.Range(xMin, xMax), 0f, Random.Range(zMin, zMax));
            }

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