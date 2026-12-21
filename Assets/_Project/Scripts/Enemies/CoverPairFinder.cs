using UnityEngine;
using UnityEngine.AI;

public static class CoverPairFinder
{
    public readonly struct PositionPair
    {
        public readonly Vector3 Cover, Peek;
        public PositionPair(Vector3 cover, Vector3 peek) { Cover = cover; Peek = peek; }
    }

    public static bool Clear(Vector3 origin, Vector3 target, LayerMask geometry, float radius = .11f)
    {
        var offset = target - origin;
        float range = offset.magnitude;
        return range > 0.05f && !Physics.CheckSphere(origin, radius, geometry, QueryTriggerInteraction.Ignore) &&
            !Physics.SphereCast(origin, radius, offset / range, out _, range,
                geometry, QueryTriggerInteraction.Ignore) && !SmokeVolume.Blocks(origin, target);
    }

    /// Require both an occluded rest point and an exposed nearby point, with actual paths to both.
    /// No valid wall/pair means keep the standard authored AI.
    public static bool Find(NavMeshAgent agent, Vector3 seen, LayerMask geometry, Vector3? excluded,
        NavMeshPath path, System.Predicate<Vector3> reserved, out PositionPair choice)
    {
        choice = default;
        if (agent == null || !agent.isOnNavMesh || geometry.value == 0) return false;
        Vector3 here = agent.nextPosition;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        float best = float.PositiveInfinity;
        for (int i = 0; i < 12; ++i)
        {
            float a = i * Mathf.PI / 6f;
            Vector3 direction = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
            for (float r = 2.5f; r <= 5.1f; r += 2.5f)
            {
                if (!NavMesh.SamplePosition(here + direction * r, out var cover, .75f, filter)) continue;
                if (Mathf.Abs(cover.position.y - here.y) > 1f || (cover.position - seen).sqrMagnitude < 9f ||
                    (excluded.HasValue && (cover.position - excluded.Value).sqrMagnitude < 3f) ||
                    (reserved != null && reserved(cover.position)) || !UsableBody(cover.position, geometry)) continue;

                Vector3 eye = cover.position + Vector3.up * 1.65f;
                Vector3 occluder = seen - eye;
                float range = occluder.magnitude;
                if (range < 0.1f || !Physics.SphereCast(eye, .11f, occluder / range, out var cut, range,
                        geometry, QueryTriggerInteraction.Ignore) || cut.distance > 3.2f) continue;
                var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(cut.normal, Vector3.up)).normalized;
                if (side.sqrMagnitude < .01f) continue;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    if (!NavMesh.SamplePosition(cover.position + side * (sign * 1.4f), out var peek, .65f, filter) ||
                        (peek.position - cover.position).sqrMagnitude < .5f ||
                        (reserved != null && reserved(peek.position)) || !UsableBody(peek.position, geometry) ||
                        !Clear(peek.position + Vector3.up * 1.65f, seen, geometry)) continue;
                    if (NavMesh.Raycast(cover.position, peek.position, out _, filter) ||
                        !NavMesh.CalculatePath(here, cover.position, filter, path) ||
                        path.status != NavMeshPathStatus.PathComplete) continue;
                    float length = Length(path);
                    if (length >= best || length > 9.5f) continue;
                    best = length;
                    choice = new PositionPair(cover.position, peek.position);
                }
            }
        }
        return !float.IsPositiveInfinity(best);
    }

    /// A second unit chooses a clearly different approach rather than walking into the first one's slot.
    public static bool TryAlternate(NavMeshAgent agent, Vector3 partner, Vector3 target, LayerMask geometry,
        NavMeshPath path, System.Predicate<Vector3> reserved, out Vector3 choice)
    {
        choice = default;
        Vector3 bearing = Vector3.ProjectOnPlane(partner - target, Vector3.up);
        if (bearing.sqrMagnitude < 1f || !agent.isOnNavMesh) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        float best = float.PositiveInfinity;
        float r = Mathf.Clamp(bearing.magnitude, 4f, 7f);
        for (int side = -1; side <= 1; side += 2)
        {
            var p = target + Quaternion.AngleAxis(72 * side, Vector3.up) * bearing.normalized * r;
            if (!NavMesh.SamplePosition(p - Vector3.up, out var node, 1.7f, filter) ||
                Mathf.Abs(node.position.y - agent.nextPosition.y) > 1.3f ||
                (reserved != null && reserved(node.position)) || !UsableBody(node.position, geometry) || !Clear(node.position + Vector3.up * 1.65f, target, geometry) ||
                !NavMesh.CalculatePath(agent.nextPosition, node.position, filter, path) ||
                path.status != NavMeshPathStatus.PathComplete) continue;
            float length = Length(path);
            if (length > 13f || length >= best) continue;
            best = length;
            choice = node.position;
        }
        return !float.IsPositiveInfinity(best);
    }

    public static bool UsableBody(Vector3 p, LayerMask geometry) =>
        !Physics.CheckCapsule(p + Vector3.up * .39f, p + Vector3.up * 1.5f, .29f, geometry, QueryTriggerInteraction.Ignore);

    private static float Length(NavMeshPath path)
    {
        float total = 0;
        var corners = path.corners;
        for (int i = 1; i < corners.Length; ++i) total += Vector3.Distance(corners[i-1], corners[i]);
        return total;
    }
}
