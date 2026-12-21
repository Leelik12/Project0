// Real-play smoke for the shipping enemies, driven by one disposable Editor batch process.
// Run: Unity -projectPath <Project0> -batchmode -executeMethod StreetCombatPlayProbe.Begin -logFile <log>
// Do NOT pass -quit (the probe exits itself). A graphics device is required for PNG captures.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class StreetCombatPlayProbe
{
    const string Armed = "Zero.StreetCombatProbe.Armed";
    const string Outcome = "Zero.StreetCombatProbe.Outcome";
    const string Mixed = "Zero.StreetCombatProbe.Mixed";
    const string RequireHumanoid = "Zero.StreetCombatProbe.RequireHumanoid";
    const string Special = "Zero.StreetCombatProbe.Special";
    const string Out = "Logs/HumanCast/CombatProbe";
    static readonly Vector3 Stage = new(0f,20f,0f);
    static readonly (string prefab,string style)[] Inventory =
    {
        ("EnemyKamikaze","Runner"),("EnemyShield","Brute"),("EnemySniper","Hunter"),
        ("EnemyWithMeeleWeapon1","Runner"),("EnemyWithPistol1","Hunter"),("EnemyWithPistol2","Hunter"),
        ("EnemyWithRifle1","Brute"),("EnemyWithRifle2","Brute"),("EnemyWithRifle3","Brute")
    };
    static readonly (string prefab,string style)[] Core = {Inventory[3], Inventory[4], Inventory[6]};
    static readonly List<string> Lines = new();
    static readonly Stack<IEnumerator> Stack = new();
    static NavMeshDataInstance navigation;
    static GameObject floor, target, patrol, wall;
    static PlayerHealth targetHealth;
    static Transform targetHead;
    static Camera optics;
    static int errors, damageEvents, deathEvents, frame, screenshots, meleeHits, rangedHits, rangedCues;
    static readonly PropertyInfo ActionActive = typeof(EnemyGun).GetProperty("IsActionActive",BindingFlags.NonPublic|BindingFlags.Instance);
    static readonly FieldInfo LegacyTelegraph = typeof(EnemyGun).GetField("isTelegraphing",BindingFlags.NonPublic|BindingFlags.Instance);
    static string scope;
    static float started;
    static GameObject spawnRoot;
    static EnemyHealth trackedHealth;
    static StreetCombatPlayProbe() => EditorApplication.playModeStateChanged += State;

    public static void Begin() => Launch(false,false,false);
    public static void BeginWithCorridor() => Launch(true,false,false);
    public static void BeginHumanoidWithCorridor() => Launch(true,true,false);
    public static void BeginExtended() => Launch(true,false,true);
    public static void BeginExtendedHumanoid() => Launch(true,true,true);

    static void Launch(bool corridor,bool strictHumanoid,bool includeSpecial)
    {
        if (!Application.isBatchMode || EditorApplication.isPlaying)
            throw new InvalidOperationException("Run the combat smoke in a dedicated Unity batch editor.");
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            throw new InvalidOperationException("Combat smoke captures require a graphics device; omit -nographics.");
        Directory.CreateDirectory(Out);
        File.WriteAllText(Path.Combine(Out,"Result.txt"),"RUNNING\n");
        // The shipping combat gate must be tested at an actual combat build index, not bypassed.
        // Disable authored actors only in this batch instance. Do not save the opened campaign scene.
        var scene=EditorSceneManager.OpenScene(CampaignRoute.AtriumPath,OpenSceneMode.Single);
        if(!scene.IsValid() || !CampaignRoute.IsCombatScene(scene.buildIndex))
            throw new InvalidOperationException("The Atrium is not configured at a campaign combat build index.");
        foreach(var root in scene.GetRootGameObjects()) root.SetActive(false);
        SessionState.SetBool(Armed,true);
        SessionState.SetBool(Mixed,corridor);
        SessionState.SetBool(RequireHumanoid,strictHumanoid);
        SessionState.SetBool(Special,includeSpecial);
        SessionState.SetInt(Outcome,2);
        // Delay so -executeMethod returns before the editor attempts its Play Mode transition.
        EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
    }

    static void State(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Armed,false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            started = Time.realtimeSinceStartup;
            frame = -1;
            Application.logMessageReceived += CaptureErrors;
            EditorApplication.update += Pump;
            Stack.Push(Execute());
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseBool(Armed);
            SessionState.EraseBool(Mixed);
            SessionState.EraseBool(RequireHumanoid);
            SessionState.EraseBool(Special);
            int code = SessionState.GetInt(Outcome,2);
            SessionState.EraseInt(Outcome);
            EditorApplication.Exit(code);
        }
    }

    static void CaptureErrors(string message,string trace,LogType type)
    {
        if (type is not (LogType.Error or LogType.Assert or LogType.Exception)) return;
        errors++;
        Note($"LOG {type} [{scope}] {message} {trace.Split('\n')[0]}");
    }

    static void Pump()
    {
        if (frame == Time.frameCount) return;
        frame = Time.frameCount;
        try
        {
            if (Time.realtimeSinceStartup - started > 250f) throw new TimeoutException("Global gameplay smoke deadline exceeded.");
            while (Stack.Count != 0)
            {
                IEnumerator step = Stack.Peek();
                if (!step.MoveNext()) { (step as IDisposable)?.Dispose(); Stack.Pop(); continue; }
                if (step.Current is IEnumerator next) { Stack.Push(next); continue; }
                return;
            }
        }
        catch (Exception e)
        {
            errors++;
            Note("ABORT " + scope + ": " + e);
        }
        Finish();
    }

    static void Finish()
    {
        EditorApplication.update -= Pump;
        Application.logMessageReceived -= CaptureErrors;
        GameEvents.PlayerDamaged -= OnDamage;
        GameEvents.EnemyKilled -= OnDeath;
        if (navigation.valid) navigation.Remove();
        Stack.Clear();
        Note($"RESULT hardFailures={errors} captures={screenshots} playSeconds={Time.timeSinceLevelLoad:F1}. Raw live Play Mode; no headset or real player input.");
        File.WriteAllLines(Path.Combine(Out,"Result.txt"),Lines);
        SessionState.SetInt(Outcome,errors > 0 ? 1 : 0);
        EditorApplication.isPlaying = false;
    }

    static void OnDamage(float amount) { if (amount > 0) damageEvents++; }
    static void OnDeath(EnemyHealth enemy) { if (enemy && (enemy==trackedHealth || (spawnRoot && enemy.transform.IsChildOf(spawnRoot.transform)))) deathEvents++; }
    static void Note(string line) { Lines.Add(line); Debug.Log("STREET_PROBE " + line); }
    static void Expect(bool condition,string label)
    {
        if (condition) Note("PASS ["+scope+"] "+label);
        else { errors++; Note("FAIL ["+scope+"] "+label); }
    }
    static IEnumerator Wait(Func<bool> ready,float seconds)
    {
        float deadline = Time.time + seconds;
        while (!ready() && Time.time < deadline) yield return null;
    }
    static IEnumerator Frames(int count)
    {
        for (int i=0;i<count;i++) yield return null;
    }

    static IEnumerator Execute()
    {
        scope="Setup";
        Time.timeScale=1f;
        GameState.Kerenzikov=false;
        GameState.SpeedBuffAfterDamage=false;
        GameState.PlayerHealthLeft=-1f;
        var settings=NavMesh.GetSettingsByID(0);
        var source=new NavMeshBuildSource {shape=NavMeshBuildSourceShape.Box,size=new Vector3(80f,.2f,80f),
            transform=Matrix4x4.Translate(Stage+Vector3.down*.1f),area=0};
        var bounds=new Bounds(Stage, new Vector3(94f,12f,94f));
        var data=NavMeshBuilder.BuildNavMeshData(settings,new List<NavMeshBuildSource>{source},bounds,Vector3.zero,Quaternion.identity);
        if (!data) throw new InvalidOperationException("Could not build the disposable NavMesh.");
        navigation=NavMesh.AddNavMeshData(data);
        floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name="Probe floor";
        floor.transform.SetPositionAndRotation(Stage+Vector3.down*.11f,Quaternion.identity);
        floor.transform.localScale=new Vector3(80f,.2f,80f);
        floor.layer=3;
        var floorMat=new Material(Shader.Find("Universal Render Pipeline/Lit")); floorMat.color=new Color(.18f,.21f,.23f);
        floor.GetComponent<Renderer>().sharedMaterial=floorMat;
        wall=new GameObject("Opaque LOS screen");
        wall.layer=3;
        var box=wall.AddComponent<BoxCollider>(); box.size=new Vector3(5,3,.35f);
        patrol=new GameObject("Grounded patrol waypoint");
        patrol.transform.position=Stage+Vector3.forward*3.4f;
        CreateTarget();
        if(!Object.FindAnyObjectByType<AudioListener>()) targetHead.gameObject.AddComponent<AudioListener>();
        var active=SceneManager.GetActiveScene();
        if(!CampaignRoute.IsCombatScene(active.buildIndex))throw new InvalidOperationException($"Combat gate closed for {active.name} index {active.buildIndex}");
        Note($"SCENE {active.name} index={active.buildIndex}, buildCount={SceneManager.sceneCountInBuildSettings}, timeScale={Time.timeScale}; original roots disabled and never saved");
        GameEvents.PlayerDamaged += OnDamage;
        GameEvents.EnemyKilled += OnDeath;
        var cameraRoot=new GameObject("Actual play camera");
        optics=cameraRoot.AddComponent<Camera>(); optics.enabled=false; optics.nearClipPlane=.04f;
        optics.farClipPlane=65f; optics.clearFlags=CameraClearFlags.SolidColor;
        optics.backgroundColor=new Color(.09f,.116f,.145f); optics.useOcclusionCulling=false;
        optics.GetUniversalAdditionalCameraData().allowXRRendering=false;
        Key("Soft front",new Color(1f,.88f,.76f),1.25f,new Vector3(26f,207f,0f));
        Key("Blue edge",new Color(.57f,.74f,1f),.8f,new Vector3(26f,26f,0f));
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.34f,.37f,.42f);
        yield return Frames(2);
        targetHealth.currentHealth=targetHealth.maxHealth;
        Expect(navigation.valid && NavMesh.SamplePosition(Stage,out _,1f,NavMesh.AllAreas),"real temporary NavMesh and physics floor");
        for (int run=1;run<=3;run++)
        {
            foreach (var spec in Inventory)
            {
                scope=$"{run}/3 INVENTORY {spec.prefab}";
                yield return InventoryCase(spec.prefab,spec.style);
            }
            foreach (var spec in Core)
            {
                scope=$"{run}/3 COMBAT {spec.prefab}";
                yield return CombatCase(spec.prefab,spec.style,run==1);
            }
        }
        scope="OFFENSE AGGREGATE";
        Expect(meleeHits>0,"natural melee windup/strike physically damaged the dummy at least once");
        Expect(rangedHits>0 && rangedCues>0, $"natural ranged attack confirmed: {rangedHits} player hit events, {rangedCues} observed warning cues");
        if (SessionState.GetBool(Mixed,false)) yield return CorridorCase();
        if(SessionState.GetBool(Special,false)) yield return SpecialRoles();
        Note("ENEMY_REUSE unsupported: EnemyDeathState destroys NPCs; each repeated cycle uses a fresh official prefab. No pool is simulated.");
    }

    static void CreateTarget()
    {
        target=new GameObject("Synthetic player fixture");
        target.SetActive(false); target.tag="Player";
        // Damage goes through the actual health component; no XR hardware or hand actions required.
        targetHealth=target.AddComponent<PlayerHealth>(); targetHealth.maxHealth=10000f;
        targetHealth.controller=new GameObject("Unused move provider anchor");
        targetHealth.controller.transform.SetParent(target.transform);
        targetHealth.HealButton=new InputActionProperty(new InputAction("Probe heal"));
        targetHealth.SandevistanButton=new InputActionProperty(new InputAction("Probe slow"));
        targetHealth.MenuButton=new InputActionProperty(new InputAction("Probe menu"));
        var capsule=target.AddComponent<CapsuleCollider>(); capsule.radius=.43f; capsule.height=1.94f; capsule.center=Vector3.up*.99f;
        var rb=target.AddComponent<Rigidbody>();rb.isKinematic=true; rb.useGravity=false;
        targetHead=new GameObject("Visibility anchor").transform;
        targetHead.SetParent(target.transform,false); targetHead.localPosition=Vector3.up*1.67f;
        target.transform.position=Stage + Vector3.forward*9f;
        target.SetActive(true);
    }

    static void Key(string name,Color color,float energy,Vector3 rotation)
    {
        var o=new GameObject(name); o.transform.rotation=Quaternion.Euler(rotation);
        var light=o.AddComponent<Light>(); light.type=LightType.Directional;light.color=color;light.intensity=energy;
    }

    static (EnemyStateManager enemy,EnemyHealth health,Collider[] collision,RuntimeAnimatorController controller,Transform[] bones,int[] firePoints) Spawn(string prefab,Vector3? startPosition=null)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/"+prefab+".prefab");
        if (!source) throw new InvalidOperationException("Prefab missing: "+prefab);
        var root=new GameObject("Disposable fixture: "+prefab); root.SetActive(false);
        var go=Object.Instantiate(source,startPosition??Stage,Quaternion.identity,root.transform); spawnRoot=root;
        var enemy=go.GetComponentInChildren<EnemyStateManager>(true);
        var health=go.GetComponentInChildren<EnemyHealth>(true);
        if (!enemy || !enemy.agent || !enemy.animator || !health) throw new InvalidOperationException("Incomplete prefab: "+prefab);
        Collider[] collision=go.GetComponentsInChildren<Collider>(true);
        int[] muzzle=go.GetComponentsInChildren<EnemyGun>(true).Select(g=>g.firePoint?g.firePoint.GetInstanceID():0).OrderBy(n=>n).ToArray();
        RuntimeAnimatorController controller=enemy.animator.runtimeAnimatorController;
        var bones=enemy.animator.GetComponentsInChildren<Transform>(true).Where(b=>b.name.IndexOf("mixamorig",StringComparison.OrdinalIgnoreCase)>=0).ToArray();
        enemy.player=target.transform;enemy.playerHead=targetHead;
        enemy.patrolPoints=new[]{patrol.transform};enemy.timeIdle=10000f;
        enemy.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        root.SetActive(true);
        return (enemy,health,collision,controller,bones,muzzle);
    }

    static SkinnedMeshRenderer Skin(EnemyStateManager enemy,string style) =>
        enemy.GetComponentsInChildren<SkinnedMeshRenderer>(true)
        .Where(x=>x.enabled && x.gameObject.activeInHierarchy && x.bones.Length>=12 && x.sharedMesh &&
            x.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name=="Chrome Body ["+style+"]"))
        .OrderByDescending(x=>x.sharedMesh.vertexCount).FirstOrDefault();

    static IEnumerator InventoryCase(string prefab,string style)
    {
        ShowWall(Stage,Stage+Vector3.forward*9f);
        target.transform.position=Stage+Vector3.forward*9f; Physics.SyncTransforms();
        var sample=Spawn(prefab);
        yield return Frames(4);
        var enemy=sample.enemy;var skin=Skin(enemy,style);
        Expect(enemy.CurrentState==enemy.IdleState,"prefab Start registered and stayed Idle behind opaque collider");
        Expect(EnemyManager.AllEnemies.Contains(enemy) && enemy.agent.isActiveAndEnabled && enemy.agent.isOnNavMesh,"registered and snapped to the test NavMesh");
        Expect(skin && skin.sharedMaterials.Any(m=>m && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")),"new active weighted "+style+" body has real textures");
        var animation = enemy.animator.runtimeAnimatorController;
        Expect(animation && enemy.animator.parameters.Any(p=>p.name=="MoveBlend" && p.type==AnimatorControllerParameterType.Float),
            "shipping locomotion controller active (MoveBlend) and selected: "+(animation?animation.name:"none"));
        bool human=enemy.animator.avatar && enemy.animator.avatar.isValid && enemy.animator.isHuman;
        if(SessionState.GetBool(RequireHumanoid,false))
            Expect(human && enemy.animator.GetBoneTransform(HumanBodyBones.Hips) &&
                enemy.animator.GetBoneTransform(HumanBodyBones.LeftHand) && enemy.animator.GetBoneTransform(HumanBodyBones.RightHand),
                "active valid humanoid Avatar exposes hips and both original hands");
        else Note($"RIG [{scope}] runtime={(human?"Humanoid":"Generic")}; no implicit claim of upgraded animation");
        var survivingBones=new HashSet<Transform>(enemy.animator.GetComponentsInChildren<Transform>(true));
        Expect(sample.bones.Length>=12 && sample.bones.All(survivingBones.Contains),"mapped Mixamo transform objects preserved");
        Expect(spawnRoot.GetComponentsInChildren<Collider>(true).SequenceEqual(sample.collision),"spawn preserved all collider bindings");
        Expect(spawnRoot.GetComponentsInChildren<EnemyGun>(true).Select(g=>g.firePoint?g.firePoint.GetInstanceID():0).OrderBy(n=>n).SequenceEqual(sample.firePoints),
            "spawn preserved any original muzzle anchors");
        Expect(!enemy.CanSeePlayer(),"opaque cover blocks direct sight");
        Expect(!sample.health.IsDead && sample.health.GetCurrentHp()>0f,"new instance starts alive");
        Object.Destroy(spawnRoot);yield return Frames(2);
        Expect(!EnemyManager.AllEnemies.Contains(enemy),"destroy unregisters the instance");
    }

    static void ShowWall(Vector3 from,Vector3 to)
    {
        Vector3 flat=Vector3.ProjectOnPlane(to-from,Vector3.up);
        var mid=from+flat*.52f+Vector3.up*1.18f;
        wall.transform.SetPositionAndRotation(mid,Quaternion.LookRotation(flat.sqrMagnitude>.001f?flat:Vector3.forward));
        wall.SetActive(true);Physics.SyncTransforms();
    }
    static void HideWall() { wall.SetActive(false);Physics.SyncTransforms(); }
    static void PlaceTarget(Vector3 location) { target.transform.position=location;Physics.SyncTransforms(); }

    static IEnumerator CombatCase(string prefab,string style,bool capture)
    {
        PlaceTarget(Stage+Vector3.forward*9f);ShowWall(Stage,target.transform.position);
        var sample=Spawn(prefab);
        var e=sample.enemy;
        yield return Frames(8);
        var skin=Skin(e,style);
        Expect(e.CurrentState==e.IdleState && !e.CanSeePlayer(),"initial real Animator/gameplay Idle, behind a wall");
        int idleHash=e.animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        PoseStamp(skin,"Idle");
        if (capture && skin) Capture(e,skin,style,"Idle");
        e.timeIdle=.02f;
        Vector3 from=e.transform.position;
        yield return Wait(()=>e.CurrentState==e.PatrolState && (e.transform.position-from).sqrMagnitude>.12f,3.8f);
        Expect(e.CurrentState==e.PatrolState && Vector3.Distance(from,e.transform.position)>.30f && e.animator.GetBool("isPatrol"),
            "unscripted Patrol moved along navmesh while target remained obscured");
        yield return Frames(10);
        int patrolHash=e.animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        bool blendExists=e.animator.parameters.Any(p=>p.name=="MoveBlend" && p.type==AnimatorControllerParameterType.Float);
        Expect(blendExists && e.animator.GetFloat("MoveBlend")>.10f && !e.animator.applyRootMotion,
            "moving NavMesh feeds visible blend; animation does not move the root twice");
        if(e.CurrentState==e.PatrolState && blendExists && e.animator.GetFloat("MoveBlend")>.10f)
        {
            PoseStamp(skin,"Walk");
            if(capture && skin) Capture(e,skin,style,"Walk");
        }
        e.timeIdle=10000f;
        // Put the target in front at the actor's own authored attack range. We never manually switch AI state.
        float distance=Mathf.Clamp(e.attackDistance*.53f,.94f,3.45f);
        Vector3 forward=Vector3.ProjectOnPlane(e.transform.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.9f)forward=Vector3.forward;
        PlaceTarget(e.transform.position+forward*distance);
        int healthHitsBefore=damageEvents;
        HideWall();
        yield return Wait(()=>e.CurrentState==e.AttackState && e.animator.GetBool("isAttack"),4.0f);
        Expect(e.CurrentState==e.AttackState,$"visible target enters Attack through the shipping state machine: actual={e.CurrentState?.GetType().Name}; visible={e.CanSeePlayer()}; d={e.DistanceToPlayer():F2}; playerHp={targetHealth.currentHealth:F1}; paused={targetHealth.IsPaused}");
        float watchUntil=Time.time+.75f;
        float reportAt=Time.time;
        while(!e.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Attack") && Time.time<watchUntil)
        {
            if(Time.time>=reportAt) { MotionTrace(e,"transition");reportAt=Time.time+.19f; }
            yield return null;
        }
        MotionTrace(e,"post-wait");
        int attackHash=e.animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        Expect(e.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Attack") && attackHash!=idleHash,
            $"controller evaluated Attack (idle={idleHash}, patrol={patrolHash}, attack={attackHash})");
        if(e.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Attack"))
        {
            PoseStamp(skin,"Attack");
            if(capture && skin) Capture(e,skin,style,"Attack");
        }
        var gun=e.GetComponentInChildren<EnemyGun>();
        bool sawCue=false;
        yield return Wait(()=>{
            if(gun && HasCue(gun)) sawCue=true;
            return damageEvents>healthHitsBefore || sawCue;
        },3.7f);
        if(sawCue)
        {
            rangedCues++;
            var cuePoint = typeof(EnemyGun).GetField("fixedWarningPoint", BindingFlags.NonPublic | BindingFlags.Instance);
            float settledCueAngle = float.PositiveInfinity;
            bool aimCaptured = false;
            yield return Wait(()=>{
                if (gun && gun.firePoint && cuePoint?.GetValue(gun) is Vector3 point)
                {
                    float error = Vector3.Angle(gun.firePoint.forward, point - gun.firePoint.position);
                    settledCueAngle = Mathf.Min(settledCueAngle, error);
                    if (capture && skin && !aimCaptured && error < 7f)
                    {
                        aimCaptured = true;
                        Capture(e, skin, style, "Aim");
                    }
                }
                return damageEvents>healthHitsBefore;
            },.80f);
            Expect(settledCueAngle < 7f, $"visible prop aligns during its fixed warning (nearest {settledCueAngle:F1} degrees)");
        }
        int realHits=damageEvents-healthHitsBefore;
        if(gun)rangedHits+=realHits;else meleeHits+=realHits;
        if(gun && gun.firePoint)
        {
            var muzzle=gun.firePoint;
            bool hit=Physics.Raycast(muzzle.position,muzzle.forward,out var line,gun.range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Note($"OFFENSE [{scope}] hits={realHits}, liveCue={sawCue}, rayHit={(hit?line.collider.name:"none")}, aimErrorDeg={Vector3.Angle(muzzle.forward,targetHead.position-muzzle.position):F1}");
        }
        else Note($"OFFENSE [{scope}] actual player damage events={realHits}");
        // Move player behind a body-sized screen, without changing animator, game weapons or combat parameters.
        Vector3 beforeObscure=e.lastKnownPosition ?? targetHead.position;
        ShowWall(e.transform.position,target.transform.position);
        int hitsOnBlock=damageEvents;
        yield return Wait(()=>e.CurrentState!=e.AttackState,1.15f);
        Expect(e.CurrentState!=e.AttackState && !e.CanSeePlayer(),"lost sight exits attack");
        Expect(!e.lastKnownPosition.HasValue || Vector3.Distance(e.lastKnownPosition.Value,beforeObscure)<.02f,"occluded target does not update the sight memory");
        yield return Wait(()=>false,.40f);
        Expect(damageEvents==hitsOnBlock,"no damage crossed the collider");
        HideWall();
        forward=Vector3.ProjectOnPlane(e.transform.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.9f)forward=Vector3.forward;
        PlaceTarget(e.transform.position+forward*distance);
        yield return Wait(()=>e.CurrentState==e.AttackState,4f);
        Expect(e.CurrentState==e.AttackState,"reacquired target returns to Attack again");
        // Real damage path, death callback exactly once, agent no longer drives movement.
        deathEvents=0;
        sample.health.TakeDamage(sample.health.maxHealth*50f,sample.health.transform.position+Vector3.up,Vector3.back,false);
        sample.health.TakeDamage(sample.health.maxHealth*50f);
        Expect(sample.health.IsDead && e.CurrentState==e.DeathState && !e.agent.enabled && !e.enabled && deathEvents==1,
            "death removes AI/nav, fires exactly one kill, ignores repeated damage");
        int hitsBeforeDeath=damageEvents;
        yield return Wait(()=>false,.60f);
        Expect(hitsBeforeDeath==damageEvents,"pending attacks do not damage after death");
        bool deathState=e.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Death")
             || e.animator.GetNextAnimatorStateInfo(0).IsName("Base Layer.Death");
        Note($"DEATH ANIM [{scope}] Death state observed={deathState}, animatorActive={e.animator.isActiveAndEnabled}");
        Object.Destroy(spawnRoot);yield return Frames(2);
        Expect(!EnemyManager.AllEnemies.Contains(e),"death cleanup unregisters before next fresh instance");
        targetHealth.currentHealth=targetHealth.maxHealth;
    }

    // Optional real three-on-one lane. Keep base probe reproducible even while new mixed-combat features evolve.
    static IEnumerator CorridorCase()
    {
        scope="MIXED CORRIDOR";
        GameObject Side(float x)
        {
            var o=new GameObject("Carving corridor wall");
            o.layer=3; o.transform.position=Stage+new Vector3(x,1.35f,3.8f);
            var col=o.AddComponent<BoxCollider>();col.size=new Vector3(.35f,2.7f,17f);
            var nav=o.AddComponent<NavMeshObstacle>();nav.shape=NavMeshObstacleShape.Box;nav.size=col.size;
            nav.carving=true;nav.carveOnlyStationary=false;return o;
        }
        var left=Side(-1.64f);var right=Side(1.64f);
        PlaceTarget(Stage+Vector3.forward*3.1f);ShowWall(Stage,target.transform.position);
        var a=Spawn("EnemyWithMeeleWeapon1",Stage+new Vector3(0,0,.03f));var ar=spawnRoot;
        var b=Spawn("EnemyWithPistol1",Stage+new Vector3(-.72f,0,-1.26f));var br=spawnRoot;
        var c=Spawn("EnemyWithRifle1",Stage+new Vector3(.72f,0,-2.62f));var cr=spawnRoot;
        var enemies=new[]{a.enemy,b.enemy,c.enemy};
        yield return Frames(8);
        Expect(enemies.All(e=> e.agent.isOnNavMesh && e.CurrentState==e.IdleState) &&
            enemies.All(e=>!e.CanSeePlayer()),"three agents are on navmesh and blocked by the same screen");
        var path = new NavMeshPath();
        Expect(a.enemy.agent.CalculatePath(Stage+Vector3.forward*6f,path) && path.status==NavMeshPathStatus.PathComplete,
            "carved narrow aisle remains navigable end to end");
        HideWall();
        yield return Wait(()=>enemies.Any(e=> e.CurrentState==e.AttackState),4.0f);
        var lead=enemies.FirstOrDefault(e=> e.CurrentState==e.AttackState);
        Expect(lead!=null,"at least one of the three foes reached anticipation/attack");
        if (lead!=null)
        {
            trackedHealth=lead.GetComponent<EnemyHealth>();
            if (!trackedHealth) trackedHealth=lead.GetComponentInChildren<EnemyHealth>();
            if(trackedHealth)
            {
                deathEvents=0;
                trackedHealth.TakeDamage(trackedHealth.maxHealth*50f,lead.transform.position+Vector3.up,Vector3.forward,false);
                Expect(deathEvents==1 && lead.CurrentState==lead.DeathState && !lead.agent.enabled,"kill on first Attack frame cancels that actor");
            }
            else Expect(false,"attacking actor health absent");
            trackedHealth=null;
            yield return Wait(()=>enemies.Any(e=>e!=lead && e.CurrentState==e.AttackState),4f);
            Expect(enemies.Any(e=>e!=lead && e.CurrentState==e.AttackState && e.agent.isOnNavMesh),
                "surviving opponents still engage without being jammed by the dead actor");
        }
        Vector3 blockerFrom=Stage+Vector3.forward*(enemies.Where(e=>e && e!=lead).Select(e=>e.transform.position.z).DefaultIfEmpty(0f).Max());
        // A thin barrier still spans the entire corridor. Back the dummy away before measuring interrupted fire.
        PlaceTarget(Stage+Vector3.forward*5.7f);
        ShowWall(blockerFrom,target.transform.position);
        int hitCount=damageEvents;
        yield return Wait(()=>false,1.1f);
        Expect(hitCount==damageEvents,"no queued shot or melee strike damaged the dummy through the full-width wall");
        Object.Destroy(ar);Object.Destroy(br);Object.Destroy(cr);Object.Destroy(left);Object.Destroy(right);
        HideWall();yield return Frames(3);
        Expect(enemies.All(e=>!EnemyManager.AllEnemies.Contains(e)),"all three actors unregistered after mixed pull");
    }

    static void MotionTrace(EnemyStateManager enemy,string sample)
    {
        var rig=enemy.animator;
        var state=rig.GetCurrentAnimatorStateInfo(0);
        var next=rig.GetNextAnimatorStateInfo(0);
        var transition=rig.GetAnimatorTransitionInfo(0);
        string Clips(AnimatorClipInfo[] clips) => string.Join("/", clips.Select(c=>c.clip.name+":"+c.weight.ToString("F2")));
        Note($"MOTION [{scope}/{sample}] attack={rig.GetBool("isAttack")}, speed={rig.speed:F2}, current={state.fullPathHash}@{state.normalizedTime:F3} [{Clips(rig.GetCurrentAnimatorClipInfo(0))}], next={next.fullPathHash}@{next.normalizedTime:F3} [{Clips(rig.GetNextAnimatorClipInfo(0))}], inTransition={rig.IsInTransition(0)} transitionAt={transition.normalizedTime:F3} transitionDuration={transition.duration:F3} ");
    }
    static bool HasCue(EnemyGun gun) =>
        gun && (ActionActive?.GetValue(gun) as bool? ?? LegacyTelegraph?.GetValue(gun) as bool? ?? false);

    static IEnumerator SpecialRoles()
    {
        scope="SPECIAL KAMIKAZE";
        PlaceTarget(Stage+Vector3.forward*1.22f);ShowWall(Stage,target.transform.position);
        var chargeSample=Spawn("EnemyKamikaze");
        var charge=chargeSample.enemy.GetComponentInChildren<KamikazeEnemy>();
        yield return Wait(()=>false,.30f);
        Expect(charge && !charge.IsFuseLit && !charge.HasExploded && !chargeSample.enemy.CanSeePlayer(),
            "charger does not commit through opaque near cover");
        HideWall();
        yield return Wait(()=>charge && charge.IsFuseLit,3.8f);
        Expect(charge && charge.IsFuseLit,"clear close target starts committed fuse");
        if(charge && charge.IsFuseLit)
        {
            int before=damageEvents;
            PlaceTarget(Stage+Vector3.forward*9f);
            yield return Wait(()=>charge && charge.HasExploded,2.4f);
            Expect(charge.HasExploded && chargeSample.health.IsDead,"committed fuse completes once (enemy death)");
            Expect(damageEvents==before,"player who cleared blast radius took no damage");
        }
        Object.Destroy(spawnRoot);yield return Frames(3);

        scope="SPECIAL SHIELD";
        PlaceTarget(Stage+Vector3.forward*1.15f);ShowWall(Stage,target.transform.position);
        var riotSample=Spawn("EnemyShield");
        var guard=riotSample.enemy.GetComponentInChildren<ShieldEnemy>();
        var shield=riotSample.enemy.GetComponentInChildren<ShieldPlate>();
        var colliders=shield ? shield.GetComponents<Collider>() : Array.Empty<Collider>();
        yield return Frames(9);
        Expect(guard && !guard.IsBroken && colliders.Any(c=>c.enabled),"shipping shield starts blocking");
        HideWall();
        yield return Wait(()=>guard && guard.AttackWindow && riotSample.enemy.CurrentState==riotSample.enemy.AttackState,4f);
        yield return Frames(2);
        Expect(guard && guard.AttackWindow && colliders.Length>0 && colliders.All(c=>!c.enabled),
            "during natural shield attack there is a readable real collider opening");
        PlaceTarget(Stage+Vector3.forward*8.5f);
        ShowWall(riotSample.enemy.transform.position,target.transform.position);
        yield return Wait(()=>guard && !guard.AttackWindow && colliders.Any(c=>c.enabled),2.6f);
        Expect(guard && !guard.AttackWindow && colliders.Any(c=>c.enabled),"guard recovers its actual collider after punish window");
        Object.Destroy(spawnRoot);yield return Frames(3);

        scope="SPECIAL SNIPER";
        PlaceTarget(Stage+Vector3.forward*8f);ShowWall(Stage,target.transform.position);
        var sniperSample=Spawn("EnemySniper");
        var gun=sniperSample.enemy.GetComponentInChildren<EnemyGun>();
        yield return Frames(9);
        Expect(gun && !HasCue(gun),"sniper does not pre-commit through opaque cover");
        HideWall();
        yield return Wait(()=>HasCue(gun),6.2f);
        bool warning=HasCue(gun);
        Expect(warning,"real animation event leads to live sniper warning");
        if(warning)
        {
            ShowWall(sniperSample.enemy.transform.position,target.transform.position);
            int before=damageEvents;
            yield return Wait(()=>!HasCue(gun),1.85f);
            Expect(!HasCue(gun) && damageEvents==before,"blocking clear shot during first warning frame cancels fire with no damage");
        }
        Object.Destroy(spawnRoot);HideWall();yield return Frames(3);
    }

    static void PoseStamp(SkinnedMeshRenderer skin,string state)
    {
        if(!skin){Expect(false,state+" visual not instantiated");return;}
        var mesh=new Mesh();skin.BakeMesh(mesh);
        var b=mesh.bounds;
        bool sane=mesh.vertexCount>1000&&b.size.sqrMagnitude>.1f&&b.size.sqrMagnitude<36f &&
            !float.IsNaN(b.center.y)&&!float.IsInfinity(b.center.y);
        Expect(sane,$"{state} real baked mesh ({mesh.vertexCount} vertices, local bounds {b.size:F2})");
        Object.Destroy(mesh);
    }

    static void Capture(EnemyStateManager e,SkinnedMeshRenderer skin,string style,string state)
    {
        Vector3 f=Vector3.ProjectOnPlane(e.transform.forward,Vector3.up).normalized;
        if(f.sqrMagnitude<.9f)f=Vector3.forward;
        Bounds bounds=skin.bounds;
        Vector3 focus=e.transform.position+Vector3.up*(Mathf.Clamp(bounds.size.y,1.2f,2.25f)*.51f);
        Vector3 direction=Quaternion.Euler(0,29,0)*f;
        optics.orthographic=true;optics.orthographicSize=1.21f;
        optics.transform.SetPositionAndRotation(focus+direction*4f+Vector3.up*.43f,
            Quaternion.LookRotation(-direction*4f-Vector3.up*.43f));
        var tex=new RenderTexture(720,1000,24,RenderTextureFormat.ARGB32);
        var prev=RenderTexture.active;
        var data=new Texture2D(tex.width,tex.height,TextureFormat.RGB24,false);
        try
        {
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=tex};
            if(RenderPipeline.SupportsRenderRequest(optics,request))RenderPipeline.SubmitRenderRequest(optics,request);
            else {optics.targetTexture=tex;optics.Render();}
            RenderTexture.active=tex;
            data.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
            data.Apply(false,false);
            var pixel=data.GetPixels32();
            var center=pixel[pixel.Length/2+tex.width/2];
            if(pixel.Count(x=>Math.Abs(x.r-center.r)+Math.Abs(x.g-center.g)+Math.Abs(x.b-center.b)>24)<5000)
                throw new InvalidOperationException("render lacks enough differentiated pixels");
            File.WriteAllBytes(Path.Combine(Out,style+"_"+state+".png"),data.EncodeToPNG());screenshots++;
        }
        catch(Exception ex){Expect(false,"could not capture "+state+": "+ex.Message);}
        finally
        {
            optics.targetTexture=null;RenderTexture.active=prev;tex.Release();Object.Destroy(tex);Object.Destroy(data);
        }
    }
}
#endif

