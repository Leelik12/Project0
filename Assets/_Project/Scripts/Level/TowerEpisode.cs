using UnityEngine;

/// <summary>A scene-local, authored campaign objective. Other modes never consult this gate.</summary>
[DisallowMultipleComponent]
public sealed class TowerEpisode : MonoBehaviour
{
    [SerializeField] private string objective;
    [SerializeField] private Transform checkpoint;
    [SerializeField] private Transform entryNavAnchor;

    public bool IsComplete { get; private set; }
    public string Objective => objective;
    public Transform Checkpoint => checkpoint;
    public Transform EntryNavAnchor => entryNavAnchor;
    public bool IsConfigured => isActiveAndEnabled && checkpoint && checkpoint.gameObject.activeInHierarchy &&
        checkpoint.gameObject.scene == gameObject.scene && !string.IsNullOrWhiteSpace(objective);

    public void Configure(string objective, Transform checkpoint)
    {
        if (IsComplete || string.IsNullOrWhiteSpace(objective) || !checkpoint ||
            checkpoint.gameObject.scene != gameObject.scene) return;
        this.objective = objective;
        this.checkpoint = checkpoint;
    }

    public void SetEntryNavAnchor(Transform entry)
    {
        if (entry && entry.gameObject.scene == gameObject.scene) entryNavAnchor = entry;
    }
    public void SetObjective(string next)
    {
        if (!IsComplete && !string.IsNullOrWhiteSpace(next)) objective = next;
    }
    public bool Complete()
    {
        if (IsComplete || !IsConfigured) return false;
        IsComplete = true;
        return true;
    }

    public string Describe(Transform eyes)
    {
        if (eyes == null || checkpoint == null) return objective;
        var delta = checkpoint.position - eyes.position;
        var flat = Vector3.ProjectOnPlane(delta, Vector3.up);
        if (flat.sqrMagnitude < 3f && Mathf.Abs(delta.y) < 2.5f) return objective;
        var forward = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
        return objective + " | " + FloorRules.Bearing(Vector3.SignedAngle(forward, flat, Vector3.up)) +
            " (" + Mathf.CeilToInt(delta.magnitude) + " м по прямой)";
    }
}
