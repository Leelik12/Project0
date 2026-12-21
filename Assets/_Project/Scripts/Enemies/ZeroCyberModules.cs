using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Detachable mechanical plates only. The underlying humanoid mesh, rig, and colliders stay intact.</summary>
public sealed class ZeroCyberModules : MonoBehaviour
{
    private enum Function { Sensor, ToolBus, Drive }
    private struct Slot
    {
        public Transform Anchor;
        public GameObject Plate;
        public MeshRenderer PlateRenderer;
        public Function Role;
        public float Integrity;
    }
    private const float HitRadius=0.25f;
    private static Mesh mesh;
    private static Material material;
    private static int users;
    private readonly Slot[] slots=new Slot[3];
    private EnemyStateManager behaviour;
    private EnemyGun tool;
    private bool ready;
    private bool usesFittedHardware;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Listen()
    {
        GameEvents.EnemyHit -= OnEnemyHit;
        GameEvents.EnemyHit += OnEnemyHit;
    }

    public static void Attach(Animator rig)
    {
        if(!rig || !rig.isHuman || !rig.avatar || !rig.avatar.isValid)return;
        var enemy=rig.GetComponentInParent<EnemyHealth>();
        var manager=rig.GetComponentInParent<EnemyStateManager>();
        if(!enemy || !manager || enemy.GetComponent<ZeroCyberModules>())return;
        if(!material)
        {
            var shader=Resources.Load<Shader>("ZeroFxSprite");
            if(!shader || !shader.isSupported)return;
            material=new Material(shader){name="Armor module telemetry"};
            material.SetFloat("_Dst",(float)BlendMode.One);material.SetFloat("_Form",1);
        }
        if(!mesh)mesh=BuildPlate();
        var c=enemy.gameObject.AddComponent<ZeroCyberModules>();
        c.usesFittedHardware=enemy.gameObject.scene.name=="HighFloor";
        c.behaviour=manager;c.tool=rig.GetComponentInChildren<EnemyGun>();
        if(!c.tool)c.tool=enemy.GetComponentInChildren<EnemyGun>();
        var arm=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var left=rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        if(c.tool && arm && left && (left.position-c.tool.transform.position).sqrMagnitude<(arm.position-c.tool.transform.position).sqrMagnitude)arm=left;
        c.Mount(0,rig.GetBoneTransform(HumanBodyBones.Head),Function.Sensor,Vector3.up*.085f,.078f,Mathf.Max(6,enemy.maxHealth*.18f));
        if(c.tool)c.Mount(1,arm,Function.ToolBus,Vector3.zero,.092f,Mathf.Max(7,enemy.maxHealth*.23f));
        c.Mount(2,rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg),Function.Drive,Vector3.zero,.091f,Mathf.Max(8,enemy.maxHealth*.24f));
        c.ready=true;users++;
    }

    private void Mount(int index,Transform socket,Function function,Vector3 displacement,float worldSize,float integrity)
    {
        if(!socket)return;
        var g=new GameObject(function+" module");g.layer=socket.gameObject.layer;
        g.transform.SetPositionAndRotation(socket.position+behaviour.transform.TransformDirection(displacement),behaviour.transform.rotation);
        g.transform.localScale=Vector3.one*worldSize;g.transform.SetParent(socket,true);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        // F61 already renders fitted implants on the character. Keep the original damage socket,
        // but do not cover the authored skin with an additive shell while attached.
        r.enabled=!usesFittedHardware;
        slots[index]=new Slot {Anchor=g.transform,Plate=g,PlateRenderer=r,Role=function,Integrity=integrity};
    }

    private static void OnEnemyHit(EnemyHitInfo hit)
    {
        if(!hit.Enemy || hit.Damage<=0 || hit.Killed || hit.Direction.sqrMagnitude<.0001f)return;
        if(hit.Enemy.TryGetComponent<ZeroCyberModules>(out var c))c.Evaluate(hit);
    }

    private void Evaluate(EnemyHitInfo hit)
    {
        int i=-1;float min=HitRadius*HitRadius;
        for(int k=0;k<slots.Length;k++)
        {
            if(!slots[k].Plate)continue;
            if(hit.Headshot && slots[k].Role!=Function.Sensor)continue;
            if(!hit.Headshot && slots[k].Role==Function.Sensor)continue;
            float d=(slots[k].Anchor.position-hit.Point).sqrMagnitude;
            if(d<min){i=k;min=d;}
        }
        if(i<0)return;
        ref var slot=ref slots[i];slot.Integrity-=hit.Damage;
        if(slot.Integrity>0)return;
        var pos=slot.Anchor.position;
        // Generic chips and sparks, no blood and no changes to the hit collider or animator.
        ZeroImpactFx.Pulse(pos,-hit.Direction.normalized);
        // In F61 the additive mesh appears only as a brief electric fragment at detachment.
        if(usesFittedHardware && slot.PlateRenderer)slot.PlateRenderer.enabled=true;
        // Preserve the model/rig; only this separate indicator plate flicks free.
        slot.Plate.AddComponent<ZeroLooseModule>().Begin(-hit.Direction.normalized);
        slot.Plate=null;
        if(!behaviour)return;
        switch(slot.Role)
        {
            case Function.Sensor:
                behaviour.basicAngle*=.65f;
                behaviour.viewAngle*=.65f;
                break;
            case Function.ToolBus:
                if(tool)tool.enabled=false;
                break;
            case Function.Drive:
                behaviour.walkSpeed*=.65f;
                behaviour.runSpeed*=.65f;
                if(behaviour.agent && behaviour.agent.enabled)behaviour.agent.speed*=.65f;
                break;
        }
    }

    private static Mesh BuildPlate()
    {
        var m=new Mesh {name="Detachable robot plate"};
        m.vertices=new [] {new Vector3(-.72f,-.2f,.62f),new Vector3(.72f,-.2f,.62f),new Vector3(.46f,.45f,.62f),new Vector3(-.46f,.45f,.62f),
            new Vector3(-.72f,-.2f,-.62f),new Vector3(.72f,-.2f,-.62f),new Vector3(.46f,.45f,-.62f),new Vector3(-.46f,.45f,-.62f)};
        var c=new Color32(42,160,169,171);m.colors32=new[]{c,c,c,c,c,c,c,c};
        m.uv=new [] {new Vector2(.27f,.4f),new Vector2(.73f,.4f),new Vector2(.69f,.62f),new Vector2(.31f,.62f),
            new Vector2(.27f,.4f),new Vector2(.73f,.4f),new Vector2(.69f,.62f),new Vector2(.31f,.62f)};
        m.triangles=new[]{0,1,2,0,2,3,4,6,5,4,7,6,4,0,3,4,3,7,1,5,6,1,6,2,3,2,6,3,6,7,4,5,1,4,1,0};
        m.RecalculateBounds();m.UploadMeshData(true);return m;
    }

    private void OnDestroy()
    {
        if(!ready || --users>0)return;
        if(material)Destroy(material);if(mesh)Destroy(mesh);material=null;mesh=null;
    }
}
