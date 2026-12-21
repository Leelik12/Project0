using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Materialize the approved HUM1 cast on its original skeletons rather than show donor
// Mixamo skins up to Start(). Only call for the active, already-open F61 scene.
public static class F61HumanCastInstall
{
    const string ScenePath = "Assets/_Project/Scenes/HighFloor.unity";
    const string Art = "Assets/_Project/Art/LevelOverhaul/HighFloor/";
    const string Log = "[F61 cast] ";
    static readonly HashSet<string> CastRoles = new(){"Runner","Hunter","Heavy"};
    static readonly HashSet<string> Donors = new() {
        "vanguard_Mesh", "vanguard_visor", "Ch44", "ely_vanguardsoldier_kerwinatienza_Mesh"
    };
    static EnemyStateManager[] Actors(Scene s) => s.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<EnemyStateManager>(true)).ToArray();
    static SkinnedMeshRenderer[] Legacy(EnemyStateManager e) => e.animator.GetComponentsInChildren<SkinnedMeshRenderer>(true)
        .Where(x => x.sharedMesh && Donors.Contains(x.sharedMesh.name)).ToArray();
    static string Role(ChromeEnemyPresentation.Style s) => s switch {
        ChromeEnemyPresentation.Style.Brute => "Heavy", ChromeEnemyPresentation.Style.Runner => "Runner", _ => "Hunter"
    };
    static void Check(bool yes,string info) { if(!yes) throw new InvalidOperationException(Log+info); }
    static void Record(Object o) {
        EditorUtility.SetDirty(o);
        if(PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
    static void Persist(EnemyStateManager e,string role,SkinnedMeshRenderer body,SkinnedMeshRenderer[] donors,
        Dictionary<string,List<Object>> added) {
        // Each role has just one set of materials. Its fitted body meshes are sub-assets
        // sharing the original approved imported maps; there is no per-instance mesh copy.
        string path=Art+"F61_Cast_"+role+".mat";
        var materials=body.sharedMaterials;
        Check(materials.Length>0 && materials.All(x=>x),"Invalid materials on "+e.name);
        var main=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!main) {
            main=new Material(materials[0]);
            AssetDatabase.CreateAsset(main,path);
        }
        if(!added.TryGetValue(path,out var contents))
            added[path]=contents=AssetDatabase.LoadAllAssetsAtPath(path).ToList();
        var ready=new Material[materials.Length];ready[0]=main;
        for(int i=1;i<ready.Length;i++) {
            string key=role+" "+i.ToString("D2")+" "+materials[i].name;
            ready[i]=contents.OfType<Material>().FirstOrDefault(m=>m.name==key);
            if(!ready[i]) {
                ready[i]=new Material(materials[i]){name=key};
                AssetDatabase.AddObjectToAsset(ready[i],path);contents.Add(ready[i]);
            }
        }
        var donor=donors.OrderByDescending(x=>x.sharedMesh.bindposes.Length).First().sharedMesh;
        Check(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(donor,out string guid,out long id),"Missing donor asset "+e.name);
        var input=body.sharedMesh;
        int rigScale=Mathf.RoundToInt(Mathf.Abs(e.animator.transform.lossyScale.y)*1000);
        string keyMesh="Street human / "+role+" / "+guid+"_"+id+"_"+rigScale+"_"+body.bones.Length;
        var fitted=contents.OfType<Mesh>().FirstOrDefault(x=>x.name==keyMesh);
        if(!fitted) {
            fitted=Object.Instantiate(input); fitted.name=keyMesh;
            AssetDatabase.AddObjectToAsset(fitted,path);contents.Add(fitted);
        }
        Check(fitted.vertexCount==input.vertexCount && fitted.bindposes.Length==body.bones.Length,"Fitted body mismatch "+e.name);
        body.sharedMesh=fitted; body.sharedMaterials=ready; EditorUtility.SetDirty(main); Record(body);
    }

    public static void Apply() => Apply(SceneManager.GetActiveScene());
    public static void Apply(Scene s) {
        Check(s.isLoaded && s.path==ScenePath,"Must operate on the open HighFloor scene.");
        var actors=Actors(s); Check(actors.Length>=12,"Expected all authored inhabitants.");
        var added=new Dictionary<string,List<Object>>();
        foreach(var e in actors) {
            // These prefabs author a Generic animator; Start binds the validated Mixamo Avatar.
            Check(e.animator && ChromeRigBones.CanMap(e.animator) && e.agent && e.GetComponent<EnemyHealth>(),e.name+" rig/nav/health missing");
            var donors=Legacy(e);Check(donors.Length>0,e.name+" unrecognised donor: do not modify.");
            var style=ChromeEnemyPresentation.Select(e,donors);
            string role=Role(style);
            var controller=e.animator.runtimeAnimatorController;
            var colliders=e.GetComponentsInChildren<Collider>(true);
            var equip=e.GetComponentsInChildren<EnemyGun>(true);
            var root=e.transform.Find("Chrome Body ["+style+"]");
            if(!root) {
                Check(ChromeEnemyPresentation.TryApply(e,out var actual) && style==actual,"Could not build "+role+" on "+e.name);
                root=e.transform.Find("Chrome Body ["+style+"]");
            }
            Check(root && root.gameObject.activeSelf,e.name+" invalid host");
            var body=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
            Check(body.enabled && body.sharedMesh && body.rootBone && body.bones.All(x=>x),e.name+" failed skin");
            if(!EditorUtility.IsPersistent(body.sharedMesh)) Persist(e,role,body,donors,added);
            foreach(var d in donors) {d.enabled=false;Record(d);}
            Check(controller==e.animator.runtimeAnimatorController && colliders.SequenceEqual(e.GetComponentsInChildren<Collider>(true)) &&
                equip.SequenceEqual(e.GetComponentsInChildren<EnemyGun>(true)),e.name+" gameplay components changed");
            Record(root.gameObject);Record(body);
        }
        AssetDatabase.SaveAssets();
        foreach(string asset in added.Keys) AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceSynchronousImport);
        EditorSceneManager.MarkSceneDirty(s);
        Validate(s,false);
    }

    public static void ValidateSaved() => Validate(SceneManager.GetActiveScene(),false);
    public static void Validate(Scene s,bool live) {
        Check(s.path==ScenePath,"Wrong stage.");
        var roles=new Dictionary<string,int>();int active=0,donorsMuted=0,waiting=0,animated=0;
        var pendingGate=new HashSet<EnemyStateManager>();
        if(live) {
            foreach(var gate in s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ActivateOnTrigger>(true))) {
                if(!gate.isActiveAndEnabled)continue;
                var register=new SerializedObject(gate).FindProperty("enemyStateManagers");
                if(register==null || !register.isArray)continue;
                for(int i=0;i<register.arraySize;i++)
                    if(register.GetArrayElementAtIndex(i).objectReferenceValue is EnemyStateManager p)pendingGate.Add(p);
            }
        }
        var actors=Actors(s);Check(actors.Length>=12,"Roster missing: "+actors.Length);
        foreach(var e in actors) {
            var donors=Legacy(e);var expected=Role(ChromeEnemyPresentation.Select(e,donors));
            Check(donors.Length>0 && donors.All(x=>!x.enabled),e.name+" legacy renderer still enabled.");
            var all=e.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var drawn=all.Where(x=>x.enabled && x.sharedMesh).ToArray();
            Check(drawn.Length==1,e.name+" expected ONE rendered body; found "+drawn.Length);
            var b=drawn[0];Check(b.sharedMesh.name.StartsWith("Street human / "+expected+" / ",StringComparison.Ordinal) &&
                EditorUtility.IsPersistent(b.sharedMesh) && b.rootBone && b.bones.Length>=17 &&
                b.sharedMesh.bindposes.Length==b.bones.Length && b.bones.All(x=>x && x.IsChildOf(e.transform)) &&
                b.sharedMaterials.Length==b.sharedMesh.subMeshCount &&
                b.sharedMaterials.All(x=>x && (live || EditorUtility.IsPersistent(x))) &&
                b.sharedMaterials.Any(x=>AssetDatabase.GetAssetPath(x.GetTexture("_BaseMap")).Contains("/StreetHumans/Maps/")),
                e.name+" unintended body or materials");
            if(e.gameObject.activeInHierarchy) {
                Check(b.gameObject.activeInHierarchy && !b.forceRenderingOff &&
                    b.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly,e.name+" body not renderable");
                if(live) {
                    var r=e.animator;
                    if(e.isActiveAndEnabled) {
                        Check(e.CurrentState != null && r && r.isActiveAndEnabled &&
                            r.avatar && r.avatar.isValid && r.isHuman && !r.applyRootMotion &&
                            r.runtimeAnimatorController && EnemyLocomotionAnimation.HasHumanoidClips(r.runtimeAnimatorController) &&
                            r.GetCurrentAnimatorClipInfo(0).Any(c=>c.clip && c.clip.humanMotion && c.weight>0),
                            e.name+" Start did not yield an active Humanoid animation graph");
                        animated++;
                    } else {
                        Check(pendingGate.Contains(e),e.name+" unexpectedly disabled outside a pending trigger");
                        waiting++;
                    }
                }
            }
            Check(e.GetComponent<EnemyHealth>() && e.agent && e.animator.runtimeAnimatorController &&
                ChromeRigBones.CanMap(e.animator),e.name+" missing behaviour");
            roles.TryGetValue(expected,out int prev);roles[expected]=prev+1;
            donorsMuted+=donors.Length;if(e.gameObject.activeInHierarchy)active++;
        }
        Check(CastRoles.SetEquals(roles.Keys),"missing one or more cast families");
        Debug.Log(Log+(live?"post-Start":"authored")+" verified: "+actors.Length+" bodies ("+string.Join(", ",roles.Select(k=>k.Key+" "+k.Value))+
            "), "+active+" active objects, "+donorsMuted+" legacy skins muted, zero duplicate bodies."+
            (live ? " Running Humanoids="+animated+"; pending authored gate="+waiting+"." : string.Empty));
    }

    // Opt in on an existing campaign PlayMode run: add -f61CastAudit to Unity. This
    // observer does not apply the replacement (so it catches a bad saved scene).
    [InitializeOnLoadMethod]
    static void LiveAudit() {
        if(!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-f61CastAudit"))return;
        EditorApplication.playModeStateChanged+=state=>{
            if(state==PlayModeStateChange.EnteredPlayMode) {SceneManager.sceneLoaded-=OnLoaded;SceneManager.sceneLoaded+=OnLoaded;}
            else if(state==PlayModeStateChange.ExitingPlayMode) SceneManager.sceneLoaded-=OnLoaded;
        };
    }

    sealed class Sample {
        public EnemyStateManager Enemy;
        public SkinnedMeshRenderer Skin;
        public Vector3[] Begin;
        public float Time;
    }

    // A CPU copy of the exact bound skin, not an animation metadata check or reference render.
    static Vector3[] SampleSkin(SkinnedMeshRenderer r) {
        var bake=new Mesh();
        try {
            r.BakeMesh(bake);
            var vertices=bake.vertices;var bounds=bake.bounds;
            Check(vertices.Length==r.sharedMesh.vertexCount && bounds.size.sqrMagnitude>0.04f &&
                !float.IsInfinity(bounds.size.sqrMagnitude),r.name+" invalid posed mesh");
            return Enumerable.Range(0,128).Select(i=>vertices[i*(vertices.Length-1)/127]).ToArray();
        }
        finally { Object.Destroy(bake); }
    }

    static void OnLoaded(Scene s,LoadSceneMode mode) {
        if(s.path!=ScenePath)return;
        int start=Time.frameCount, checkedFrame=-1;
        Dictionary<string,Sample> samples=null;
        void Observe() {
            if(!EditorApplication.isPlaying || !s.isLoaded) {EditorApplication.update-=Observe;return;}
            if(Time.frameCount<start+3)return;
            try {
                if(samples==null) {
                    Validate(s,true);
                    samples=new Dictionary<string,Sample>();
                    checkedFrame=Time.frameCount;
                    foreach(var e in Actors(s).Where(x=>x.isActiveAndEnabled && x.animator.isActiveAndEnabled)) {
                        var role=Role(ChromeEnemyPresentation.Select(e,Legacy(e)));
                        if(samples.ContainsKey(role))continue;
                        var skin=e.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.enabled && r.sharedMesh);
                        samples[role]=new Sample{Enemy=e,Skin=skin,Time=e.animator.GetCurrentAnimatorStateInfo(0).normalizedTime,
                            Begin=SampleSkin(skin)};
                    }
                    Check(CastRoles.SetEquals(samples.Keys),"missing live deformed samples for at least one family");
                    return;
                }
                if(Time.frameCount<checkedFrame+3)return;
                foreach(var pair in samples) {
                    var a=pair.Value;
                    var end=SampleSkin(a.Skin);
                    float max=0;
                    for(int i=0;i<end.Length;i++)max=Mathf.Max(max,(a.Begin[i]-end[i]).sqrMagnitude);
                    Check(!float.IsNaN(max) && !float.IsInfinity(max) && max>1e-10f,
                        pair.Key+" sampled skin does not deform despite an initialized Animator");
                    Debug.Log(Log+pair.Key+" real posed mesh moved "+(1000f*Mathf.Sqrt(max)).ToString("F2")+
                        " mm (renderer space), current clip "+a.Enemy.animator.GetCurrentAnimatorClipInfo(0).FirstOrDefault().clip?.name+
                        ", state normalized time "+a.Time.ToString("F3")+" -> "+a.Enemy.animator.GetCurrentAnimatorStateInfo(0).normalizedTime.ToString("F3")+".");
                }
                EditorApplication.update-=Observe;
            }
            catch(Exception e) {EditorApplication.update-=Observe;Debug.LogException(e);}
        }
        EditorApplication.update+=Observe;
    }
}
