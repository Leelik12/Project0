using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using B=UnityEngine.HumanBodyBones;

// Original game character REDLINE MK. III. Geometry is designed in an anatomical rest space;
// the model is transferred to imported bindposes, not to the current (possibly aiming) pose.
public static partial class ChromeRunnerArt
{
    sealed class Entry {public Mesh mesh; public int uses;}
    static readonly Dictionary<string,Entry> pool=new Dictionary<string,Entry>();
    internal static void Release(string key){if(!pool.TryGetValue(key,out var e)||--e.uses>0)return;pool.Remove(key);if(!e.mesh)return;if(Application.isPlaying)UnityEngine.Object.Destroy(e.mesh);else UnityEngine.Object.DestroyImmediate(e.mesh);}
    const string Name="REDLINE / independent haemopump runner";
    static readonly Material[] mats=new Material[8];
    const int Weave=0, Leather=1, Alloy=2, Steel=3, Ceramic=4, Optic=5, Rubber=6, Brass=7;
    public static void Build(Transform root) {Build(root,null);}
    public static void Build(Transform root, Animator rig)
    {
        if(!root || root.Find("REDLINE_VISUAL")) return;
        var go=new GameObject("REDLINE_VISUAL");go.layer=root.gameObject.layer;
        go.transform.SetParent(root,false);
        for(int i=0;i<mats.Length;i++) if(!mats[i])mats[i]=MakeMaterial(i);
        var g=new Form(go.transform,rig);
        g.Ensure();
    }
    static Material MakeMaterial(int id)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        var m=new Material(shader){name="REDLINE "+new[]{"Ballistic knit","Oxide leather","Machined Ti","Gunmetal","Bone ceramic","Garnet lens","Elastomer","Anodised bronze"}[id],enableInstancing=true};
        var key=id==Weave||id==Rubber?"Weave":id==Leather?"Oxblood":id==Ceramic?"Ceramic":"Alloy";
        var col=new[]{Color.white, Color.white, new Color(.92f,.96f,1f),new Color(.38f,.46f,.48f),new Color(1f,.96f,.86f),new Color(.75f,.14f,.06f),new Color(.49f,.5f,.51f),new Color(.86f,.55f,.34f)}[id];
        m.SetColor("_BaseColor",col);
        m.SetTexture("_BaseMap",Resources.Load<Texture2D>("RedlineCharacter/"+key+"_Base"));
        m.SetTexture("_BumpMap",Resources.Load<Texture2D>("RedlineCharacter/"+key+"_Normal"));m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_BumpScale",id==Weave?.64f:.55f);
        m.SetTexture("_MetallicGlossMap",Resources.Load<Texture2D>("RedlineCharacter/"+key+"_Mask"));
        m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Metallic",1f);m.SetFloat("_Smoothness",1f);
        if(id==Optic){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1.7f,.025f,.008f));}
        return m;
    }
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    sealed partial class Form
    {
        readonly Transform root;readonly Animator rig;
        readonly List<Vector3> pos=new List<Vector3>(17000);
        readonly List<Vector2> uv=new List<Vector2>(17000);
        readonly List<BoneWeight> weights=new List<BoneWeight>(17000);
        readonly List<int>[] tris=new List<int>[8];
        readonly List<B> bones=new List<B>();readonly List<Matrix4x4> rest=new List<Matrix4x4>();readonly List<Transform> joint=new List<Transform>();
        readonly Dictionary<B,Matrix4x4> imported=new Dictionary<B,Matrix4x4>();
        readonly Dictionary<B,int> which=new Dictionary<B,int>();
        readonly Dictionary<B,Vector3> canonical=new Dictionary<B,Vector3>();
        readonly Dictionary<B,B> child=new Dictionary<B,B>();
        readonly Dictionary<B,Matrix4x4> mapping=new Dictionary<B,Matrix4x4>();
        static readonly B Hip=B.Hips,Sp=B.Spine,Ch=B.Chest,Ne=B.Neck,Hd=B.Head;
        public Form(Transform current,Animator anim)
        {
            root=current;rig=ChromeRigBones.CanMap(anim)?anim:null;
            for(int i=0;i<8;i++)tris[i]=new List<int>(2400);
            canonical[Hip]=V(0,.92f,-.015f);canonical[Sp]=V(0,1.08f,-.015f);canonical[Ch]=V(0,1.28f,.015f);canonical[Ne]=V(0,1.51f,.065f);canonical[Hd]=V(0,1.59f,.09f);
            child[Hip]=Sp;child[Sp]=Ch;child[Ch]=Ne;child[Ne]=Hd;
            foreach(int s in new[]{-1,1})
            {
                B u=s<0?B.LeftUpperArm:B.RightUpperArm,l=s<0?B.LeftLowerArm:B.RightLowerArm,h=s<0?B.LeftHand:B.RightHand;
                B t=s<0?B.LeftUpperLeg:B.RightUpperLeg,k=s<0?B.LeftLowerLeg:B.RightLowerLeg,ft=s<0?B.LeftFoot:B.RightFoot;
                canonical[u]=V(s*.215f,1.442f,.015f);canonical[l]=V(s*.333f,1.18f,.035f);canonical[h]=V(s*.371f,.95f,.102f);
                canonical[t]=V(s*.103f,.925f,-.012f);canonical[k]=V(s*.133f,.52f,.055f);canonical[ft]=V(s*.148f,.115f,-.014f);
                child[u]=l;child[l]=h;child[t]=k;child[k]=ft;
            }
            if(rig)
            {
                var fit=new Dictionary<Transform,Matrix4x4>();
                foreach(var sm in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if(!sm.sharedMesh)continue;var bs=sm.bones;var ms=sm.sharedMesh.bindposes;
                    for(int i=0;i<Math.Min(bs.Length,ms.Length);i++)
                        if(bs[i]&&!fit.ContainsKey(bs[i]))fit[bs[i]]=root.worldToLocalMatrix*sm.localToWorldMatrix*ms[i].inverse;
                }
                foreach(var k in canonical.Keys){
                    var b=ChromeRigBones.Get(rig,k);if(!b)continue;
                    imported[k]=fit.TryGetValue(b,out var m)?m:root.worldToLocalMatrix*b.localToWorldMatrix;
                    which[k]=joint.Count;joint.Add(b);bones.Add(k);rest.Add(imported[k].inverse);
                }
                Vector3 up=Dir(Hip,Hd,Vector3.up),side=Dir(B.LeftUpperArm,B.RightUpperArm,Vector3.right);
                Vector3 front=Vector3.Cross(side,up).normalized;if(front.sqrMagnitude<.5f)front=Vector3.forward;
                var stature=imported.ContainsKey(Hip)&&imported.ContainsKey(Hd)?Vector3.Distance(P(Hip),P(Hd))/.676f:1f;
                foreach(B k in bones)
                {
                    var srcEnd=canonical[k]+Vector3.up*.1f;var destEnd=P(k)+up*.1f;
                    if(child.TryGetValue(k,out var next)&&imported.ContainsKey(next)){srcEnd=canonical[next];destEnd=P(next);}
                    else if(k==B.LeftHand||k==B.RightHand){
                        var par=k==B.LeftHand?B.LeftLowerArm:B.RightLowerArm;
                        if(imported.ContainsKey(par)){srcEnd=canonical[k]+(canonical[k]-canonical[par]);destEnd=P(k)+(P(k)-P(par));}
                    }
                    var src=(srcEnd-canonical[k]).normalized;var dest=(destEnd-P(k)).normalized;
                    if(dest.sqrMagnitude<.1f)dest=up;
                    Quaternion a=Orient(src,Vector3.forward),b=Orient(dest,front);
                    float along=(child.ContainsKey(k)?Vector3.Distance(destEnd,P(k))/Mathf.Max(.001f,Vector3.Distance(srcEnd,canonical[k])):stature);
                    if(along<.3f*stature || along>3*stature)along=stature;
                    mapping[k]=Matrix4x4.TRS(P(k),b,new Vector3(stature,along,stature))*Matrix4x4.TRS(canonical[k],a,Vector3.one).inverse;
                }
            }
        }
        Vector3 P(B k)=>imported[k].MultiplyPoint3x4(Vector3.zero);
        Vector3 Dir(B a,B b,Vector3 fallback)=>imported.ContainsKey(a)&&imported.ContainsKey(b)?(P(b)-P(a)).normalized:fallback;
        static Quaternion Orient(Vector3 up,Vector3 front){var f=Vector3.ProjectOnPlane(front,up).normalized;if(f.sqrMagnitude<.1f)f=Vector3.ProjectOnPlane(Vector3.right,up).normalized;return Quaternion.LookRotation(f,up);}
        int Vert(B b,Vector3 p,float x,float y){
            if(rig){if(!which.ContainsKey(b))b=which.ContainsKey(Sp)?Sp:Hip;if(mapping.TryGetValue(b,out var m))p=m.MultiplyPoint3x4(p);weights.Add(new BoneWeight{boneIndex0=which.TryGetValue(b,out var i)?i:0,weight0=1});}
            pos.Add(p);uv.Add(new Vector2(x,y));return pos.Count-1;
        }
        void Tri(int mat,int a,int b,int c){tris[mat].Add(a);tris[mat].Add(b);tris[mat].Add(c);}
        // Swept interrupted contours. The cross sections can be independently elliptical and square-oval.
        void Loft(B bone,int mat,Vector3[] p,float[] w,float[] d,int n=24,float from=-180f,float arc=360f,float exponent=.90f,Vector3 forward=default,bool ends=true)
        {
            if(forward==default) forward=Vector3.forward;
            float radius=0;
            for(int j=0;j<w.Length;j++)radius=Mathf.Max(radius,Mathf.Max(w[j],d[j]));
            int cap=radius<.018f?12:radius<.032f?16:radius<.053f?20:radius<.076f?24:radius<.095f?30:40;
            n=Mathf.Min(n,cap); // Tiny fasteners do not need face-density of the helmet and torso.
            int start=pos.Count,stride=n+1;float length=0;Vector3 firstAx=Vector3.zero,lastAx=Vector3.zero;
            for(int k=0;k<p.Length;k++){
                if(k>0)length+=Vector3.Distance(p[k],p[k-1]);
                Vector3 ax=(p[Math.Min(k+1,p.Length-1)]-p[Math.Max(k-1,0)]).normalized;
                if(k==0)firstAx=ax;lastAx=ax;
                var f=Vector3.ProjectOnPlane(forward,ax).normalized;
                if(f.sqrMagnitude<.1f)f=Vector3.ProjectOnPlane(Vector3.right,ax).normalized;
                var right=Vector3.Cross(ax,f).normalized;
                for(int j=0;j<=n;j++){
                    float a=(from+arc*j/n)*Mathf.Deg2Rad,sa=Mathf.Sin(a),ca=Mathf.Cos(a);
                    var v=p[k]+right*(Mathf.Sign(sa)*Mathf.Pow(Mathf.Abs(sa),exponent)*w[k])+f*(Mathf.Sign(ca)*Mathf.Pow(Mathf.Abs(ca),exponent)*d[k]);
                    Vert(bone,v,j/(float)n*Mathf.Max(.4f,(w[k]+d[k])*12f),length*4f);
                    if(k>0 && j>0){int i=start+(k-1)*stride+j-1;Tri(mat,i,i+1,i+stride);Tri(mat,i+1,i+stride+1,i+stride);}
                }
            }
            if(ends){int a=Vert(bone,p[0],.5f,0),b=Vert(bone,p[p.Length-1],.5f,1);for(int j=0;j<n;j++){Tri(mat,a,start+j+1,start+j);int i=start+(p.Length-1)*stride+j;Tri(mat,b,i,i+1);}}
        }
        void Sleeve(B b,int m,Vector3 a,Vector3 z,float[] q,float[] widths,float[] depths,int n=24,float from=-180,float arc=360,float e=.9f,Vector3 f=default)
        { var p=new Vector3[q.Length];for(int i=0;i<p.Length;i++)p[i]=Vector3.LerpUnclamped(a,z,q[i]);Loft(b,m,p,widths,depths,n,from,arc,e,f); }
        static readonly float[] EggQ={0,.09f,.25f,.48f,.72f,.91f,1f},EggW={.22f,.62f,.9f,1f,.93f,.62f,.18f};
        static float[] Mul(float[] a,float m){var b=new float[a.Length];for(int i=0;i<a.Length;i++)b[i]=a[i]*m;return b;}
        void Egg(B b,int m,Vector3 a,Vector3 z,float w,float d,int n=24,Vector3 f=default)=>Sleeve(b,m,a,z,EggQ,Mul(EggW,w),Mul(EggW,d),n,-180,360,.94f,f);
        void Cord(B b,int m,float r,params Vector3[] knots)
        {
            var p=new List<Vector3>();
            for(int i=0;i<knots.Length-1;i++){
                Vector3 a=knots[Math.Max(0,i-1)],c=knots[i],d=knots[i+1],e=knots[Math.Min(knots.Length-1,i+2)];
                int steps=knots.Length==2?1:3;
                for(int j=0;j<steps;j++){float t=(float)j/steps,t2=t*t;p.Add(.5f*((2*c)+(-a+d)*t+(2*a-5*c+4*d-e)*t2+(-a+3*c-3*d+e)*t2*t));}
            }
            p.Add(knots[knots.Length-1]);var w=new float[p.Count];for(int j=0;j<w.Length;j++)w[j]=r;
            Loft(b,m,p.ToArray(),w,w,8);
        }
        void Barrel(B b,int mat,Vector3 a,Vector3 z,float w,float d=0,int n=18)
        { if(d<=0)d=w;Sleeve(b,mat,a,z,new[]{0f,.08f,.18f,.82f,.92f,1f},Mul(new[]{.80f,.97f,1f,1f,.97f,.80f},w),Mul(new[]{.80f,.97f,1f,1f,.97f,.80f},d),n); }
        void FinishNormals(Mesh m){
            m.RecalculateNormals();
            // Unite the duplicated longitudinal UV seam only when its original normals are near-coplanar.
            var norms=m.normals;var sums=new Dictionary<(int,int,int),int>();
            for(int i=0;i<pos.Count;i++){Vector3 p=pos[i];var key=(Mathf.RoundToInt(p.x*100000),Mathf.RoundToInt(p.y*100000),Mathf.RoundToInt(p.z*100000));if(sums.TryGetValue(key,out var j)&&Vector3.Dot(norms[i],norms[j])>.76f){var n=(norms[i]+norms[j]).normalized;norms[i]=norms[j]=n;}else sums[key]=i;}m.normals=norms;
        }
        public void Ensure(){
            var key=new System.Text.StringBuilder();key.Append(rig?(rig.avatar?rig.avatar.GetInstanceID():-1):0);
            foreach(B k in bones){key.Append(':').Append((int)k);var p=imported[k];for(int c=0;c<16;c++)key.Append(',').Append(Mathf.RoundToInt(p[c]*100000));}
            string id=key.ToString();
            if(!pool.TryGetValue(id,out var entry)||!entry.mesh){Model();entry=new Entry{mesh=Finish()};pool[id]=entry;}
            var mesh=entry.mesh;
            if(rig&&joint.Count>0){
              var r=root.gameObject.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=mesh;r.bones=joint.ToArray();r.rootBone=rig.transform;r.sharedMaterials=mats;
              // Bounds of the standing bindspace transformed into the persistent rig root, padded for crouch/limb reach.
              Matrix4x4 toRig=rig.transform.worldToLocalMatrix*root.localToWorldMatrix;
              var cb=mesh.bounds;var ex=cb.extents;
              var buffer=new Bounds(toRig.MultiplyPoint3x4(cb.center),Vector3.zero);
              for(int i=0;i<8;i++){var pt=cb.center+new Vector3((i&1)==0?-ex.x:ex.x,(i&2)==0?-ex.y:ex.y,(i&4)==0?-ex.z:ex.z);buffer.Encapsulate(toRig.MultiplyPoint3x4(pt));}
              var sz=buffer.size;float height=Mathf.Max(sz.x,Mathf.Max(sz.y,sz.z));
              buffer.Expand(height*.77f);r.localBounds=buffer;r.updateWhenOffscreen=false;
            }else{root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;root.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mats;}
            entry.uses++;root.gameObject.AddComponent<ChromeRunnerMeshOwner>().cacheKey=id;
        }
        Mesh Finish(){
            var m=new Mesh{name=Name};m.indexFormat=pos.Count>=65000?IndexFormat.UInt32:IndexFormat.UInt16;m.SetVertices(pos);m.SetUVs(0,uv);m.subMeshCount=tris.Length;
            for(int i=0;i<tris.Length;i++)m.SetTriangles(tris[i],i,false);FinishNormals(m);m.RecalculateTangents();m.RecalculateBounds();
            if(rig&&joint.Count>0){m.bindposes=rest.ToArray();m.boneWeights=weights.ToArray();}
            return m;
        }
    }
}

