using UnityEngine;
using UnityEngine.AI;

/// Computes only while the cleared floor is waiting for departure. Distance is walking distance
/// where a complete path exists; a clearly labelled compass fallback never claims a wall is a route.
public sealed class FloorExitGuide
{
    private readonly Transform lift;
    private readonly Collider door;
    private readonly NavMeshPath path = new NavMeshPath();
    private readonly Vector3[] corners = new Vector3[64];
    private float nextPath;
    private int count;
    private bool routed;
    public FloorExitGuide(ElevatorController exit)
    {
        lift = exit.transform;
        door = exit.GetComponent<Collider>();
    }

    public string Describe(Transform eyes)
    {
        if (lift == null || eyes == null) return "Лифт открыт";
        var target = door != null ? door.bounds.center : lift.position;
        var origin = eyes.position;
        if (Time.unscaledTime >= nextPath)
        {
            nextPath = Time.unscaledTime + 0.85f;
            routed = false;
            if (NavMesh.SamplePosition(origin - Vector3.up, out var from, 2.4f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(target, out var to, 3f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete)
            {
                count = path.GetCornersNonAlloc(corners);
                routed = count > 1 && count < corners.Length;
            }
        }

        Vector3 flatTarget = target - origin; flatTarget.y = 0;
        if (flatTarget.sqrMagnitude < 2.25f && Mathf.Abs(target.y - origin.y) < 2.5f) return "Лифт рядом";
        var forward = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
        var direction = flatTarget;
        float meters = flatTarget.magnitude;
        if (routed)
        {
            int n = 1;
            while (n < count - 1 && Vector3.ProjectOnPlane(corners[n] - origin, Vector3.up).sqrMagnitude < 1f) ++n;
            direction = Vector3.ProjectOnPlane(corners[n] - origin, Vector3.up);
            meters = direction.magnitude;
            for (int i = n + 1; i < count; ++i) meters += Vector3.Distance(corners[i-1], corners[i]);
            meters += Vector3.ProjectOnPlane(target - corners[count-1], Vector3.up).magnitude;
        }
        string heading = FloorRules.Bearing(Vector3.SignedAngle(forward, direction, Vector3.up));
        return (routed ? "Лифт: " : "Лифт по прямой: ") + heading + " " + Mathf.CeilToInt(meters) + " м";
    }
}
