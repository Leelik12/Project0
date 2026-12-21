using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine;

public enum ZeroSurfaceKind { Concrete, Metal, Cyber, Wood, Glass }

/// <summary>Optional surface override. Put on a collider or its parent; no per-render material instances.</summary>
[DisallowMultipleComponent]
public sealed class ZeroSurfaceTag : MonoBehaviour
{
    [SerializeField] private ZeroSurfaceKind kind = ZeroSurfaceKind.Concrete;
    public ZeroSurfaceKind Kind => kind;

    private static readonly Dictionary<Collider, ZeroSurfaceKind> lookup = new(256);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        lookup.Clear();
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }
    private static void OnSceneUnloaded(Scene _) => lookup.Clear();

    public static ZeroSurfaceKind Classify(Collider collider)
    {
        if (!collider) return ZeroSurfaceKind.Concrete;
        if (lookup.TryGetValue(collider, out var cached)) return cached;
        var found = Resolve(collider);
        if (lookup.Count >= 256) lookup.Clear();
        lookup.Add(collider, found);
        return found;
    }

    private static ZeroSurfaceKind Resolve(Collider collider)
    {
        if (!collider) return ZeroSurfaceKind.Concrete;
        if (collider.TryGetComponent(out ZeroSurfaceTag local)) return local.kind;
        var tag = collider.GetComponentInParent<ZeroSurfaceTag>();
        if (tag) return tag.kind;
        if (collider.GetComponentInParent<EnemyHealth>()) return ZeroSurfaceKind.Cyber;
        var physicsMaterial = collider.sharedMaterial;
        if (physicsMaterial && TryName(physicsMaterial.name, out var fromPhysics)) return fromPhysics;
        if (TryName(collider.name, out var fromObject)) return fromObject;
        var renderer = collider.GetComponent<Renderer>();
        if (!renderer) renderer = collider.GetComponentInParent<Renderer>();
        // Never access Renderer.material: it clones the asset on first use.
        var material = renderer ? renderer.sharedMaterial : null;
        return material && TryName(material.name, out var fromArt) ? fromArt : ZeroSurfaceKind.Concrete;
    }

    private static bool Has(string value, string token) =>
        value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;

    public static bool TryName(string name, out ZeroSurfaceKind kind)
    {
        kind = ZeroSurfaceKind.Concrete;
        if (string.IsNullOrEmpty(name)) return false;
        if (Has(name, "glass") || Has(name, "windowpane")) kind = ZeroSurfaceKind.Glass;
        else if (Has(name, "metal") || Has(name, "steel") || Has(name, "pipe") || Has(name, "duct") ||
                 Has(name, "grate") || Has(name, "vent") || Has(name, "railing") || Has(name, "sheetiron"))
            kind = ZeroSurfaceKind.Metal;
        else if (Has(name, "wood") || Has(name, "timber") || Has(name, "plank") || Has(name, "plywood")) kind = ZeroSurfaceKind.Wood;
        else if (!(Has(name, "concrete") || Has(name, "brick") || Has(name, "stone") || Has(name, "asphalt"))) return false;
        return true;
    }
}
