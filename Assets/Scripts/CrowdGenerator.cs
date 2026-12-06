using System.Collections.Generic;
using UnityEngine;

public class CrowdGenerator : MonoBehaviour
{
    [SerializeField] Agent agentPrefab;
    [SerializeField] Transform planeSurface;
    [SerializeField, Min(1)] int agentCount = 50;
    [SerializeField] int maxAttemptsPerAgent = 30;
    [HideInInspector] public int simIndex = -1;

    readonly List<Agent> agents = new List<Agent>();

    float xMin, xMax, zMin, zMax, groundY;

    void Start()
    {
        ComputeSceneLimits();
        Generate();
    }

    void ComputeSceneLimits()
    {
        Bounds b = planeSurface.GetComponent<Collider>().bounds;
        float margin = agentPrefab.radius;       // keep agents fully on the plane
        xMin = b.min.x + margin;  xMax = b.max.x - margin;
        zMin = b.min.z + margin;  zMax = b.max.z - margin;
        groundY = b.max.y;                       // top surface of the cube
        Simulator.GetInstance().SetBounds(xMin, xMax, zMin, zMax);
    }

    void Generate()
    {
        // Unity's cylinder has its pivot in the middle, so lift it by half its height
        CapsuleCollider cap = agentPrefab.GetComponent<CapsuleCollider>();
        float halfHeight = cap.height * 0.5f * agentPrefab.transform.localScale.y;

        for (int i = 0; i < agentCount; i++)
        {
            if (!TryGetFreePosition(out float x, out float z))
            {
                Debug.LogWarning($"Only placed {agents.Count} of {agentCount} agents (no free space).");
                break;
            }

            Vector3 pos = new Vector3(x, groundY + halfHeight, z);
            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            Agent newAgent = Instantiate(agentPrefab, pos, rot, transform);
            newAgent.name = "Agent_" + i;
            agents.Add(newAgent);

            Simulator.GetInstance().AddAgent(newAgent);
        }
    }

    bool TryGetFreePosition(out float x, out float z)
    {
        float minDist = 2f * agentPrefab.radius;
        for (int attempt = 0; attempt < maxAttemptsPerAgent; attempt++)
        {
            x = Random.Range(xMin, xMax);
            z = Random.Range(zMin, zMax);

            bool free = true;
            foreach (Agent a in agents)
            {
                float dx = a.transform.position.x - x;
                float dz = a.transform.position.z - z;
                if (dx * dx + dz * dz < minDist * minDist) { free = false; break; }
            }
            if (free) return true;
        }
        x = z = 0f;
        return false;
    }
}