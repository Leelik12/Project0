using UnityEngine;

/// <summary>Fictional palm gesture: grip within the glow, then move out past its edge.</summary>
public sealed class CommandPulse
{
    private const float EnterRadius = .14f;
    private const float Travel = .15f;
    private const float MaxGestureSeconds = .8f;
    private const float MaxTrackingStep = .10f;
    private Vector3 start, last;
    private float elapsed;
    private bool armed, waitRelease;

    public bool Tick(bool pressed, bool enabled, Vector3 palmInRig, Vector3 nodeInRig, float dt)
    {
        if (!pressed || !enabled)
        {
            armed = false;
            waitRelease = false;
            return false;
        }
        if (waitRelease) return false;
        if (!armed)
        {
            if ((palmInRig - nodeInRig).sqrMagnitude > EnterRadius * EnterRadius) return false;
            start = last = palmInRig;
            elapsed = 0f;
            armed = true;
            return false;
        }
        elapsed += dt;
        if (elapsed > MaxGestureSeconds || (palmInRig - last).sqrMagnitude > MaxTrackingStep * MaxTrackingStep)
        {
            armed = false;
            waitRelease = true;
            return false;
        }
        last = palmInRig;
        if ((palmInRig - start).sqrMagnitude < Travel * Travel) return false;
        armed = false;
        waitRelease = true;
        return true;
    }

    public void Reset() => armed = waitRelease = false;
}
