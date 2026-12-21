using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Three shared world-space emitters. No spawned objects or lights per impact. Scaled time follows the game.</summary>
public sealed class ZeroImpactFx : MonoBehaviour
{
    private static ZeroImpactFx instance;
    private ParticleSystem dust, shard, pulse;
    private readonly Material[] materials = new Material[3];
    private uint sequence = 0x31c5a127;
    private int frame, used;

    private static ZeroImpactFx Get()
    {
        if (instance) return instance;
        Shader shader = Resources.Load<Shader>("ZeroFxSprite");
        if (!shader || !shader.isSupported) return null;
        var go = new GameObject("World feedback (pooled)");
        instance = go.AddComponent<ZeroImpactFx>();
        instance.dust = instance.CreateChannel(shader,"Dust",0,96,0.12f);
        instance.shard = instance.CreateChannel(shader,"Filaments",1,128,0.65f);
        instance.pulse = instance.CreateChannel(shader,"Signal ring",2,24,0);
        return instance;
    }

    private ParticleSystem CreateChannel(Shader shader,string label,int form,int budget,float gravity)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform,false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity; main.maxParticles = budget; main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.enabled = false;
        var color = ps.colorOverLifetime; color.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] {new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1)},
            new[] {new GradientAlphaKey(0,0),new GradientAlphaKey(1,0.07f),new GradientAlphaKey(0.65f,0.52f),new GradientAlphaKey(0,1)});
        color.color = grad;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,form == 1 ? 1f : 0.5f,1,form == 1 ? 0.2f : 1.4f));
        var mat = new Material(shader) {name="FX: "+label};
        mat.SetFloat("_Form",form); mat.SetFloat("_Dst",form == 0 ? (int)BlendMode.OneMinusSrcAlpha : (int)BlendMode.One);
        materials[form]=mat;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=mat; r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=false; r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        r.renderMode = form == 1 ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
        if (form == 1) {r.lengthScale=1.1f; r.velocityScale=0.024f;}
        r.maxParticleSize=0.08f;
        ps.Play(); return ps;
    }

    // Local RNG never consumes the generator used by gameplay or loot.
    private float Random01() {sequence ^= sequence<<13; sequence ^= sequence>>17; sequence ^= sequence<<5; return (sequence & 0x00ffffff) / 16777216f;}
    private bool Allow() { if (frame != Time.frameCount) {frame=Time.frameCount;used=0;} return ++used <= 16; }

    public static bool TryPlay(RaycastHit hit,float offset)
    {
        if (!hit.collider) return false;
        var fx=Get(); if (!fx) return false;
        if (!fx.Allow()) return true; // Under overload skip visuals, never spawn legacy objects.
        var normal=hit.normal.sqrMagnitude < 0.01f ? Vector3.up : hit.normal.normalized;
        var pos=hit.point+normal*Mathf.Clamp(offset,0.003f,0.04f);
        switch (ZeroSurfaceTag.Classify(hit.collider))
        {
            case ZeroSurfaceKind.Metal:
                fx.Burst(fx.shard,pos,normal,7,0.028f,3.8f,0.25f,new Color(1,0.65f,0.23f,0.86f)); break;
            case ZeroSurfaceKind.Cyber:
                fx.Burst(fx.shard,pos,normal,6,0.029f,2.4f,0.25f,new Color(0.20f,0.87f,1,0.92f));
                fx.Burst(fx.pulse,pos,normal,1,0.14f,0.14f,0.16f,new Color(0.25f,0.78f,1,0.64f)); break;
            case ZeroSurfaceKind.Glass:
                fx.Burst(fx.shard,pos,normal,5,0.033f,1.8f,0.32f,new Color(0.70f,0.94f,1,0.65f)); break;
            case ZeroSurfaceKind.Wood:
                fx.Burst(fx.dust,pos,normal,5,0.12f,0.95f,0.37f,new Color(0.48f,0.31f,0.18f,0.68f)); break;
            default:
                fx.Burst(fx.dust,pos,normal,7,0.15f,1.35f,0.43f,new Color(0.62f,0.60f,0.55f,0.68f)); break;
        }
        return true;
    }

    public static void Pulse(Vector3 pos,Vector3 direction)
    {
        var fx=Get(); if (!fx || !fx.Allow()) return;
        fx.Burst(fx.pulse,pos+direction*0.04f,direction,1,0.065f,0.42f,0.075f,new Color(0.42f,0.83f,1,0.59f));
    }

    public static void FinalSignal(Vector3 world, bool contact)
    {
        var fx=Get();if(!fx || !fx.Allow())return;
        fx.Burst(fx.dust,world,Vector3.up,contact?18:5,contact?1.35f:.38f,contact?3.5f:.65f,contact?1.4f:.71f,new Color(.17f,.26f,.31f,.62f));
        fx.Burst(fx.shard,world,Vector3.up,contact?15:4,contact?.14f:.08f,contact?5f:2.5f,.39f,new Color(.34f,.78f,.82f,.72f));
    }

    public static void RelaySignal(Vector3 world)
    {
        var fx=Get();if(!fx || !fx.Allow())return;
        fx.Burst(fx.shard,world,Vector3.up,7,.060f,1.8f,.55f,new Color(.18f,.76f,.64f,.60f));
        fx.Burst(fx.pulse,world,Vector3.up,1,.62f,.2f,.64f,new Color(.32f,.92f,.77f,.65f));
    }

    private void Burst(ParticleSystem ps,Vector3 pos,Vector3 n,int count,float size,float speed,float life,Color color)
    {
        var side=Vector3.Cross(n,Mathf.Abs(n.y)<0.85f ? Vector3.up : Vector3.right).normalized;
        var up=Vector3.Cross(n,side);
        for (int i=0;i<count;i++)
        {
            float angle=Random01()*Mathf.PI*2,spread=Mathf.Sqrt(Random01())*0.98f;
            Vector3 tangent=(Mathf.Cos(angle)*side+Mathf.Sin(angle)*up)*spread;
            var p=new ParticleSystem.EmitParams {
                position=pos+tangent*size*0.12f,velocity=(n*(0.5f+Random01()*0.5f)+tangent)*speed*(0.55f+Random01()*0.65f),
                startSize=size*(0.7f+Random01()*0.48f),startLifetime=life*(0.74f+Random01()*0.48f),
                startColor=color,rotation=Random01()*360
            };
            ps.Emit(p,1);
        }
    }

    private void OnDestroy() { foreach(var m in materials) if(m) Destroy(m); if(instance==this) instance=null; }
}
