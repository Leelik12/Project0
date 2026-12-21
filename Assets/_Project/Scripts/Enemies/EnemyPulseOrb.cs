using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// A fictional grab-and-return pulse in TechnoDeath. Only clear, reachable floor slots are eligible.
public sealed class EnemyPulseOrb : MonoBehaviour
{
    private static EnemyPulseOrb active;
    private static readonly Color Amber = new(1f, .29f, .025f);
    private static readonly Color Armed = new(1f, .08f, .025f);
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private const float Fuse = 3.1f, Radius = 2.45f;
    private const float ChargeSize = .24f;
    private Rigidbody body;
    private XRGrabInteractable grab;
    private Renderer shell;
    private MaterialPropertyBlock block;
    private Material glow;
    private LayerMask mask;
    private Vector3 destination;
    private float triggerAt, interceptEnd, nextBlink;
    private bool inFlight;

    private static Vector3 From(EnemyStateManager npc) => npc.transform.position + Vector3.up * 1.15f;

    public static bool TrySelectSpot(EnemyStateManager npc, LayerMask geometry, Vector3 known, out Vector3 p)
    {
        p = default;
        if (active != null || npc.agent == null || !npc.agent.isOnNavMesh) return false;
        Vector3 launch = From(npc);
        Vector3 to = Vector3.ProjectOnPlane(launch - known, Vector3.up);
        if (to.sqrMagnitude < 10f || to.sqrMagnitude > 150f) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = npc.agent.agentTypeID, areaMask = npc.agent.areaMask };
        Vector3 point = known - Vector3.up;
        for (int i = 0; i < 9; ++i)
        {
            Vector3 offset = Quaternion.AngleAxis(i * 42f, Vector3.up) * to.normalized * 1.7f;
            if (!NavMesh.SamplePosition(point + offset, out var end, .8f, filter)) continue;
            if (Mathf.Abs(end.position.y - point.y) > 1.25f || (end.position - launch).sqrMagnitude < 9f) continue;
            Vector3 candidate = end.position + Vector3.up * .32f;
            if (!CoverPairFinder.Clear(launch, candidate, geometry, .14f)) continue;
            p = candidate;
            return true;
        }
        return false;
    }

    public static bool TryDeploy(EnemyStateManager source, LayerMask geometry, Vector3 p)
    {
        Vector3 launch = From(source);
        if (active != null || !CoverPairFinder.Clear(launch, p, geometry, .14f)) return false;
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Enemy pulse orb (grab to redirect)";
        SceneManager.MoveGameObjectToScene(go, source.gameObject.scene);
        go.transform.position = launch;
        go.transform.localScale = Vector3.one * ChargeSize;
        var orb = go.AddComponent<EnemyPulseOrb>();
        orb.destination = p; orb.mask = geometry; orb.inFlight = true;
        orb.triggerAt = Time.time + Fuse; orb.interceptEnd = Time.time + .6f;
        orb.shell = go.GetComponent<Renderer>();
        var lit = Shader.Find("Universal Render Pipeline/Unlit");
        if (lit != null)
        {
            orb.glow = new Material(lit) { color = Amber };
            orb.shell.sharedMaterial = orb.glow;
        }
        orb.block = new MaterialPropertyBlock();
        orb.body = go.AddComponent<Rigidbody>();
        orb.body.useGravity = false;
        orb.body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        orb.grab = go.AddComponent<XRGrabInteractable>();
        orb.grab.useDynamicAttach = true;
        orb.grab.selectEntered.AddListener(_ => orb.inFlight = false);
        orb.grab.selectExited.AddListener(_ => orb.body.useGravity = true);
        active = orb;
        return true;
    }

    private void FixedUpdate()
    {
        if (inFlight)
        {
            if (grab.isSelected) { inFlight = false; return; }
            Vector3 next = Vector3.MoveTowards(body.position, destination, 14f * Time.fixedDeltaTime);
            var d = next - body.position;
            if (d.sqrMagnitude > .0001f && !CoverPairFinder.Clear(body.position, next, mask, .12f)) EndGlide();
            else
            {
                body.linearVelocity = d / Time.fixedDeltaTime;
                if ((next - destination).sqrMagnitude < .003f || Time.time >= interceptEnd) EndGlide();
            }
        }
    }

    private void EndGlide()
    {
        inFlight = false;
        body.linearVelocity *= .2f;
        body.useGravity = true;
    }

    private void Update()
    {
        if (Time.time >= triggerAt) { Resolve(); return; }
        if (Time.time < nextBlink) return;
        float left = triggerAt - Time.time;
        nextBlink = Time.time + Mathf.Lerp(.11f, .29f, Mathf.InverseLerp(0, Fuse, left));
        shell.GetPropertyBlock(block);
        Color color = Mathf.PingPong(Time.time * 17f, 1f) > .42f ? Amber : Armed;
        block.SetColor(BaseColor, color);
        shell.SetPropertyBlock(block);
    }

    private void Resolve()
    {
        Vector3 origin = transform.position;
        PlayerHealth player = PlayerHealth.Current;
        Camera view = Camera.main;
        if (player != null && view != null)
        {
            Vector3 to = view.transform.position - Vector3.up * .62f;
            if ((to - origin).sqrMagnitude < Radius * Radius && CoverPairFinder.Clear(origin, to, mask, .03f))
                player.TakeDamageFrom(16f, origin);
        }
        // Redirecting the orb is useful: a nearby visible robot loses a brief moment, not a cheap through-wall hit.
        foreach (var other in EnemyManager.AllEnemies)
        {
            if (other == null || other.CurrentState == other.DeathState) continue;
            Vector3 to = other.transform.position + Vector3.up;
            if ((to - origin).sqrMagnitude < Radius * Radius && CoverPairFinder.Clear(origin, to, mask, .03f))
                other.Stun(1.25f);
        }
        ExplosionFlash.Spawn(origin, Radius, Amber, 4f);
        Destroy(gameObject);
        enabled = false;
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
        if (glow != null) Destroy(glow);
    }
}
