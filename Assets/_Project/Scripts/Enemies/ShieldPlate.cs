using UnityEngine;

/// <summary>Scene-authored shield collision can be lowered independently of the visual model.</summary>
public class ShieldPlate : MonoBehaviour
{
    [SerializeField] private ShieldEnemy owner;
    private Collider[] colliders;
    private bool[] authoredEnabled;
    private bool blocking = true;
    private void Awake() => Cache();
    private void Cache()
    {
        if (colliders != null) return;
        colliders = GetComponents<Collider>();
        authoredEnabled = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; ++i) authoredEnabled[i] = colliders[i].enabled;
        if (owner == null) owner = GetComponentInParent<ShieldEnemy>();
    }

    public void SetBlocking(bool value)
    {
        Cache();
        blocking = value;
        for (int i = 0; i < colliders.Length; ++i)
            if (colliders[i] != null) colliders[i].enabled = authoredEnabled[i] && value;
    }

    public void Absorb(Vector3 point, float damage)
    {
        if (blocking && owner != null) owner.Absorb(point, damage);
    }
}
