using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

// Apply to open F61; the caller owns scene save and all image/PlayMode verification.
public static class F61WayfindingV4
{
    const float X=-118.010f;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static void Check(bool v,string m){if(!v)throw new InvalidOperationException("F61 wayfinding: "+m);}
    static void Dirty(UnityEngine.Object o){
        if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        EditorUtility.SetDirty(o);
    }
    static readonly Vector3 Eye08=P(-115.28f,710.47f,26.80f), Eye09=P(-111.38f,711.50f,22.09f), West=P(-120.00f,710.32f,24.45f);
    // Native editor ray/triangle query also handles non-readable imported meshes. Bounds only
    // filter candidates: never snap to a combined renderer's bounding box.
    static readonly MethodInfo CastMesh=typeof(HandleUtility).GetMethod("IntersectRayMesh",
        BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static,null,
        new[]{typeof(Ray),typeof(Mesh),typeof(Matrix4x4),typeof(RaycastHit).MakeByRefType()},null);
    sealed class Skin
    {
        public readonly MeshRenderer r; public readonly Mesh m;
        public Skin(MeshRenderer r,Mesh m){this.r=r;this.m=m;}
    }
    static bool First(Skin[] skins,Vector3 start,Vector3 end,out float nearest,out string name)
    {
        float max=Vector3.Distance(start,end);nearest=max;name=null;
        if(max<.006f)return false;var ray=new Ray(start,(end-start)/max);
        foreach(var s in skins){
            if(!s.r.bounds.IntersectRay(ray,out var box)||box>nearest)continue;
            var pars=new object[]{ray,s.m,s.r.localToWorldMatrix,new RaycastHit()};
            if(!(bool)CastMesh.Invoke(null,pars))continue;
            var hit=(RaycastHit)pars[3];float d=Vector3.Dot(hit.point-start,ray.direction);
            if(d<.0005f || d>=nearest)continue;
            nearest=d;name=s.r.name;
        }return name!=null;
    }
    static Skin[] Skins(Scene s,Transform rig)
    {
        return s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true))
            .Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&!r.forceRenderingOff&&!r.transform.IsChildOf(rig)&&
                !r.TryGetComponent<TMP_Text>(out _) && r.bounds.SqrDistance(P(X,710.60f,25.1f))<110)
            .Select(r=>new Skin(r,r.GetComponent<MeshFilter>()?.sharedMesh)).Where(o=>o.m!=null).ToArray();
    }
    static void Fascia(Scene scene,Transform stage){
        var rig=stage.GetComponentsInChildren<Transform>().Single(t=>t.name=="Corpo transom / engineered light and ID");
        var skins=Skins(scene,rig);Check(CastMesh!=null && skins.Length>10,"missing render projection");
        foreach(float side in new[]{1f,-1f}){
            var n=Vector3.right*side;
            var mounts=rig.GetComponentsInChildren<MeshRenderer>(true).Where(r=>Mathf.Sign(r.bounds.center.x-X)==side).ToArray();
            var housing=mounts.Single(r=>r.name=="Machined anode housing");
            var diffuser=mounts.Single(r=>r.name=="Recessed amber ceramic diffuser");
            var label=rig.GetComponentsInChildren<TextMeshPro>(true).Single(t=>Vector3.Dot(-t.transform.forward,n)>.9f);
            var eyes=side>0?new[]{Eye08,Eye09}:new[]{West};
            bool mounted=false;
            // z, printed baseline centre, usable face width. Left/right shoulders are
            // outside the traversable span. Try a full-width header only when actually visible.
            foreach(var pick in new[]{P(25.025f,710.892f,2.26f), P(25.025f,710.995f,2.26f),P(27.35f,710.19f,.99f),P(27.43f,710.36f,.96f),P(22.64f,710.24f,.95f)}){
                float z=pick.x,y=pick.y,w=pick.z,h=w>1.5f?.115f:.115f;
                float outer=-9999;var depths=new List<float>();
                foreach(float zz in new[]{-.45f,-.2f,0f,.20f,.45f})foreach(float yy in new[]{-.047f,.036f,.105f}){
                    var center=P(X,y+yy,z+zz*w);
                    var start=center+n*.89f;
                    if(!First(skins,start,center-n*.12f,out var d,out _))continue;
                    float project=.89f-d; depths.Add(project);outer=Mathf.Max(outer,project);
                }
                if(depths.Count<12 || outer<-.10f || outer>.84f || depths.Count(v=>outer-v<.07f)<9)continue;
                var basePoint=P(X,y,z)+n*(outer+.010f);
                bool clear=true;
                foreach(var eye in eyes)foreach(float zz in new[]{-.39f,0,.39f})foreach(float yy in new[]{-.025f,.105f}){
                    var target=basePoint+Vector3.forward*zz*w+Vector3.up*yy+n*.007f;
                    var dir=(target-eye).normalized;
                    if(First(skins,eye,target-dir*.008f,out _,out _)){clear=false;break;}
                }
                if(!clear)continue;
                // Existing high/low authored geometry only. Keep the hardware attached to
                // the observed front surface; each transform is derived from renderer bounds.
                void Fit(MeshRenderer r,Vector3 pos,float worldLength,float worldHeight){
                    var t=r.transform;var oldScale=t.localScale;
                    var axes=new[]{t.right,t.up,t.forward};
                    int longIndex=Enumerable.Range(0,3).OrderByDescending(i=>Mathf.Abs(Vector3.Dot(axes[i],Vector3.forward))).First();
                    int heightIndex=Enumerable.Range(0,3).OrderByDescending(i=>Mathf.Abs(Vector3.Dot(axes[i],Vector3.up))).First();
                    oldScale[longIndex]*=worldLength/r.bounds.size.z;oldScale[heightIndex]*=worldHeight/r.bounds.size.y;
                    t.localScale=oldScale;t.position+=pos-r.bounds.center;Dirty(t);
                }
                float ly=y+.115f;
                Fit(housing,P(X,ly,z)+n*(outer+.013f),w,.052f);
                Fit(diffuser,P(X,ly,z)+n*(outer+.0305f),w*.958f,.026f);
                label.enabled=true;label.transform.SetPositionAndRotation(basePoint,Quaternion.LookRotation(-n,Vector3.up));
                label.transform.localScale=Vector3.one;label.fontSize=1;label.enableAutoSizing=false;
                label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Overflow;
                label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(3.2f,.34f);
                label.text=w>1.5f?(side>0?"02   /   NORTH CONFERENCE":"02   /   SKY GALLERY"):(side>0?"02 / CONFERENCE":"02 / GALLERY");
                label.color=new Color(.97f,.92f,.77f);label.ForceMeshUpdate(true,true);
                var tb=label.textBounds;float k=Mathf.Min((w*.92f)/Mathf.Max(tb.size.x,.001f),h/Mathf.Max(tb.size.y,.001f));
                label.transform.localScale=Vector3.one*k;
                label.transform.position+=basePoint-label.transform.TransformPoint(tb.center);
                Dirty(label);Dirty(label.transform);mounted=true;
                Debug.Log($"F61 V4 {(side>0?"east":"west")} face {basePoint:F3}; {depths.Count}/15 architectural anchors; {eyes.Length*6} eye rays unobstructed; graphic {tb.size.x*k:F2} x {tb.size.y*k:F3}m.");break;
            }
            Check(mounted,"cannot verify a backed visible face on "+side);
        }
    }

    public static void Apply(Scene scene){
        Check(scene.isLoaded && scene.path=="Assets/_Project/Scenes/HighFloor.unity","wrong scene");
        var stage=scene.GetRootGameObjects().Single(r=>r.name=="F61 / Two-level North Conference").transform;
        Fascia(scene,stage);EditorSceneManager.MarkSceneDirty(scene);
    }
}