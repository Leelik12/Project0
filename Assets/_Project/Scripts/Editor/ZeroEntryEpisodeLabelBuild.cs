using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Surface prints, not camera-facing waypoints: snap to the actual imported triangles.
// Keeps the gameplay objects and serialized TMP references intact. No collider, new light,
// texture, or material instance is added. Rebuilding the level repeats the same bake.
public static partial class ZeroEntryEpisodeBuild
{
    static Transform ChildOf(Transform parent,string name) => parent.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
    public static void RefreshEntryLabels(Scene scene,TextWriter report)
    {
        if(scene.name!=SceneName || !scene.isLoaded) throw new InvalidOperationException("Expected Entry");
        var roots=scene.GetRootGameObjects();
        var e=roots.Single(r=>r.name==EpisodeRoot).transform;
        var art=roots.Single(r=>r.name==ArtStage).transform;
        var a=Required(art,"Panel A / Inspection"); var b=Required(art,"Panel B / Service");
        var dock=Required(e,"Inspection cradle / dielectric tray");
        var desk=ChildOf(e,"Near A / cassette issue desk");
        var print=Required(e,"Guide / cradle").GetComponent<TextMeshPro>();
        // Under the rolled lip, on the outside of the existing pressed-metal tray. It is
        // intentionally not on the bottom where the cassette would hide the message.
        var bounds=PhysicalType.BoundsOf(dock);
        PhysicalType.Print(print,dock,bounds.center,Vector3.right,.26f,.029f,report);
        // Keep both route selectors on their own housings. Avoid the printed reader decal:
        // use the two available casing strips, not the existing credential image.
        void OnReader(string label,Transform reader,float height,float width,float lineHeight) {
            var t=ChildOf(e,label).GetComponent<TextMeshPro>();
            if(label=="Marker / A")t.text="A  /  INSPECTION";
            if(label=="Marker / B")t.text="B  /  BYPASS";
            if(label=="Guide / ENTRY A or B")t.text="CHOOSE A OR B";
            PhysicalType.Print(t,reader,reader.position+Vector3.up*height,reader.forward,width,lineHeight,report);
        }
        // Face centre: printed credentials live around 1.116 m; these two strips sit on
        // the adjacent front of the metal casing rather than covering the original art.
        OnReader("Marker / A",a,1.205f,.234f,.027f);
        OnReader("Guide / ENTRY A or B",a,1.047f,.23f,.025f);
        OnReader("Marker / B",b,1.205f,.234f,.027f);
        PhysicalType.Print(Required(e,"Marker / SORT B").GetComponent<TextMeshPro>(),desk,
            desk.position+Vector3.up*.852f,desk.forward,.42f,.039f,report);
        var hand=ChildOf(e,"B / manual service release");
        var relay=ChildOf(e,"Display / manual relay").GetComponent<TextMeshPro>();
        PhysicalType.Print(relay,hand,hand.position+Vector3.up*1.205f,hand.forward,.234f,.028f,report);
        foreach (var t in e.GetComponentsInChildren<TextMeshPro>(true).Where(t=>t.name=="Counter status" || t.name.StartsWith("Identity / ",StringComparison.Ordinal)))
        {
            var station=t.transform.parent;
            var shell=ChildOf(station,"Confirm transit");
            bool title=t.name.StartsWith("Identity / ",StringComparison.Ordinal);
            if(title)t.text=station.name.StartsWith("CLAIM")?"CLAIM A":"DISPATCH B";
            PhysicalType.Print(t,shell,shell.position+Vector3.up*(title?1.205f:1.047f),shell.forward,.23f,.025f,report);
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }
}

public static class PhysicalType
{
    public static Bounds BoundsOf(Transform t) {
        var rs=t.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.GetComponent<MeshFilter>()&&!r.GetComponent<TextMeshPro>()).ToArray();
        if(rs.Length==0)throw new InvalidDataException("No physical mesh on "+t.name);
        var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;
    }
    // Editor-only ray against the imported art, not a coarse collider. Inspectable even
    // with runtime Read/Write disabled. Explicit positive and negative scales supported.
    static bool Face(Transform body,Vector3 origin,Vector3 dir,out Vector3 point,out Vector3 normal) {
        point=normal=Vector3.zero;float best=float.PositiveInfinity;
        foreach(var f in body.GetComponentsInChildren<MeshFilter>(true)) {
            var m=f.sharedMesh;if(!m || f.GetComponent<TextMeshPro>())continue;
            var vertices=m.vertices; var tri=m.triangles;
            var matrix=f.transform.localToWorldMatrix;var inv=matrix.inverse;
            var loc=inv.MultiplyPoint3x4(origin);var d=inv.MultiplyVector(dir);
            for(int i=0;i<tri.Length;i+=3) {
                var a=vertices[tri[i]];var e=vertices[tri[i+1]]-a;var h=vertices[tri[i+2]]-a;
                var p=Vector3.Cross(d,h);float k=Vector3.Dot(e,p);if(Mathf.Abs(k)<1e-12f)continue;
                var s=loc-a;float u=Vector3.Dot(s,p)/k;if(u<0 || u>1)continue;
                var q=Vector3.Cross(s,e);float v=Vector3.Dot(d,q)/k;if(v<0 || v+u>1)continue;
                float z=Vector3.Dot(h,q)/k;if(z<0 || z>=best)continue;
                var n=inv.transpose.MultiplyVector(Vector3.Cross(e,h)).normalized;
                if(Vector3.Dot(n,-dir)<0)n=-n;
                best=z;point=origin+dir*z;normal=n;
            }
        }
        return !float.IsInfinity(best);
    }
    public static void Print(TextMeshPro t,Transform body,Vector3 centre,Vector3 front,float width,float height,TextWriter log,Vector3? upHint=null) {
        front.Normalize();
        // Search within a small authored casing band; reject a corner with no
        // backing, tips of bevels, separated letters, or a gap behind any corner.
        for(int i=0;i<17;i++) {
            float dy=(i%2==0?1:-1)*((i+1)/2)*.003f;
            if(!Face(body,centre+Vector3.up*dy+front*2,-front,out var pos,out var n) || Vector3.Dot(n,front)<.79f)continue;
            var up=Vector3.ProjectOnPlane(upHint??Vector3.up,n).normalized;
            var right=Vector3.Cross(up,n).normalized;
            bool flat=true;
            foreach(float x in new[]{-.51f,0f,.51f})foreach(float y in new[]{-.51f,0f,.51f}){
                var corner=pos+right*(width*x)+up*(height*y);
                if(!Face(body,corner+n*.012f,-n,out var hit,out var norm) || Mathf.Abs(Vector3.Dot(hit-corner,n))>.0017f || Vector3.Dot(norm,n)<.97f)flat=false;
            }
            if(!flat)continue;
            // Small true surface offset prevents z-fighting in VR, including at the
            // tower's ~709m world-coordinate elevation. Fit the live longest state.
            t.transform.SetPositionAndRotation(pos+n*.0009f,Quaternion.LookRotation(-n,up));
            t.rectTransform.pivot=new Vector2(.5f,.5f);t.rectTransform.sizeDelta=new Vector2(width,height);
            t.margin=Vector4.zero;t.enableAutoSizing=true;t.fontSizeMin=.025f;t.fontSizeMax=.85f;
            t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Truncate;
            t.alignment=TextAlignmentOptions.Center;t.ForceMeshUpdate(true,true);EditorUtility.SetDirty(t);
            log?.WriteLine($"{t.name}: 9 backed samples; 0.9 mm offset; {width:F3} x {height:F3} m; on {body.name}, {pos:F3} normal {n:F3}");
            return;
        }
        throw new InvalidDataException($"No continuous model face for '{t.name}' on {body.name} near {centre:F3}, bounds {BoundsOf(body)}.");
    }
    public static void Conference(Transform stage,TextWriter report) {
        var panel=stage.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="F61 / Conference transfer");
        var shell=panel.Cast<Transform>().Single(t=>t.name=="F61 conference transfer terminal");
        var texts=panel.GetComponentsInChildren<TextMeshPro>(true);
        // The printed F61 and meter bars occupy the upper LCD. The two state lines
        // go in its actual unused lower band, inside the existing radiused glass.
        Print(texts.Single(t=>t.name=="F61 / CONFERENCE TRANSFER"),shell,shell.position+Vector3.up*1.251f,panel.forward,.28f,.026f,report);
        Print(texts.Single(t=>t.name=="F61 / ROUTE CLEARANCE REQUIRED"),shell,shell.position+Vector3.up*1.205f,panel.forward,.28f,.034f,report);
        // Four companion workstations use the exact same authored model. The printed
        // F61 / meter bars remain in the upper half of the glass on every reader.
        var episode=stage.gameObject.scene.GetRootGameObjects().Single(r=>r.name=="F61 / Corporate and service clearance");
        foreach(var name in new[]{"Corporate reader","Shift ledger","Service power","Lift dispatch"}) {
            var device=episode.transform.Cast<Transform>().Single(x=>x.name=="F61 / "+name);
            var casing=device.Cast<Transform>().Single(x=>x.name=="HF12_AccessPedestal");
            var lines=device.Cast<Transform>().Select(x=>x.GetComponent<TextMeshPro>()).Where(x=>x).ToArray();
            if(lines.Length!=2)throw new InvalidDataException("Unexpected reader line count on "+name);
            Print(lines[0],casing,casing.position+Vector3.up*1.251f,device.forward,.28f,.026f,report);
            Print(lines[1],casing,casing.position+Vector3.up*1.205f,device.forward,.28f,.034f,report);
        }
        var lintel=stage.Cast<Transform>().Single(t=>t.name=="Portal / lintel");
        var portal=stage.GetComponentsInChildren<TextMeshPro>(true).Single(t=>t.name=="F61 / NORTH CONFERENCE / TRANSFER");
        Print(portal,lintel,lintel.position,Vector3.left,.95f,.055f,report);
        var deck=stage.Cast<Transform>().Single(t=>t.name=="Optional raised lookout");
        var tread=stage.GetComponentsInChildren<TextMeshPro>(true).Single(t=>t.name=="F61 / OVERLOOK / OPTIONAL");
        var climb=Vector3.ProjectOnPlane(deck.forward,Vector3.up).normalized;
        var normal=(Vector3.up-climb*(1.05f/4.12f)).normalized;
        Print(tread,deck,deck.position+climb*.9f+Vector3.up*.235f,normal,.69f,.084f,report,climb);
        EditorSceneManager.MarkSceneDirty(stage.gameObject.scene);
    }
    public static void SaveAndPlayReview() { SaveReviewedScenes(); TowerCampaignPlayProbe.Begin(); }
    public static void SaveReviewedScenes() {
        if(!Application.isBatchMode)throw new InvalidOperationException("Dedicated editor required");
        using var report=File.CreateText("Logs/LevelOverhaul/PhysicalSignReview.txt");
        var entry=EditorSceneManager.OpenScene("Assets/_Project/Scenes/TheFirstLevel.unity");
        ZeroEntryEpisodeBuild.RefreshEntryLabels(entry,report);
        var hf=EditorSceneManager.OpenScene("Assets/_Project/Scenes/HighFloor.unity",OpenSceneMode.Additive);
        Conference(hf.GetRootGameObjects().Single(r=>r.name=="F61 / Two-level North Conference").transform,report);
        if(!EditorSceneManager.SaveScene(entry)||!EditorSceneManager.SaveScene(hf))throw new IOException("Unable to persist label repairs");
        report.WriteLine("SAVED both scenes; interaction transforms, models and colliders unchanged.");
    }
}
