using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using B = UnityEngine.HumanBodyBones;

/// <summary>Read-only semantic sockets for the existing prefab rigs, including the legacy Generic clips.
/// No avatar, animator, skeleton or imported transform is rebuilt or reassigned.</summary>
public static class ChromeRigBones
{
    private sealed class Map { public readonly Dictionary<B, Transform> Bone = new(); }
    private static readonly ConditionalWeakTable<Animator, Map> Cache = new();

    private static readonly (B, string)[] Aliases = {
        (B.Hips,"hips|pelvis|hip"),(B.Spine,"spine|spine01|spine1"),
        (B.Chest,"chest|spine1|spine02|spine2|thorax"),
        (B.UpperChest,"upperchest|spine2|spine03|spine3"),
        (B.Neck,"neck|neck1|neck01"),(B.Head,"head|head01"),
        (B.LeftShoulder,"leftshoulder|leftclavicle|claviclel|shoulderl"),
        (B.RightShoulder,"rightshoulder|rightclavicle|clavicler|shoulderr"),
        (B.LeftUpperArm,"leftarm|leftupperarm|upperarml|larml|lupperarm|arml"),
        (B.RightUpperArm,"rightarm|rightupperarm|upperarmr|rupperarm|armr"),
        (B.LeftLowerArm,"leftforearm|leftlowerarm|lowerarml|forearml|lforearm"),
        (B.RightLowerArm,"rightforearm|rightlowerarm|lowerarmr|forearmr|rforearm"),
        (B.LeftHand,"lefthand|handl|lhand|leftwrist|wristl"),
        (B.RightHand,"righthand|handr|rhand|rightwrist|wristr"),
        (B.LeftUpperLeg,"leftupleg|leftthigh|leftupperleg|thighl|upperlegl|lthigh"),
        (B.RightUpperLeg,"rightupleg|rightthigh|rightupperleg|thighr|upperlegr|rthigh"),
        (B.LeftLowerLeg,"leftleg|leftlowerleg|leftcalf|calfl|shinl|lowerlegl|lcalf"),
        (B.RightLowerLeg,"rightleg|rightlowerleg|rightcalf|calfr|shinr|lowerlegr|rcalf"),
        (B.LeftFoot,"leftfoot|footl|lfoot|anklel"),(B.RightFoot,"rightfoot|footr|rfoot|ankler"),
        (B.LeftToes,"lefttoebase|lefttoe|toesl|toel"),(B.RightToes,"righttoebase|righttoe|toesr|toer"),
        (B.LeftMiddleProximal,"lefthandmiddle1|leftmiddle1|middle01l|middle1l"),
        (B.RightMiddleProximal,"righthandmiddle1|rightmiddle1|middle01r|middle1r"),
    };

    private static string Key(string value)
    {
        int ns=value.LastIndexOf(':');if(ns>=0)value=value.Substring(ns+1);
        var sb=new StringBuilder(value.Length);
        foreach (char c in value) if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        var n=sb.ToString();
        foreach (var prefix in new[]{"mixamorig","bip001","bip01","def","armature"})
        {
            if (!n.StartsWith(prefix,System.StringComparison.Ordinal)) continue;
            int k=prefix.Length;
            while(k<n.Length&&char.IsDigit(n[k]))k++;
            n=n.Substring(k);
            break;
        }
        return n;
    }

    private static Map Build(Animator rig)
    {
        var table = new Dictionary<string, Transform>();
        void Add(Transform t){if(t&&!table.ContainsKey(Key(t.name)))table.Add(Key(t.name),t);}
        foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            foreach(var t in skin.bones)Add(t);
        foreach(var t in rig.GetComponentsInChildren<Transform>(true))Add(t);
        bool humanoid=rig.avatar && rig.avatar.isValid && rig.isHuman;
        var map=new Map();
        foreach(var (bone,keys) in Aliases)
        {
            Transform bound=humanoid?rig.GetBoneTransform(bone):null;
            if(!bound)foreach(var k in keys.Split('|'))if(table.TryGetValue(k,out bound)&&bound)break;
            if(bound)map.Bone[bone]=bound;
        }
        return map;
    }

    public static Transform Get(Animator rig, B bone)
    {
        return rig && Cache.GetValue(rig, Build).Bone.TryGetValue(bone,out var t) ? t : null;
    }

    public static bool CanMap(Animator rig)
    {
        return Get(rig,B.Hips) && Get(rig,B.Head) &&
               Get(rig,B.LeftUpperArm) && Get(rig,B.RightUpperArm) &&
               Get(rig,B.LeftUpperLeg) && Get(rig,B.RightUpperLeg);
    }
}
