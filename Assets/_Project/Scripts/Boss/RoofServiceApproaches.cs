using TMPro;
using UnityEngine;

/// Authored roof approach positions for the existing two ward enemies. No shield, victory, or weapon gate.
[DisallowMultipleComponent]
public sealed class RoofServiceApproaches : MonoBehaviour
{
    [SerializeField] private Transform west, east;
    [SerializeField] private TMP_Text westSign, eastSign;
    private readonly RaycastHit[] groundHits = new RaycastHit[14];

    public void Configure(Transform a, Transform b, TMP_Text left, TMP_Text right)
    {
        west=a; east=b; westSign=left; eastSign=right;
    }

    [SerializeField] private Transform landing, cover01, cover02, crossover;

    public Transform Landing => landing;
    public Transform Crossover => crossover;
    public Transform Cover(int index) => index==0 ? cover01 : index==1 ? cover02 : null;

    public void ConfigureApproach(Transform start, Transform first, Transform second, Transform hub)
    {
        landing=start;cover01=first;cover02=second;crossover=hub;
    }

    [SerializeField] private GameObject westOuter, eastOuter;

    public void ConfigureShells(GameObject a,GameObject b) {westOuter=a;eastOuter=b;}

    public void AddOuterShell(int slot,Transform view)
    {
        if(!view)return;
        var source=slot==0?westOuter:slot==1?eastOuter:null;
        if(!source)return;
        var shell=Instantiate(source,view,false);
        shell.name=slot==0?"Ward A / armoured petals":"Ward B / ceramic guards";
        foreach(var r in shell.GetComponentsInChildren<MeshRenderer>())
        {
            r.gameObject.layer=view.gameObject.layer;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=true;
        }
    }

    public Transform Anchor(int slot) => slot==0 ? west : slot==1 ? east : null;

    public bool TryRelayPoint(int slot, Vector3 player, out Vector3 floor)
    {
        floor=default;
        var a=Anchor(slot);
        if(!isActiveAndEnabled || !a || !a.gameObject.activeInHierarchy ||
            a.gameObject.scene!=gameObject.scene || !AcceptDistance(player,a.position))return false;
        int n=Physics.RaycastNonAlloc(a.position+Vector3.up*.29f,Vector3.down,groundHits,.76f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float nearest=.78f;
        for(int i=0;i<n;++i)
        {
            var hit=groundHits[i];
            if(hit.collider.gameObject.scene!=gameObject.scene || hit.normal.y<.85f ||
                Mathf.Abs(hit.point.y-a.position.y)>.25f || hit.distance>=nearest)continue;
            nearest=hit.distance;
            floor=hit.point;
        }
        // If a wall/prop is moved into the pocket or the surface is unavailable, the original
        // dynamic point finder still runs; the boss never depends on either service lane.
        return nearest<.78f && n<groundHits.Length &&
            !Physics.CheckCapsule(floor+Vector3.up*.42f,floor+Vector3.up*1.65f,.34f,
               Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }

    public static bool AcceptDistance(Vector3 player,Vector3 pad)
    {
        var offset=pad-player;
        float planar=offset.x*offset.x+offset.z*offset.z;
        return Mathf.Abs(offset.y)<=2.65f && planar>=12.25f && planar<=625f;
    }

    public void Indicate(int slot,bool live)
    {
        var sign=slot==0?westSign:slot==1?eastSign:null;
        if(!sign)return;
        sign.text=(slot==0?"A / WEST SERVICE":"B / EAST SERVICE")+(live?"\nWARD ACTIVE":"\nCLEAR");
        sign.color=live?new Color(.44f,1f,.88f):new Color(1f,.59f,.26f);
    }

    public void Clear()
    {
        Indicate(0,false);
        Indicate(1,false);
    }
}

