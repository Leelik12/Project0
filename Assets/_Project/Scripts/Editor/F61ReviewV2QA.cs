// HighFloor review regression: actual production cameras, deterministic viewpoint pair and real scene combatants.
// No scenes, prefabs, materials or user saves are modified. Run in an isolated GPU batch editor.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class F61ReviewV2QA
{
    const string ScenePath="Assets/_Project/Scenes/HighFloor.unity", Output="Logs/LevelOverhaul/F61ReviewV2QA";
    const string Armed="TechnoDeath.F61ReviewV2.Armed", Code="TechnoDeath.F61ReviewV2.Exit";
    const int W=1440,H=900;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    struct Shot { public string id; public Vector3 eye,at; public float fov; public Shot(string i,Vector3 e,Vector3 a,float f=62){id=i;eye=e;at=a;fov=f;} }
    static readonly Shot[] S={
        new Shot("01-service-route",P(-137.25f,710.42f,25.9f),P(-139.0f,710.16f,22.08f)),
        new Shot("02-seam-west-tilt",P(-138.13f,710.42f,22.97f),P(-139.82f,710.77f,22.16f),56),
        new Shot("03-seam-entry-tilt",P(-118.07f,710.42f,39.19f),P(-117.20f,710.765f,40.93f),58),
        new Shot("04-material-stock",P(-138.53f,710.42f,22.76f),P(-139.82f,710.20f,22.16f),52),
        new Shot("05-material-side-light",P(-138.53f,710.42f,22.76f),P(-139.82f,710.20f,22.16f),52),
        new Shot("06-floor-down-walk",P(-121.20f,710.42f,38.52f),P(-124.40f,708.82f,39.05f),60),
        new Shot("07-floor-meeting",P(-116.55f,710.42f,25.70f),P(-114.82f,708.90f,26.30f),60),
        new Shot("08-portal-inside",P(-115.28f,710.47f,26.8f),P(-118.01f,709.96f,26.12f),64),
        new Shot("09-portal-terrace",P(-111.38f,711.50f,22.09f),P(-117.50f,709.94f,26.2f),62),
        new Shot("10-terrain-exempt-panorama",P(-116.79f,710.46f,25.89f),P(-110.56f,710.77f,24.26f),82),
        new Shot("11-exit-context",P(-113.38f,710.43f,17.97f),P(-114.05f,710.0f,15.26f),70)
    };
    public static void Before()=>Still(false);
    public static void After()=>Still(true);
    static void CheckBatch()
    {
        if(!Application.isBatchMode||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null||!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            throw new InvalidOperationException("Run in own batch Unity editor, production URP, real GPU; omit -nographics.");
    }
    static void Still(bool after)
    {
        CheckBatch(); if(EditorApplication.isPlaying)throw new InvalidOperationException("Expected edit mode.");
        var s=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single); if(s.isDirty)throw new InvalidOperationException("Refusing dirty scene");
        Scene scratch=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try {Render(s,scratch,after?"after":"before",false,after);}
        finally {EditorSceneManager.CloseScene(scratch,true);}
        if(s.isDirty)throw new InvalidOperationException("QA dirtied a scene; nothing saved");
    }
    static F61ReviewV2QA(){EditorApplication.playModeStateChanged+=State;}
    // No -quit: Play checks all the real scene instances and exits itself.
    public static void Play()
    {
        CheckBatch();if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Already playing.");
        Directory.CreateDirectory(Output);File.WriteAllText(Output+"/play-result.txt","PENDING");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        SessionState.SetBool(Armed,true);SessionState.SetInt(Code,2);EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;
    }
    static int startFrame,phase;
    static double started;
    static void State(PlayModeStateChange mode)
    {
        if(!SessionState.GetBool(Armed,false))return;
        if(mode==PlayModeStateChange.EnteredPlayMode){phase=0;started=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
        if(mode==PlayModeStateChange.EnteredEditMode){SessionState.EraseBool(Armed);var code=SessionState.GetInt(Code,2);SessionState.EraseInt(Code);EditorApplication.Exit(code);}
    }
    static void Tick()
    {
        try {
            if(EditorApplication.timeSinceStartup-started>150)throw new TimeoutException("Timed out entering HighFloor");
            if(phase==0)
            {
                var f=typeof(JsonPrefs).GetField("profile",BindingFlags.NonPublic|BindingFlags.Static);
                if(f==null)throw new InvalidOperationException("No isolated profile binding; aborting before scene load.");
                var isolated=new JsonGameProfile(Path.GetFullPath(Output+"/play-profile-"+DateTime.UtcNow.Ticks+".json"));f.SetValue(null,isolated);
                if(!ReferenceEquals(f.GetValue(null),isolated))throw new InvalidOperationException("Profile isolation failed");
                phase=1;GameState.BeginNewRun(); GameState.RunInProgress=true;
                SceneManager.LoadScene(CampaignRoute.HighFloor,LoadSceneMode.Single);startFrame=Time.frameCount;return;
            }
            if(Time.frameCount<startFrame+12||SceneManager.GetActiveScene().path!=ScenePath)return;
            var scene=SceneManager.GetActiveScene();var scratch=SceneManager.CreateScene("Volatile QA optics / F61");
            try{Render(scene,scratch,"runtime",true,true);}finally{SceneManager.SetActiveScene(scene);SceneManager.UnloadSceneAsync(scratch);}
            Finish(0,"PASS: actual HighFloor render/cast probes; inspect captured PNGs for aesthetics. No Quest/FPS test.");
        }catch(Exception e){Finish(1,"FAIL: "+e);}
    }
    static void Finish(int code,string result){EditorApplication.update-=Tick;File.WriteAllText(Output+"/play-result.txt",result);Debug.Log(result);SessionState.SetInt(Code,code);EditorApplication.isPlaying=false;}
    sealed class Capture: IDisposable
    {
        public Camera c;public Light lamp; public string dir;public List<string> log;RenderTexture rt;Texture2D tex;
        public Capture(Scene main,string dir,List<string> log)
        {
            this.dir=dir;this.log=log;
            var original=main.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(t=>t.CompareTag("MainCamera"));
            c=new GameObject("QA / stationary optical probe",typeof(Camera)).GetComponent<Camera>();c.enabled=false;
            var data=c.GetUniversalAdditionalCameraData();data.allowXRRendering=false;data.renderType=CameraRenderType.Base;
            if(original){c.cullingMask=original.cullingMask;c.allowHDR=original.allowHDR;c.clearFlags=original.clearFlags;c.backgroundColor=original.backgroundColor;
                if(original.TryGetComponent<UniversalAdditionalCameraData>(out var d)){data.volumeLayerMask=d.volumeLayerMask;data.renderPostProcessing=d.renderPostProcessing;}}
            data.volumeTrigger=c.transform;c.aspect=(float)W/H;c.nearClipPlane=.04f;c.farClipPlane=180f;c.useOcclusionCulling=false;
            lamp=new GameObject("QA / diagnostic raking source",typeof(Light)).GetComponent<Light>();lamp.type=LightType.Spot;lamp.spotAngle=65;lamp.innerSpotAngle=40;lamp.range=5;
            lamp.intensity=8;lamp.color=new Color(1,.88f,.76f);lamp.shadows=LightShadows.None;lamp.enabled=false;
            rt=new RenderTexture(W,H,24,RenderTextureFormat.ARGB32){antiAliasing=1};rt.Create();tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        }
        public Color32[] Read()
        {
            var was=RenderTexture.active;try{
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};if(!RenderPipeline.SupportsRenderRequest(c,request))throw new InvalidOperationException("No URP render request");
                RenderPipeline.SubmitRenderRequest(c,request);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,W,H),0,0,false);tex.Apply(false,false);return tex.GetPixels32();
            }finally{RenderTexture.active=was;}
        }
        public void Take(Shot shot,Vector3? actorHead=null)
        {
            var dirn=shot.at-shot.eye;c.transform.SetPositionAndRotation(shot.eye,Quaternion.LookRotation(dirn,Vector3.up));c.fieldOfView=shot.fov;
            var px=Read();File.WriteAllBytes(Path.Combine(dir,shot.id+".png"),tex.EncodeToPNG());
            var lv=new List<int>();for(int y=8;y<H;y+=16)for(int x=8;x<W;x+=16){var p=px[y*W+x];lv.Add((54*p.r+183*p.g+19*p.b)/256);}
            lv.Sort();int p5=lv[lv.Count/20],p95=lv[lv.Count*19/20];
            log.Add(FormattableString.Invariant($"FRAME\t{shot.id}\teye={shot.eye:F3}\ttarget={shot.at:F3}\tFOV={shot.fov}\tp05={p5}\tp95={p95}\tlight={(lamp.enabled?"diagnostic":"scene")}"));
            // Fixed matching zones: lower portal spill against the travel surface, not emissive reader pixels.
            // These are spot checks of delivered contrast, not a claim about artwork, BRDF or headset brightness.
            if(shot.id=="08-portal-inside"){
                Zone(px,shot.id,"portal-walk",new Rect(.23f,.25f,.31f,.29f),36);
                Zone(px,shot.id,"floor",new Rect(.28f,.045f,.28f,.10f),0);
            }else if(shot.id=="09-portal-terrace"){
                Zone(px,shot.id,"portal-fascia",new Rect(.22f,.52f,.375f,.14f),34);
                Zone(px,shot.id,"floor",new Rect(.306f,.136f,.139f,.104f),0);
            }else if(shot.id=="11-exit-context"){
                Zone(px,shot.id,"exit-front",new Rect(.31f,.30f,.38f,.34f),38);
                Zone(px,shot.id,"floor",new Rect(.33f,.095f,.32f,.11f),0);
            }
            if(actorHead.HasValue){
                var head=c.WorldToViewportPoint(actorHead.Value);
                if(head.z>0f) Zone(px,shot.id,"visible-face",new Rect(head.x-.022f,head.y-.023f,.044f,.058f),36);
            }
            if(p95<=p5+2)throw new InvalidDataException(shot.id+" empty/flat capture");
        }
        void Zone(Color32[] px,string frame,string label,Rect zone,int target)
        {
            var v=new List<int>();int shadow=0,clipped=0;
            for(int y=Mathf.Clamp((int)(H*zone.yMin),0,H-1);y<Mathf.Clamp((int)(H*zone.yMax),1,H);y+=3)
            for(int x=Mathf.Clamp((int)(W*zone.xMin),0,W-1);x<Mathf.Clamp((int)(W*zone.xMax),1,W);x+=3){
                var p=px[y*W+x];int l=(54*p.r+183*p.g+19*p.b)/256;v.Add(l);if(l<7)shadow++;if(l>=249)clipped++;
            }
            if(v.Count==0)return;
            v.Sort();int p10=v[v.Count/10],p50=v[v.Count/2],p90=v[v.Count*9/10],p98=v[v.Count*98/100];
            bool dark=target>0&&(p90<target||shadow>v.Count*.8f);
            log.Add(FormattableString.Invariant($"ZONE\t{frame}\t{label}\tP10/P50/P90/P98={p10}/{p50}/{p90}/{p98}\tdark<7={100f*shadow/v.Count:F1}%\tclip>=249={100f*clipped/v.Count:F2}%\t{(dark?"REVIEW_UNDERLIT":"inspect PNG")}"));
        }
        // Render both possible clears with a local far plane: a far-away building counts as a hole,
        // not an acceptable background. Only a narrow solid-wall ROI is tested; glass is intentionally excluded.
        public int Seam(Shot shot,bool xnormal,float baseY)
        {
            c.transform.SetPositionAndRotation(shot.eye,Quaternion.LookRotation(shot.at-shot.eye,Vector3.up));c.fieldOfView=shot.fov;
            var add=c.GetUniversalAdditionalCameraData();bool pp=add.renderPostProcessing;var flags=c.clearFlags;var bg=c.backgroundColor;float far=c.farClipPlane;
            try {
                c.farClipPlane=(shot.at-shot.eye).magnitude+.56f;c.clearFlags=CameraClearFlags.SolidColor;add.renderPostProcessing=false;
                c.backgroundColor=Color.magenta;var a=Read();c.backgroundColor=Color.green;var b=Read();
                Vector3 p=shot.at;p.y=baseY;Vector3 tang=xnormal?Vector3.forward:Vector3.right;
                var verts=new Vector2[4];int n=0;foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
                    var v=c.WorldToViewportPoint(p+tang*(.54f*i)+Vector3.up*(.085f*j));verts[n++]=new Vector2(v.x*W,v.y*H);}
                // (0,1,3,2) make the world-space band on an oblique wall; do not sample its bounding box.
                var poly=new[]{verts[0],verts[1],verts[3],verts[2]};int samples=0,bad=0,longest=0;
                int xmin=Mathf.Clamp((int)verts.Min(v=>v.x)-1,0,W-1),xmax=Mathf.Clamp((int)verts.Max(v=>v.x)+1,0,W-1);
                int ymin=Mathf.Clamp((int)verts.Min(v=>v.y)-1,0,H-1),ymax=Mathf.Clamp((int)verts.Max(v=>v.y)+1,0,H-1);
                var mask=new Color32[W*H];
                for(int y=ymin;y<=ymax;y++){int run=0;for(int x=xmin;x<=xmax;x++){
                    Vector2 q=new Vector2(x+.5f,y+.5f);bool pos=false,neg=false;
                    for(int i=0;i<4;i++){var e=poly[(i+1)%4]-poly[i];var r=q-poly[i];float cross=e.x*r.y-e.y*r.x;pos|=cross>.0001f;neg|=cross<-.0001f;}
                    if(pos&&neg){run=0;continue;}int ix=y*W+x;samples++;
                    bool gap=a[ix].r>b[ix].r+8&&b[ix].g>a[ix].g+8;
                    if(gap){bad++;run++;longest=Mathf.Max(longest,run);}else run=0;
                    mask[ix]=gap?new Color32(255,24,28,255):new Color32(22,65,56,255);
                }}
                tex.SetPixels32(mask);tex.Apply(false,false);File.WriteAllBytes(Path.Combine(dir,shot.id+"-gap-mask.png"),tex.EncodeToPNG());
                log.Add(FormattableString.Invariant($"SEAM\t{shot.id}\tclearPixels={bad}/{samples}\tmaxRun={longest}px\tfar={c.farClipPlane:F3}m\tROI=1.08x0.17m"));
                if(samples<80)throw new InvalidDataException("Misframed seam sample "+shot.id);
                return bad>Math.Max(4,samples*.0025f)&&longest>=4?1:0;
            }finally{c.farClipPlane=far;c.clearFlags=flags;c.backgroundColor=bg;add.renderPostProcessing=pp;}
        }
        public void Dispose(){if(rt){rt.Release();Object.DestroyImmediate(rt);}if(tex)Object.DestroyImmediate(tex);}
    }
    static void Render(Scene scene,Scene scratch,string label,bool cast,bool enforce){
        var dir=Path.GetFullPath(Output+"/"+label);Directory.CreateDirectory(dir);
        var lines=new List<string>{"F61 complaint probes / "+label+" / "+DateTime.UtcNow.ToString("o")};var fails=new List<string>();
        var before=SceneManager.GetActiveScene();SceneManager.SetActiveScene(scratch);
        try{using var f=new Capture(scene,dir,lines);SceneManager.SetActiveScene(scene);Physics.SyncTransforms();
            foreach(var s in S){
                f.lamp.enabled=s.id=="05-material-side-light";if(f.lamp.enabled){var pos=s.at+P(.29f,.30f,-1.30f);f.lamp.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(s.at-pos,Vector3.up));}
                f.Take(s);if(s.id.StartsWith("02")||s.id.StartsWith("03")){
                    if(f.Seam(s,s.id.StartsWith("02"),710.769f)>0)fails.Add("visible local shell break: "+s.id);
                }
            }
            foreach(var r in scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<MeshRenderer>(true))
                    .Where(x=>x.name=="Corporate continuous finish"||x.name=="Service continuous finish"))
            {
                var m=r.sharedMaterial;
                if(m) lines.Add(FormattableString.Invariant($"FLOOR_MATERIAL\t{r.name}\t{m.name}\tscale-smoothness={m.GetFloat("_Smoothness"):F3}\tnormal-strength={m.GetFloat("_BumpScale"):F3}\tpacked-map={m.GetTexture("_MetallicGlossMap")?.name}"));
            }
            if(cast)Cast(scene,f,lines,fails);
        }finally{if(before.IsValid()&&before.isLoaded)SceneManager.SetActiveScene(before);lines.Add("ISSUES "+string.Join("; ",fails));File.WriteAllLines(Path.Combine(dir,"audit.tsv"),lines);}
        if(enforce&&fails.Count>0)throw new InvalidDataException(string.Join("; ",fails));Debug.Log("F61 "+label+" QA outputs: "+dir);
    }
    static readonly string[] Legacy={"vanguard_Mesh","vanguard_visor","Ch44","ely_vanguardsoldier_kerwinatienza_Mesh"};
    static void Cast(Scene scene,Capture f,List<string> log,List<string> fails){
        var enemies=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<EnemyStateManager>(true)).ToArray();
        int active=enemies.Count(e=>e.isActiveAndEnabled);
        // ActivateOnTrigger disables three brains at Start(), not their serialized bodies.
        // Count and check all authored coats of paint, but use only actively running brains for live portraits.
        bool InternallyVisible(Transform t,Transform actor)
        {
            for(;t&&t!=actor;t=t.parent)if(!t.gameObject.activeSelf)return false;
            return t==actor;
        }
        var roles=new HashSet<string>();var photographed=new HashSet<string>();var photos=new List<(string role,Shot shot,float score,Vector3 head)>();
        var contextPhotos=new List<(string id,Shot shot,float score,Vector3 head)>();
        var portals=new[]{(id:"conference",position:P(-118.01f,709.98f,25.025f)),(id:"exit",position:P(-114.14f,709.98f,15.24f))};
        foreach(var e in enemies){
            var rr=e.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(r=>r.enabled&&!r.forceRenderingOff&&r.sharedMesh&&InternallyVisible(r.transform,e.transform)).ToArray();
            var human=rr.Where(r=>r.sharedMesh.name.StartsWith("Street human / ",StringComparison.OrdinalIgnoreCase)).ToArray();
            var legacy=rr.Where(r=>Legacy.Contains(r.sharedMesh.name)).ToArray();var rig=e.animator;
            string role=human.Length==1?human[0].sharedMesh.name.Split('/')[1].Trim():"MISSING";
            var health=e.GetComponent<EnemyHealth>();bool humanRig=rig&&rig.enabled&&rig.avatar&&rig.avatar.isValid&&rig.isHuman;
            bool live=e.isActiveAndEnabled;
            bool serialized=human.Length==1&&EditorUtility.IsPersistent(human[0].sharedMesh)&&human[0].rootBone&&human[0].bones.All(b=>b);
            log.Add(FormattableString.Invariant($"ACTOR\t{e.name}\tworld={e.transform.position:F2}\trole={role}\tAI={live}\tserialized={serialized}\thumanoid={humanRig}\tliving={health&&!health.IsDead}\tvisibleSkins={string.Join("|",rr.Select(x=>x.sharedMesh.name))}"));
            if(!serialized||legacy.Length!=0||!health||(live&&(!humanRig||health.IsDead))){fails.Add("incorrect actual actor: "+e.name);continue;}
            if(!live)continue;
            roles.Add(role);var head=rig.GetBoneTransform(HumanBodyBones.Head);var left=rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);var right=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if(!head||!left||!right){fails.Add("missing upper anatomy: "+e.name);continue;}
            Vector3 face=Vector3.ProjectOnPlane(Vector3.Cross(right.position-left.position,Vector3.up),Vector3.up).normalized;
            if(face.sqrMagnitude<.5f)face=Vector3.ProjectOnPlane(e.transform.forward,Vector3.up).normalized;
            var chest=rig.GetBoneTransform(HumanBodyBones.Chest);var focus=chest?chest.position:head.position-Vector3.up*.42f;
            foreach(float dist in new[]{2.6f,2.1f,1.65f})foreach(float angle in new[]{0f,25f,-25f,48f,-48f}){
                var eye=head.position+Quaternion.AngleAxis(angle,Vector3.up)*face*dist;eye.y=e.transform.position.y+1.62f;
                bool Clear(Vector3 target){
                    var d=target-eye;return !Physics.RaycastAll(eye,d.normalized,d.magnitude-.025f,~0,QueryTriggerInteraction.Ignore)
                          .Any(h=>!h.transform.IsChildOf(e.transform));
                }
                if(!Clear(head.position)||!Clear(focus)||Physics.CheckSphere(eye,.075f,~0,QueryTriggerInteraction.Ignore))continue;
                photos.Add((role,new Shot("live-"+role.ToLowerInvariant()+"-front",eye,focus,52),dist-Mathf.Abs(angle)*.024f,head.position));
                foreach(var portal in portals){
                    float separation=Vector3.Distance(portal.position,focus);
                    Vector3 aim=(focus-eye).normalized,context=(portal.position-eye).normalized;
                    float sharedFrame=Vector3.Dot(aim,context);
                    if(separation>5.6f||sharedFrame<.56f)continue;
                    var composition=Vector3.Lerp(head.position,focus,.64f);
                    composition+=Vector3.ProjectOnPlane(portal.position-composition,aim)*.15f;
                    var shot=new Shot("live-"+portal.id+"-route-with-actor-front",eye,composition,62);
                    contextPhotos.Add((portal.id,shot,sharedFrame*5f-separation*.14f-Mathf.Abs(angle)*.012f,head.position));
                } 
            }
        }
        foreach(var group in photos.GroupBy(p=>p.role)){var s=group.OrderByDescending(c=>c.score).First();f.Take(s.shot,s.head);photographed.Add(s.role);}
        foreach(var p in portals){
            var best=contextPhotos.Where(x=>x.id==p.id).OrderByDescending(x=>x.score).FirstOrDefault();
            if(best.id==null)log.Add("REVIEW\t"+p.id+"\tNo unobstructed actual front view sharing the portal frame with an active actor.");
            else f.Take(best.shot,best.head);
        }
        if(enemies.Length!=12)fails.Add("expected 12 serialized authored actors, found "+enemies.Length);
        if(active!=9)fails.Add("expected 9 running brains after the scene's real ActivateOnTrigger boot, found "+active);
        foreach(string role in new[]{"Runner","Hunter","Heavy"})if(!roles.Contains(role)||!photographed.Contains(role))fails.Add("missing live front portrait or role: "+role);
        log.Add($"CAST\tauthored={enemies.Length}\tactive={active}\twaitingForTrigger={enemies.Length-active}\troles={string.Join(",",roles)}\tfrontPhotos={string.Join(",",photographed)}");
    }
}

