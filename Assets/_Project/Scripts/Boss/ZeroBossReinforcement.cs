using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Two fictional ward relays arrive from paired floor portals. They do not fire or need a NavMesh.</summary>
public sealed class ZeroBossReinforcement : MonoBehaviour
{
    private const float Lifetime=21f;
    private static readonly RaycastHit[] groundHits=new RaycastHit[12];
    private readonly ZeroBossRelay[] relays=new ZeroBossRelay[2];
    private Material material;
    private Mesh mesh;
    private EnemyHealth boss;
    private RoofServiceApproaches routes;
    private Transform player;
    private bool stopped;
    private int live;
    private float resistance=1f;

    public int ActiveRelays => live;

    public static float Resistance(int count) => Mathf.Lerp(1f,.72f,Mathf.Clamp01(count/2f));

    public static ZeroBossReinforcement Begin(HelicopterController encounter)
    {
        var wave=encounter.gameObject.AddComponent<ZeroBossReinforcement>();
        wave.Launch(encounter.health,encounter.player,encounter.GetComponent<RoofServiceApproaches>());
        return wave;
    }

    private void Launch(EnemyHealth owner,Transform origin,RoofServiceApproaches authored)
    {
        boss=owner;player=origin;routes=authored;
        var shader=Resources.Load<Shader>("ZeroFxSprite");
        if(!shader || !shader.isSupported)return;
        material=new Material(shader){name="Ward relay hologram"};
        material.SetFloat("_Dst",(float)BlendMode.One);material.SetFloat("_Form",1);
        mesh=BuildCore();
        StartCoroutine(Wave());
    }

    private IEnumerator Wave()
    {
        if(!player)yield break;
        // Two relay pulses, just like the base encounter. Existing defenses and lifetime are unchanged.
        var forward=Vector3.ProjectOnPlane(player.forward,Vector3.up).normalized;
        if(forward==Vector3.zero)forward=Vector3.forward;
        if(PickFloor(0,forward,-1,out var first,out var west))
        {
            ZeroImpactFx.RelaySignal(first+Vector3.up*.3f);
            yield return new WaitForSeconds(.65f);
            Place(0,first,west);
        }
        yield return new WaitForSeconds(.45f);
        if(stopped || !player || !boss || boss.IsDead)yield break;
        if(PickFloor(1,forward,1,out var second,out var east))
        {
            ZeroImpactFx.RelaySignal(second+Vector3.up*.3f);
            yield return new WaitForSeconds(.65f);
            Place(1,second,east);
        }
    }

    private bool PickFloor(int slot,Vector3 forward,float side,out Vector3 floor,out bool authored)
    {
        floor=default;
        authored=routes && routes.TryRelayPoint(slot,player.position,out floor);
        return authored || TryFindFloor(player.position,forward,side,out floor);
    }

    private static bool TryFindFloor(Vector3 player,Vector3 forward,float side,out Vector3 point)
    {
        var right=Vector3.Cross(Vector3.up,forward);
        for(int i=0;i<5;i++)
        {
            var candidate=player+right*side*(5.2f+i*.65f)+forward*(3.6f+i*.35f);
            int count=Physics.RaycastNonAlloc(candidate+Vector3.up*2.6f,Vector3.down,groundHits,5.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float best=float.MaxValue;point=default;
            for(int j=0;j<count;j++)
            {
                var hit=groundHits[j];
                if(hit.normal.y<.65f || hit.distance>=best || Mathf.Abs(hit.point.y-player.y)>1.65f)continue;
                best=hit.distance;point=hit.point;
            }
            if(best<float.MaxValue && !Physics.CheckSphere(point+Vector3.up*1.35f,.48f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
        }
        point=default;return false;
    }

    private void Place(int slot,Vector3 floor,bool authored)
    {
        if(stopped || !boss || boss.IsDead || !player || (player.position-floor).sqrMagnitude<9)return;
        var thing=new GameObject("Ward relay / hostile signal");thing.transform.position=floor+Vector3.up*.24f;
        int layer=LayerMask.NameToLayer("Enemy");
        if(layer>=0)thing.layer=layer;
        thing.tag="Body";
        var health=thing.AddComponent<EnemyHealth>();health.maxHealth=health.currentHealth=24;
        var radius=thing.AddComponent<SphereCollider>();radius.radius=.28f;
        var view=new GameObject("Relay graphic");view.transform.SetParent(thing.transform,false);view.layer=thing.layer;
        if(!WardRelayArt.Build(view.transform))
        {
            // Keep the readable original signal if the optional art asset cannot be loaded.
            view.transform.localScale=Vector3.one*.36f;
            view.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=view.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
        var relay=thing.AddComponent<ZeroBossRelay>(); relay.Setup(this,health,view.transform,floor,Lifetime,authored?slot:-1);
        if(authored && routes){routes.AddOuterShell(slot,view.transform);routes.Indicate(slot,true);}
        relays[slot]=relay;live++;ApplyResistance();
    }

    public void RelayOffline(int slot=-1)
    {
        live=Mathf.Max(0,live-1);ApplyResistance();
        if(slot>=0 && routes)routes.Indicate(slot,false);
    }

    private void ApplyResistance()
    {
        float next=Resistance(live);
        if(boss)boss.damageTakenMultiplier *= next / resistance;
        resistance=next;
    }

    public void ShutDown()
    {
        if(stopped)return;
        stopped=true;StopAllCoroutines();
        foreach(var relay in relays)if(relay)relay.PowerDown(signal:false);
        live=0;ApplyResistance();
        if(routes)routes.Clear();
    }

    private static Mesh BuildCore()
    {
        var m=new Mesh {name="Octahedral ward lattice"};
        m.vertices=new [] { Vector3.up,Vector3.down,Vector3.right,Vector3.forward,Vector3.left,Vector3.back };
        m.colors32=new [] { new Color32(75,220,202,210),new Color32(50,149,175,145),new Color32(20,128,100,92),
            new Color32(40,190,183,120),new Color32(20,128,100,92),new Color32(40,190,183,120) };
        m.uv=new [] {new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(.32f,.5f),new Vector2(.5f,.68f),new Vector2(.68f,.5f),new Vector2(.5f,.32f)};
        m.triangles=new[]{0,2,3,0,3,4,0,4,5,0,5,2,1,3,2,1,4,3,1,5,4,1,2,5};
        m.RecalculateBounds();m.UploadMeshData(true);return m;
    }

    private void OnDestroy() {ShutDown();if(mesh)Destroy(mesh);if(material)Destroy(material);}
}
