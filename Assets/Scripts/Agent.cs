using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(PathManager))]
public class Agent : MonoBehaviour
{
    public float maxSpeed = 2f;
    public float radius = 0.22f;                     // keep equal to the capsule collider radius
    public float maxForce = 8f;
    public Vector3 velocity;                         // magnitude = speed

    [HideInInspector] public int simIndex = -1;      // index in the Simulator's list
    [HideInInspector] public GridCell cell;          // cell the agent is currently counted in

    public PathManager Path { get; private set; }
    public float Mass => rb.mass;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Path = GetComponent<PathManager>();
    }

    void Update()
    {
        rb.position += velocity * Time.deltaTime;
    }

    void OnDestroy()
    {
        if (Simulator.Instance != null) Simulator.Instance.RemoveAgent(this);
    }
}