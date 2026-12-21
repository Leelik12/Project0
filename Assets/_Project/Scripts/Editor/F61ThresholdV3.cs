using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// Repairs two pre-existing missing walking junctions. Does not alter door objects, XR
// callbacks, the conference portal, links, or existing floor renderers/colliders.
public static class F61ThresholdV3
{
    const string Art="Assets/_Project/Art/LevelOverhaul/HighFloor/";
    const string Marker="F61 / Structural thresholds";
    static string PathOf(Transform t)=> t.parent?PathOf(t.parent)+"/"+t.name:t.name;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static void Check(bool ok,string detail){if(!ok)throw new InvalidDataException("F61 V3 thresholds: "+detail);}
    sealed class Cut
    {
        public readonly string id,left,right; public readonly float x0,x1,z,y0,y1;
        public Cut(string id,float x0,float x1,float z,float y0,float y1,string left,string right){this.id=id;this.x0=x0;this.x1=x1;this.z=z;this.y0=y0;this.y1=y1;this.left=left;this.right=right;}
    }
    static readonly Cut[] Cuts={
        new Cut("Room1", -118.0975f,-117.9330f,34.0533f,708.800f,708.869f,"Corridor","Room1"),
        new Cut("CoolRoom",-132.1441f,-131.9520f,38.0133f,708.826f,708.800f,"CoolRoom","Corridor")
    };
    static int Count<T>(Scene s) where T:Component=>s.GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<T>(true).Length);
    static Mesh FaceSource()
    {
        var m=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"F61_Architecture_Kit_CorporateFloor.asset");
        Check(m,"missing Blender baked low-poly pan");
        return m;
    }
    static Vector2[] Plan(Mesh m)
    {
        var v=m.vertices;var ix=m.triangles;
        var list=new List<Vector3>(6);
        for(int i=0;i<ix.Length;i+=3){
            var a=v[ix[i]];var b=v[ix[i+1]];var c=v[ix[i+2]];
            if(Vector3.Cross(b-a,c-a).y>1f&&Mathf.Abs(a.y-b.y)<.0001f&&Mathf.Abs(a.y-c.y)<.0001f){list.Add(a);list.Add(b);list.Add(c);}
        }
        Check(list.Count==6,"the native low-poly pan no longer has two broad top faces");
        var minX=list.Min(p=>p.x);var maxX=list.Max(p=>p.x);var minZ=list.Min(p=>p.z);var maxZ=list.Max(p=>p.z);
        return list.Select(p=>new Vector2(Mathf.InverseLerp(minX,maxX,p.x),Mathf.InverseLerp(minZ,maxZ,p.z))).ToArray();
    }
    static RaycastHit[] CastHits=new RaycastHit[48];
    static bool FindFloor(PhysicsScene ph,string expect,float x,float z,float nominal,out float y)
    {
        y=0;string stem="All/Level/"+expect+"/Floor/";
        int h=ph.Raycast(P(x,709.07f,z),Vector3.down,CastHits,.43f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<h;i++){
            var hit=CastHits[i];
            if(hit.normal.y<.85f||Mathf.Abs(hit.point.y-nominal)>.075f||!PathOf(hit.collider.transform).StartsWith(stem,StringComparison.Ordinal))continue;
            y=hit.point.y;return true;
        }
        return false;
    }
    static Mesh Save(Mesh fresh)
    {
        string p=Art+fresh.name+".asset";var m=AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if(m){EditorUtility.CopySerialized(fresh,m);EditorUtility.SetDirty(m);UnityEngine.Object.DestroyImmediate(fresh);return m;}
        AssetDatabase.CreateAsset(fresh,p);return fresh;
    }
    public static void ApplyActive()
    {
        var s=SceneManager.GetActiveScene();Check(s.isLoaded&&s.path=="Assets/_Project/Scenes/HighFloor.unity","open HighFloor first");
        var roots=s.GetRootGameObjects();if(roots.Any(r=>r.name==Marker)){Debug.Log("F61 structural thresholds already installed.");return;}
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"F61_Corpo_ServiceScreed.mat");
        Check(mat&&mat.GetTexture("_BaseMap"),"real Painter service finish missing");
        var chart=Plan(FaceSource());int old=Count<Collider>(s),oldA=Count<UnityEngine.AI.NavMeshAgent>(s);
        var ph=s.GetPhysicsScene();Physics.SyncTransforms();
        var outLines=new List<string>();var stage=new GameObject(Marker);
        int checks=0;
        foreach(var c in Cuts)
        {
            // Previous render/prefab inventory established these floor bounds from both sides.
            // Sample existing collision reference planes before creating any new collision.
            var a=new List<float>();var b=new List<float>();
            const float half=.85f;
            foreach(float dz in new[]{-.65f,-.32f,0f,.32f,.65f}){
                bool al=FindFloor(ph,c.left,c.x0-.065f,c.z+dz,c.y0,out float y0);
                bool ar=FindFloor(ph,c.right,c.x1+.065f,c.z+dz,c.y1,out float y1);
                if(al)a.Add(y0);
                if(ar)b.Add(y1);
            }
            // Some kit floors have a narrow lip and beveled collision edge but no consistent
            // ray at +/-65mm. Keep previously measured render planes only if both decks are
            // still present and there is at least one independently detected grade on each.
            if(a.Count<2||b.Count<2){
                foreach(float dx in new[]{.12f,.18f,.24f})foreach(float dz in new[]{-.35f,0,.35f}){
                    if(FindFloor(ph,c.left,c.x0-dx,c.z+dz,c.y0,out float y0))a.Add(y0);
                    if(FindFloor(ph,c.right,c.x1+dx,c.z+dz,c.y1,out float y1))b.Add(y1);
                }
            }
            Check(a.Count>0&&b.Count>0,c.id+" adjacent stock decks no longer support grade");
            a.Sort();b.Sort();var actual0=a[a.Count/2];var actual1=b[b.Count/2];
            Check(Mathf.Abs(actual0-c.y0)<=.075f&&Mathf.Abs(actual1-c.y1)<=.075f,c.id+" rise changed");
            float yL=c.y0,yR=c.y1; // match continuous visible flooring exactly, not unrelated hidden proxy geometry
            Check(Mathf.Abs(actual1-actual0)<.096f&&Mathf.Abs(yR-yL)/(c.x1-c.x0)<.52f,c.id+" unwalkable transition");

            // A 2 mm lapped edge prevents a rounding slit without laying a second floor.
            float size=c.x1-c.x0+.004f;
            var basis=P(c.x0-.002f,yL,c.z-half);
            var vertices=chart.Select(p=>P(p.x*size,Mathf.Lerp(yL,yR,p.x)-yL,2*half*p.y)).ToArray();
            var render=new Mesh{name="F61_Threshold_"+c.id};
            render.vertices=vertices;render.uv=vertices.Select(p=>new Vector2(p.x+12,p.z)).ToArray();
            render.triangles=new[]{0,1,2,3,4,5};render.RecalculateNormals();render.RecalculateTangents();render.RecalculateBounds();
            Check(render.normals.All(n=>n.y>.85f),c.id+" floor pan normals are wrong");
            var obj=new GameObject(c.id+" / fitted threshold tread",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(stage.transform,false);obj.transform.position=basis;
            obj.GetComponent<MeshFilter>().sharedMesh=Save(render);
            var rr=obj.GetComponent<MeshRenderer>();rr.sharedMaterial=mat;rr.shadowCastingMode=ShadowCastingMode.Off;rr.receiveShadows=true;
            var collision=new Mesh{name="F61_Threshold_"+c.id+"_Support"};
            collision.vertices=new[]{P(0,0,0),P(0,0,2*half),P(size,yR-yL,2*half),P(size,yR-yL,0)};
            collision.triangles=new[]{0,1,2,0,2,3};collision.RecalculateBounds();
            var mc=obj.AddComponent<MeshCollider>();mc.sharedMesh=Save(collision);mc.convex=false;mc.isTrigger=false;
            GameObjectUtility.SetStaticEditorFlags(obj,StaticEditorFlags.BatchingStatic|StaticEditorFlags.NavigationStatic);
            Physics.SyncTransforms();
            int hitCount=0;
            foreach(float z in new[]{-.74f,-.56f,-.37f,-.19f,0f,.19f,.37f,.56f,.74f})
            for(int i=0;i<9;i++){
                float t=(i+1f)/10f, x=basis.x+t*size,y=Mathf.Lerp(yL,yR,t);
                int hits=ph.Raycast(P(x,y+.13f,c.z+z),Vector3.down,CastHits,.25f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                Check(Enumerable.Range(0,hits).Any(j=>CastHits[j].collider==mc&&CastHits[j].normal.y>.85f&&Mathf.Abs(CastHits[j].point.y-y)<.003f),
                    c.id+" support fails slope/height/grid at "+P(x,y,c.z+z).ToString("F4"));
                hitCount++;
            }
            checks+=hitCount;
            outLines.Add($"{c.id}: {(c.x1-c.x0)*100:F2}cm by {half*2:F2}m, endpoints {yL:F3}/{yR:F3} vs stock collider samples {actual0:F3}/{actual1:F3}, {hitCount}/81 grounded treads");
        }
        Check(Count<Collider>(s)==old+2&&Count<UnityEngine.AI.NavMeshAgent>(s)==oldA,"unexpected added colliders/agents");
        outLines.Add($"Total {checks}/162 support rays; collider count {old}->{old+2}. Door events, gate/link dimensions and existing floors were not changed.");
        File.WriteAllLines("Logs/LevelOverhaul/F61ThresholdV3QA.txt",outLines);Debug.Log(string.Join(" | ",outLines));
        EditorSceneManager.MarkSceneDirty(s);
    }
}
