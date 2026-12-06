using UnityEngine;

[DefaultExecutionOrder(-100)] // runs before the other two
public class Tracker : MonoBehaviour
{
    [SerializeField, Min(0f)] float smoothing = 10f; // higher = snappier, 0 = no smoothing
    [SerializeField] bool ignoreVertical = true;
    [SerializeField] bool debug = true;

    public Vector3 RawVelocity { get; private set; }  // world space, m/s
    public Vector3 Velocity { get; private set; }     // smoothed, world space
    public Vector3 LocalVelocity => transform.InverseTransformDirection(Velocity);
    public float Speed => Velocity.magnitude;

    Vector3 lastPos;

    void Start() => lastPos = transform.position;

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 delta = transform.position - lastPos;
        lastPos = transform.position;
        if (ignoreVertical) delta.y = 0f;

        RawVelocity = delta / dt;

        // frame-rate independent exponential smoothing
        float k = smoothing <= 0f ? 1f : 1f - Mathf.Exp(-smoothing * dt);
        Velocity = Vector3.Lerp(Velocity, RawVelocity, k);

        if (Velocity.sqrMagnitude < 1e-4f) Velocity = Vector3.zero; // snap to rest
    }

    void OnDrawGizmos()
    {
        if (!debug || !Application.isPlaying) return;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position + Vector3.up * 0.1f, RawVelocity);
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position + Vector3.up * 0.1f, Velocity);
    }
}