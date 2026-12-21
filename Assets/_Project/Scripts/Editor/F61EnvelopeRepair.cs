using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// Mesh-only interior envelope. No collider, NavMesh or gameplay writes. Invoke with HighFloor open.
public static class F61EnvelopeRepair
{
    const string ScenePath="Assets/_Project/Scenes/HighFloor.unity";
    const string Art="Assets/_Project/Art/LevelOverhaul/HighFloor/";
    const string Name="F61 / Sealed architectural envelope";
    static string PathOf(Transform t)=> t.parent?PathOf(t.parent)+"/"+t.name:t.name;
    static readonly HashSet<string> OriginalSlabs=new(){"LP_wall_plain_snaps","blank_wall_C","blank_wall_D","decorative_wall_5","decorative_wall_6","decorative_wall_G"};
    class Part {
        public string id;
        public Matrix4x4 mat;
        public Vector3 c,d;
        public Quaternion rot;
        public bool upper;
    }

    // Extract the actual bevelled, closed backpan island from the Blender low/baked atlas.
    // Do not author new noise, generate a cube or use renderer bounds as raycast evidence.
    static Mesh Pan()
    {
        var src=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"F61_Architecture_Kit_CorporateWall.asset");
        if(!src)throw new FileNotFoundException("Missing Blender/Painter wall kit");
        var v=src.vertices; var n=src.normals;var uv=src.uv;var tan=src.tangents;var ix=src.triangles;
        int[] parent=Enumerable.Range(0,v.Length).ToArray();
        int Root(int a){while(parent[a]!=a){parent[a]=parent[parent[a]];a=parent[a];}return a;}
        void Union(int a,int b){parent[Root(a)]=Root(b);}
        var same=new Dictionary<Vector3Int,int>();
        for(int i=0;i<v.Length;i++){
           var k=Vector3Int.RoundToInt(v[i]*100000f);
           if(same.TryGetValue(k,out int j))Union(i,j);else same[k]=i;
        }
        for(int j=0;j<ix.Length;j+=3){Union(ix[j],ix[j+1]);Union(ix[j+1],ix[j+2]);}
        var islands=Enumerable.Range(0,v.Length).GroupBy(Root).Select(g=>{
          var ids=g.ToArray();var b=new Bounds(v[ids[0]],Vector3.zero);foreach(var i in ids)b.Encapsulate(v[i]);
          return (ids,b);
        }).Where(a=>a.b.size.x>1.16f && a.b.size.y>2.36f && a.b.size.z>.055f && a.b.size.z<.08f).ToArray();
        if(islands.Length!=1)throw new InvalidDataException("Unable to isolate authored closed wall pan: "+islands.Length);
        var ids=islands[0].ids; int root=Root(ids[0]); var map=new Dictionary<int,int>();for(int j=0;j<ids.Length;j++)map[ids[j]]=j;
        var tris=new List<int>();for(int j=0;j<ix.Length;j+=3)if(Root(ix[j])==root){tris.Add(map[ix[j]]);tris.Add(map[ix[j+1]]);tris.Add(map[ix[j+2]]);}
        var m=new Mesh{name="F61 authored backpan (temporary combiner source)"};
        m.vertices=ids.Select(i=>v[i]).ToArray();m.normals=ids.Select(i=>n[i]).ToArray();m.tangents=ids.Select(i=>tan[i]).ToArray();m.uv=ids.Select(i=>uv[i]).ToArray();m.triangles=tris.ToArray();m.RecalculateBounds();
        return m;
    }

    static bool Hits(Vector3 o,Vector3 d, Vector3[] v,int[] ix)
    {
        for(int j=0;j<ix.Length;j+=3){
            var a=v[ix[j]];var e1=v[ix[j+1]]-a;var e2=v[ix[j+2]]-a;
            var p=Vector3.Cross(d,e2);float det=Vector3.Dot(e1,p);if(Mathf.Abs(det)<1e-8f)continue;
            var t=o-a;float u=Vector3.Dot(t,p)/det;if(u<-.00001f||u>1.00001f)continue;
            var q=Vector3.Cross(t,e1);float w=Vector3.Dot(d,q)/det;if(w<-.00001f||w+u>1.00001f)continue;
            float hit=Vector3.Dot(e2,q)/det;if(hit>=0&&hit<1.035f)return true;
        }
        return false;
    }


    // Small cuts in the underlying walking skin under the two old doors, not the reworked
    // conference portal. Only fill where real existing colliders form a walkable threshold.
    static string InstallSupportedSills(Scene scene, Transform stage)
    {
        Physics.SyncTransforms();
        var ph=scene.GetPhysicsScene();
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"F61_Corpo_ServiceScreed.mat");
        if(!mat)return "Threshold check skipped because the revision's Painter service finish has not been imported yet.";
        var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();var notes=new List<string>();
        Vector3 anchor=new Vector3(-125f,708f,37f);
        foreach(var cut in new[]{
            (id:"Room1",x0:-118.0975f,x1:-117.9330f,z:34.0533f,l:708.800f,r:708.869f),
            (id:"CoolRoom",x0:-132.1441f,x1:-131.9520f,z:38.0133f,l:708.826f,r:708.800f)})
        {
            int before=v.Count, hits=0;
            float Left(float t)=>Mathf.Lerp(cut.x0-.0015f,cut.x1+.0015f,t);
            bool Supported(float t,float z)
            {
                if(!ph.Raycast(new Vector3(Left(t),708.99f,z),Vector3.down,out var h,.31f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
                return h.normal.y>=.74f&&Mathf.Abs(h.point.y-Mathf.Lerp(cut.l,cut.r,t))<=.076f;
            }
            const int nz=16,nx=4;
            for(int j=0;j<nz;j++){
                float z0=cut.z-.88f+j*1.76f/nz,z1=z0+1.76f/nz;
                for(int i=0;i<nx;i++){
                    float a=i/(float)nx,b=(i+1f)/nx;
                    if(!Supported(a+.0001f,z0+.001f)||!Supported(b-.0001f,z0+.001f)||
                       !Supported(a+.0001f,z1-.001f)||!Supported(b-.0001f,z1-.001f)||!Supported((a+b)*.5f,(z0+z1)*.5f))continue;
                    var p=new Vector3(Left(a),Mathf.Lerp(cut.l,cut.r,a)+.001f,z0)-anchor;var q=new Vector3(Left(b),Mathf.Lerp(cut.l,cut.r,b)+.001f,z0)-anchor;
                    int k=v.Count;var delta=new Vector3(0,0,z1-z0);v.AddRange(new[]{p,p+delta,q+delta,q});
                    uv.AddRange(new[]{new Vector2(p.x,p.z),new Vector2(p.x,p.z+delta.z),new Vector2(q.x,q.z+delta.z),new Vector2(q.x,q.z)});
                    ix.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});hits++;
                }
            }
            if(hits!=nx*nz){
                v.RemoveRange(before,v.Count-before);uv.RemoveRange(before,uv.Count-before);ix.RemoveRange(before/4*6,ix.Count-before/4*6);
                notes.Add(cut.id+" not covered: support samples passed "+hits+"/"+(nx*nz));
            }
            else notes.Add(cut.id+" visual sill fitted; support "+hits+"/"+(nx*nz));
        }
        if(v.Count>0){
            string path=Art+"F61_Envelope_SupportedSills.asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var fresh=new Mesh{name="F61_Envelope_SupportedSills"};
            fresh.SetVertices(v);fresh.SetUVs(0,uv);fresh.SetTriangles(ix,0);fresh.RecalculateNormals();fresh.RecalculateTangents();fresh.RecalculateBounds();
            if(asset){EditorUtility.CopySerialized(fresh,asset);EditorUtility.SetDirty(asset);UnityEngine.Object.DestroyImmediate(fresh);}
            else{asset=fresh;AssetDatabase.CreateAsset(asset,path);}
            var obj=new GameObject("Supported grade transitions",typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(stage,false);obj.transform.position=anchor;
            obj.GetComponent<MeshFilter>().sharedMesh=asset;
            var rr=obj.GetComponent<MeshRenderer>();rr.sharedMaterial=mat;rr.shadowCastingMode=ShadowCastingMode.Off;rr.receiveShadows=true;
        }
        return string.Join("; ",notes);
    }

    public static void ApplyToOpenScene()
    {
        var s=SceneManager.GetActiveScene();if(s.path!=ScenePath||!s.isLoaded)throw new InvalidOperationException("Open HighFloor before applying envelope repair");
        var roots=s.GetRootGameObjects();
        if(roots.Any(r=>r.name==Name)){Debug.Log("F61 envelope already installed.");return;}
        var all=roots.SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>r.gameObject.activeInHierarchy).ToArray();
        var colliders=roots.SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).Count();
        var mesh=Pan();var b0=mesh.bounds;var pieces=new List<Part>();
        void Add(string id, Vector3 center,Vector3 dim, bool normalX,bool upper=false){
            var rot=normalX?Quaternion.Euler(0,90,0):Quaternion.identity;
            var sc=new Vector3(dim.x/b0.size.x,dim.y/b0.size.y,dim.z/b0.size.z);
            pieces.Add(new Part{id=id,c=center,d=dim,rot=rot,upper=upper,mat=Matrix4x4.TRS(center,rot,sc)*Matrix4x4.Translate(-b0.center)});
        }
        int standard=0,upperCount=0;var report=new List<string>();
        foreach(var r in all){
            string path=PathOf(r.transform);string m=r.GetComponent<MeshFilter>()?.sharedMesh?.name??"";
            bool upper=path.StartsWith("F61 / Two-level North Conference/High room /")&&path.EndsWith("bulkhead",StringComparison.Ordinal);
            if(!upper&&!(path.StartsWith("All/Level/",StringComparison.Ordinal)&&path.Contains("/Walls/")&&OriginalSlabs.Contains(m)))continue;
            var b=r.bounds;bool nx=b.size.x<b.size.z;float w=nx?b.size.z:b.size.x;float t=nx?b.size.x:b.size.z;
            float clippedBase=upper?Mathf.Max(b.min.y+.005f,710.923f):Mathf.Max(b.min.y+.012f,708.819f);
            float clippedTop=upper?Mathf.Min(b.max.y-.015f,712.423f):Mathf.Min(b.max.y-.013f,710.757f);
            if(clippedTop-clippedBase<1.28f||w<1.02f||t>.40f)continue;
            float top=b.max.y+.024f, bottom=b.min.y-.025f;
            // Keep the splash/backing sheet recessed between the two outer wall claddings.
            Add(path+" / backing",new Vector3(b.center.x,(top+bottom)/2,b.center.z),
                new Vector3(w+.054f,top-bottom,Mathf.Min(.027f,t*.28f)),nx,upper);
            float soffit=upper?712.44f:(path.Contains("/Room1/")||path.Contains("/Room2/")?710.8489f:710.7802f);
            // Machined overlap, ~1 cm below soffit, joins ceiling bevels; no added head-height obstruction.
            Add(path+" / socket",new Vector3(b.center.x,soffit+.020f,b.center.z),
                new Vector3(w+.058f,.062f,t+.15f),nx,upper);
            if(upper){
                // The raised room's four existing walls sit ~6 cm above the lower wall/window frames,
                // plus a 14 cm sideways step. Return only across that seam, not across the window field.
                Add(path+" / upper transition",new Vector3(b.center.x,710.884f,b.center.z),
                    new Vector3(w+.09f,.116f,.46f),nx,true);
                upperCount++;
            } else standard++;
        }
        if(standard!=76||upperCount!=4)throw new InvalidDataException($"F61 envelope layout changed: {standard} lower, {upperCount} upper; re-audit before applying.");
        var donor=all.Single(r=>PathOf(r.transform)=="All/Level/Room1/Potolok/floor_6");
        var annex=all.Single(r=>PathOf(r.transform)=="All/Level/Room2/Floor/floor_6 (2)");
        var stage=new GameObject(Name);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"F61_Architecture_Painter.mat");
        if(!mat||!mat.GetTexture("_BaseMap"))throw new InvalidDataException("Missing Painter material for recessed structural returns");
        int chunks=0;var mvert=mesh.vertices;var mtri=mesh.triangles;
        int rays=0;
        foreach(var p in pieces){
            bool liner=p.id.EndsWith("/ backing",StringComparison.Ordinal);
            var expected=p.rot*Vector3.forward;var longitudinal=p.rot*Vector3.right;var inv=p.mat.inverse;
            var heights=liner?new[]{.018f,.50f,.982f}:new[]{.12f,.5f,.88f};
            foreach(float h in heights)foreach(float lateral in new[]{-.481f,0f,.481f})foreach(float sign in new[]{-1f,1f}){
                var target=p.c+Vector3.up*((h-.5f)*p.d.y)+longitudinal*(lateral*p.d.x);
                float eye=liner&&!p.upper?710.39f:target.y-.36f;
                var origin=target+expected*(1.15f*sign); origin.y=eye;
                if(!Hits(inv.MultiplyPoint3x4(origin),inv.MultiplyVector(target-origin),mvert,mtri))
                    throw new InvalidDataException("Open envelope triangle at "+p.id+" "+target.ToString("F4"));
                rays++;
            }
        }
        foreach(var g in pieces.GroupBy(p=>(Mathf.FloorToInt(p.c.x/9),Mathf.FloorToInt(p.c.z/9)))){
           var origin=new Vector3(g.Key.Item1*9,709,g.Key.Item2*9);
           var pass=new Mesh{name="F61_Envelope_"+g.Key.Item1+"_"+g.Key.Item2,indexFormat=IndexFormat.UInt32};
           pass.CombineMeshes(g.Select(p=>new CombineInstance{mesh=mesh,transform=Matrix4x4.Translate(-origin)*p.mat}).ToArray(),true,true,false);
           var path=Art+pass.name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
           if(saved){EditorUtility.CopySerialized(pass,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(pass);}
           else{saved=pass;AssetDatabase.CreateAsset(saved,path);}
           var obj=new GameObject(saved.name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(stage.transform,false);obj.transform.position=origin;
           obj.GetComponent<MeshFilter>().sharedMesh=saved;var mr=obj.GetComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=true;chunks++;
        }
        // Annex extends one full ceiling bay past the raised conference roof. Match the rest
        // of the service side using the original overhead module and orientation, not a new low ceiling over the terrace.
        var cap=new GameObject("Conference annex / missing overhead bay",typeof(MeshFilter),typeof(MeshRenderer));
        cap.transform.SetParent(donor.transform.parent,false);cap.transform.localRotation=donor.transform.localRotation;cap.transform.localScale=donor.transform.localScale;
        var pos=new Vector3(annex.bounds.center.x,donor.bounds.center.y,annex.bounds.center.z);
        cap.transform.position=donor.transform.position+pos-donor.bounds.center;cap.transform.SetParent(stage.transform,true);
        cap.GetComponent<MeshFilter>().sharedMesh=donor.GetComponent<MeshFilter>().sharedMesh;
        var roof=cap.GetComponent<MeshRenderer>();roof.sharedMaterials=donor.sharedMaterials;roof.shadowCastingMode=donor.shadowCastingMode;roof.receiveShadows=donor.receiveShadows;
        if((roof.bounds.center-pos).sqrMagnitude>.0003f||roof.bounds.size.x<2.64f||roof.bounds.size.z<2.64f||Mathf.Abs(roof.bounds.min.y-710.8489f)>.012f)
            throw new InvalidDataException("Annex soffit mirror/transform mismatch "+roof.bounds);
        string transitions=InstallSupportedSills(s,stage.transform);Debug.Log("F61 supported threshold audit: "+transitions);
        report.Add(transitions);
        if(stage.GetComponentsInChildren<Collider>(true).Length!=0||s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).Count()!=colliders)throw new InvalidOperationException("Envelope changed gameplay collision");
        UnityEngine.Object.DestroyImmediate(mesh);
        var summary=$"F61 sealed envelope: {standard}+{upperCount} solid footprints, {pieces.Count} recessed liners/returns, {chunks} render chunks, annex overhead bay fitted; {rays} actual opposed triangle samples, no changed colliders ({colliders}).";
        report.Add(summary);report.Add("panorama, door apertures and glass fields intentionally excluded; annex cap "+roof.bounds);
        foreach(var p in pieces)report.Add(p.id+"\t"+p.c.ToString("F3")+"\t"+p.d.ToString("F3"));
        File.WriteAllLines("Logs/LevelOverhaul/F61EnvelopeAudit.tsv",report);
        EditorSceneManager.MarkSceneDirty(s);Debug.Log(summary);
    }
}
