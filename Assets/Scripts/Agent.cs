using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(PathManager))]
public class Agent : MonoBehaviour
{
    public float maxSpeed = 2f;
    public float radius = 0.5f;
    public Vector3 velocity;                         // magnitude = speed

    [HideInInspector] public int simIndex = -1;      // index in the Simulator's list

    public PathManager Path { get; private set; }
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Path = GetComponent<PathManager>();
    }

    void Update()
    {
        // Apply the velocity decided by the simulator every frame (smooth at any FPS).
        // Moving the Rigidbody instead of the transform lets the physics engine
        // handle collisions (slide 15).
        rb.position += velocity * Time.deltaTime;
    }

    void OnDestroy()
    {
        if (Simulator.Instance != null) Simulator.Instance.RemoveAgent(this);
    }
}