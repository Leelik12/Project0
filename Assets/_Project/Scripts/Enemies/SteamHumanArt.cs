using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using B = UnityEngine.HumanBodyBones;
using O = UnityEngine.Object;

/// <summary>Renders original Blender human art on the pre-existing gameplay skeleton. No new Animator, bones, colliders or weapon mounts.</summary>
public static class SteamHumanArt
{
    #pragma warning disable CS0649 // Filled by Unity's JsonUtility.
    [Serializable] sealed class Slot { public string name, albedo, mask, normal, emission; public float[] color, glow; public float metallic, smoothness, cutoff, normalScale; public int alpha, twoSided; }
    [Serializable] sealed class Joint { public string name; public float[] start,end; }
    [Serializable] sealed class Header { public Slot[] slots; public Joint[] joints; public int version; }
    #pragma warning restore CS0649
    sealed class Skin { public Mesh mesh; public Material[] mats; public Joint[] joints; public B[] ids; public Dictionary<(int,int),Mesh> fits = new(); public Grip grip; }
    static readonly Dictionary<string,Skin> skins = new();
    static Vector3 V(float[] xyz) => new Vector3(xyz[0],xyz[1],xyz[2]);
    static Color C(float[] a) { var c=new Color(a[0],a[1],a[2],a.Length>3?a[3]:1);return c.gamma; }
    static Material MakeMaterial(Shader shader, Slot slot)
    {
        var m=new Material(shader){name=slot.name,enableInstancing=true};
        void Tex(string field,string id,string keyword=null) {
            if(string.IsNullOrEmpty(id))return;
            var t=Resources.Load<Texture2D>("StreetHumans/Maps/"+id);
            if(!t)throw new InvalidDataException("Missing human texture: "+id);
            m.SetTexture(field,t);if(keyword!=null)m.EnableKeyword(keyword);
        }
        m.SetColor("_BaseColor",C(slot.color)); Tex("_BaseMap",slot.albedo);
        Tex("_BumpMap",slot.normal,"_NORMALMAP");m.SetFloat("_BumpScale",slot.normalScale);
        Tex("_MetallicGlossMap",slot.mask,"_METALLICSPECGLOSSMAP");
        m.SetFloat("_Metallic",slot.metallic);m.SetFloat("_Smoothness",slot.smoothness);
        if(slot.twoSided!=0)m.SetFloat("_Cull",(float)CullMode.Off);
        if(slot.alpha==1) {
            m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",slot.cutoff);m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=(int)RenderQueue.AlphaTest;
        } else if(slot.alpha==2) {
            m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_ZWrite",0);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType","Transparent");m.renderQueue=(int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster",false);m.SetShaderPassEnabled("DepthOnly",false);
        }
        if(!string.IsNullOrEmpty(slot.emission) || slot.glow[0]+slot.glow[1]+slot.glow[2]>.0001f) {
            Tex("_EmissionMap",slot.emission);m.SetColor("_EmissionColor",C(slot.glow));m.EnableKeyword("_EMISSION");
        }
        return m;
    }
    // HND2 is an optional, small Hunter supplement. The original HUM1 mesh/material arrays remain authoritative.
    const string Hunter = "Hunter";
    const int BaseBones = 17, FingerBones = 30;
    sealed class Grip
    {
        public Joint[] joints;
        public B[] ids;
        public int[] changed;
        public BoneWeight[] weights;
        public Dictionary<(int,int),Mesh> fits = new();
    }

    static Grip LoadGrip(byte[] primary, int vertexCount)
    {
        var file = Resources.Load<TextAsset>("StreetHumans/Hunter/BodyHands");
        if (!file) return null;
        try
        {
            using var stream = new MemoryStream(file.bytes, false);
            using var reader = new BinaryReader(stream);
            if (stream.Length < 20 || reader.ReadUInt32() != 0x32444e48u || reader.ReadInt32() != primary.Length) return null;
            uint expected = reader.ReadUInt32();
            uint stamp = 2166136261u;
            foreach (byte value in primary) stamp = unchecked((stamp ^ value) * 16777619u);
            if (stamp != expected) return null; // A refreshed Body never accepts stale index records.
            int size = reader.ReadInt32();
            if (size < 2 || size > 65536 || size > stream.Length - stream.Position - 4) return null;
            var hdr = JsonUtility.FromJson<Header>(Encoding.UTF8.GetString(reader.ReadBytes(size)));
            if (hdr == null || hdr.version != 2 || hdr.joints == null || hdr.joints.Length != FingerBones) return null;
            var ids = new B[FingerBones]; var seen = new HashSet<B>();
            for (int i = 0; i < ids.Length; i++)
            {
                var joint = hdr.joints[i];
                if (joint == null || !Enum.TryParse(joint.name, false, out ids[i]) || !FingerInfo(ids[i], out _, out _)
                    || !seen.Add(ids[i]) || !Finite3(joint.start) || !Finite3(joint.end)
                    || (V(joint.start) - V(joint.end)).sqrMagnitude < .00001f) return null;
            }
            int n = reader.ReadInt32();
            if (n <= 0 || n > vertexCount || stream.Length - stream.Position != 12L * n) return null;
            var changed = new int[n]; var weights = new BoneWeight[n];
            int previous = -1;
            for (int i = 0; i < n; i++)
            {
                int row = reader.ReadInt32();
                int a=reader.ReadByte(), b=reader.ReadByte(), c=reader.ReadByte(), d=reader.ReadByte();
                int x=reader.ReadByte(), y=reader.ReadByte(), z=reader.ReadByte(), w=reader.ReadByte();
                if (row <= previous || row >= vertexCount || x+y+z+w != 255 || x<y || y<z || z<w ||
                    Math.Max(Math.Max(a,b),Math.Max(c,d)) >= BaseBones+FingerBones ||
                    !(a>=BaseBones && x>0 || b>=BaseBones && y>0 || c>=BaseBones && z>0 || d>=BaseBones && w>0)) return null;
                previous = changed[i] = row;
                weights[i] = new BoneWeight { boneIndex0=a, boneIndex1=b, boneIndex2=c, boneIndex3=d,
                    weight0=x/255f, weight1=y/255f, weight2=z/255f, weight3=w/255f };
            }
            return new Grip { joints=hdr.joints, ids=ids, changed=changed, weights=weights };
        }
        catch (Exception e) when (e is IOException || e is ArgumentException || e is UnityException) { return null; }
    }

    static bool Finite3(float[] v)
    {
        if (v == null || v.Length != 3) return false;
        foreach(float f in v) if (float.IsNaN(f) || float.IsInfinity(f)) return false;
        return true;
    }

    static bool FingerInfo(B bone, out bool left, out string generic)
    {
        string key = bone.ToString();
        left = key.StartsWith("Left", StringComparison.Ordinal);
        generic = null;
        bool right = key.StartsWith("Right", StringComparison.Ordinal);
        if (!left && !right) return false;
        string side = left ? "Left" : "Right";
        string digit = key.Substring(side.Length);
        int joint;
        if (digit.EndsWith("Proximal", StringComparison.Ordinal)) { digit = digit.Substring(0,digit.Length-8); joint=1; }
        else if (digit.EndsWith("Intermediate", StringComparison.Ordinal)) { digit = digit.Substring(0,digit.Length-12); joint=2; }
        else if (digit.EndsWith("Distal", StringComparison.Ordinal)) { digit = digit.Substring(0,digit.Length-6); joint=3; }
        else return false;
        if (digit is not ("Thumb" or "Index" or "Middle" or "Ring" or "Little")) return false;
        generic = side+"Hand"+(digit=="Little"?"Pinky":digit)+joint;
        return true;
    }

    static string FingerKey(string raw)
    {
        int n = raw.LastIndexOf(':');
        var key = n >= 0 ? raw.Substring(n+1) : raw;
        if (key.StartsWith("mixamorig",StringComparison.OrdinalIgnoreCase))
        {
            int k=9;
            while(k < key.Length && (char.IsDigit(key[k]) || key[k]=='_')) ++k;
            key = key.Substring(k);
        }
        return key;
    }

    static Transform[] ResolveGrip(Grip grip, Animator rig, Dictionary<Transform, Matrix4x4> rest, Transform[] legacy)
    {
        if (grip == null) return null;
        bool humanoid=rig.avatar && rig.avatar.isValid && rig.isHuman;
        var generic = new Dictionary<string,Transform>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in rest.Keys)
        {
            string key=FingerKey(t.name);
            if (!generic.ContainsKey(key)) generic.Add(key,t);
        }
        var result = new Transform[BaseBones+FingerBones];
        Array.Copy(legacy,result,BaseBones);
        Transform leftWrist=ChromeRigBones.Get(rig,B.LeftHand), rightWrist=ChromeRigBones.Get(rig,B.RightHand);
        var used=new HashSet<Transform>();
        for (int i = 0; i < FingerBones; i++)
        {
            FingerInfo(grip.ids[i],out bool left,out var alias);
            var t=humanoid ? rig.GetBoneTransform(grip.ids[i]) : null;
            var wrist=left ? leftWrist : rightWrist;
            if (!t || !rest.ContainsKey(t) || !t.IsChildOf(wrist)) generic.TryGetValue(alias,out t);
            if (!t || !wrist || !t.IsChildOf(wrist) || !rest.ContainsKey(t) || !used.Add(t)) return null;
            result[BaseBones+i]=t;
        }
        return result;
    }


    static Skin Load(string role)
    {
        if(skins.TryGetValue(role,out var found)&&found.mesh)return found;
        if(role!="Runner"&&role!="Hunter"&&role!="Heavy")return null;
        var file=Resources.Load<TextAsset>("StreetHumans/"+role+"/Body");
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!file||!shader)return null;
        var primary=file.bytes;using var s=new MemoryStream(primary,false);using var r=new BinaryReader(s);
        if(r.ReadUInt32()!=0x314d5548u) throw new InvalidDataException("Human art signature");
        int h=r.ReadInt32();if(h<1||h>1048576||h>s.Length-8)throw new InvalidDataException("Human header");
        var hdr=JsonUtility.FromJson<Header>(Encoding.UTF8.GetString(r.ReadBytes(h)));
        if(hdr.version!=1||hdr.joints.Length!=17||hdr.slots.Length<1||hdr.slots.Length>256)throw new InvalidDataException("Human art schema");
        int n=r.ReadInt32();if(n<3||n>1500000||40L*n>s.Length-s.Position)throw new InvalidDataException("Human vertex count");
        var vert=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var bw=new BoneWeight[n];
        Vector3 Read3()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        for(int i=0;i<n;i++) {
            vert[i]=Read3();normals[i]=Read3();uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            int a=r.ReadByte(),b=r.ReadByte(),c=r.ReadByte(),d=r.ReadByte();int w=r.ReadByte(),x=r.ReadByte(),y=r.ReadByte(),z=r.ReadByte();
            if(Math.Max(Math.Max(a,b),Math.Max(c,d))>=17||w+x+y+z!=255)throw new InvalidDataException("Human weights");
            bw[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,boneIndex2=c,boneIndex3=d,weight0=w/255f,weight1=x/255f,weight2=y/255f,weight3=z/255f};
        }
        var groups=new int[hdr.slots.Length][];
        for(int i=0;i<groups.Length;i++) {
            int k=r.ReadInt32();if(k<0||k%3!=0||k>5000000||4L*k>s.Length-s.Position)throw new InvalidDataException("Human faces");
            var arr=new int[k]; for(int j=0;j<k;j++){int idx=r.ReadInt32();if((uint)idx>=(uint)n)throw new InvalidDataException("Human index");arr[j]=idx;}groups[i]=arr;
        }
        if(s.Position!=s.Length)throw new InvalidDataException("Human trailing bytes");
        var ids=Array.ConvertAll(hdr.joints,j=>(B)Enum.Parse(typeof(B),j.name));var srcbp=Array.ConvertAll(hdr.joints,j=>Matrix4x4.Translate(-V(j.start)));
        var mats=Array.ConvertAll(hdr.slots,slot=>MakeMaterial(shader,slot));
        var m=new Mesh{name="Street human / "+role,indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
        m.vertices=vert;m.normals=normals;m.uv=uv;m.boneWeights=bw;m.bindposes=srcbp;m.subMeshCount=groups.Length;
        for(int i=0;i<groups.Length;i++)m.SetTriangles(groups[i],i,false);
        m.RecalculateTangents();m.RecalculateBounds();
        return skins[role]=new Skin {mesh=m,mats=mats,joints=hdr.joints,ids=ids,grip=role==Hunter?LoadGrip(primary,n):null};
    }
    static Quaternion Frame(Vector3 along,Vector3 forward)
    {
        along.Normalize();var f=Vector3.ProjectOnPlane(forward,along);
        if(f.sqrMagnitude<.00001f)f=Vector3.ProjectOnPlane(Vector3.right,along);
        if(f.sqrMagnitude<.00001f)f=Vector3.ProjectOnPlane(Vector3.up,along);
        return Quaternion.LookRotation(f.normalized,along);
    }
    static B Next(B id)=>id switch {
        B.Hips=>B.Spine,B.Spine=>B.Chest,B.Chest=>B.Neck,B.Neck=>B.Head,
        B.LeftUpperArm=>B.LeftLowerArm,B.LeftLowerArm=>B.LeftHand,B.LeftHand=>B.LeftMiddleProximal,
        B.RightUpperArm=>B.RightLowerArm,B.RightLowerArm=>B.RightHand,B.RightHand=>B.RightMiddleProximal,
        B.LeftUpperLeg=>B.LeftLowerLeg,B.LeftLowerLeg=>B.LeftFoot,B.LeftFoot=>B.LeftToes,
        B.RightUpperLeg=>B.RightLowerLeg,B.RightLowerLeg=>B.RightFoot,B.RightFoot=>B.RightToes,_=>B.LastBone
    };
    public static bool TryBuild(Animator rig,Transform parent,string role)
    {
        if(!parent)return false;
        string name="Street Human "+role;
        if(parent.Find(name))return true;
        var art=Load(role);if(art==null)return false;
        Mesh mesh=art.mesh;Transform[] real=null;Transform hips=null;Bounds bounds=mesh.bounds;
        if(rig) {
            if(!ChromeRigBones.CanMap(rig))return false;
            var rest=new Dictionary<Transform,Matrix4x4>();int key=0,longest=0;
            foreach(var src in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                if(!src.sharedMesh||src.name.StartsWith("Street Human ",StringComparison.Ordinal))continue;
                var bb=src.bones;var bp=src.sharedMesh.bindposes;var toWorld=src.transform.localToWorldMatrix;
                if(bp.Length>longest){key=src.sharedMesh.GetInstanceID();longest=bp.Length;}
                for(int i=0;i<Math.Min(bb.Length,bp.Length);i++)if(bb[i]&&!rest.ContainsKey(bb[i]))rest.Add(bb[i],toWorld*bp[i].inverse);
            }
            if(key==0)return false; // never fit from an arbitrary current animation pose
            Transform Bone(B id)=>ChromeRigBones.Get(rig,id);
            Matrix4x4 R(Transform t)=>rest[t];
            Vector3 P(Transform t)=>R(t).GetColumn(3);
            real=Array.ConvertAll(art.ids,Bone);if(Array.Exists(real,t=>!t||!rest.ContainsKey(t)))return false;
            hips=Bone(B.Hips);var head=Bone(B.Head);var up=(P(head)-P(hips)).normalized;
            var right=P(Bone(B.RightUpperArm))-P(Bone(B.LeftUpperArm));var front=Vector3.Cross(right,up).normalized;
            if(front.sqrMagnitude<.1f)return false;
            var hm=V(art.joints[Array.IndexOf(art.ids,B.Hips)].start);
            var hd=V(art.joints[Array.IndexOf(art.ids,B.Head)].start);
            float scale=Vector3.Distance(P(hips),P(head))/Vector3.Distance(hm,hd);
            var variant=(key,Mathf.RoundToInt(scale/Mathf.Max(.000001f,Mathf.Abs(rig.transform.lossyScale.y))*1000f));
            var fingers=ResolveGrip(art.grip,rig,rest,real);
            bool useGrip=fingers!=null;
            var bindCache=useGrip ? art.grip.fits : art.fits;
            if(useGrip)real=fingers;
            if(!bindCache.TryGetValue(variant,out mesh)||!mesh) {
                var poses=new Matrix4x4[real.Length];var bodyFrame=Quaternion.LookRotation(front,up);
                for(int i=0;i<BaseBones;i++) {
                    var j=art.joints[i];var id=art.ids[i];var start=V(j.start);var seg=V(j.end)-start;float len=seg.magnitude;
                    bool foot=id==B.LeftFoot||id==B.RightFoot, hand=id==B.LeftHand||id==B.RightHand;
                    B nextId=Next(id);var next=nextId!=B.LastBone?Bone(nextId):null;
                    var actual=(next&&rest.ContainsKey(next))?P(next)-P(real[i]):(bodyFrame*seg)*scale;
                    if(actual.sqrMagnitude<.000001f)actual=(bodyFrame*seg)*scale;
                    float axial=!hand&&!foot?Mathf.Clamp(actual.magnitude/len,scale*.65f,scale*1.5f):scale;
                    if(foot){seg=Vector3.ProjectOnPlane(seg,Vector3.up);actual=Vector3.ProjectOnPlane(actual,up);if(actual.sqrMagnitude<.000001f)actual=front;}
                    var srcRot=Frame(seg,foot?Vector3.up:Vector3.forward);
                    var dstRot=Frame(actual,foot?up:front);
                    poses[i]=R(real[i]).inverse*Matrix4x4.TRS(P(real[i]),dstRot,new Vector3(scale,axial,scale))
                             *Matrix4x4.Rotate(Quaternion.Inverse(srcRot))*Matrix4x4.Translate(-start);
                }
                if(useGrip)
                {
                    int left=Array.IndexOf(art.ids,B.LeftHand), rightHand=Array.IndexOf(art.ids,B.RightHand);
                    if(left<0||rightHand<0)return false;
                    // Every added matrix begins from the exact authored palm fit. This makes the neutral
                    // surface identical to HUM1, including wrist seams, while its posed fingers follow
                    // their existing source animation. No model/skeleton/socket is moved.
                    for(int i=0;i<FingerBones;i++)
                    {
                        FingerInfo(art.grip.ids[i],out bool isLeft,out _);
                        int wrist=isLeft ? left : rightHand;
                        poses[BaseBones+i]=R(real[BaseBones+i]).inverse * R(real[wrist]) * poses[wrist];
                    }
                }
                mesh=O.Instantiate(art.mesh);mesh.name=art.mesh.name+" / rig "+key+(useGrip?" / grip47":"");
                if(useGrip)
                {
                    var weights=mesh.boneWeights;
                    for(int i=0;i<art.grip.changed.Length;i++)weights[art.grip.changed[i]]=art.grip.weights[i];
                    mesh.bindposes=poses;
                    mesh.boneWeights=weights;
                }
                else mesh.bindposes=poses;
                bindCache[variant]=mesh;
            }
            // Bounds are deliberately conservative around the root bone (not a world or enemy-root offset).
            var p=hips.worldToLocalMatrix.MultiplyPoint3x4(P(hips));
            float ext=2.9f*scale/Mathf.Max(.00001f,Mathf.Min(Mathf.Abs(hips.lossyScale.x),Mathf.Abs(hips.lossyScale.y),Mathf.Abs(hips.lossyScale.z)));
            bounds=new Bounds(p,Vector3.one*ext);
        }
        var go=new GameObject(name); go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;
        Renderer rr;
        if(rig){var s=go.AddComponent<SkinnedMeshRenderer>();s.sharedMesh=mesh;s.bones=real;s.rootBone=hips;s.quality=SkinQuality.Bone4;s.localBounds=bounds;rr=s;}
        else{go.AddComponent<MeshFilter>().sharedMesh=mesh;rr=go.AddComponent<MeshRenderer>();}
        rr.sharedMaterials=art.mats;rr.shadowCastingMode=ShadowCastingMode.On;rr.receiveShadows=true;rr.lightProbeUsage=LightProbeUsage.BlendProbes;
        return true;
    }
}
