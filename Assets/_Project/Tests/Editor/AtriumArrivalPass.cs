#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Obj=UnityEngine.Object;

// Art-only, in metres. Float geometry is generated in station-local coordinates and batched by finish.
// No colliders, gameplay objects, or alterations to the existing weapon benches or gate surrounds.
public static class AtriumArrivalPass
{
    const string A="Assets/_Project/Art/Atrium/ArrivalPrintForms.png";
    const string D="Assets/_Project/Scenes/Atrium/";
    static Material enamel,body,lip,pad,dark,pearl,metal,print,screen,ochre;
    const string Root="Arrival / Bureau of passage";
    public static void Apply(Transform shell,Transform scenic,string folder)
    {
        if(scenic==null)throw new ArgumentNullException(nameof(scenic));
        for(int i=scenic.childCount-1;i>=0;i--)
            if(scenic.GetChild(i).name==Root)Obj.DestroyImmediate(scenic.GetChild(i).gameObject);
        var root=new GameObject(Root).transform;root.SetParent(scenic,false);
        Material Get(string n) => AssetDatabase.LoadAssetAtPath<Material>(D+n+".mat") ??
            throw new InvalidOperationException("Missing Atrium finish: "+n);
        body=Get("AT_AL_Surface_ServicePowder"); enamel=Get("AT_AL_Surface_ClinicEnamel");
        lip=Get("AT_AL_Surface_CounterLip"); pad=Get("AT_AL_Surface_TexturedRubber");
        dark=Get("AT_AL_Surface_DarkPostSteel"); pearl=Get("AT_AL_IvoryGlass");
        metal=Get("AT_AL_Surface_CounterSatin"); ochre=Get("AT_AL_Ocher");
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(A) ?? throw new InvalidOperationException("Missing ArrivalPrintForms art.");
        if(AssetImporter.GetAtPath(A) is TextureImporter ti && (ti.npotScale!=TextureImporterNPOTScale.None || ti.wrapMode!=TextureWrapMode.Clamp))
        { ti.npotScale=TextureImporterNPOTScale.None;ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=2048;ti.mipmapEnabled=true;ti.SaveAndReimport();tex=AssetDatabase.LoadAssetAtPath<Texture2D>(A); }
        Material Make(string n,bool lit)
        {
            string p=folder+"/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}
            m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",lit?.47f:.24f);
            if(lit){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.white*.55f);m.SetTexture("_EmissionMap",tex);}
            EditorUtility.SetDirty(m);return m;
        }
        print=Make("Arrival_Letterpress",false);screen=Make("Arrival_Phosphor",true);
        var gate=new Shop(root,new(3.85f,3,-.24f),0,"TicketValidator",folder);
        Validator(gate);gate.Save();
        var office=new Shop(root,new(-5.84f,3,-3.91f),180,"PassOffice",folder);
        Office(office);office.Save();PendantPair(root,folder);
    }

    // Two separate pools: the entry should read from hanging glass and reflected pavement,
    // not an invisible point parked at eye height. Units are metres; floor here is Y=3.
    static void PendantPair(Transform root,string folder)
    {
        var hardware = new Shop(root,Vector3.zero,0,"FareHallPendules",folder);
        Material Glass(string key,Color hdr)
        {
            string path=folder+"/"+key+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(shader==null)throw new InvalidOperationException("Missing URP lamp-glass shader.");
            if(!mat){mat=new Material(shader){name=key};AssetDatabase.CreateAsset(mat,path);}
            if(mat.shader!=shader)mat.shader=shader;
            mat.SetColor("_BaseColor",hdr);
            EditorUtility.SetDirty(mat);
            return mat;
        }
        // Old enamel inspection pendant: amber pool on the entry bench and first fork.
        Head(new(-2.70f,5.92f,-.89f),new(-1.59f,3.43f,-1.08f),
            "Fare inspection / sodium china hat",new(1f,.62f,.34f),
            Glass("AT_Arrival_SodiumOpal",new(3.90f,1.77f,.54f)),11.3f,56,4.7f,true);
        // Slightly narrower clean-silver task light on the contactless reader; no spill across the room.
        Head(new(3.49f,5.94f,-.98f),new(3.96f,3.93f,-.22f),
            "Validator / blue-white downlight",new(.55f,.81f,1f),
            Glass("AT_Arrival_ColdOpal",new(1.38f,2.50f,3.22f)),6.1f,47,3.85f,false);
        hardware.Save();
        void Head(Vector3 c,Vector3 target,string label,Color hue,Material glass,float watt,float angle,float range,bool shadow)
        {
            Vector3 axis=(c-target).normalized;
            Quaternion tilt=Quaternion.FromToRotation(Vector3.up,axis);
            Vector3 At(float x,float y,float z)=>c+tilt*new Vector3(x,y,z);
            var top=At(0,.345f,0); var ceiling=new Vector3(top.x,8.625f,top.z);
            // Ceiling rose, steel drop with compression couplings and a short rubber flex.
            hardware.Tube(metal,ceiling,ceiling+Vector3.up*.034f,.108f,26);
            hardware.Tube(dark,top+Vector3.up*.09f,ceiling,.014f,12);
            hardware.Tube(lip,top+Vector3.up*.09f,top+Vector3.up*.17f,.026f,14);
            hardware.Tube(dark,At(0,.26f,0),top+Vector3.up*.13f,.031f,16);
            hardware.Tube(lip,At(0,.245f,0),At(0,.297f,0),.074f,26);
            // Smooth rolled outer brim, shaded reflector interior and recessed, actually luminous lens.
            hardware.Shade(enamel,c,tilt,new Vector2[]{new(.306f,0),new(.311f,.011f),new(.303f,.027f),new(.253f,.040f),new(.225f,.065f),new(.186f,.122f),new(.134f,.188f),new(.080f,.217f),new(.071f,.252f)},false);
            hardware.Shade(metal,c,tilt,new Vector2[]{new(.303f,.003f),new(.298f,.020f),new(.242f,.038f),new(.219f,.064f),new(.190f,.091f)},true);
            hardware.Tube(glass,At(0,.071f,0),At(0,.081f,0),.207f,36);
            foreach(float x in new[]{-.136f,.136f})
            {
                float extent=Mathf.Sqrt(.285f*.285f-x*x);
                hardware.Tube(lip,At(x,.014f,-extent),At(x,.014f,extent),.006f,8);
            }
            var go=new GameObject(label);go.transform.SetParent(hardware.Root,false);
            go.transform.SetPositionAndRotation(c-axis*.024f,Quaternion.LookRotation(-axis,Vector3.forward));
            var l=go.AddComponent<Light>();
            l.type=LightType.Spot;l.color=hue;l.intensity=watt;l.spotAngle=angle;
            l.innerSpotAngle=angle*.57f;l.range=range;l.renderMode=LightRenderMode.Auto;
            l.shadows=shadow?LightShadows.Hard:LightShadows.None;
            if(shadow){l.shadowStrength=.87f;l.shadowBias=.02f;l.shadowNormalBias=.13f;l.shadowNearPlane=.06f;l.shadowResolution=LightShadowResolution.Medium;}
        }
    }
    static void Validator(Shop s)
    {
        // Cast plinth, turned neck, and asymmetric sheet metal fascia with a raised scanner shelf.
        s.Plate(dark,0,.065f,0,.55f,.13f,.29f,.055f);
        s.Plate(metal,0,.143f,0,.49f,.048f,.26f,.023f);
        s.Plate(body,0,.57f,0,.35f,.86f,.22f,.060f);
        s.Plate(pad,0,.55f,-.117f,.277f,.67f,.020f,.037f);
        for(int i=0;i<6;i++)s.Plate(dark,0,.36f+i*.052f,-.136f,.19f,.015f,.018f,.007f);
        s.Plate(lip,0,.875f,-.021f,.43f,.064f,.25f,.025f);
        s.Plate(dark,0,1.22f,-.007f,.74f,.72f,.307f,.104f);
        s.Plate(lip,0,1.242f,-.135f,.728f,.657f,.102f,.094f);
        s.Plate(enamel,0,1.249f,-.179f,.704f,.628f,.092f,.085f);
        s.Plate(pad,-.050f,1.293f,-.225f,.465f,.285f,.057f,.042f);
        s.Plate(dark,-.050f,1.293f,-.2525f,.415f,.235f,.012f,.026f);
        s.Card(0,-.050f,1.293f,-.2595f,.398f,.215f,true);
        s.Card(1,-.052f,1.488f,-.227f,.290f,.087f);
        // Striped transparent cover on the contactless reader with tactile bead and chamfered bezel.
        s.Plate(lip,.241f,1.300f,-.221f,.126f,.261f,.067f,.044f);
        s.Plate(dark,.241f,1.300f,-.261f,.101f,.234f,.031f,.037f);
        for(int j=0;j<3;j++)s.Arc(pearl,new(.242f,1.279f,-.279f),.015f+j*.010f,46,134,.0017f);
        s.Disc(ochre,.242f,1.259f,-.279f,.0038f,.003f);
        foreach(float x in new[]{-.297f,.297f})foreach(float y in new[]{1.002f,1.505f})s.Screw(x,y,-.226f,.010f);
        s.Plate(pad,-.044f,1.071f,-.233f,.356f,.048f,.042f,.019f);
        s.Plate(lip,-.044f,1.053f,-.255f,.324f,.012f,.038f,.005f);
        // Receipt still feeding: folded curl, front face actually carries the printed form.
        s.Card(2,-.057f,1.012f,-.266f,.105f,.080f);
        for(int i=0;i<4;i++){float x=-.098f+i*.029f;s.Plate(metal,x,.962f,-.234f,.011f,.027f,.010f,.004f);}
        // Shoulder-mounted paper roll drum, pressed circular lid and external retaining clip.
        var a=new Vector3(.375f,1.117f,-.035f);
        s.Tube(pad,a,a+Vector3.right*.045f,.099f);a.x+=.035f;
        s.Tube(enamel,a,a+Vector3.right*.110f,.093f);a.x+=.110f;
        s.Tube(lip,a,a+Vector3.right*.008f,.097f);a.x+=.008f;
        s.Tube(pad,a,a+Vector3.right*.008f,.065f);
        s.Tube(ochre,a+Vector3.right*.008f,a+Vector3.right*.016f,.020f);
        // Entry-side guard hoop recedes along the pre-existing rail, never across either route.
        for(int j=0;j<2;j++)
        { float x=.79f+j*.86f;s.Plate(metal,x,.029f,.075f,.152f,.055f,.184f,.022f);s.Tube(dark,new(x,.05f,.075f),new(x,.756f,.075f),.031f);}
        s.Rail(lip,new[]{new Vector3(.79f,.67f,.075f),new(.79f,.815f,.075f),new(.798f,.851f,.075f),new(.817f,.877f,.075f),new(.853f,.892f,.075f),new(1.59f,.892f,.075f),new(1.626f,.877f,.075f),new(1.645f,.852f,.075f),new(1.65f,.815f,.075f),new(1.65f,.67f,.075f)},.027f);
    }
    static void Office(Shop s)
    {
        // Shallow keyed service wicket: within the non-walkable wall band, under 45 cm projection.
        s.Plate(dark,0,1.31f,-.015f,2.81f,2.54f,.145f,.071f);
        s.Plate(body,0,.53f,-.100f,2.68f,.86f,.093f,.043f);
        for(int i=0;i<3;i++)
        {
            float x=-.879f+i*.88f;
            s.Plate(enamel,x,.55f,-.154f,.834f,.755f,.049f,.038f);
            s.Plate(dark,x,.832f,-.184f,.183f,.033f,.027f,.012f);
            s.Plate(lip,x,.825f,-.203f,.151f,.018f,.045f,.008f);
            foreach(float dx in new[]{-.33f,.33f})s.Screw(x+dx,.245f,-.184f,.011f);
        }
        // Ribbed shutter half-open over printed service timetables. Narrow slats have a proud folded return.
        s.Plate(pad,-.34f,1.59f,-.083f,1.76f,1.065f,.056f,.032f);
        s.Card(8,-.72f,1.477f,-.115f,.69f,.341f);s.Card(4,.016f,1.477f,-.115f,.64f,.341f);
        for(int j=0;j<5;j++)
        { float y=2.113f-j*.067f;s.Plate(metal,-.34f,y,-.132f,1.79f,.063f,.051f,.014f);
          s.Plate(lip,-.34f,y-.024f,-.160f,1.76f,.008f,.009f,.003f); }
        foreach(float x in new[]{-1.255f,.577f})
        {s.Plate(enamel,x,1.604f,-.146f,.076f,1.16f,.122f,.029f);s.Plate(lip,x,1.60f,-.207f,.027f,1.08f,.021f,.009f);}
        s.Plate(body,0,2.367f,-.124f,2.72f,.38f,.154f,.062f);s.Plate(lip,0,2.181f,-.180f,2.66f,.023f,.109f,.010f);
        s.Card(3,-.17f,2.367f,-.205f,1.64f,.289f,true);
        s.Plate(metal,0,1.029f,-.172f,2.72f,.096f,.354f,.040f);
        s.Plate(lip,0,.998f,-.342f,2.67f,.040f,.041f,.016f);
        // Rolled tray edges surrounding an actual recessed pass hand-off aperture.
        s.Plate(pad,-.33f,1.085f,-.189f,.514f,.021f,.224f,.009f);
        s.Plate(lip,-.33f,1.104f,-.089f,.521f,.041f,.021f,.008f);
        foreach(float x in new[]{-.584f,-.076f})s.Plate(metal,x,1.099f,-.19f,.021f,.034f,.214f,.008f);
        s.Card(2,-.33f,1.174f,-.119f,.175f,.104f);
        // Clock face with separate bezel, twelve indices, and independent hour/minute hands.
        s.Disc(lip,1.024f,1.950f,-.115f,.154f,.054f);s.Disc(enamel,1.024f,1.950f,-.145f,.137f,.012f);
        for(int j=0;j<12;j++){float t=j*Mathf.PI/6;var v=new Vector3(Mathf.Sin(t),Mathf.Cos(t),0);var c=new Vector3(1.024f,1.950f,-.157f);
            s.Tube(dark,c+v*.106f,c+v*.124f,j%3==0?.0038f:.0025f,6);}
        var hub=new Vector3(1.024f,1.950f,-.161f);s.Tube(dark,hub,hub+new Vector3(-.052f,.040f,0),.005f,8);
        s.Tube(ochre,hub,hub+new Vector3(.085f,.036f,0),.0035f,8);s.Disc(lip,hub.x,hub.y,hub.z-.003f,.011f,.006f);
        // Talk-back grille with concentric perforations, guarded brass button and folded label frame.
        s.Plate(lip,1.009f,1.426f,-.128f,.507f,.544f,.071f,.043f);s.Plate(body,1.009f,1.426f,-.169f,.474f,.509f,.026f,.032f);
        s.Disc(lip,1.009f,1.494f,-.197f,.116f,.023f);s.Disc(metal,1.009f,1.494f,-.211f,.104f,.008f);
        for(int ring=1;ring<=3;ring++)for(int j=0;j<ring*7;j++){float an=2*Mathf.PI*j/(ring*7)+ring*.34f;
            s.Disc(pad,1.009f+Mathf.Sin(an)*.023f*ring,1.494f+Mathf.Cos(an)*.023f*ring,-.217f,.0068f,.003f,10);}
        s.Disc(dark,.881f,1.285f,-.209f,.037f,.029f);s.Disc(ochre,.881f,1.285f,-.228f,.027f,.012f);s.Card(6,1.092f,1.279f,-.188f,.173f,.078f);
        // Transaction light under the valance and worn bump rail with two wall saddles.
        s.Plate(pad,-.33f,2.170f,-.205f,1.5f,.046f,.075f,.014f);
        s.Plate(pearl,-.33f,2.148f,-.236f,1.43f,.023f,.028f,.009f);
        s.Rail(lip,new[]{new Vector3(-1.04f,.308f,-.171f),new(-1.04f,.308f,-.246f),new(-1.023f,.308f,-.272f),new(-.99f,.308f,-.283f),new(.99f,.308f,-.283f),new(1.023f,.308f,-.272f),new(1.04f,.308f,-.246f),new(1.04f,.308f,-.171f)},.027f);
        // A small external form rack on the jamb: separate envelopes rise above each folded-metal pocket.
        s.Plate(dark,1.745f,1.36f,-.042f,.622f,1.10f,.092f,.039f);
        s.Card(10,1.745f,1.79f,-.092f,.55f,.123f);
        for(int j=0;j<3;j++)
        {
            float y=1.006f+j*.225f,z=-.117f;
            s.Plate(ochre,1.745f,y+.080f,z,.411f,.192f,.026f,.009f);s.Card(j==1?7:2,1.745f,y+.085f,z-.015f,.396f,.18f);
            s.Plate(body,1.745f,y-.005f,-.158f,.538f,.113f,.054f,.015f);
            s.Plate(lip,1.745f,y+.048f,-.183f,.516f,.011f,.019f,.004f);
            foreach(float x in new[]{1.498f,1.992f})s.Screw(x,y,-.187f,.008f);
        }
        var lamp=new GameObject("Wicket task light").AddComponent<Light>();lamp.transform.SetParent(s.Root,false);
        lamp.transform.localPosition=new(-.30f,2.151f,-.262f);
        lamp.transform.localRotation=Quaternion.LookRotation(new Vector3(0,-1,.10f));
        lamp.type=LightType.Spot;lamp.spotAngle=78;lamp.innerSpotAngle=40;lamp.range=1.57f;lamp.intensity=2.7f;lamp.color=new(1f,.73f,.47f);
        lamp.shadows=LightShadows.None;lamp.renderMode=LightRenderMode.Auto;
    }
    sealed class Part
    {
        public readonly List<Vector3> pos=new(),normal=new();public readonly List<Vector2> uv=new();public readonly List<int> tri=new();
        public int V(Vector3 p,Vector3 n,Vector2 u){int k=pos.Count;pos.Add(p);normal.Add(n);uv.Add(u);return k;}
        public void T(int a,int b,int c){tri.Add(a);tri.Add(b);tri.Add(c);}
    }
    sealed class Shop
    {
        public readonly Transform Root;readonly string name,folder;
        readonly Dictionary<Material,Part> parts=new();
        public Shop(Transform owner,Vector3 p,float yaw,string name,string folder)
        {
            this.name=name;this.folder=folder;Root=new GameObject(name).transform;
            Root.SetParent(owner,false);Root.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        }
        Part P(Material m){if(!parts.TryGetValue(m,out var p)){p=new Part();parts.Add(m,p);}return p;}
        // Front, return and rear hems on a precisely rounded rectangle; no geometry scaled at runtime.
        public void Plate(Material mat,float x,float y,float z,float w,float h,float depth,float r)
        {
            var p=P(mat);var c=new Vector3(x,y,z);r=Mathf.Min(r,Mathf.Min(w,h)*.47f);
            float bevel=Mathf.Min(r*.48f,depth*.23f);
            const int n=24;var at=new Vector2[n];var norm=new Vector2[n];var ring=new int[4,n];
            float[] longitudinal={-depth*.5f,-depth*.5f+bevel,depth*.5f-bevel,depth*.5f};
            for(int j=0;j<n;j++)
            { int q=j/6;float t=(q+((j%6)/5f))*Mathf.PI*.5f;var a=new Vector2(Mathf.Cos(t),Mathf.Sin(t));
                var o=new Vector2(q is 0 or 3?w*.5f-r:-w*.5f+r,q<=1?h*.5f-r:-h*.5f+r);
                at[j]=o+a*r;norm[j]=a;
                for(int l=0;l<4;l++)
                {Vector2 v=at[j]-(l==0||l==3?bevel:0)*a;Vector3 side=new(a.x,a.y,0);
                    var no=l==0?(side*.36f+Vector3.back).normalized:l==3?(side*.36f+Vector3.forward).normalized:side;
                    ring[l,j]=p.V(c+new Vector3(v.x,v.y,longitudinal[l]),no,new((x+v.x)*.83f+(l==1||l==2?longitudinal[l]:0),(y+v.y)*.83f));}
            }
            int[] capF=new int[n],capB=new int[n];int fc=p.V(c+Vector3.back*depth*.5f,Vector3.back,new(x*.83f,y*.83f));
            int bc=p.V(c+Vector3.forward*depth*.5f,Vector3.forward,new(x*.83f,y*.83f));
            for(int j=0;j<n;j++)
            {Vector2 v=at[j]-bevel*norm[j];Vector2 uv=new((x+v.x)*.83f,(y+v.y)*.83f);
                capF[j]=p.V(c+new Vector3(v.x,v.y,-depth*.5f),Vector3.back,uv);
                capB[j]=p.V(c+new Vector3(v.x,v.y,depth*.5f),Vector3.forward,uv);}
            for(int j=0;j<n;j++)
            {int k=(j+1)%n;p.T(fc,capF[k],capF[j]);p.T(bc,capB[j],capB[k]);
                for(int l=0;l<3;l++){p.T(ring[l,j],ring[l,k],ring[l+1,k]);p.T(ring[l,j],ring[l+1,k],ring[l+1,j]);}}
        }

        public void Tube(Material m,Vector3 a,Vector3 b,float radius,int steps=20)
        {
            var p=P(m);var dir=(b-a).normalized;
            var u=Vector3.Cross(Mathf.Abs(dir.y)<.9f?Vector3.up:Vector3.right,dir).normalized;var v=Vector3.Cross(dir,u);
            int i0=p.pos.Count;float len=(b-a).magnitude;
            for(int j=0;j<=steps;j++){float f=(float)j/steps,t=f*2*Mathf.PI;Vector3 n=u*Mathf.Cos(t)+v*Mathf.Sin(t);
                p.V(a+radius*n,n,new(f*2*Mathf.PI*radius,a.y));p.V(b+radius*n,n,new(f*2*Mathf.PI*radius,a.y+len));}
            int fc=p.V(a,-dir,Vector2.one*.5f),bc=p.V(b,dir,Vector2.one*.5f);
            int ends=p.pos.Count;
            for(int j=0;j<=steps;j++){float t=(float)j/steps*2*Mathf.PI;float co=Mathf.Cos(t),si=Mathf.Sin(t);
                var n=u*co+v*si;var uv=new Vector2(co,si)*radius;p.V(a+n*radius,-dir,uv);p.V(b+n*radius,dir,uv);}
            for(int j=0;j<steps;j++){int t=i0+j*2,k=t+2;p.T(t,k,k+1);p.T(t,k+1,t+1);
                int ce=ends+j*2;p.T(fc,ce+2,ce);p.T(bc,ce+1,ce+3);}
        }

        public void Shade(Material m,Vector3 center,Quaternion rotation,Vector2[] profile,bool inside)
        {
            const int count=36;
            var p=P(m);int first=p.pos.Count;
            for(int j=0;j<profile.Length;j++)
            {
                Vector2 v=profile[j], slope=profile[Math.Min(j+1,profile.Length-1)]-profile[Math.Max(0,j-1)];
                for(int k=0;k<=count;k++)
                {
                    float f=k/(float)count,t=f*2*Mathf.PI;
                    Vector3 radial=new(Mathf.Cos(t),0,Mathf.Sin(t));
                    var n=(radial*slope.y-Vector3.up*slope.x).normalized*(inside?-1f:1f);
                    p.V(center+rotation*(radial*v.x+Vector3.up*v.y),rotation*n,new(f*1.7f,v.y));
                    if(j==0 || k==count)continue;
                    int a=first+(j-1)*(count+1)+k,b=a+1,c=a+count+1,d=c+1;
                    if(!inside){p.T(a,c,b);p.T(b,c,d);}else{p.T(a,b,c);p.T(b,d,c);}
                }
            }
        }
        public void Disc(Material m,float x,float y,float z,float r,float depth,int n=28)
            =>Tube(m,new(x,y,z-depth*.5f),new(x,y,z+depth*.5f),r,n);
        public void Screw(float x,float y,float z,float r)
        {Disc(lip,x,y,z,r,.004f,12);Tube(dark,new(x-r*.55f,y-r*.25f,z-.0028f),new(x+r*.55f,y+r*.25f,z-.0028f),r*.10f,6);}
        public void Rail(Material m,Vector3[] pts,float r)
        {for(int i=1;i<pts.Length;i++)Tube(m,pts[i-1],pts[i],r,16);}
        public void Arc(Material m,Vector3 c,float r,float from,float to,float gauge)
        {
            Vector3 At(float t)=>c+new Vector3(Mathf.Cos(t*Mathf.Deg2Rad)*r,Mathf.Sin(t*Mathf.Deg2Rad)*r,0);
            for(int j=0;j<8;j++)Tube(m,At(Mathf.Lerp(from,to,j/8f)),At(Mathf.Lerp(from,to,(j+1)/8f)),gauge,6);
        }
        public void Card(int slot,float x,float y,float z,float w,float h,bool illuminated=false)
        {
            var p=P(illuminated?screen:print);int col=slot%3,row=slot/3;
            float u0=(col*512f+3)/1536,u1=(col*512f+509)/1536;
            float v0=1f-(row*256f+253)/1024,v1=1f-(row*256f+3)/1024;
            int k=p.pos.Count;var n=Vector3.back;
            p.V(new(x-w*.5f,y-h*.5f,z),n,new(u0,v0));p.V(new(x-w*.5f,y+h*.5f,z),n,new(u0,v1));
            p.V(new(x+w*.5f,y+h*.5f,z),n,new(u1,v1));p.V(new(x+w*.5f,y-h*.5f,z),n,new(u1,v0));p.T(k,k+1,k+2);p.T(k,k+2,k+3);
        }
        public void Save()
        {
            foreach(var pair in parts)
            {
                string key="AT_Arrival_"+name+"_"+pair.Key.name.Replace(" ","_");string path=folder+"/"+key+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh{name=key};AssetDatabase.CreateAsset(mesh,path);}
                var p=pair.Value;mesh.Clear();mesh.indexFormat=p.pos.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
                mesh.SetVertices(p.pos);mesh.SetNormals(p.normal);mesh.SetUVs(0,p.uv);mesh.SetTriangles(p.tri,0);
                mesh.RecalculateTangents();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                var go=new GameObject(pair.Key.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(Root,false);
                go.GetComponent<MeshFilter>().sharedMesh=mesh;var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=pair.Key;
                r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;r.shadowCastingMode=(name=="TicketValidator" && (pair.Key==body || pair.Key==dark || pair.Key==enamel))?ShadowCastingMode.On:ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
            }
        }
    }
}
#endif