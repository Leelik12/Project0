using UnityEngine;
// Mesh is transient and per avatar bind convention, shared across repeated instances of the same rig.
public sealed class ChromeRunnerMeshOwner:MonoBehaviour
{
    internal string cacheKey;
    void OnDestroy(){if(cacheKey!=null) ChromeRunnerArt.Release(cacheKey);}
}

