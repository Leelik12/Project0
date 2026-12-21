using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class AtriumDetailCollisionGuard
{
    private readonly Scene scene;
    private readonly Dictionary<Collider, string> snapshots;
    private readonly string label;

    public AtriumDetailCollisionGuard(Scene scene,string label)
    {
        this.scene=scene;this.label=label;
        snapshots=Colliders().ToDictionary(c=>c,Signature);
    }

    private IEnumerable<Collider> Colliders() =>
        scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Collider>(true));

    private static string Signature(Collider c)
    {
        var t=c.transform;
        var shape=c switch
        {
            BoxCollider b => b.center.ToString("R")+"|"+b.size.ToString("R"),
            CapsuleCollider b => b.center.ToString("R")+"|"+b.height+"|"+b.radius+"|"+b.direction,
            SphereCollider b => b.center.ToString("R")+"|"+b.radius,
            MeshCollider b => (b.sharedMesh?b.sharedMesh.GetInstanceID():0)+"|"+b.convex,
            _ => ""
        };
        return t.position.ToString("R")+"|"+t.rotation.ToString("R")+"|"+t.lossyScale.ToString("R")+
            "|"+t.gameObject.layer+"|"+t.gameObject.activeInHierarchy+"|"+c.enabled+"|"+c.isTrigger+"|"+shape;
    }

    public void Validate()
    {
        var actual=Colliders().ToArray();
        if(actual.Length!=snapshots.Count)
            throw new InvalidOperationException(label+" altered the original collider count: "+snapshots.Count+" → "+actual.Length);
        foreach(var c in actual)
            if(!snapshots.TryGetValue(c,out var old)||old!=Signature(c))
                throw new InvalidOperationException(label+" altered collider "+c.name);
        Debug.Log("ATRIUM_DETAIL_COLLIDERS "+label+" unchanged="+actual.Length);
    }
}
