using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// Lower east wall only. A maintenance spur for the market drainage and a secured stock of replacement filters.
/// Built before saving Atrium. This never introduces a collider, touch target, pickup or route condition.
public static class AtriumRearService
{
    private const string Art="Assets/_Project/Art/Atrium/";
    private const string Street="Assets/_Project/Art/CyberStreet/";
    public const string RootName="Контур Д-9 — нижний техсервис";
    private static readonly Vector3 AxisX=Vector3.right,Up=Vector3.up,Fwd=Vector3.forward;

    public static void Build(Transform finish)
    {
        if(finish==null) return;
        var prior=finish.Find(RootName);
        if(prior!=null) Object.DestroyImmediate(prior.gameObject);
        Transform root=Add(finish,RootName,Vector3.zero,Quaternion.identity);
        root.SetPositionAndRotation(new(10.285f,0,19.5f),Quaternion.Euler(0,-90,0));
        // Replace the decorative vent at 18.8 only; the original collision wall is separate.
        foreach(var old in finish.GetComponentsInChildren<MeshRenderer>(true))
        {
            Vector3 p=old.transform.position;
            if(old.gameObject.name.StartsWith("Сервис / ",System.StringComparison.Ordinal) &&
               p.x>10.13f && p.x<10.33f && Mathf.Abs(p.z-18.8f)<.12f) old.enabled=false;
        }

        var skin=new Finishes();
        var kit=new ShopMesh();
        Envelope(kit,skin);
        Drainage(kit,skin);
        Breaker(kit,skin);
        Reserve(kit,skin);
        Practicals(kit,skin);

        var routeFace=AssetDatabase.LoadAssetAtPath<Material>(Art+"RouteIdentity/ATX_Maintenance.mat");
        kit.Panel(routeFace!=null?routeFace:skin.Print,new(-.18f,2.543f,.353f),new(1.39f,.70f),routeFace!=null?-1:3);
        kit.Save(root);

        Vector3 pumpAxis=(PumpTarget-PumpOrigin).normalized;
        Spot(root,"D9 / caged amber pump pendant",PumpOrigin+pumpAxis*.115f,PumpTarget,
            new(1f,.75f,.49f),2.72f,5.25f,62f,36f,true);
        Spot(root,"D9 / inspection bar under breaker lip",PanelOrigin+new Vector3(0,-.013f,.004f),PanelTarget,
            new(.56f,.76f,.80f),1.31f,.70f,74f,43f,false);

        View(root,"CAM / 09 Техконтур Д-9",new(7.84f,1.66f,16.18f),new(9.92f,1.29f,20.05f));
        View(root,"CAM / 10 Насос и питание",new(8.17f,1.50f,17.00f),new(10.0f,1.19f,18.79f));
        View(root,"CAM / 11 Резерв техсервиса",new(8.25f,1.65f,20.57f),new(10.0f,1.25f,21.78f));
    }


    // Both photometric sources are tied to the modeled optic. The key stays inside the
    // service spur instead of projecting from the route into the whole back wall.
    private static readonly Vector3 PumpOrigin=new(-1.78f,2.532f,.621f);
    private static readonly Vector3 PumpTarget=new(-2.20f,1.237f,.399f);
    private static readonly Vector3 PanelOrigin=new(.025f,2.095f,.509f);
    private static readonly Vector3 PanelTarget=new(.097f,1.593f,.366f);

    private static void Practicals(ShopMesh k,Finishes m)
    {
        var axis=(PumpTarget-PumpOrigin).normalized;
        var q=Quaternion.FromToRotation(Up,axis);
        // Bent steel arm, mounting rose, strain relief and a chained porcelain socket.
        k.Block(m.Cast,new(-1.78f,2.735f,.112f),new(.199f,.23f,.096f),.018f);
        foreach (float dx in new[]{-.069f,.069f})
            k.Bolt(m.Bare,new(-1.78f+dx,2.732f,.164f),Fwd,.013f);
        k.Spline(m.Bare,.022f,new(-1.78f,2.722f,.142f),new(-1.78f,2.752f,.290f),
            new(-1.773f,2.773f,.511f),new(-1.75f,2.747f,.612f),new(-1.728f,2.68f,.645f));
        k.Spline(m.Black,.010f,new(-1.97f,2.81f,.15f),new(-2.00f,2.624f,.29f),
            new(-1.877f,2.617f,.439f),new(-1.80f,2.736f,.534f),new(-1.731f,2.674f,.648f));
        k.Barrel(m.Ceramic,PumpOrigin-axis*.091f,axis,.041f,.097f,28);
        k.Lathe(m.Paint,PumpOrigin,axis,36,new(.02f,-.095f),new(.060f,-.082f),new(.093f,-.062f),
            new(.121f,-.026f),new(.147f,.019f),new(.147f,.030f),new(.137f,.033f));
        k.Lathe(m.Bare,PumpOrigin,axis,36,new(.138f,.030f),new(.126f,.015f),
            new(.090f,-.019f),new(.052f,-.034f));
        k.Lathe(m.Glass,PumpOrigin,axis,32,new(.048f,-.04f),new(.067f,-.022f),new(.071f,.011f),
            new(.067f,.044f),new(.047f,.077f),new(.020f,.085f),new(0,.086f));
        // Open wire protects the opal glass. It is not a second diffuse luminous disc.
        for(int i=0;i<8;i++)
        {
            Vector3 radial=q*Quaternion.AngleAxis(i*45f,Up)*AxisX;
            k.Spline(m.Black,.0058f,PumpOrigin+radial*.136f+axis*.026f,
                PumpOrigin+radial*.119f+axis*.065f,PumpOrigin+radial*.073f+axis*.101f,
                PumpOrigin+radial*.038f+axis*.108f);
        }
        k.Lathe(m.Bare,PumpOrigin,axis,36,new(.067f,.091f),new(.076f,.091f),new(.080f,.098f),
            new(.072f,.104f),new(.067f,.100f));
        // Enclosed five-slot inspection bar screwed to the breaker rim. Near field only.
        k.Block(m.Black,PanelOrigin+new Vector3(0,.044f,-.054f),new(.405f,.090f,.117f),.018f);
        k.Block(m.Bare,PanelOrigin+new Vector3(0,.021f,-.013f),new(.379f,.043f,.099f),.008f);
        k.Block(m.Strip,PanelOrigin,new(.338f,.014f,.073f),.005f);
        foreach(float x in new[]{-.120f,-.060f,0f,.060f,.12f})
            k.Block(m.Black,PanelOrigin+new Vector3(x,-.007f,0),new(.009f,.009f,.072f),.0025f);
    }
    private static void Envelope(ShopMesh k,Finishes m)
    {
        // A backed service chase inside the original alcove. Hardware stops well short of the traversable lane.
        for(int i=0;i<7;i++)
        {
            float x=-2.82f+i*.91f;
            k.Block(m.Concrete,new(x,1.31f,.014f),new(.905f,2.61f,.090f),.015f);
            if(i%2==0) k.Block(m.Paint,new(x+.44f,1.59f,.073f),new(.066f,2.32f,.107f),.010f);
        }
        k.Block(m.Black,new(0,.157f,.08f),new(6.43f,.265f,.152f),.026f);
        k.Block(m.Bare,new(0,2.85f,.101f),new(6.43f,.165f,.177f),.026f);
        k.Block(m.Black,new(-.18f,2.543f,.276f),new(1.48f,.74f,.143f),.026f);
        k.Block(m.Bare,new(0,2.657f,.115f),new(6.44f,.13f,.176f),.014f);

        // Separate smooth pipe and cable conduits, assembled from short ferrules and field bends.
        k.Spline(m.Paint,.067f,new(-2.81f,2.472f,.236f),new(-2.15f,2.478f,.246f),new(-.78f,2.478f,.246f),new(.72f,2.478f,.246f),new(2.07f,2.478f,.246f),new(2.95f,2.457f,.247f));
        k.Spline(m.Ochre,.031f,new(-2.74f,2.294f,.241f),new(-1.7f,2.304f,.270f),new(-.50f,2.304f,.272f),new(.71f,2.308f,.273f),new(2.26f,2.302f,.269f),new(3.0f,2.284f,.226f));
        for(int i=0;i<9;i++)
        {
            float x=-2.70f+i*.672f;
            k.Barrel(m.Bare,new(x,2.478f,.246f),AxisX,.079f,.041f,32);
            k.Barrel(m.Bare,new(x,2.306f,.270f),AxisX,.044f,.028f,30);
            k.Block(m.Black,new(x,2.383f,.101f),new(.074f,.35f,.131f),.010f);
            k.Bolt(m.Bare,new(x,2.37f,.184f),Fwd,.013f);
        }

        // Standard drainage grates are thin dressing on the known 0.015 m overlay.
        for(int i=0;i<8;i++)
        {
            float x=-2.89f+i*.80f;
            k.Block(m.Black,new(x,.024f,.65f),new(.75f,.013f,.41f),.005f);
            k.Block(m.Bare,new(x,.033f,.481f),new(.75f,.009f,.026f),.003f);
            k.Block(m.Bare,new(x,.033f,.820f),new(.75f,.009f,.026f),.003f);
            for(int j=0;j<12;j++)
                k.Block(m.Bare,new(x-.337f+j*.059f,.033f,.65f),new(.021f,.013f,.332f),.003f);
        }
    }

    private static void Drainage(ShopMesh k,Finishes m)
    {
        k.Block(m.Paint,new(-2.09f,.154f,.421f),new(1.63f,.265f,.69f),.036f);
        k.Block(m.Bare,new(-2.09f,.322f,.423f),new(1.54f,.089f,.60f),.020f);
        for(int side=-1;side<=1;side+=2)
        {
            k.Block(m.Paint,new(-2.15f+side*.44f,.409f,.414f),new(.238f,.17f,.36f),.021f);
            for(int j=0;j<2;j++) k.Bolt(m.Bare,new(-2.15f+side*.44f,.510f,.285f+j*.219f),Up,.025f);
        }
        // Cast pump volute, recessed front inspection face, independent axial motor to the right.
        Vector3 scroll=new(-2.39f,.755f,.513f);
        k.Lathe(m.Cast,scroll,Fwd,48,new(.00f,-.175f),new(.255f,-.175f),new(.300f,-.133f),new(.305f,.074f),
            new(.292f,.119f),new(.241f,.148f),new(.208f,.150f),new(.200f,.111f),new(.000f,.110f));
        k.Barrel(m.Bare,scroll+Fwd*.136f,Fwd,.257f,.031f,48);
        k.Barrel(m.Black,scroll+Fwd*.156f,Fwd,.211f,.016f,48);
        k.Barrel(m.Paint,scroll+Fwd*.164f,Fwd,.163f,.020f,48);
        k.Barrel(m.Bare,scroll+Fwd*.187f,Fwd,.054f,.027f,40);
        for(int i=0;i<10;i++)
        {
            float a=i*2*Mathf.PI/10;
            k.Bolt(m.Bare,scroll+new Vector3(Mathf.Cos(a)*.231f,Mathf.Sin(a)*.231f,.154f),Fwd,.019f);
        }
        Vector3 motor=new(-1.78f,.763f,.448f);
        k.Barrel(m.Paint,motor,AxisX,.203f,.477f,44);
        k.Barrel(m.Bare,motor-AxisX*.246f,AxisX,.225f,.060f,42);
        k.Barrel(m.Bare,motor+AxisX*.246f,AxisX,.223f,.057f,42);
        k.Barrel(m.Black,motor+AxisX*.286f,AxisX,.157f,.020f,42);
        for(int i=0;i<14;i++)
        {
            float a=i*360f/14f;
            Quaternion roll=Quaternion.AngleAxis(a,AxisX);
            k.Block(m.Cast,motor+roll*Up*.213f,new(.347f,.043f,.037f),.005f,roll);
        }
        for(int i=0;i<8;i++)
        {
            float a=(i+.5f)*Mathf.PI*2/8;
            k.Bolt(m.Bare,motor+AxisX*.278f+new Vector3(0,Mathf.Cos(a)*.190f,Mathf.Sin(a)*.190f),AxisX,.013f);
        }
        k.Block(m.Black,motor+new Vector3(-.06f,.19f,.04f),new(.223f,.153f,.223f),.027f);
        k.Spline(m.Cast,.099f,new(-2.44f,.97f,.46f),new(-2.44f,1.25f,.40f),new(-2.5f,1.44f,.33f),new(-2.68f,1.53f,.296f),new(-2.89f,1.63f,.283f),new(-2.96f,1.93f,.268f),new(-2.96f,2.47f,.246f));
        k.Barrel(m.Bare,new(-2.44f,1.08f,.434f),Up,.137f,.076f,42);
        k.Barrel(m.Bare,new(-2.96f,1.71f,.27f),Up,.134f,.062f,42);
        k.Barrel(m.Bare,new(-2.96f,2.43f,.249f),Up,.124f,.061f,42);
        k.Spline(m.Ochre,.037f,new(-1.48f,.78f,.413f),new(-1.41f,1.019f,.343f),new(-1.45f,1.15f,.230f),new(-1.57f,1.20f,.189f),new(-1.6f,1.51f,.178f),new(-1.6f,2.304f,.270f));
        k.Barrel(m.Bare,new(-1.60f,1.71f,.190f),Up,.058f,.074f,32);
        Gauge(k,m,new(-2.19f,1.43f,.424f),.116f,-29f);
        k.Block(m.Black,new(-2.03f,1.801f,.113f),new(.813f,.407f,.135f),.016f);
        k.Panel(m.Print,new(-2.03f,1.801f,.184f),new(.766f,.376f),0);
    }

    private static void Breaker(ShopMesh k,Finishes m)
    {
        // A purpose-built open maintenance cabinet: rails, breaker modules, sorted bundled conductors.
        // All of this remains scenery, with no simulation or dangerous real hardware guidance intended.
        var c=new Vector3(.052f,1.277f,.227f);
        k.Block(m.Black,c+new Vector3(0,0,-.061f),new(1.42f,1.78f,.249f),.046f);
        k.Block(m.Cast,c+new Vector3(0,-.015f,-.011f),new(1.23f,1.59f,.116f),.037f);
        k.Block(m.Paint,c+new Vector3(0,+.858f,.064f),new(1.43f,.12f,.37f),.034f);
        k.Block(m.Paint,c+new Vector3(0,-.858f,.064f),new(1.43f,.12f,.37f),.034f);
        for(int side=-1;side<=1;side+=2)
        {
            k.Block(m.Paint,c+new Vector3(side*.659f,0,.066f),new(.111f,1.711f,.363f),.031f);
            for(int j=0;j<6;j++) k.Bolt(m.Bare,c+new Vector3(side*.665f,-.671f+j*.266f,.256f),Fwd,.013f);
        }
        for(int row=0;row<3;row++)
        {
            float y=c.y+.459f-row*.38f;
            k.Block(m.Bare,new(.175f,y-.01f,.291f),new(1.012f,.056f,.062f),.007f);
            for(int i=0;i<6;i++)
            {
                float x=-.239f+.161f*i;
                var body=i%3==0?m.Ceramic:m.Paint;
                k.Block(body,new(x,y,.364f),new(.153f,.239f,.133f),.015f);
                k.Block(m.Black,new(x,y-.027f,.444f),new(.102f,.086f,.042f),.012f);
                Quaternion slope=Quaternion.Euler(i%4==0?22:-18,0,0);
                k.Block(i%4==0?m.Ochre:m.Bare,new(x,y-.022f,.483f),new(.067f,.054f,.043f),.008f,slope);
                k.Bolt(m.Bare,new(x,y+.077f,.435f),Fwd,.009f);
                k.Block(i%4==0?m.DiodeAmber:m.DiodeMint,new(x,y+.11f,.436f),new(.039f,.016f,.020f),.004f);
            }
        }
        for(int i=0;i<5;i++)
        {
            float x=-.224f+.157f*i;
            k.Spline(i%3==0?m.Ochre:i%3==1?m.Paint:m.Black,.013f,
                new(x,1.864f,.392f),new(x,1.978f,.437f),new(x+.046f,2.019f,.445f),new(x+.117f,2.039f,.409f),new(x+.174f,2.155f,.327f),new(x+.173f,2.276f,.292f));
            k.Bolt(m.Bare,new(x+.148f,2.162f,.344f),Fwd,.013f);
        }
        k.Block(m.Bare,new(.194f,2.003f,.420f),new(.969f,.051f,.048f),.009f);
        for(int i=0;i<2;i++)
        {
            k.Barrel(m.Bare,new(.711f,.906f+i*.69f,.477f),Up,.042f,.236f,28);
            k.Barrel(m.Black,new(.711f,.786f+i*.69f,.477f),Up,.023f,.031f,28);
        }

        Quaternion q=Quaternion.Euler(0,31f,0);
        Vector3 open=new(.901f,1.277f,.492f);
        k.Block(m.Ochre,open,new(.421f,1.719f,.072f),.034f,q);
        k.Block(m.Paint,open+q*new Vector3(0,0,.042f),new(.347f,1.588f,.036f),.018f,q);
        for(int i=0;i<6;i++)
            k.Block(m.Black,open+q*new Vector3(0,.43f-i*.058f,.062f),new(.258f,.023f,.012f),.004f,q);
        k.Block(m.Black,open+q*new Vector3(.094f,-.223f,.062f),new(.063f,.229f,.029f),.010f,q);
        k.Block(m.Bare,open+q*new Vector3(.094f,-.223f,.089f),new(.026f,.141f,.021f),.007f,q);
        k.Block(m.Black,new(-.131f,.513f,.315f),new(.617f,.253f,.10f),.015f);
        k.Panel(m.Print,new(-.131f,.513f,.368f),new(.574f,.229f),1);
    }

    private static void Reserve(ShopMesh k,Finishes m)
    {
        Vector3 rack=new(2.184f,.068f,.118f);
        k.Block(m.Black,rack+new Vector3(0,.921f,.049f),new(1.56f,1.649f,.167f),.038f);
        k.Block(m.Paint,rack+new Vector3(0,1.792f,.335f),new(1.57f,.112f,.554f),.031f);
        for (int i=0;i<=3;i++)
        {
            float y=.148f+i*.389f;
            k.Block(m.Bare,rack+new Vector3(0,y,.340f),new(1.52f,.087f,.568f),.023f);
            k.Block(m.Black,rack+new Vector3(0,y+.045f,.608f),new(1.44f,.024f,.048f),.007f);
        }
        for(int side=-1;side<=1;side+=2)
        {
            k.Block(m.Paint,rack+new Vector3(side*.726f,.913f,.541f),new(.105f,1.729f,.172f),.028f);
            for(int j=0;j<5;j++) k.Bolt(m.Bare,rack+new Vector3(side*.725f,.255f+j*.276f,.636f),Fwd,.017f);
        }
        // Old textile filter cans are repurposed as protected spares; lock bar makes this distinct from pickups.
        for(int i=0;i<4;i++)
        {
            var p=rack+new Vector3(-.53f+i*.342f,.294f,.335f);
            k.Barrel(i%2==0?m.Paint:m.Ceramic,p,Up,.105f,.205f,40);
            k.Barrel(m.Bare,p+Up*.113f,Up,.115f,.028f,40);
            k.Barrel(m.Bare,p-Up*.099f,Up,.112f,.021f,40);
            for(int j=0;j<9;j++)
            {
                float a=j*Mathf.PI*2/9;
                Quaternion spin=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
                k.Block(m.Black,p+spin*Fwd*.106f,new(.014f,.151f,.009f),.003f,spin);
            }
        }
        for(int i=0;i<3;i++)
        {
            var p=rack+new Vector3(-.445f+i*.436f,.667f,.344f);
            k.Block(i==1?m.Ochre:m.Paint,p,new(.386f,.235f,.40f),.027f);
            k.Block(m.Bare,p+new Vector3(0,.116f,0),new(.387f,.038f,.406f),.008f);
            k.Block(m.Black,p+new Vector3(0,-.021f,.205f),new(.147f,.062f,.031f),.011f);
            for(int s=-1;s<=1;s+=2) k.Bolt(m.Bare,p+new Vector3(s*.138f,.054f,.203f),Fwd,.012f);
        }
        for(int i=0;i<2;i++)
        {
            var p=rack+new Vector3(-.278f+i*.543f,1.068f,.320f);
            k.Block(m.Ceramic,p,new(.439f,.255f,.351f),.036f);
            k.Block(m.Paint,p+new Vector3(0,0,.176f),new(.313f,.123f,.019f),.012f);
            for(int j=0;j<4;j++) k.Block(m.Black,p+new Vector3(0,.037f-j*.024f,.186f),new(.272f,.009f,.015f),.002f);
        }
        k.Barrel(m.Bare,rack+new Vector3(0,.758f,.646f),AxisX,.022f,1.32f,24);
        k.Block(m.Ochre,rack+new Vector3(.021f,.733f,.672f),new(.09f,.11f,.051f),.014f);
        k.Block(m.Black,rack+new Vector3(.020f,1.544f,.369f),new(.851f,.382f,.097f),.016f);
        k.Panel(m.Print,rack+new Vector3(.020f,1.544f,.420f),new(.792f,.342f),2);
    }

    private static void Gauge(ShopMesh k,Finishes m,Vector3 p,float r,float needle)
    {
        k.Barrel(m.Black,p,Fwd,r*1.03f,.056f,40);
        k.Barrel(m.Bare,p+Fwd*.033f,Fwd,r,.019f,40);
        k.Barrel(m.Ceramic,p+Fwd*.045f,Fwd,r*.864f,.010f,40);
        for(int i=0;i<17;i++)
        {
            float ang=-115f+i*14.375f;
            Quaternion q=Quaternion.Euler(0,0,ang);
            k.Block(m.Black,p+Fwd*.054f+q*Up*(r*.69f),new(.008f,i%4==0?.021f:.011f,.006f),.0014f,q);
        }
        Quaternion n=Quaternion.Euler(0,0,needle);
        k.Block(m.Ochre,p+Fwd*.061f+n*Up*r*.26f,new(.013f,r*.96f,.006f),.003f,n);
        k.Barrel(m.Bare,p+Fwd*.064f,Fwd,r*.101f,.017f,24);
    }

    private static Transform Add(Transform parent,string label,Vector3 p,Quaternion q)
    {
        Transform t=new GameObject(label).transform;t.SetParent(parent,false);t.localPosition=p;t.localRotation=q;return t;
    }
    private static void Spot(Transform root,string label,Vector3 location,Vector3 aim,Color color,float radius,float intensity,float angle,float inner,bool casts)
    {
        var t=Add(root,label,location,Quaternion.LookRotation(aim-location));
        var l=t.gameObject.AddComponent<Light>();l.type=LightType.Spot;l.color=color;l.range=radius;l.intensity=intensity;
        l.spotAngle=angle;l.innerSpotAngle=inner;
        l.shadows=casts?LightShadows.Hard:LightShadows.None;
        if(casts){l.shadowStrength=.70f;l.shadowBias=.035f;l.shadowNormalBias=.035f;l.shadowNearPlane=.08f;
            l.shadowResolution=UnityEngine.Rendering.LightShadowResolution.Low;}
    }
    private static void View(Transform root,string label,Vector3 world,Vector3 target)
    {
        var view=Add(root,label,Vector3.zero,Quaternion.identity);
        view.SetPositionAndRotation(world,Quaternion.LookRotation(target-world));
    }

    private sealed class Finishes
    {
        public readonly Material Paint,Cast,Bare,Black,Ochre,Ceramic,Concrete,Print,DiodeAmber,DiodeMint,Glass,Strip;
        public Finishes()
        {
            Paint=Make("sealed petrol steel","CS_SteelPetrol",new(.72f,.77f,.73f),.60f,.53f);
            Cast=Make("rough mechanical cast iron","CS_PatchDeck",new(.63f,.66f,.66f),.61f,.42f);
            Bare=Make("machined nickel ferrules","CS_PatchDeck",new(.93f,.91f,.83f),.75f,.65f);
            Black=Make("graphite rubber and channels","CS_GlossGrime",new(.39f,.42f,.42f),.05f,.34f);
            Ochre=Make("aged ochre enamel","CS_SteelOcher",new(.88f,.72f,.57f),.32f,.49f);
            Ceramic=Make("ivory breaker ceramic","CS_GlossGrime",new(1.10f,1.00f,.78f),.01f,.44f);
            Concrete=Make("pitted service liner","CS_GlossGrime",new(.75f,.74f,.68f),.04f,.33f);
            Glass=Optic("opal_work_lens",new Color(3.2f,1.73f,.64f));
            Strip=Optic("inspection_bar_lens",new Color(.49f,1.10f,1.37f));
            Print=Make("stamped brass plates","",Color.white,.20f,.48f);
            Print.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"AtriumRearMaintenancePlates.png"));
            DiodeAmber=Make("amber equipment diode","",new(.93f,.42f,.09f),.04f,.60f);
            DiodeMint=Make("muted green equipment diode","",new(.38f,.76f,.61f),.04f,.60f);
            DiodeAmber.EnableKeyword("_EMISSION");DiodeAmber.SetColor("_EmissionColor",new Color(.72f,.25f,.034f));
            DiodeMint.EnableKeyword("_EMISSION");DiodeMint.SetColor("_EmissionColor",new Color(.12f,.34f,.23f));
            EditorUtility.SetDirty(Print);EditorUtility.SetDirty(DiodeAmber);EditorUtility.SetDirty(DiodeMint);
        }

        private static Material Optic(string key,Color glow)
        {
            var path=Art+"D9_"+key+".mat";
            var sh=Shader.Find("Universal Render Pipeline/Unlit");
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(sh){name="D9 "+key}; AssetDatabase.CreateAsset(m,path); }
            m.shader=sh;
            m.SetColor("_BaseColor",glow);
            EditorUtility.SetDirty(m);
            return m;
        }
        private static Material Make(string name,string source,Color tint,float metallic,float smoothness)
        {
            var sourceMat=string.IsNullOrEmpty(source)?null:AssetDatabase.LoadAssetAtPath<Material>(Street+source+".mat");
            string path=Art+"D9_"+name.Replace(' ','_')+".mat";
            Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null)
            {
                m=sourceMat!=null?new Material(sourceMat):new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.name="D9 "+name;
                AssetDatabase.CreateAsset(m,path);
            }
            else if(sourceMat!=null) m.CopyPropertiesFromMaterial(sourceMat);
            m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smoothness);
            m.SetFloat("_BumpScale",.58f);
            m.SetFloat("_OcclusionStrength",.58f);
            m.SetTextureScale("_BaseMap",Vector2.one);
            EditorUtility.SetDirty(m);
            return m;
        }
    }

    private sealed class ShopMesh
    {
        private readonly Dictionary<Material,Part> bins=new();
        private Part For(Material mat)
        {
            if(!bins.TryGetValue(mat,out var p)) bins[mat]=p=new Part();
            return p;
        }

        public void Block(Material mat,Vector3 p,Vector3 size,float rounding,Quaternion q=default)
        {
            if(q.x==0f && q.y==0f && q.z==0f && q.w==0f) q=Quaternion.identity;
            var dst=For(mat);Vector3 half=size*.5f;
            float radius=Mathf.Min(rounding,Mathf.Min(half.x,Mathf.Min(half.y,half.z))*.72f);
            Vector3 core=half-Vector3.one*radius;
            Vector3[] normals={Fwd,-Fwd,AxisX,-AxisX,Up,-Up};
            // Rounded six-face net; 4 samples per axis carry a true modeled bevel.
            const int count=4;
            foreach(var n in normals)
            {
                Vector3 u=Vector3.Cross(Mathf.Abs(n.y)>.9f ? Fwd : Up,n),v=Vector3.Cross(n,u);
                float hx=Extent(half,u),hy=Extent(half,v),hz=Extent(half,n);
                int start=dst.V.Count;
                for(int y=0;y<count;y++) for(int x=0;x<count;x++)
                {
                    float lx=Coord(x,hx,radius),ly=Coord(y,hy,radius);
                    Vector3 point=n*hz+u*lx+v*ly;
                    Vector3 clamped=new(Mathf.Clamp(point.x,-core.x,core.x),Mathf.Clamp(point.y,-core.y,core.y),Mathf.Clamp(point.z,-core.z,core.z));
                    Vector3 outward=(point-clamped).normalized;
                    dst.Put(p+q*(clamped+outward*radius),q*outward,new(lx*.51f+p.x*.18f,ly*.51f+p.y*.23f));
                    if(x==count-1||y==count-1)continue;
                    int i=start+y*count+x;
                    dst.Tri(i,i+1,i+count+1);dst.Tri(i,i+count+1,i+count);
                }
            }
        }
        private static float Extent(Vector3 h,Vector3 n)=>Mathf.Abs(n.x)*h.x+Mathf.Abs(n.y)*h.y+Mathf.Abs(n.z)*h.z;
        private static float Coord(int i,float h,float r)=>i==0?-h:i==1?-h+r:i==2?h-r:h;

        public void Barrel(Material m,Vector3 p,Vector3 axis,float radius,float depth,int n)
        {
            float h=depth*.5f,e=Mathf.Min(.018f,depth*.23f,radius*.14f);
            Lathe(m,p,axis,n,new(0,-h),new(radius-e,-h),new(radius,-h+e),new(radius,h-e),new(radius-e,h),new(0,h));
        }
        public void Bolt(Material m,Vector3 p,Vector3 axis,float radius)
        {
            Lathe(m,p,axis,10,new(0,-radius*.22f),new(radius*1.10f,-radius*.22f),new(radius*1.15f,0),new(radius*.97f,radius*.19f),new(0,radius*.19f));
            Lathe(m,p+axis*(radius*.26f),axis,6,new(radius*.76f,-radius*.21f),new(radius*.91f,-radius*.10f),
                new(radius*.91f,radius*.28f),new(radius*.72f,radius*.44f),new(0,radius*.44f));
        }
        public void Lathe(Material mat,Vector3 p,Vector3 axis,int n,params Vector2[] ry)
        {
            var dst=For(mat);int at=dst.V.Count;int width=n+1;
            var q=Quaternion.FromToRotation(Up,axis.normalized);
            for(int j=0;j<ry.Length;j++)
            {
                Vector2 slope=(ry[Mathf.Min(ry.Length-1,j+1)]-ry[Mathf.Max(0,j-1)]).normalized;
                for(int i=0;i<=n;i++)
                {
                    float a=i*2*Mathf.PI/n;
                    float x=Mathf.Sin(a),z=Mathf.Cos(a);
                    dst.Put(p+q*new Vector3(x*ry[j].x,ry[j].y,z*ry[j].x),
                        q*new Vector3(slope.y*x,-slope.x,slope.y*z).normalized,
                        new((float)i/n*Mathf.PI*Mathf.Max(.08f,ry[j].x)+p.x*.22f,ry[j].y*.51f+p.y*.22f));
                    if(i==n||j==ry.Length-1) continue;
                    int k=at+j*width+i;
                    if(ry[j].x>.0001f)dst.Tri(k,k+1,k+width+1);
                    if(ry[j+1].x>.0001f)dst.Tri(k,k+width+1,k+width);
                }
            }
        }

        public void Spline(Material mat,float radius,params Vector3[] points)
        {
            const int steps=5,rings=12;
            var samples=new List<Vector3>(points.Length*steps);
            for(int i=0;i<points.Length-1;i++)
                for(int j=0;j<steps;j++)
                {
                    Vector3 a=points[Mathf.Max(0,i-1)],b=points[i],c=points[i+1],d=points[Mathf.Min(points.Length-1,i+2)];
                    float t=(float)j/steps;
                    samples.Add(.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t));
                }
            samples.Add(points[points.Length-1]);
            var dst=For(mat);int start=dst.V.Count;
            float length=0f;
            for(int i=0;i<samples.Count;i++)
            {
                if(i>0)length+=Vector3.Distance(samples[i-1],samples[i]);
                Vector3 t=(samples[Mathf.Min(samples.Count-1,i+1)]-samples[Mathf.Max(0,i-1)]).normalized;
                Vector3 u=Vector3.Cross(t,Mathf.Abs(t.z)>.94f?Up:Fwd).normalized;
                Vector3 v=Vector3.Cross(t,u);
                for(int j=0;j<=rings;j++)
                {
                    float a=j*2*Mathf.PI/rings;
                    Vector3 n=u*Mathf.Cos(a)+v*Mathf.Sin(a);
                    dst.Put(samples[i]+n*radius,n,new((float)j/rings*Mathf.PI*radius,length*.51f));
                    if(i==samples.Count-1||j==rings) continue;
                    int k=start+i*(rings+1)+j,next=k+rings+1;
                    dst.Tri(k,k+1,next);dst.Tri(k+1,next+1,next);
                }
            }
        }
        public void Panel(Material mat,Vector3 p,Vector2 size,int tile)
        {
            var dst=For(mat);int q=dst.V.Count;
            float lo=tile<0?0:(tile%2)*.5f+.014f;
            float hi=tile<0?1:lo+.472f;
            float bottom=tile<0?0:tile<2?.518f:.018f;
            float top=tile<0?1:bottom+.464f;
            float x=size.x*.5f,y=size.y*.5f;
            // +Z is the viewer-facing side. Local -X is screen right from that angle.
            dst.Put(p+new Vector3(-x,-y,0),Fwd,new(hi,bottom));
            dst.Put(p+new Vector3(+x,-y,0),Fwd,new(lo,bottom));
            dst.Put(p+new Vector3(-x,+y,0),Fwd,new(hi,top));
            dst.Put(p+new Vector3(+x,+y,0),Fwd,new(lo,top));
            dst.Tri(q,q+1,q+2);dst.Tri(q+2,q+1,q+3);
        }

        public void Save(Transform root)
        {
            foreach(var set in bins)
            {
                var m=set.Key;
                string file="D9_Mesh_"+m.name.Replace(' ','_').Replace('-','_');
                string path=Art+file+".asset";
                Mesh made=set.Value.Build(file);
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(mesh==null){ mesh=made;AssetDatabase.CreateAsset(mesh,path); }
                else{ EditorUtility.CopySerialized(made,mesh); Object.DestroyImmediate(made);EditorUtility.SetDirty(mesh); }
                var go=new GameObject(m.name,typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(root,false);
                go.isStatic=true;
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=m;
                r.lightProbeUsage=LightProbeUsage.BlendProbes;
                r.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
                r.shadowCastingMode=m.name.Contains("rough mechanical cast iron")?ShadowCastingMode.On:ShadowCastingMode.Off;
            }
        }
    }

    private sealed class Part
    {
        public readonly List<Vector3> V=new();
        private readonly List<Vector3> normal=new();
        private readonly List<Vector2> uv=new();
        private readonly List<int> indices=new();
        public void Put(Vector3 p,Vector3 n,Vector2 t){V.Add(p);normal.Add(n);uv.Add(t);}
        public void Tri(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
        public Mesh Build(string name)
        {
            var mesh=new Mesh{name=name};
            if(V.Count>ushort.MaxValue)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(V);mesh.SetNormals(normal);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
