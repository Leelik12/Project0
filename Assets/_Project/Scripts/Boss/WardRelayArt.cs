using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Visual-only, authored service relay. Runtime and the review camera use the same metre-scale model.</summary>
public static class WardRelayArt
{
    const string ModelPath = "WardRelay/WardRelayShell";
    const string SurfacePath = "WardRelay/WR04_Surface";
    public static bool Build(Transform root)
    {
        if (!root) return false;
        GameObject model = Resources.Load<GameObject>(ModelPath);
        Material surface = Resources.Load<Material>(SurfacePath);
        if (!model || !surface) return false;
        GameObject view = Object.Instantiate(model, root, false);
        view.name = "WRD-04 optical relay";
        view.transform.localPosition = Vector3.zero;
        foreach (var renderer in view.GetComponentsInChildren<MeshRenderer>(true))
        {
            renderer.gameObject.layer = root.gameObject.layer;
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }
        // Standalone FBX named LOD group; explicit membership also works with importers
        // which do not generate a LODGroup from the naming convention.
        var tiers = new Renderer[3];
        foreach (var renderer in view.GetComponentsInChildren<MeshRenderer>(true))
        {
            for (int i = 0; i < tiers.Length; i++)
                if (renderer.name.EndsWith("_LOD" + i, System.StringComparison.Ordinal))
                    tiers[i] = renderer;
        }
        if (tiers[0] && tiers[1] && tiers[2])
        {
            var lod = view.GetComponentInChildren<LODGroup>(true);
            if (!lod) lod = view.AddComponent<LODGroup>();
            lod.SetLODs(new[]{
                new LOD(.18f,new Renderer[]{tiers[0]}),
                new LOD(.048f,new Renderer[]{tiers[1]}),
                new LOD(.001f,new Renderer[]{tiers[2]})
            });
            lod.animateCrossFading = false;
            lod.RecalculateBounds();
        }
        return true;
    }
}

