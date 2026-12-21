using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>MOTH, an original transit-sector signal hunter. Every visible body surface is authored for
/// this model; existing humanoid skins are used ONLY for avatar reference bind matrices (and may be disabled).
/// Build(root) makes the neutral inspection pose; Build(root, humanoid) follows actual animation/ragdoll bones.
/// A live instance has one skinned draw, one material, no update callback and no new colliders.</summary>
public static class ChromeHunterArt
{
    const string Name="MOTH Signal Hunter";
    const string Path="ChromeHunter/";
    struct Socket { public HumanBodyBones id; public Vector3 start,end; }
    static Mesh neutral;
    static Socket[] sockets;
    static Material surface;
    static readonly Dictionary<(int,int),Mesh> variants=new();

    public static GameObject Build(Transform root) => Build(root,null);
    public static GameObject Build(Transform root, Animator rig)
    {
        if(!root)return null;
        var old=root.Find(Name); if(old)return old.gameObject;
        if(!Load())return null;
        var go=new GameObject(Name);go.transform.SetParent(root,false);go.layer=root.gameObject.layer;
        if(!rig || !ChromeRigBones.CanMap(rig))
        {
            go.AddComponent<MeshFilter>().sharedMesh=neutral;
            Visual(go.AddComponent<MeshRenderer>());
            return go;
        }
        // Capture rest-space bones from existing avatar mesh, never from an already bent elbow / shooting pose.
        var rest=new Dictionary<Transform,Matrix4x4>();int baseMeshKey=0,baseMeshBoneCount=-1;
        foreach(var src in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!src.sharedMesh || src.name==Name)continue;
            var rb=src.bones;var bp=src.sharedMesh.bindposes;var toWorld=src.transform.localToWorldMatrix; if(bp.Length>baseMeshBoneCount){baseMeshBoneCount=bp.Length;baseMeshKey=src.sharedMesh.GetInstanceID();}
            for(int i=0;i<Math.Min(rb.Length,bp.Length);i++)
                if(rb[i]&&!rest.ContainsKey(rb[i]))rest.Add(rb[i],toWorld*bp[i].inverse);
        }
        Transform Bone(HumanBodyBones id) => ChromeRigBones.Get(rig,id);
        Matrix4x4 Rest(Transform b) => rest.TryGetValue(b,out var m) ? m : b.localToWorldMatrix;
        Vector3 Pos(Transform b) => Rest(b).GetColumn(3);
        Transform hips=Bone(HumanBodyBones.Hips),head=Bone(HumanBodyBones.Head);
        if(!hips||!head) { go.AddComponent<MeshFilter>().sharedMesh=neutral;Visual(go.AddComponent<MeshRenderer>());return go; }
        var real=new Transform[sockets.Length];
        for(int i=0;i<sockets.Length;i++)
        {
            var id=sockets[i].id; real[i]=Bone(id);
            if(!real[i])real[i]=(id==HumanBodyBones.Neck?Bone(HumanBodyBones.Chest):null)??(id==HumanBodyBones.Chest?Bone(HumanBodyBones.Spine):null)??hips;
        }
        var l=Bone(HumanBodyBones.LeftUpperArm);var r=Bone(HumanBodyBones.RightUpperArm);
        Vector3 up=(Pos(head)-Pos(hips)).normalized;
        Vector3 lateral=l&&r?(Pos(r)-Pos(l)).normalized:rig.transform.right;
        Vector3 front=Vector3.Cross(lateral,up).normalized;
        if(front.sqrMagnitude<.1f)front=rig.transform.forward;
        if(Vector3.Dot(front,rig.transform.forward)<0)front=-front;
        float scale=Mathf.Max(.01f,Vector3.Distance(Pos(hips),Pos(head))/.64f);
        var key=(rig.avatar?rig.avatar.GetInstanceID():baseMeshKey,Mathf.RoundToInt(scale/Mathf.Max(.00001f,rig.transform.lossyScale.y)*1000f));
        if(!variants.TryGetValue(key,out var fitted)||!fitted)
        {
            var bp=new Matrix4x4[sockets.Length];
            for(int i=0;i<sockets.Length;i++)
            {
                var socket=sockets[i];var bone=real[i];
                Vector3 p=Pos(bone),dir=(socket.end-socket.start).normalized;float len=Vector3.Distance(socket.start,socket.end);
                var id=socket.id;Transform next=null;
                switch(id){
                    case HumanBodyBones.Hips:next=Bone(HumanBodyBones.Spine);break;
                    case HumanBodyBones.Spine:next=Bone(HumanBodyBones.Chest);break;
                    case HumanBodyBones.Chest:next=Bone(HumanBodyBones.Neck);break;
                    case HumanBodyBones.Neck:next=head;break;
                    case HumanBodyBones.LeftUpperArm:next=Bone(HumanBodyBones.LeftLowerArm);break;
                    case HumanBodyBones.RightUpperArm:next=Bone(HumanBodyBones.RightLowerArm);break;
                    case HumanBodyBones.LeftLowerArm:next=Bone(HumanBodyBones.LeftHand);break;
                    case HumanBodyBones.RightLowerArm:next=Bone(HumanBodyBones.RightHand);break;
                    case HumanBodyBones.LeftHand:next=Bone(HumanBodyBones.LeftMiddleProximal);break;
                    case HumanBodyBones.RightHand:next=Bone(HumanBodyBones.RightMiddleProximal);break;
                    case HumanBodyBones.LeftUpperLeg:next=Bone(HumanBodyBones.LeftLowerLeg);break;
                    case HumanBodyBones.RightUpperLeg:next=Bone(HumanBodyBones.RightLowerLeg);break;
                    case HumanBodyBones.LeftLowerLeg:next=Bone(HumanBodyBones.LeftFoot);break;
                    case HumanBodyBones.RightLowerLeg:next=Bone(HumanBodyBones.RightFoot);break;
                    case HumanBodyBones.LeftFoot:next=Bone(HumanBodyBones.LeftToes);break;
                    case HumanBodyBones.RightFoot:next=Bone(HumanBodyBones.RightToes);break;
                }
                bool isFoot=id==HumanBodyBones.LeftFoot||id==HumanBodyBones.RightFoot;
                bool isHand=id==HumanBodyBones.LeftHand||id==HumanBodyBones.RightHand;
                Vector3 actual=next?(Pos(next)-p):((isFoot?front:(id==HumanBodyBones.Head?up:Quaternion.LookRotation(front,up)*dir))*len*scale);
                if(actual.sqrMagnitude<.000001f)actual=Quaternion.LookRotation(front,up)*dir*len*scale;
                if(isFoot)
                {
                    // A toe socket is far below the ankle on the imported generic rigs.
                    // It gives us shoe heading, not the pitch of a flat bind-pose sole.
                    dir=Vector3.ProjectOnPlane(dir,Vector3.up).normalized;
                    var soleHeading=Vector3.ProjectOnPlane(actual,up);
                    actual=(soleHeading.sqrMagnitude>.000001f?soleHeading.normalized:front)*len*scale;
                }
                var refRot=Frame(dir,isFoot?Vector3.up:Vector3.forward);
                var dstRot=Frame(actual.normalized,isFoot?up:front);
                // Fit seams to the actual avatar's elbow/knee/chest distances without changing width.
                float axial=next&&!isHand?Mathf.Clamp(actual.magnitude/len,scale*.54f,scale*1.67f):scale;
                var target=Matrix4x4.TRS(p,dstRot,new Vector3(scale,axial,scale))
                          *Matrix4x4.Rotate(Quaternion.Inverse(refRot))*Matrix4x4.Translate(-socket.start);
                bp[i]=Rest(bone).inverse*target;
            }
            fitted=UnityEngine.Object.Instantiate(neutral); fitted.name="MOTH / "+(rig.avatar?rig.avatar.name:"generic skeleton");
            fitted.bindposes=bp;variants[key]=fitted;
        }
        var sk=go.AddComponent<SkinnedMeshRenderer>();sk.sharedMesh=fitted;sk.bones=real;sk.rootBone=hips;sk.quality=SkinQuality.Bone1;Visual(sk);
        Vector3 centre=go.transform.InverseTransformPoint((Pos(head)+Pos(hips))*.5f-up*scale*.3f);
        float extent=scale/Mathf.Max(.0001f,Mathf.Abs(go.transform.lossyScale.y));
        sk.localBounds=new Bounds(centre,new Vector3(2.6f,2.9f,2.6f)*extent);
        return go;
    }
    static Quaternion Frame(Vector3 dir,Vector3 refAxis)
    {
        Vector3 f=Vector3.ProjectOnPlane(refAxis,dir);
        if(f.sqrMagnitude<.0001f)f=Vector3.ProjectOnPlane(Vector3.right,dir);
        if(f.sqrMagnitude<.0001f)f=Vector3.ProjectOnPlane(Vector3.up,dir);
        return Quaternion.LookRotation(f.normalized,dir);
    }
    static void Visual(Renderer r)
    {r.sharedMaterial=surface;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;r.lightProbeUsage=LightProbeUsage.BlendProbes;}
    static bool Load()
    {
        if(neutral&&surface&&sockets!=null)return true;
        var data=Resources.Load<TextAsset>(Path+"MothHunter");if(!data)return false;
        using var br=new BinaryReader(new MemoryStream(data.bytes));
        if(new string(br.ReadChars(4))!="MOTH") return false;
        int n=br.ReadInt32(),nt=br.ReadInt32(),nb=br.ReadInt32();
        if(n<100 || n>300000 || nt<100 || nt>1500000 || nb!=17)return false;
        sockets=new Socket[nb];var bind=new Matrix4x4[nb];
        Vector3 V()=>new(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
        for(int b=0;b<nb;b++){var id=Enum.Parse<HumanBodyBones>(new string(br.ReadChars(br.ReadByte())));var a=V();sockets[b]=new Socket{id=id,start=a,end=V()};bind[b]=Matrix4x4.Translate(-a);}
        var points=new Vector3[n];var uv=new Vector2[n];var bw=new BoneWeight[n];
        for(int i=0;i<n;i++){points[i]=V();uv[i]=new Vector2(br.ReadSingle(),br.ReadSingle());bw[i]=new BoneWeight{boneIndex0=br.ReadByte(),weight0=1};}
        var tris=new int[nt];for(int i=0;i<nt;i++)tris[i]=br.ReadInt32();
        neutral=new Mesh{name="MOTH | precision shell, cowl and optics",indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
        neutral.vertices=points;neutral.uv=uv;neutral.triangles=tris;neutral.boneWeights=bw;neutral.bindposes=bind;
        neutral.RecalculateNormals();neutral.RecalculateTangents();neutral.RecalculateBounds();
        var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)return false;
        surface=new Material(shader){name="MOTH | ceramic / scanned twill / distressed titanium",enableInstancing=true};
        surface.SetColor("_BaseColor",Color.white);surface.SetTexture("_BaseMap",Resources.Load<Texture2D>(Path+"MothColor"));
        surface.SetTexture("_MetallicGlossMap",Resources.Load<Texture2D>(Path+"MothSurface"));
        surface.SetTexture("_BumpMap",Resources.Load<Texture2D>(Path+"MothNormal"));
        surface.SetTexture("_EmissionMap",Resources.Load<Texture2D>(Path+"MothGlow"));
        surface.SetFloat("_Metallic",1f);surface.SetFloat("_Smoothness",.94f);surface.SetFloat("_BumpScale",.8f);surface.SetColor("_EmissionColor",Color.white*1.45f);
        surface.EnableKeyword("_METALLICSPECGLOSSMAP");surface.EnableKeyword("_NORMALMAP");surface.EnableKeyword("_EMISSION");return true;
    }
}


