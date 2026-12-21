using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Signal courier 0/7. Original segmented Blender geometry, one shared scanned-PBR atlas.</summary>
public static class ChromePlayerArt
{
    const string Art = "ChromePlayer/Operator";
    const string Mat = "ChromePlayer/OperatorWeave";
    public const string VisualName = "Sector 07 | Courier body";
    public static GameObject Build(Transform root) => Build(root,null);
    /// <summary>Default: one complete standing, untracked studio model. Rig is optional.</summary>
    public static GameObject Build(Transform root, Animator rig)
    {
        if(!root)return null;
        var found=root.Find(VisualName);
        if(found)return found.gameObject;
        var source=Resources.Load<GameObject>(Art);
        var material=Resources.Load<Material>(Mat);
        if(!source || !material)return null;
        var frame=new GameObject(VisualName);frame.transform.SetParent(root,false);
        var sourceInstance=Object.Instantiate(source,frame.transform,false);
        sourceInstance.name="Operator mesh";
        var renderers=sourceInstance.GetComponentsInChildren<MeshRenderer>(true);
        Bounds bounds=default;bool first=true;
        foreach(var renderer in renderers)
        {
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.On;
            renderer.allowOcclusionWhenDynamic=false;
            if(first){bounds=renderer.bounds;first=false;}else bounds.Encapsulate(renderer.bounds);
        }
        // Unity imports native FBX at project metre scale; normalize only if a future DCC changes units.
        if(first){Object.Destroy(frame);return null;}
        if(rig && rig.isHuman && rig.avatar && rig.avatar.isValid)
            frame.AddComponent<ChromeOperatorHumanoid>().Init(frame.transform,rig);
        return frame;
    }
    public static GameObject Bind(XRBodyColliderSync owner)
    {
        if(!owner)return null;
        var existing=owner.transform.Find(VisualName);
        if(existing)return existing.gameObject;
        var head=owner.BodyView;
        if(!head || !head.TryGetComponent<Camera>(out _))return null;
        var frame=Build(owner.transform);
        if(frame)frame.AddComponent<ChromeOperatorTracking>().Init(owner.transform,head);
        return frame;
    }
}
internal struct ChromeOperatorPart
{
    public Transform node;
    public Vector3 p;
    public Quaternion q;
    public ChromeOperatorPart(Transform frame,Transform t)
    {node=t;p=frame.InverseTransformPoint(t.position);q=Quaternion.Inverse(frame.rotation)*t.rotation;}
    public void Show(bool visible){if(node && node.gameObject.activeSelf!=visible)node.gameObject.SetActive(visible);}
    public void Move(Transform frame,Vector3 position,Quaternion localPose)
    {if(node)node.SetPositionAndRotation(frame.TransformPoint(position),frame.rotation*localPose*q);}
}
internal sealed class ChromeOperatorSet
{
    public ChromeOperatorPart torso,pelvis,head;
    public readonly ChromeOperatorPart[] arm=new ChromeOperatorPart[2], fore=new ChromeOperatorPart[2], glove=new ChromeOperatorPart[2],
        thigh=new ChromeOperatorPart[2], shin=new ChromeOperatorPart[2], foot=new ChromeOperatorPart[2];
    public ChromeOperatorSet(Transform frame)
    {
        var table=new Dictionary<string,ChromeOperatorPart>();
        foreach(var t in frame.GetComponentsInChildren<Transform>(true))
            if(t.name.StartsWith("P_",System.StringComparison.Ordinal))table[t.name]=new ChromeOperatorPart(frame,t);
        ChromeOperatorPart F(string n)=>table.TryGetValue("P_"+n,out var p)?p:default;
        torso=F("Torso");pelvis=F("Pelvis");head=F("Head");
        for(int i=0;i<2;i++){var s=i==0?"L":"R";arm[i]=F("UpperArm"+s);fore[i]=F("Forearm"+s);glove[i]=F("Glove"+s);thigh[i]=F("Thigh"+s);shin[i]=F("Shin"+s);foot[i]=F("Foot"+s);}
        // FBX carries a right/left handed conversion. Use actual rig-space joint positions,
        // not DCC bone suffixes, to route the controller on each anatomical side.
        if(arm[0].node && arm[1].node && arm[0].p.x>arm[1].p.x)
        {
            foreach(var pair in new[]{arm,fore,glove,thigh,shin,foot}){var t=pair[0];pair[0]=pair[1];pair[1]=t;}
        }
    }
}
// The XR project has hand-only controllers, not a humanoid skeleton. Drive *only* this new visual:
// no Rigidbody, collider, character controller, input binding, weapon or hand transform is moved.
[DefaultExecutionOrder(110)]
public sealed class ChromeOperatorTracking : MonoBehaviour
{
    Transform origin,eye;
    readonly Transform[] controllers=new Transform[2];
    ChromeOperatorSet set;float yaw,walk,amp,scale=1;
    Vector3 previous;bool ready;
    public void Init(Transform o,Transform h)
    {
        origin=o;eye=h;set=new ChromeOperatorSet(transform);
        foreach(var t in o.GetComponentsInChildren<Transform>(true))
        {if(t.name=="Left Controller")controllers[0]=t;else if(t.name=="Right Controller")controllers[1]=t;}
        set.head.Show(false);set.glove[0].Show(false);set.glove[1].Show(false);
        yaw=o.eulerAngles.y;
        float hi=o.InverseTransformPoint(h.position).y;
        if(hi>1.3f && hi<2.1f)scale=Mathf.Clamp(hi/1.665f,.8f,1.22f);
        previous=h.position;ready=true;Pose(0);
    }
    void LateUpdate(){if(ready && eye && origin)Pose(Time.unscaledDeltaTime);}
    void Pose(float dt)
    {
        var forward=Vector3.ProjectOnPlane(eye.forward,Vector3.up);
        if(forward.sqrMagnitude>.12f)
        {
            float target=Quaternion.LookRotation(forward).eulerAngles.y;
            float diff=Mathf.DeltaAngle(yaw,target);
            if(dt<=0)yaw=target;
            else if(Mathf.Abs(diff)>14)yaw=Mathf.MoveTowardsAngle(yaw,target,dt*(110f+Mathf.Abs(diff)*2));
        }
        var facing=Quaternion.Euler(0,yaw,0);
        var ground=origin.position.y;
        // The modeled eye lies ~17 cm forward of this visual root. Putting the head inside the shirt exposes its back faces when the player looks down.
        var footpoint=new Vector3(eye.position.x,ground,eye.position.z)+facing*Vector3.back*(.17f*scale);
        var delta=eye.position-previous;delta.y=0;previous=eye.position;
        float sp=dt>.0001f && delta.magnitude<.5f ? delta.magnitude/dt : 0f;
        amp=Mathf.MoveTowards(amp,Mathf.Clamp01((sp-.10f)/1.2f),dt*4.5f);
        if(sp>.15f)walk+=Mathf.Min(sp,3.8f)*dt*5.2f;
        transform.SetPositionAndRotation(footpoint,facing);transform.localScale=Vector3.one*scale;
        float eyeY=(eye.position.y-ground)/scale;
        if(eyeY<.2f || eyeY>3.1f){if(transform.childCount>0)transform.GetChild(0).gameObject.SetActive(false);return;}
        if(transform.childCount>0 && !transform.GetChild(0).gameObject.activeSelf)transform.GetChild(0).gameObject.SetActive(true);
        var drop=Vector3.up*Mathf.Clamp(eyeY-1.67f,-.89f,.14f);
        var shoulderOffset=drop;
        set.pelvis.Move(transform,set.pelvis.p+drop,Quaternion.identity);
        set.torso.Move(transform,set.torso.p+shoulderOffset,Quaternion.identity);
        for(int i=0;i<2;i++)
        {
            float side=i==0?-1:1;
            var arm=set.arm[i];var fore=set.fore[i];var glove=set.glove[i];
            if(controllers[i] && controllers[i].gameObject.activeInHierarchy)
            {
                var goal=transform.InverseTransformPoint(controllers[i].position);
                var shoulder=arm.p+shoulderOffset;
                // Keep the game hand/controller unobstructed. Do not stretch beyond tracking range.
                Vector3 dir=goal-shoulder;
                goal-=dir.normalized*.073f;
                Solve(arm,fore,glove,shoulder,goal,new Vector3(side*.72f,-.75f,-.62f));
            }
            else{arm.Move(transform,arm.p+shoulderOffset,Quaternion.identity);fore.Move(transform,fore.p+shoulderOffset,Quaternion.identity);}
            var thigh=set.thigh[i];var shin=set.shin[i];var foot=set.foot[i];
            float phase=walk+(i==0?0:Mathf.PI);
            var step=new Vector3(0,Mathf.Max(0,Mathf.Sin(phase))*.052f*amp,Mathf.Cos(phase)*.115f*amp);
            var ankle=foot.p+step;
            var knee=Solve(thigh,shin,foot,thigh.p+drop,ankle,new Vector3(side*.15f,.12f,1));
            foot.Move(transform,knee,Quaternion.Euler(Mathf.Sin(phase)*6*amp,0,0));
        }
    }
    Vector3 Solve(ChromeOperatorPart upper,ChromeOperatorPart lower,ChromeOperatorPart tip,Vector3 a,Vector3 target,Vector3 bend)
    {
        Vector3 u=lower.p-upper.p,v=tip.p-lower.p;float l1=u.magnitude,l2=v.magnitude;
        if(l1<.01f || l2<.01f)return target;
        var vdir=target-a;float d=Mathf.Clamp(vdir.magnitude,Mathf.Abs(l1-l2)+.002f,l1+l2-.001f);
        var dir=vdir.sqrMagnitude>.00001f?vdir.normalized:Vector3.down;
        var plane=Vector3.ProjectOnPlane(bend,dir);if(plane.sqrMagnitude<.0001f)plane=Vector3.ProjectOnPlane(Vector3.right,dir);plane.Normalize();
        float along=(d*d+l1*l1-l2*l2)/(2*d);
        var b=a+dir*along+plane*Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));var c=a+dir*d;
        upper.Move(transform,a,Quaternion.FromToRotation(u,b-a));lower.Move(transform,b,Quaternion.FromToRotation(v,c-b));return c;
    }
}
public sealed class ChromeOperatorHumanoid : MonoBehaviour
{
    struct Link{public Transform bone,node;public Vector3 p;public Quaternion q;}
    readonly List<Link> parts=new List<Link>();
    public void Init(Transform frame,Animator rig)
    {
        var set=new ChromeOperatorSet(frame);
        void Pair(ChromeOperatorPart p,HumanBodyBones b)
        {
            var bone=rig.GetBoneTransform(b);if(!bone||!p.node)return;
            parts.Add(new Link{bone=bone,node=p.node,p=bone.InverseTransformPoint(p.node.position),q=Quaternion.Inverse(bone.rotation)*p.node.rotation});
        }
        Pair(set.head,HumanBodyBones.Head);Pair(set.torso,HumanBodyBones.Chest);Pair(set.pelvis,HumanBodyBones.Hips);
        Pair(set.arm[0],HumanBodyBones.LeftUpperArm);Pair(set.fore[0],HumanBodyBones.LeftLowerArm);Pair(set.glove[0],HumanBodyBones.LeftHand);
        Pair(set.arm[1],HumanBodyBones.RightUpperArm);Pair(set.fore[1],HumanBodyBones.RightLowerArm);Pair(set.glove[1],HumanBodyBones.RightHand);
        Pair(set.thigh[0],HumanBodyBones.LeftUpperLeg);Pair(set.shin[0],HumanBodyBones.LeftLowerLeg);Pair(set.foot[0],HumanBodyBones.LeftFoot);
        Pair(set.thigh[1],HumanBodyBones.RightUpperLeg);Pair(set.shin[1],HumanBodyBones.RightLowerLeg);Pair(set.foot[1],HumanBodyBones.RightFoot);
    }
    void LateUpdate(){foreach(var l in parts)if(l.bone && l.node)l.node.SetPositionAndRotation(l.bone.TransformPoint(l.p),l.bone.rotation*l.q);}
}
