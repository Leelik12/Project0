using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using H = UnityEngine.HumanBodyBones;
using O = UnityEngine.Object;

/// <summary>
/// A Humanoid view of the existing Mixamo skeleton. No weapon, collider, rigidbody, mesh, or
/// actual bone transform is moved; the T pose belongs only to a short-lived avatar builder hierarchy.
/// Existing generic paths stay intact for original clips and as a fallback for invalid avatars.
/// </summary>
public static class ZeroMixamoRig
{
    static readonly H[] required =
    {
        H.Hips,H.Spine,H.Head,
        H.LeftUpperArm,H.LeftLowerArm,H.LeftHand,H.RightUpperArm,H.RightLowerArm,H.RightHand,
        H.LeftUpperLeg,H.LeftLowerLeg,H.LeftFoot,H.RightUpperLeg,H.RightLowerLeg,H.RightFoot
    };
    sealed class Recipe
    {
        public HumanDescription Description;
        public List<Transform> Transforms;
        public int[] Parents;
        public Dictionary<H,Transform> Mapped;
        public string Key;
    }
    static readonly Dictionary<string,Avatar> cached = new(StringComparer.Ordinal);

    // Refuse to bind unrelated rigs, e.g. the player's XR rig and the helicopter.
    static string MixamoName(string name)
    {
        int colon=name.LastIndexOf(':');
        if (colon<0 || !name.StartsWith("mixamorig",StringComparison.OrdinalIgnoreCase)) return null;
        return name.Substring(colon+1);
    }
    static string SourceBone(H bone) => bone switch
    {
        H.Chest => "Spine1", H.UpperChest => "Spine2",
        H.LeftUpperArm => "LeftArm", H.RightUpperArm => "RightArm",
        H.LeftLowerArm => "LeftForeArm", H.RightLowerArm => "RightForeArm",
        H.LeftUpperLeg => "LeftUpLeg", H.RightUpperLeg => "RightUpLeg",
        H.LeftLowerLeg => "LeftLeg", H.RightLowerLeg => "RightLeg",
        H.LeftToes => "LeftToeBase", H.RightToes => "RightToeBase",
        _ => FingerBone(bone.ToString())
    };
    static string FingerBone(string slot)
    {
        bool left=slot.StartsWith("Left",StringComparison.Ordinal);
        bool right=slot.StartsWith("Right",StringComparison.Ordinal);
        if (!left && !right) return slot;
        string side=left?"Left":"Right";
        string suffix=slot.Substring(side.Length);
        string[] stages={"Proximal","Intermediate","Distal"};
        for (int i=0;i<stages.Length;i++)
        {
            if (!suffix.EndsWith(stages[i],StringComparison.Ordinal)) continue;
            string digit=suffix.Substring(0,suffix.Length-stages[i].Length);
            if (digit=="Little") digit="Pinky";
            return side+"Hand"+digit+(i+1);
        }
        return slot;
    }
    static bool TryRecipe(Animator rig,out Recipe recipe)
    {
        recipe=null;
        if (!rig) return false;
        var root=rig.transform;
        var all=root.GetComponentsInChildren<Transform>(true);
        var candidates=new Dictionary<string,Transform>(StringComparer.OrdinalIgnoreCase);
        Transform hips=null;
        foreach (var t in all)
        {
            var n=MixamoName(t.name);
            if (n=="Hips")
            {
                if (hips) return false; // ambiguous duplicate rigs
                hips=t;
            }
        }
        if (!hips || hips==root) return false;
        foreach (var t in all)
        {
            if (!t.IsChildOf(hips)) continue;
            string n=MixamoName(t.name);
            if (n!=null && !candidates.TryAdd(n,t)) return false;
        }
        var humans=new List<HumanBone>();
        var mapped=new Dictionary<H,Transform>();
        foreach (string humanName in HumanTrait.BoneName)
        {
            if (!Enum.TryParse<H>(humanName.Replace(" ",""),true,out var slot) ||
                !candidates.TryGetValue(SourceBone(slot),out var t)) continue;
            mapped.Add(slot,t);
            humans.Add(new HumanBone { humanName=humanName,boneName=t.name,limit=new HumanLimit {useDefaultValues=true} });
        }
        foreach (var h in required) if (!mapped.ContainsKey(h)) return false;

        // Include tip/end transforms and every ancestor along the original relative paths.
        // Exclude non-skeletal attachments such as the grip and all physics GameObjects.
        var include=new HashSet<Transform>{root};
        foreach (var t in candidates.Values)
            for (var p=t;p&&p!=root;p=p.parent) include.Add(p);
        var bones=new List<Transform>(include.Count);
        var indices=new Dictionary<Transform,int>();
        var names=new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in all)
        {
            if (!include.Contains(t)) continue;
            // HumanDescription.skeleton addresses bones by their exact unique Transform name.
            if (!names.Add(t.name)) return false;
            indices.Add(t,bones.Count); bones.Add(t);
        }
        var parents=new int[bones.Count];
        var skeleton=new SkeletonBone[bones.Count];

        // Prefer bind space from the original mesh, not a loaded idle/aim pose or the newer
        // visual's fitted mesh. Tips absent from legacy skinning keep authored local offsets.
        var rests=new Dictionary<Transform,Matrix4x4>();
        foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!skin.sharedMesh || skin.name.StartsWith("Street Human ",StringComparison.Ordinal)) continue;
            var bs=skin.bones;var bind=skin.sharedMesh.bindposes;var toWorld=skin.transform.localToWorldMatrix;
            for (int i=0;i<Math.Min(bs.Length,bind.Length);i++)
            {
                var t=bs[i];
                if (t&&include.Contains(t)&&!rests.ContainsKey(t)) rests.Add(t,toWorld*bind[i].inverse);
            }
        }
        var localToWorld=new Matrix4x4[bones.Count];
        for (int i=0;i<bones.Count;i++)
        {
            var t=bones[i];
            parents[i]=i==0?-1:indices[t.parent];
            var node=new SkeletonBone {name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale};
            if (i==0)
            {
                node.position=Vector3.zero;node.rotation=Quaternion.identity;node.scale=Vector3.one;
                localToWorld[i]=root.localToWorldMatrix;
            }
            else
            {
                var p=localToWorld[parents[i]];
                if (rests.TryGetValue(t,out var rest))
                {
                    var m=p.inverse*rest;
                    var scl=m.lossyScale;
                    if (m.determinant>1e-8f && scl.x>0f && scl.y>0f && scl.z>0f)
                    {
                        node.position=m.GetColumn(3);node.rotation=m.rotation;node.scale=scl;
                    }
                }
                localToWorld[i]=p*Matrix4x4.TRS(node.position,node.rotation,node.scale);
            }
            skeleton[i]=node;
        }
        var key=new StringBuilder(bones.Count*72);
        int R(float n)=>Mathf.RoundToInt(n*100000f);
        void Key(Vector3 v) => key.Append(R(v.x)).Append(',').Append(R(v.y)).Append(',').Append(R(v.z)).Append(';');
        for (int i=0;i<skeleton.Length;i++)
        {
            var o=skeleton[i];var r=o.rotation;
            key.Append(parents[i]).Append('/').Append(o.name.Length).Append('/').Append(o.name).Append(':');
            Key(o.position); Key(o.scale); Key(new Vector3(r.x,r.y,r.z)); key.Append(R(r.w)).Append(';');
        }
        recipe=new Recipe
        {
            Transforms=bones, Parents=parents, Mapped=mapped, Key=key.ToString(),
            Description=new HumanDescription
            {
                human=humans.ToArray(),skeleton=skeleton,upperArmTwist=.5f,lowerArmTwist=.5f,
                upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=.05f,legStretch=.05f,
                feetSpacing=0,hasTranslationDoF=false
            }
        };
        return true;
    }

    /// <summary>The source bind-space description, before any normalization on the temporary proxy.</summary>
    public static bool TryDescribe(Animator rig,out HumanDescription description)
    {
        if (TryRecipe(rig,out var r)){description=r.Description;return true;}
        description=default;return false;
    }

    static Avatar Build(Recipe recipe)
    {
        if (cached.TryGetValue(recipe.Key,out var existing) && existing) return existing;
        var skeleton=recipe.Description.skeleton;
        var proxy=new Transform[skeleton.Length];
        var root=new GameObject(skeleton[0].name){hideFlags=HideFlags.HideAndDontSave};
        proxy[0]=root.transform;
        Avatar built=null;
        try
        {
            for (int i=1;i<skeleton.Length;i++)
            {
                var node=skeleton[i];
                var go=new GameObject(node.name){hideFlags=HideFlags.HideAndDontSave};
                var t=proxy[i]=go.transform;
                t.SetParent(proxy[recipe.Parents[i]],false);
                t.localPosition=node.position;t.localRotation=node.rotation;t.localScale=node.scale;
            }
            Transform At(H slot)=>proxy[recipe.Transforms.IndexOf(recipe.Mapped[slot])];

            // Walking.fbx has a shallow arm bend in its bind pose. Orient both guides in the
            // temporary skeleton only: never stretch arm lengths, roll fingers or touch live grips.
            var left=At(H.LeftUpperArm);var right=At(H.RightUpperArm);
            var lateral=Vector3.ProjectOnPlane(left.position-right.position,Vector3.up).normalized;
            if (lateral.sqrMagnitude>.9f)
            {
                void Orient(H first,H next,Vector3 axis)
                {
                    var a=At(first);var b=At(next);
                    var current=b.position-a.position;
                    if (current.sqrMagnitude>1e-8f && Vector3.Angle(current,axis)>2f)
                        a.rotation=Quaternion.FromToRotation(current,axis)*a.rotation;
                }
                Orient(H.LeftUpperArm,H.LeftLowerArm,lateral);
                Orient(H.RightUpperArm,H.RightLowerArm,-lateral);
                Orient(H.LeftLowerArm,H.LeftHand,lateral);
                Orient(H.RightLowerArm,H.RightHand,-lateral);
            }
            var reference=new SkeletonBone[skeleton.Length];
            for (int i=0;i<reference.Length;i++)
            {
                var p=proxy[i];
                reference[i]=new SkeletonBone{name=p.name,position=p.localPosition,rotation=p.localRotation,scale=p.localScale};
            }
            var desc=recipe.Description;desc.skeleton=reference;
            built=AvatarBuilder.BuildHumanAvatar(root,desc);
            if (!built || !built.isValid || !built.isHuman)
            {
                DestroyOwned(built);
                return null;
            }
            built.name=skeleton[0].name+" | Mixamo full humanoid";built.hideFlags=HideFlags.DontSave;
            cached[recipe.Key]=built;
            return built;
        }
        finally { DestroyOwned(root); }
    }

    static void DestroyOwned(O obj)
    {
        if (!obj) return;
        if (Application.isPlaying) O.Destroy(obj);
        else O.DestroyImmediate(obj);
    }

    /// <summary>
    /// Call before entering the first animation state. Returns false without replacing the original
    /// working configuration if the new avatar cannot resolve every mapped joint on this very rig.
    /// The caller retains its playable Generic fallback and must not retry every frame.
    /// </summary>
    public static bool TryApply(Animator rig)
    {
        if (!TryRecipe(rig,out var recipe)) return false;
        bool Matches()
        {
            if (!rig.avatar || !rig.avatar.isValid || !rig.isHuman) return false;
            foreach (var kv in recipe.Mapped)
                if (rig.GetBoneTransform(kv.Key)!=kv.Value) return false;
            return true;
        }
        if (Matches()) return true;
        var old=rig.avatar;
        try
        {
            var avatar=Build(recipe);
            if (!avatar) return false;
            rig.avatar=avatar;
            if (Matches()) return true;
        }
        catch (InvalidOperationException)
        {
            // A prefab variant can have a different root name/hierarchy. Keep its known-good rig.
        }
        rig.avatar=old;
        return false;
    }
}
