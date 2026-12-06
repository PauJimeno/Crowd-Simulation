using System.Collections.Generic;
using UnityEngine;

public class Simulator : MonoBehaviour
{
    static Simulator _instance;
    public static Simulator Instance => _instance;           // null-safe access (e.g. on quit)
    public static Simulator GetInstance()
    {
        if (_instance == null)
        {
            GameObject go = new GameObject("Simulator");
            _instance = go.AddComponent<Simulator>();
        }
        return _instance;
    }

    // Scene limits (set by CrowdGenerator)
    float xMin = -10f, xMax = 10f, zMin = -10f, zMax = 10f;

    readonly List<Agent> agents = new List<Agent>();
    readonly List<Agent> pendingRemoval = new List<Agent>();
    bool updating;

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
    }

    // ---------- Scene limits ----------
    public void SetBounds(float xMin, float xMax, float zMin, float zMax)
    {
        this.xMin = xMin; this.xMax = xMax; this.zMin = zMin; this.zMax = zMax;
    }

    public Vector3 RandomPoint(float y)
    {
        return new Vector3(Random.Range(xMin, xMax), y, Random.Range(zMin, zMax));
    }

    // ---------- Agent management (O(1) add / remove) ----------
    public void AddAgent(Agent a)
    {
        a.simIndex = agents.Count;
        agents.Add(a);
    }

    public void RemoveAgent(Agent a)
    {
        if (updating) { pendingRemoval.Add(a); return; }
        RemoveNow(a);
    }

    void RemoveNow(Agent a)
    {
        int i = a.simIndex;
        if (i < 0) return;
        int last = agents.Count - 1;
        agents[i] = agents[last];       // swap the last agent into the hole
        agents[i].simIndex = i;
        agents.RemoveAt(last);
        a.simIndex = -1;
    }

    // ---------- Simulation ----------
    void FixedUpdate()
    {
        UpdateSimulation(Time.fixedDeltaTime);
    }

    void UpdateSimulation(float dt)
    {
        updating = true;

        for (int i = 0; i < agents.Count; i++)
        {
            Agent a = agents[i];
            PathManager path = a.Path;

            // 2D vector to the goal (ignore Y)
            Vector3 toGoal = path.Goal - a.transform.position;
            toGoal.y = 0f;

            // Goal reached? Threshold grows with step length to avoid overshooting
            float threshold = Mathf.Max(path.goalRadius, a.maxSpeed * dt);
            if (toGoal.magnitude <= threshold)
            {
                path.AssignNewGoal();
                toGoal = path.Goal - a.transform.position;
                toGoal.y = 0f;
            }

            a.velocity = toGoal.normalized * a.maxSpeed;

            // TODO: scene boundary check (e.g. zero the velocity component pointing outside)
        }

        updating = false;

        foreach (Agent a in pendingRemoval) RemoveNow(a);
        pendingRemoval.Clear();
    }
}