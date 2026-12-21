using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Fourth-floor VR set piece. The guards interact only with an abstract ring-shaped game hazard.
[RequireComponent(typeof(EnemyHealth))]
public sealed class SecurityUnit : MonoBehaviour
{
    private readonly RaycastHit[] obstacles = new RaycastHit[16];
    private SecurityArt art;
    private K04ServiceEpisode episode;
    private bool phaseRequested;
    private Transform model;
    private EnemyHealth health;
    private Collider hitbox;
    private NavMeshAgent walk;
    private NavMeshQueryFilter filter;
    private LineRenderer outline, sweep, safeBoundary;
    private AudioSource sound;
    private Camera view;
    private Vector3 home, pulseCenter;
    private float radius, strikeAt, cooldown, sweepTill, sweepBegan, nextSight, nextDestination, floorY, orbit;
    private int phase=1, phaseTwoPulses;
    private float safeCore;
    private bool captain, engaged, charging, visible, dead;

    public void Build(bool guard, int agentTypeId, int areaMask)
    {
        captain=guard;
        home=transform.position;
        filter=new NavMeshQueryFilter {agentTypeID=agentTypeId,areaMask=areaMask};
        health=GetComponent<EnemyHealth>();
        health.maxHealth=guard?380f:45f;
        health.currentHealth=health.maxHealth;
        health.hitDamageModifier=p=>SecurityRules.DamageMultiplier(captain,phase,transform.InverseTransformPoint(p));
        model=new GameObject("Security chassis").transform;
        model.SetParent(transform,false);
        art=new SecurityArt(model,guard);
        if (guard)
        {
            var body=gameObject.AddComponent<CapsuleCollider>();
            body.height=2.24f; body.radius=.46f; body.center=new Vector3(0,1.10f,0); hitbox=body;
            walk=gameObject.AddComponent<NavMeshAgent>();
            walk.agentTypeID=agentTypeId; walk.areaMask=areaMask;
            walk.acceleration=13f; walk.angularSpeed=300f; walk.speed=2.5f;
            walk.radius=.46f; walk.height=2.2f; walk.stoppingDistance=1.98f;
            walk.updateRotation=false;
            walk.obstacleAvoidanceType=ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            if (NavMesh.SamplePosition(home,out var start,1.55f,filter)) transform.position=home=start.position;
            else walk.enabled=false; // fail open: never require an unreachable NavMesh to defeat the boss
        }
        else
        {
            var body=model.gameObject.AddComponent<BoxCollider>();
            body.size=new Vector3(1.43f,.48f,.80f);
            model.gameObject.layer=gameObject.layer;
            model.gameObject.tag=gameObject.tag;
            hitbox=body;
            model.localPosition=Vector3.up*1.52f;
        }

        // World-space rings do not turn or drift after warning begins.
        outline=SecurityArt.Ring("Edge — move outside",transform);
        sweep=SecurityArt.Ring("Charging sweep",transform);
        if(guard) safeBoundary=SecurityArt.Ring("Safe center — violet attack",transform);
        sound=gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        sound.spatialBlend=1f;
        sound.minDistance=2f;
        sound.maxDistance=23f;
        sound.rolloffMode=AudioRolloffMode.Logarithmic;
        sound.dopplerLevel=0f;
        SecuritySounds.Route(sound);
        orbit=(home.x+home.z)*.35f;
    }

    public void BindEpisode(K04ServiceEpisode service) { if(captain && service) { episode=service; episode.BindCaptain(this); } }

    private void OnEnable() { GameEvents.EnemyKilled+=OnKilled; }
    private void OnDisable() { GameEvents.EnemyKilled-=OnKilled; }
    private void OnKilled(EnemyHealth other)
    {
        if (other!=health || dead) return;
        if(captain && episode) episode.BeginInterphase();
        dead=true;
        hitbox.enabled=false;
        HideRings();
        if (walk!=null) walk.enabled=false;
        SecuritySounds.Play(sound,2,.28f);
        Destroy(gameObject,1.05f);
    }

    private void Update()
    {
        if (health==null || Time.timeScale<=0f) return;
        if (dead)
        {
            model.localRotation *= Quaternion.Euler(25f*Time.deltaTime,0,45f*Time.deltaTime);
            model.localScale=Vector3.MoveTowards(model.localScale,Vector3.zero,Time.deltaTime*1.4f);
            return;
        }
        PlayerHealth player=PlayerHealth.Current;
        if (player==null || player.IsPaused || player.GetCurrentHealth()<=0f) { HideRings(); return; }
        if (view==null) view=Camera.main;
        Vector3 eyes=view!=null ? view.transform.position : player.transform.position+Vector3.up*1.55f;
        Vector3 feet = eyes;
        feet.y=floorY;
        float now=Time.time;
        if (captain && phase==1 && SecurityRules.Phase(health.currentHealth,health.maxHealth)==2)
        {
            if(!phaseRequested)
            {
                phaseRequested=true;
                if(episode) episode.BeginInterphase();
            }
            if(!episode || episode.CanEnterPhaseTwo) EnterOverdrive(now);
        }
        Vector3 origin= captain?transform.position+Vector3.up*1.20f:model.position;
        float distance=(origin-eyes).sqrMagnitude;
        if (now>=nextSight)
        {
            nextSight=now+.16f;
            floorY=player.transform.position.y;
            if (NavMesh.SamplePosition(eyes-Vector3.up*1.5f,out var floor,1.55f,filter)) floorY=floor.position.y;
            feet.y=floorY;
            visible=distance<(captain?156f:85f) && !PlayerStealth.IsInvisible && ClearSegment(origin,eyes);
            if (!engaged && (visible || health.currentHealth<health.maxHealth)) { engaged=true; cooldown=now+.7f; }
        }
        if (!engaged) return;

        if (charging)
        {
            if (now<strikeAt)
            {
                if (captain) AimAt(feet);
                float progress=1f-Mathf.Clamp01((strikeAt-now)/Windup());
                DrawWarning(progress);
                art.Animate(captain,phase,health.currentHealth/health.maxHealth,progress,0f);
                return;
            }

            charging=false;
            sweepTill=now+.44f;
            sweepBegan=now;
            HideRings();
            cooldown=now+(captain && phase==2 ? 1.15f : captain ? 1.88f : 1.62f);
            // Knockdown is a game metric only. Walls and vertical separation block the pulse.
            if (SecurityRules.InPulse(feet,pulseCenter,radius,safeCore) && ClearSegment(pulseCenter+Vector3.up*.31f,eyes))
                player.TakeDamageFrom((captain?(phase==2?23f:16f):9f)*(GameState.Difficulty?1.18f:1f),pulseCenter);
            SecuritySounds.Play(sound,1,captain?.55f:.32f);
        }

        if (sweepTill>now) DrawRing(sweep,Mathf.Lerp(Mathf.Max(.18f,safeCore),radius,(now-sweepBegan)/.44f),Tint(),1f-(now-sweepBegan)/.44f,.14f);
        else sweep.enabled=false;
        if (captain) MoveGuard(feet,visible);
        else Hover();

        if (now>=cooldown && visible &&
            (eyes-origin).sqrMagnitude <= (captain && phase==2 ? 14.5f : 10.1f))
        {
            if (walk!=null && walk.isActiveAndEnabled && walk.isOnNavMesh) walk.isStopped=true;
            pulseCenter= captain ? transform.position : home+(model.localPosition.x*transform.right+model.localPosition.z*transform.forward);
            if (NavMesh.SamplePosition(pulseCenter,out var hit,1.6f,filter)) pulseCenter.y=hit.position.y;
            radius=captain?(phase==2?SecurityRules.OverdriveRadius:SecurityRules.GuardRadius):SecurityRules.DroneRadius;
            safeCore=captain && phase==2 && (phaseTwoPulses++ & 1)==0 ? SecurityRules.SafeCoreRadius : 0f;
            charging=true;
            strikeAt=now+Windup();
            DrawWarning(0f);
            SecuritySounds.Play(sound,0,captain?.39f:.28f);
        }
        art.Animate(captain,phase,health.currentHealth/health.maxHealth,0f,walk!=null?Mathf.Clamp01(walk.velocity.magnitude/2f):0f);
    }

    private void EnterOverdrive(float now)
    {
        phase=2; charging=false; engaged=true; sweepTill=0f;
        HideRings();
        cooldown=now+1.2f+(episode && episode.CompletedManually ? 3f : 0f);
        SecuritySounds.Play(sound,2,.44f);
    }
    private void MoveGuard(Vector3 feet, bool seen)
    {
        if (seen) AimAt(feet);
        if (walk==null || !walk.isActiveAndEnabled || !walk.isOnNavMesh) return;
        walk.speed=phase==2?3.2f:2.55f;
        walk.stoppingDistance=phase==2?2.45f:1.98f;
        walk.isStopped=!seen;
        if (seen && Time.time>=nextDestination)
        {
            nextDestination=Time.time+.17f;
            walk.SetDestination(feet);
        }
    }

    private void AimAt(Vector3 feet)
    {
        Vector3 flat=feet-transform.position; flat.y=0f;
        if(flat.sqrMagnitude>.05f) transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(flat),280f*Time.deltaTime);
    }

    private void Hover()
    {
        orbit+=Time.deltaTime*2.35f;
        Vector3 local=new(Mathf.Sin(orbit)*1.3f,1.52f+Mathf.Sin(orbit*1.67f)*.24f, Mathf.Cos(orbit)*1.3f);
        Vector3 desired=transform.TransformPoint(local);
        Vector3 diff=desired-model.position;
        // Interpolate the decorative orbit; never sweep the collider through a scene wall.
        if (ClearSegment(home+Vector3.up*1.45f,desired) && ClearSegment(model.position,desired))
            model.position=Vector3.MoveTowards(model.position,desired,3.8f*Time.deltaTime);
        if(diff.sqrMagnitude>.07f)
            model.localRotation=Quaternion.Slerp(model.localRotation,Quaternion.Euler(7f*Mathf.Cos(orbit),orbit*Mathf.Rad2Deg+90f,-10f*Mathf.Sin(orbit)),Time.deltaTime*6f);
    }

    private float Windup()=>captain?(phase==2?SecurityRules.OverdriveWindup:SecurityRules.GuardWindup):SecurityRules.DroneWindup;
    private Color Tint()=>captain?(phase==2?SecurityArt.Violet:SecurityArt.Amber):SecurityArt.Cyan;
    private void DrawWarning(float progress)
    {
        DrawRing(outline,radius,Tint(),.52f+progress*.48f,.065f);
        if (safeCore>.01f) DrawRing(safeBoundary,safeCore,SecurityArt.Cyan,.88f,.055f);
        DrawRing(sweep,Mathf.Lerp(Mathf.Max(radius*.12f,safeCore),radius,progress),Tint(),.65f,.077f);
    }

    private void HideRings()
    {
        outline.enabled=sweep.enabled=false;
        if (safeBoundary!=null) safeBoundary.enabled=false;
    }

    private void DrawRing(LineRenderer ring,float size,Color c,float alpha,float thickness)
    {
        ring.enabled=true;
        ring.transform.SetPositionAndRotation(pulseCenter+Vector3.up*.075f,Quaternion.identity);
        ring.transform.localScale=new(size,1f,size);
        c.a=Mathf.Clamp01(alpha);
        ring.startColor=ring.endColor=c;
        ring.widthMultiplier=thickness;
    }

    private bool ClearSegment(Vector3 start,Vector3 end)
    {
        Vector3 ray=end-start;
        float d=ray.magnitude;
        if (d<.01f) return true;
        int n=Physics.RaycastNonAlloc(start,ray/d,obstacles,d,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;++i)
        {
            Collider c=obstacles[i].collider;
            if (c==null || c.transform.IsChildOf(transform) || c.GetComponentInParent<EnemyHealth>()!=null ||
                c.GetComponentInParent<PlayerHealth>()!=null) continue;
            var grab=c.GetComponentInParent<XRGrabInteractable>();
            if(grab!=null && grab.isSelected) continue;
            return false;
        }
        return true;
    }
}
