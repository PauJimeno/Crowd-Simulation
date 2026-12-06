using UnityEngine;

[DefaultExecutionOrder(100)] // runs after Tracker and OrientationManager
[RequireComponent(typeof(Animator), typeof(Tracker))]
public class Locomotion : MonoBehaviour
{
    [SerializeField] string velXParam = "velX";
    [SerializeField] string velZParam = "velZ";
    [SerializeField] string moveParam = "";     // optional bool, e.g. "Move" if you use an Idle state
    [SerializeField] float moveThreshold = 0.05f;
    [SerializeField] float dampTime = 0.1f;     // extra smoothing on the animator side

    Animator anim;
    Tracker tracker;
    int velX, velZ, move;

    void Awake()
    {
        anim = GetComponent<Animator>();
        tracker = GetComponent<Tracker>();
        anim.applyRootMotion = false; // the character is moved by us, not by the clips

        velX = Animator.StringToHash(velXParam);
        velZ = Animator.StringToHash(velZParam);
        move = string.IsNullOrEmpty(moveParam) ? 0 : Animator.StringToHash(moveParam);
    }

    void Update()
    {
        Vector3 local = tracker.LocalVelocity; // m/s, relative to where the character faces

        anim.SetFloat(velX, local.x, dampTime, Time.deltaTime);
        anim.SetFloat(velZ, local.z, dampTime, Time.deltaTime);
        if (move != 0) anim.SetBool(move, tracker.Speed > moveThreshold);
    }
}