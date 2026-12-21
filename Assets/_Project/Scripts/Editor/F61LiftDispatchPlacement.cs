using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Move the original dispatch assembly intact. No scene objects or bindings are replaced.
public static class F61LiftDispatchPlacement
{
    const string ScenePath = "Assets/_Project/Scenes/HighFloor.unity";
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static void Check(bool ok,string s){if(!ok)throw new InvalidDataException("F61 dispatch: "+s);}
    public static void ApplyAndPreview()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
        var terminal=all.Single(t=>t.name=="F61 / Lift dispatch");
        var xr=terminal.GetComponent<XRSimpleInteractable>();
        var art=terminal.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="HF12_AccessPedestal");
        var surface=all.Select(t=>t.GetComponent<NavMeshSurface>()).First(n=>n&&n.navMeshData);
        Check(xr && xr.enabled && xr.colliders.Any(c=>c&&c.enabled&&c.isTrigger),"existing XR button is missing");
        var f=new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
        var ph=scene.GetPhysicsScene();
        Physics.SyncTransforms();
        var oldStand=P(-112.84f,708.82f,15.98f);
        bool hasData=NavMesh.SamplePosition(oldStand,out _,.55f,f);
        if(!hasData)surface.AddData();
        try
        {
            Check(NavMesh.SamplePosition(oldStand,out var from,.55f,f),"cannot anchor approach navigation");
            var eye=P(-113.38f,710.43f,17.97f);
            var door=P(-113.1459f,709.70f,15.2435f);
            var view=Vector3.ProjectOnPlane(door-eye,Vector3.up).normalized;
            var side=Vector3.Cross(Vector3.up,view);
            float doorDepth=Vector3.Dot(door-eye,view);
            var cols=new Collider[32];
            bool Free(Vector3 p,float height,float radius)=>ph.OverlapCapsule(p+Vector3.up*(radius+.055f),p+Vector3.up*(height-radius),radius,cols,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)==0;
            bool Ground(float x,float z,out RaycastHit hit)=>ph.Raycast(P(x,709.06f,z),Vector3.down,out hit,.53f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.normal.y>.84f;
            float Project(Vector3 p)=>Vector3.Dot(p-eye,side)*doorDepth/Mathf.Max(.12f,Vector3.Dot(p-eye,view));
            var original=terminal.position;var oldRotation=terminal.rotation;
            var b=art.bounds;var originalBase=P(b.center.x,b.min.y,b.center.z);
            var delta=Quaternion.Inverse(oldRotation)*(original-originalBase);
            var oldRoute=Enumerable.Range(0,9).Select(i=>15.13f+i*.12f).Where(z=>Ground(door.x,z,out var h)&&Free(h.point,1.67f,.23f)).ToArray();
            int grounded=0, clear=0, stanceGood=0, silhouette=0, reachable=0;
            var candidates=Enumerable.Range(0,37).SelectMany(ix=>Enumerable.Range(0,30).Select(iz=>P(-115.10f+ix*.115f,708.8f,14.95f+iz*.11f)))
                .Where(p=>Mathf.Abs(Project(p))>=1.12f)
                .OrderBy(p=>Vector3.Distance(p,door)+Mathf.Abs(p.z-door.z)*.18f).ToArray();
            foreach(var guess in candidates)
            {
                if(!Ground(guess.x,guess.z,out var h))continue;grounded++;
                var p=h.point+Vector3.up*.008f;
                if(!Free(p,1.56f,.31f))continue;clear++;
                foreach(var towards in new[]{P(0,0,1),P(-.52f,0,.85f),P(.55f,0,.83f),P(-.84f,0,.54f),P(.84f,0,.54f)}.Select(d=>d.normalized))
                {
                    var stand=p+towards*.85f;
                    if(!NavMesh.SamplePosition(stand,out var nav,.38f,f)||Mathf.Abs(nav.position.y-stand.y)>.19f||!Free(nav.position,1.67f,.255f))continue;
                    var path=new NavMeshPath();
                    if(!NavMesh.CalculatePath(from.position,nav.position,f,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                    stanceGood++;
                    var q=Quaternion.LookRotation(towards);
                    terminal.SetPositionAndRotation(p+q*delta,q);
                    Physics.SyncTransforms();
                    var bound=art.bounds;
                    var xs=new[]{bound.min.x,bound.max.x};var zs=new[]{bound.min.z,bound.max.z};
                    var projected=xs.SelectMany(x=>zs.Select(z=>Project(P(x,bound.center.y,z)))).ToArray();
                    float margin=projected.All(d=>d>0)||projected.All(d=>d<0)?projected.Min(d=>Mathf.Abs(d)):0;
                    if(margin<.88f)continue;silhouette++;
                    var e=nav.position+Vector3.up*1.52f;
                    var near=xr.colliders.Where(c=>c&&c.enabled&&c.isTrigger).Select(c=>c.ClosestPoint(e)).OrderBy(v=>Vector3.Distance(v,e)).First();
                    var d=near-e;
                    if(d.magnitude<.20f||d.magnitude>1.10f||ph.Raycast(e,d.normalized,out _,d.magnitude-.025f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                    reachable++;
                    Check(oldRoute.Length>=4 && oldRoute.All(z=>Ground(door.x,z,out var support)&&Free(support.point,1.67f,.23f)),"new position obstructs existing clear path");
                    EditorUtility.SetDirty(terminal);
                    EditorSceneManager.MarkSceneDirty(scene);
                    Check(EditorSceneManager.SaveScene(scene),"scene could not be saved");
                    Debug.Log($"F61 dispatch relocated {original:F3} -> {terminal.position:F3}; projection clears center by {margin:F2} m; {oldRoute.Length}/{oldRoute.Length} centerline player capsules remain clear; complete NavMesh path and {d.magnitude:F2} m to the original live XR trigger.");
                    return;
                }
                terminal.SetPositionAndRotation(original,oldRotation);Physics.SyncTransforms();
            }
            throw new InvalidDataException($"No verified side position. {grounded} supported; {clear} pedestal fits; {stanceGood} nav stances; {silhouette} visually clear; {reachable} reachable; {oldRoute.Length} open center samples.");
        }
        finally{if(!hasData)surface.RemoveData();}
    }
}
