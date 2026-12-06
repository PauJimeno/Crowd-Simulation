using UnityEngine;

[RequireComponent(typeof(Tracker))]
public class OrientationManager : MonoBehaviour
{
    [SerializeField, Min(0f)] float turnSmoothing = 8f;  // higher = turns faster
    [SerializeField] float minSpeed = 0.1f;              // don't turn when (almost) stopped
    public bool fixedOrientation = false;                // tick in Inspector or press the key
    [SerializeField] bool debug = true;

    Tracker tracker;
    Vector3 targetDir;

    void Awake() => tracker = GetComponent<Tracker>();

    void Update()
    {
        if (fixedOrientation) return;

        Vector3 v = tracker.Velocity;
        v.y = 0f;
        if (v.magnitude < minSpeed) return;

        targetDir = v.normalized;
        Quaternion target = Quaternion.LookRotation(targetDir, Vector3.up);
        float k = 1f - Mathf.Exp(-turnSmoothing * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, k);
    }

    void OnDrawGizmos()
    {
        if (!debug) return;
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position + Vector3.up * 0.1f, transform.forward);
        if (Application.isPlaying && !fixedOrientation)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position + Vector3.up * 0.1f, targetDir);
        }
    }
}