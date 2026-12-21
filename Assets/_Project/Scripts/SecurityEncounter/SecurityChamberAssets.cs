using System.Collections.Generic;
using UnityEngine;

/// Only owns transient art assets created by the chamber, never shared built-in/project meshes.
public sealed class SecurityChamberAssets : MonoBehaviour
{
    private readonly List<Object> owned = new();
    public void Own(Object asset) { if (asset != null) owned.Add(asset); }
    private void OnDestroy()
    {
        foreach (var asset in owned)
        {
            if (asset==null) continue;
            if (Application.isPlaying) Destroy(asset); else DestroyImmediate(asset);
        }
    }
}
