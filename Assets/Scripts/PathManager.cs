using UnityEngine;

public class PathManager : MonoBehaviour
{
    public float goalRadius = 0.3f;          // minimum distance to count as "reached"
    public Vector3 Goal { get; private set; }

    // Awake, not Start: the Simulator may tick before a freshly instantiated
    // agent's Start has run, and it needs a goal from the first tick.
    void Awake()
    {
        AssignNewGoal();
    }

    public void AssignNewGoal()
    {
        Goal = Simulator.GetInstance().RandomPoint(transform.position.y);
    }

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, Goal);
        Gizmos.DrawWireSphere(Goal, goalRadius);
    }
}