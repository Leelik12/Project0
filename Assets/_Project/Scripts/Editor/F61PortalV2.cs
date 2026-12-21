using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Apply only to the caller's open HighFloor. Do not save or launch another Editor.
public static class F61PortalV2
{
    const string Dir="Assets/_Project/Art/LevelOverhaul/HighFloor/";
    const string Room="F61 / Two-level North Conference", Marker="West gallery / unified transfer entrance";
    const float X=-118.010f, South=23.18f, North=26.87f, Y=708.84f;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static void Check(bool v,string m){if(!v)throw new InvalidOperationException("F61 shared entrance: "+m);}
    static Transform Child(Transform p,string name)=>p.Cast<Transform>().Single(x=>x.name==name);
    static void Dirty(UnityEngine.Object o){
        if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        EditorUtility.SetDirty(o);
    }
    static void Retire(Transform t){
        Check(!t.GetComponentsInChildren<MonoBehaviour>(true).Any(m=>m!=null), "unexpected gameplay component "+t.name);
        t.gameObject.SetActive(false);Dirty(t.gameObject);
    }
    static void Place(Transform t, Vector3 pos, Vector3 size){
        Check(t.parent.lossyScale==Vector3.one && Quaternion.Angle(t.rotation,Quaternion.identity)<.02f,"unexpected source basis "+t.name);
        t.position=pos;t.localScale=size;Dirty(t);
    }
    // A real Blender high/low frame section from the Painter-baked F61 kit, not a Unity cube.
    static void EndCap(Transform root,Mesh rail,Material mat,Vector3 c,Vector3 dims,Quaternion q,string name){
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);
        var b=rail.bounds;var s=V(dims.x/b.size.x,dims.y/b.size.y,dims.z/b.size.z);
        go.transform.SetPositionAndRotation(c-q*Vector3.Scale(s,b.center),q);go.transform.localScale=s;
        go.GetComponent<MeshFilter>().sharedMesh=rail;go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic|StaticEditorFlags.ReflectionProbeStatic);
    }
    static bool Ground(PhysicsScene ph, Vector3 p,out float h){
        h=0;if(!ph.Raycast(V(p.x,709.02f,p.z),Vector3.down,out var hit,.59f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.normal.y<.85f)return false;
        h=hit.point.y;return true;
    }
    static readonly Collider[] Buffer=new Collider[16];
    static bool RoomFor(PhysicsScene ph,Vector3 p,float rad,float H){
        if(!Ground(ph,p,out float h))return false;
        return ph.OverlapCapsule(V(p.x,h+.055f+rad,p.z),V(p.x,h+H-rad,p.z),rad,Buffer,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)==0;
    }
    static void Validate(Scene scene,Transform stage){
        Physics.SyncTransforms();
        var ph=scene.GetPhysicsScene();
        // Keep both existing routes and remove the former central post. Do not infer this from bounds.
        var centers=new[]{24.15f,25.15f,26.06f};
        foreach(float z in centers)for(int i=0;i<7;i++){
            Vector3 p=V(Mathf.Lerp(-118.47f,-117.63f,i/6f),Y,z);
            Check(RoomFor(ph,p,.23f,1.67f),"player sweep blocked at "+p.ToString("F3"));
        }
        var link=stage.GetComponentsInChildren<NavMeshLink>(true).Single(l=>l.name=="F61 / open threshold navigation");
        Check(link.enabled && link.gameObject.activeInHierarchy && link.bidirectional && link.width>=1.49f,"original traversal link lost");
        var panel=Child(stage,"F61 / Conference transfer");
        Check(panel.TryGetComponent<XRSimpleInteractable>(out var xri) && xri.enabled && xri.colliders.Any(c=>c && c.enabled && c.isTrigger),"lost transfer interaction");
        Check(panel.position.z<South+.05f || panel.position.z>North-.05f,"terminal still in mouth of portal");
        var stance=panel.position+panel.forward*.72f;
        Check(RoomFor(ph,stance,.25f,1.67f),"reader stance obstructed: "+stance);
        var eye=V(stance.x,Y+1.55f,stance.z);var ray=panel.position-eye;
        Check(!ph.Raycast(eye,ray.normalized,out _,ray.magnitude-.03f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"reader occluded at eye height");
        Debug.Log($"F61 PORTAL V2: two origins -> one {North-South-.15f:F2} m architectural opening. 21 capsule samples passed, grounded; retained original bidirectional link and XR reader at {panel.position:F2}.");
    }

    public static void Apply(Scene scene){
        Check(scene.isLoaded && scene.name=="HighFloor","wrong scene");var roots=scene.GetRootGameObjects();
        var stage=roots.Single(g=>g.name==Room).transform;
        if(stage.Cast<Transform>().Any(t=>t.name==Marker)){Validate(scene,stage);return;}
        var all=roots.Single(g=>g.name=="All").transform;
        var room=all.Find("Level/Room2");Check(room,"Room2 missing");
        var oldDoor=room.Find("door_1 (1)");var middle=room.Find("Walls/floor_6 (11)");var oldHeader=room.Find("Walls/floor_6 (12)");
        Check(oldDoor && middle && oldHeader && oldDoor.childCount==0 && oldDoor.GetComponent<MeshFilter>().sharedMesh.name=="frame_door_1" && Vector3.Distance(oldDoor.GetComponent<Renderer>().bounds.center,V(-118.0947f,709.8019f,24.1532f))<.035f,"old open fixed door-frame mismatch");
        Check(Vector3.Distance(middle.GetComponent<Renderer>().bounds.center,V(-117.9579f,709.8589f,25.3258f))<.035f,"old dividing joint mismatch");
        var initial=Child(stage,"Portal / south jamb");var head=Child(stage,"Portal / lintel");var threshold=Child(stage,"Conference port / grounded machined sill");
        var northPost=Child(stage,"Portal / north jamb");var rim=stage.Cast<Transform>().Where(t=>t.name=="Portal / illuminated metal reveal").ToArray();
        Check(rim.Length==2,"expected pair of old reveals");
        var text=Child(stage,"F61 / NORTH CONFERENCE / TRANSFER").GetComponent<TMP_Text>();
        var term=Child(stage,"F61 / Conference transfer");var termModel=term.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="HF12_AccessPedestal");
        var overhead=all.Find("Level/Corridor/Walls").Cast<Transform>()
            .Where(t=>t.name=="Wall Plain (5)").Select(t=>t.GetComponent<MeshRenderer>()).Single(r=>r &&
                Vector3.Distance(r.bounds.center,V(-118.0975f,712.3867f,24.1533f))<.035f);
        Check(!overhead.GetComponentsInChildren<MonoBehaviour>(true).Any(m=>m!=null),"unexpected overhead gameplay binding");
        var section=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"F61_Architecture_Kit_Jamb.asset");
        var coating=AssetDatabase.LoadAssetAtPath<Material>(Dir+"F61_Corpo_Enclosure.mat");
        var matte=AssetDatabase.LoadAssetAtPath<Material>(Dir+"HF_Anodised.mat");
        Check(section && coating && matte && text,"production trim/material or mounted sign missing");
        float mid=(South+North)*.5f, span=North-South;
        Retire(oldDoor);Retire(middle);Retire(oldHeader);foreach(var r in rim)Retire(r);
        Retire(Child(stage,"Portal / warm service beacon"));
        // Outer south post replaces the old divider; no invisible collider across the new span.
        Place(initial,V(X,709.852f,South),V(.40f,2.105f,.125f));
        Place(head,V(X,710.902f,mid),V(.425f,.195f,span+.18f));
        var mat=head.GetComponent<Renderer>();mat.sharedMaterial=matte;Dirty(mat);
        // The static original overdoor started 6.8 cm below the new shared head,
        // exposing its lower edge on only one half. Raise it inside the transom.
        // Old bottom 710.7367 -> 710.8267 overlaps new head [710.8045,710.9995].
        // Both normal-side liner and soffit still connect above; no new visible gap.
        overhead.transform.position+=Vector3.up*.090f;Dirty(overhead.transform);
        Check(overhead.bounds.min.y>=mat.bounds.min.y+.008f &&
            overhead.bounds.min.y<=mat.bounds.max.y-.048f,"overhead no longer overlaps common transom");
        // Keep the subtle height transition; extend it across the former decorative frame and central joint.
        var ss=threshold.localScale;ss.z=span-.05f;threshold.localScale=ss;
        var sp=threshold.position;sp.z=mid;threshold.position=sp;Dirty(threshold);
        var sillRenderer=threshold.GetComponent<Renderer>();sillRenderer.sharedMaterial=matte;Dirty(sillRenderer);
        var root=new GameObject(Marker);root.transform.SetParent(stage,false);
        var core=head.GetComponent<Renderer>();Vector3 poleSize=V(.103f,1.976f,.052f);
        foreach(float side in new[]{-1f,1f}){
            Quaternion rotation=Quaternion.LookRotation(Vector3.right*-side,Vector3.up);
            float face=X+side*.213f;
            foreach(float z in new[]{South,North})EndCap(root.transform,section,coating,V(face,709.815f,z),poleSize,rotation,"Access / recessed anodised return");
            // Mounted fascia above the inscription; does not intersect the opening or the text's plane.
            EndCap(root.transform,section,coating,V(face,710.982f,mid),V(.031f,span+.13f,.043f),
                Quaternion.LookRotation(Vector3.right*-side,Vector3.forward),"Access / continuous transom edge");
        }
        var oldLabel=text.transform.position;oldLabel.x=core.bounds.min.x-.0015f;oldLabel.z=mid;oldLabel.y=710.902f;
        text.transform.position=oldLabel;Dirty(text.transform);
        // Anchor the original complete reader, including both mounted text lines and trigger,
        // in a side recess rather than silhouetting it against a false doorway.
        var ph=scene.GetPhysicsScene();Physics.SyncTransforms();
        var direction=V(.22f,0,1).normalized;
        bool placed=false;
        foreach(var candidate in new[]{V(-116.88f,Y,22.72f),V(-116.68f,Y,22.72f),V(-116.58f,Y,22.42f),V(-116.78f,Y,22.12f),V(-116.39f,Y,22.04f)}){
            if(!Ground(ph,candidate,out float y) || !RoomFor(ph,candidate,.26f,1.6f) || !RoomFor(ph,candidate+direction*.87f,.27f,1.67f))continue;
            var center=V(candidate.x,y,candidate.z);var q=Quaternion.LookRotation(direction);
            // The FBX contact patch, not its author pivot, is the floor anchor.
            var baseP=V(termModel.bounds.center.x,termModel.bounds.min.y,termModel.bounds.center.z);
            Vector3 delta=Quaternion.Inverse(term.rotation)*(term.position-baseP);
            term.SetPositionAndRotation(center+q*delta,q);Dirty(term);placed=true;break;
        }
        Check(placed,"audited side alcoves no longer offer a safe reader stance");
        Validate(scene,stage);EditorSceneManager.MarkSceneDirty(scene);
    }
}

