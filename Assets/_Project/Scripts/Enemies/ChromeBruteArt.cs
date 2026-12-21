using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using B=UnityEngine.HumanBodyBones;

/// <summary>Foundry-77. One authored mesh and one atlas. Binds its segmented pressure suit to the
/// original humanoid avatar, with original weapons, hitboxes, hand sockets and gameplay untouched.</summary>
public static class ChromeBruteArt
{
 const string Body="ChromeBrute/Foundry77", Mat="ChromeBrute/FoundryPlate", Name="F77 - industrial pressure frame";
 static readonly B[] ids={B.Hips,B.Spine,B.Chest,B.Neck,B.Head,B.LeftUpperArm,B.LeftLowerArm,B.LeftHand,B.LeftUpperLeg,B.LeftLowerLeg,B.LeftFoot,B.RightUpperArm,B.RightLowerArm,B.RightHand,B.RightUpperLeg,B.RightLowerLeg,B.RightFoot};
 static readonly Vector3[] source={
  new(0,.99f,0),new(0,1.12f,-.005f),new(0,1.34f,-.012f),new(0,1.595f,.004f),new(0,1.665f,.018f),
  new(-.225f,1.535f,-.005f),new(-.424f,1.317f,.02f),new(-.525f,1.086f,.072f),new(-.112f,.92f,-.003f),new(-.133f,.515f,.015f),new(-.144f,.112f,-.012f),
  new(.225f,1.535f,-.005f),new(.424f,1.317f,.02f),new(.525f,1.086f,.072f),new(.112f,.92f,-.003f),new(.133f,.515f,.015f),new(.144f,.112f,-.012f)};
 static readonly int[] ends={1,2,3,4,-1,6,7,-1,9,10,-1,12,13,-1,15,16,-1};
 // Several instances of the same serialized avatar use exactly the same skin, including post-ragdoll blending.
 static readonly Dictionary<int, Mesh> cached=new();
 static Mesh art;static Material material;
 public static GameObject Build(Transform root)=>Build(root,root?root.GetComponentInChildren<Animator>(true):null);
 public static GameObject Build(Transform root, Animator rig)
 {
  if(!root)return null;
  var existing=root.Find(Name);if(existing)return existing.gameObject;
  if(!art)art=Resources.Load<Mesh>(Body);if(!material)material=Resources.Load<Material>(Mat);
  if(!art||!material){ Debug.LogWarning("Foundry-77 character mesh or material was not imported.");return null; }
  if(!rig)
  {
   var still=New(root);still.AddComponent<MeshFilter>().sharedMesh=art;
   still.AddComponent<MeshRenderer>().sharedMaterial=material;return still;
  }
  if(!ChromeRigBones.CanMap(rig))return null;
  var bones=new Transform[ids.Length];for(int i=0;i<ids.Length;i++)bones[i]=ChromeRigBones.Get(rig,ids[i]);
  if(!bones[2]) bones[2]=ChromeRigBones.Get(rig,B.UpperChest)??bones[1];
  if(!bones[3]) bones[3]=bones[4];
  foreach(var t in bones)if(!t)return null;
  // A pose already sampled before Start is not a bind pose. Recover true rest transforms from the original mesh.
  var rest=new Dictionary<Transform,Matrix4x4>();int skinId=0;
  foreach(var sk in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
  {
   if(!sk.sharedMesh || sk.sharedMesh.name.StartsWith("Foundry"))continue;
   var bs=sk.bones;var bp=sk.sharedMesh.bindposes;if(bs.Length!=bp.Length)continue;
   if(bs.Length>8)skinId=sk.sharedMesh.GetInstanceID();
   for(int i=0;i<bs.Length;i++)if(bs[i]&&!rest.ContainsKey(bs[i]))
    rest.Add(bs[i],sk.transform.localToWorldMatrix*bp[i].inverse);
  }
  var neutral=new Matrix4x4[ids.Length];var pos=new Vector3[ids.Length];
  for(int i=0;i<bones.Length;i++)
  {
   if(!rest.TryGetValue(bones[i],out neutral[i]))
   {
    // Bridge unweighted joints (e.g. Neck) via their nearest weighted ancestor rather than capturing the entire animated frame.
    var par=bones[i].parent;
    while(par&&!rest.ContainsKey(par))par=par.parent;
    neutral[i]=par?rest[par]*par.worldToLocalMatrix*bones[i].localToWorldMatrix:bones[i].localToWorldMatrix;
   }
   pos[i]=neutral[i].GetColumn(3);
  }
  var up=(pos[4]-pos[0]).normalized;
  var right=(pos[11]-pos[5]).normalized;
  var front=Vector3.Cross(right,up).normalized;
  if(front.sqrMagnitude<.1f)return null;
  var scale=(pos[4]-pos[0]).magnitude/(source[4]-source[0]).magnitude;
  var rootWorld=root.localToWorldMatrix;
  var rootInv=root.worldToLocalMatrix;
  var pose=new Matrix4x4[ids.Length];var maps=new Matrix4x4[ids.Length];
  int hash=unchecked(((rig.avatar?rig.avatar.GetInstanceID():0)*397)^skinId);
  for(int i=0;i<ids.Length;i++)
  {
   pose[i]=neutral[i].inverse*rootWorld;
   int end=ends[i];var oldUp=Vector3.up;var newUp=up;float sy=scale;
   if(end>=0 && (pos[end]-pos[i]).sqrMagnitude>.000025f)
   {
    oldUp=(source[end]-source[i]).normalized;newUp=(pos[end]-pos[i]).normalized;
    sy=Mathf.Clamp((pos[end]-pos[i]).magnitude/(source[end]-source[i]).magnitude,.55f*scale,1.65f*scale);
   }
   if(i==7||i==13)
   {
    oldUp=(source[i]-source[i-1]).normalized;newUp=(pos[i]-pos[i-1]).normalized;
   }
   var authored=Matrix4x4.TRS(source[i],Axis(oldUp,Vector3.forward),Vector3.one);
   var world=Matrix4x4.TRS(pos[i],Axis(newUp,front),new Vector3(scale,sy,scale));
   maps[i]=rootInv*world*authored.inverse;
   unchecked{for(int j=0;j<16;j++){hash=hash*31+Mathf.RoundToInt(maps[i][j]*1024);hash=hash*31+Mathf.RoundToInt(pose[i][j]*1024);}}
  }
  if(!cached.TryGetValue(hash,out var fitted)||!fitted)
  {
   fitted=Object.Instantiate(art);fitted.name="Foundry 77 // articulated pressure rig";
   var vertices=fitted.vertices;var normal=fitted.normals;var uv2=fitted.uv2;var weight=new BoneWeight[vertices.Length];
   var normals=new Matrix4x4[ids.Length];for(int j=0;j<ids.Length;j++)normals[j]=maps[j].inverse.transpose;
   for(int j=0;j<vertices.Length;j++)
   {
    int b=Mathf.Clamp(Mathf.RoundToInt(uv2[j].x),0,ids.Length-1);
    vertices[j]=maps[b].MultiplyPoint3x4(vertices[j]);normal[j]=normals[b].MultiplyVector(normal[j]).normalized;
    weight[j]=new BoneWeight{boneIndex0=b,weight0=1f};
   }
   fitted.vertices=vertices;fitted.normals=normal;fitted.bindposes=pose;fitted.boneWeights=weight;
   fitted.RecalculateTangents();fitted.RecalculateBounds();cached[hash]=fitted;
  }
  var go=New(root);var view=go.AddComponent<SkinnedMeshRenderer>();
  view.sharedMesh=fitted;view.sharedMaterial=material;view.bones=bones;
  // A renderer-local bound stays stable across ragdoll and gun-ready animations. Don't inherit a skinned head's tiny bound.
  view.rootBone=go.transform;var bound=fitted.bounds;bound.Expand(new Vector3(.75f,.6f,.95f)*scale/Mathf.Max(.001f,root.lossyScale.y));view.localBounds=bound;
  view.quality=SkinQuality.Bone1;view.shadowCastingMode=ShadowCastingMode.On;view.updateWhenOffscreen=false;
  FitWard(rig);
  return go;
 }
 internal static void FitWard(Animator rig)
 {
  var owner=rig.GetComponentInParent<ShieldEnemy>();if(!owner)return;
  var plate=owner.GetComponentInChildren<ShieldPlate>(true);
  if(!plate || !plate.transform.parent)return;
  var original=plate.transform.parent.Find("RiotShieldModel");
  if(!original || plate.transform.parent.Find("Foundry ward display"))return;
  var panel=Resources.Load<Mesh>("ChromeBrute/FoundryWard");var finish=Resources.Load<Material>("ChromeBrute/FoundryPlate");if(!panel||!finish)return;
  var go=new GameObject("Foundry ward display");
  go.layer=original.gameObject.layer;
  go.transform.SetParent(plate.transform.parent,false);
  go.AddComponent<MeshFilter>().sharedMesh=panel;
  go.AddComponent<MeshRenderer>().sharedMaterial=finish;
  foreach(var view in original.GetComponentsInChildren<MeshRenderer>(true))view.enabled=false;
 }

 static Quaternion Axis(Vector3 axis,Vector3 forward)
 {
  var z=Vector3.ProjectOnPlane(forward,axis);
  if(z.sqrMagnitude<.0001f)z=Vector3.ProjectOnPlane(Vector3.right,axis);
  return Quaternion.LookRotation(z.normalized,axis.normalized);
 }
 static GameObject New(Transform root)
 {
  var go=new GameObject(Name);go.transform.SetParent(root,false);go.layer=root.gameObject.layer;return go;
 }
}




