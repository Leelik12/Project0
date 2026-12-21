using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class AtriumDispensaryPass
{
    const string Art="Assets/_Project/Art/Atrium/";
    const string ScenePath="Assets/_Project/Scenes/Atrium.unity";
    const string Socket="ALLEY / CLINIC PROPS";
    const string Marker="ALLEY / M7 DISPENSARY DETAIL";

    [MenuItem("Tools/TechnoDeath/Detail Atrium Dispensary")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Run the M-7 pass in edit mode.");
        var previous=SceneManager.GetActiveScene();
        var scene=SceneManager.GetSceneByPath(ScenePath);
        bool opened=!scene.isLoaded;
        if(opened) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        else if(scene.isDirty)throw new InvalidOperationException("Save your own Atrium edits before applying M-7.");
        try
        {
            SceneManager.SetActiveScene(scene);
            var anchors=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))
                .Where(t=>t.name==Socket).ToArray();
            if(anchors.Length!=1)throw new InvalidOperationException("Expected one M-7 pharmacy socket; found "+anchors.Length);
            var old=anchors[0].parent.GetComponentsInChildren<MeshFilter>(true).First(f=>f.name.StartsWith("AT_Alley_Clinic_",StringComparison.Ordinal));
            var folder=System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(old.sharedMesh)).Replace('\\','/');
            Apply(null,anchors[0].parent,folder);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Could not save M-7.");
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if(opened && scene.IsValid())EditorSceneManager.CloseScene(scene,true);
            if(previous.IsValid() && previous.isLoaded)SceneManager.SetActiveScene(previous);
        }
    }

    /// Does not open, save or edit the collider shell, and leaves the existing pickup intact.
    public static void Apply(Transform shell,Transform scenic,string folder)
    {
        if(scenic==null)throw new ArgumentNullException(nameof(scenic));
        if(shell!=null && scenic.gameObject.scene!=shell.gameObject.scene)throw new InvalidOperationException("M-7 must use one scene.");
        if(string.IsNullOrEmpty(folder)||!folder.StartsWith("Assets/_Project/",StringComparison.Ordinal)||!AssetDatabase.IsValidFolder(folder))
            throw new InvalidOperationException("Invalid M-7 generated asset folder.");
        var anchors=scenic.GetComponentsInChildren<Transform>(true).Where(t=>t.name==Socket).ToArray();
        if(anchors.Length!=1)throw new InvalidOperationException("M-7 pharmacy socket missing or ambiguous.");
        var alley=anchors[0].parent;
        if(FindDirectChild(alley,Marker)!=null){Debug.Log("ATRIUM_DISPENSARY_ALREADY_INSTALLED");return;}

        var stock=Need(Art+"AtriumDispensaryDisplay.fbx");
        var desk=Need(Art+"AtriumClinicScanner.fbx");
        var group=new GameObject(Marker);
        group.transform.SetParent(alley,false);

        var changes=new List<(MeshFilter filter,Mesh old,Mesh trimmed,int removed)>();
        try
        {
            Place(stock,"M7 / wrapped display and crimped vials",group.transform,alley,new Vector3(3.238f,1.274f,11.98f),
                new Bounds(new Vector3(3.192f,1.53f,11.98f),new Vector3(.35f,.64f,2.42f)));
            Place(desk,"M7 / thermal scanner and Cell 07 dock",group.transform,alley,new Vector3(2.625f,1.056f,12.57f),
                new Bounds(new Vector3(2.64f,1.24f,12.61f),new Vector3(.65f,.43f,1.34f)));

            // Only 3×4 former stock rectangles from AtriumAlleyBuilder. Leave frame, glass and light untouched.
            var former=new Bounds[12];
            for(int j=0;j<3;j++)
            for(int k=0;k<4;k++)
            {
                float along=-.86f+.86f*j-.19f+.12f*k;
                former[j*4+k]=new Bounds(new Vector3(3.267f,1.48f+(k%2)*.085f,11.98f-along),new Vector3(.0705f,.2585f,.0885f));
            }
            var windows=alley.GetComponentsInChildren<MeshFilter>(true)
                .Where(f=>f.name.StartsWith("AT_Alley_Clinic_",StringComparison.Ordinal)).ToArray();
            foreach(var filter in windows)
                Stage(filter,(a,b,c)=>former.Any(x=>x.Contains(a)&&x.Contains(b)&&x.Contains(c)));
            int rectTriangles=changes.Sum(t=>t.removed);
            if(rectTriangles!=144)
                throw new InvalidOperationException($"Expected 12 box silhouettes (144 triangles), found {rectTriangles}. No old display was removed.");

            var dense=FindDirectChild(alley,"ALLEY / DENSE SERVICE DETAIL");
            var old=FindDirectChild(dense,"05 CLINIC / cold supplies");
            var oldFilter=old!=null?old.GetComponent<MeshFilter>():null;
            if(oldFilter==null)throw new InvalidOperationException("Old clinic countertop set is missing.");
            Stage(oldFilter,(a,b,c)=>a.y>=1.047f && b.y>=1.047f && c.y>=1.047f);
            int deskTriangles=changes.Where(t=>t.filter==oldFilter).Sum(t=>t.removed);
            if(deskTriangles<36)throw new InvalidOperationException("No stock on the old desktop was detected; refusing to stack two sets.");

            foreach(var trim in changes)
            {
                string key=new string(trim.filter.name.Select(c=>char.IsLetterOrDigit(c)?c:'_').ToArray());
                string path=folder+"/AT_Dispensary_Clear_"+key+".asset";
                var oldMesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(oldMesh==null)
                {
                    trim.trimmed.name="M7 trimmed / "+trim.filter.name;
                    AssetDatabase.CreateAsset(trim.trimmed,path);
                    oldMesh=trim.trimmed;
                }
                else
                {
                    EditorUtility.CopySerialized(trim.trimmed,oldMesh);
                    Object.DestroyImmediate(trim.trimmed);
                    EditorUtility.SetDirty(oldMesh);
                }
                trim.filter.sharedMesh=oldMesh;
                EditorUtility.SetDirty(trim.filter);
            }
            Debug.Log($"ATRIUM_DISPENSARY_READY retiredWindowTriangles={rectTriangles} retiredCounterTriangles={deskTriangles} originalCollidersUntouched=true");
        }
        catch
        {
            foreach(var trim in changes)
            {
                if(trim.filter!=null && trim.old!=null)trim.filter.sharedMesh=trim.old;
                if(trim.trimmed!=null && !AssetDatabase.Contains(trim.trimmed))Object.DestroyImmediate(trim.trimmed);
            }
            if(group!=null)Object.DestroyImmediate(group);
            throw;
        }

        void Stage(MeshFilter filter,Func<Vector3,Vector3,Vector3,bool> drop)
        {
            Mesh source=filter.sharedMesh;
            if(source==null || !source.isReadable)throw new InvalidOperationException("Unreadable generated pharmacy mesh: "+filter.name);
            var vertices=source.vertices;
            var toAlley=alley.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            for(int i=0;i<vertices.Length;i++)vertices[i]=toAlley.MultiplyPoint3x4(vertices[i]);
            int removed=0;
            var lists=new List<int>[source.subMeshCount];
            for(int sub=0;sub<source.subMeshCount;sub++)
            {
                var input=source.GetTriangles(sub);
                var output=lists[sub]=new List<int>(input.Length);
                for(int i=0;i<input.Length;i+=3)
                {
                    int a=input[i],b=input[i+1],c=input[i+2];
                    if(drop(vertices[a],vertices[b],vertices[c])){removed++;continue;}
                    output.Add(a);output.Add(b);output.Add(c);
                }
            }
            if(removed==0)return;
            var result=Object.Instantiate(source);
            for(int sub=0;sub<lists.Length;sub++)result.SetTriangles(lists[sub],sub,false);
            changes.Add((filter,source,result,removed));
        }
    }

    // Unity Transform.Find interprets slash as a child path separator, even when it is a literal part of the name.
    static Transform FindDirectChild(Transform parent,string literal)
    {
        if(parent==null)return null;
        for(int i=0;i<parent.childCount;i++)
        {
            var child=parent.GetChild(i);
            if(string.Equals(child.name,literal,StringComparison.Ordinal))return child;
        }
        return null;
    }

    static GameObject Need(string path)
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(model==null)throw new InvalidOperationException("Import this M-7 model before the scene pass: "+path);
        return model;
    }

    static void Place(GameObject prefab,string name,Transform group,Transform alley,Vector3 where,Bounds fit)
    {
        var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,group);
        if(model==null)throw new InvalidOperationException("Could not instantiate "+prefab.name);
        model.name=name;
        model.transform.localPosition=where;
        // Preserve the imported FBX conversion. Authored front becomes +Z, then faces -X into the aisle.
        model.transform.localRotation=Quaternion.Euler(0,-90,0)*model.transform.localRotation;
        var mf=model.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null).ToArray();
        if(mf.Length==0)throw new InvalidOperationException(name+" contains no visible imported mesh.");
        if(model.GetComponentsInChildren<Collider>(true).Length!=0)
            throw new InvalidOperationException(name+" must not add collisions beside the player or pickup.");
        Bounds modelBounds=new Bounds(alley.InverseTransformPoint(mf[0].transform.TransformPoint(mf[0].sharedMesh.bounds.center)),Vector3.zero);
        foreach(var f in mf)
        {
            Bounds b=f.sharedMesh.bounds;
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                modelBounds.Encapsulate(alley.InverseTransformPoint(f.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)))));
            var renderer=f.GetComponent<MeshRenderer>();
            if(renderer!=null){renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;}
        }
        if(!fit.Contains(modelBounds.min)||!fit.Contains(modelBounds.max)||modelBounds.size.z<modelBounds.size.x*1.7f)
            throw new InvalidOperationException(name+" does not fit its allocated counter volume: "+modelBounds);
        Debug.Log($"{name} center={modelBounds.center:F3} extent={modelBounds.size:F3} facesAlley=-X");
    }
}

