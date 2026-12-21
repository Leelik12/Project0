using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Lives only on the chosen floor, not in the campaign or in the main menu.
public sealed class ArcadeFloorDriver : MonoBehaviour
{
    private readonly List<EnemyHealth> living = new();
    private readonly List<GameObject> templates = new();
    private readonly List<EnemyStateManager> waking = new();
    private NavMeshPath path;
    private HelicopterController boss;
    private Transform player;
    private bool ready, intermission;
    private float nextSpawn, blockedSince = -1f, waitUntil;
    private int issued, target;
    private int lastSecond = -1, lastCount = -1, lastWave = -1;

    public void Prepare(Scene scene)
    {
        LevelManager manager = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (var m in root.GetComponentsInChildren<LevelManager>(true)) { manager = m; m.enabled = false; }
            foreach (var e in root.GetComponentsInChildren<SceneLoaderBase>(true)) e.enabled = false;
            foreach (var pick in root.GetComponentsInChildren<ItemPickupTrigger>(true)) pick.gameObject.SetActive(false);
            if (boss == null) boss = root.GetComponentInChildren<HelicopterController>(true);
            if (ArcadeModes.Kind == ArcadeKind.Waves)
                foreach (var trigger in root.GetComponentsInChildren<ActivateOnTrigger>(true)) trigger.enabled = false;
        }
        if (manager != null && manager.optionalItem != null) manager.optionalItem.SetActive(false);
        if (manager != null && manager.enemies != null)
            foreach (var obj in manager.enemies)
            {
                if (obj == null) { Fail(); return; }
                var hp = obj.GetComponentInChildren<EnemyHealth>(true);
                if (hp == null) { Fail(); return; }
                if (ArcadeModes.Kind == ArcadeKind.Waves)
                {
                    if (hp.TryGetComponent<EnemyStateManager>(out var ai) && ai.agent != null && !templates.Contains(obj))
                        templates.Add(obj);
                    obj.SetActive(false); // keep unstarted scene instances as immutable templates
                }
                else if (!living.Contains(hp)) living.Add(hp);
            }
        if (ArcadeModes.Kind == ArcadeKind.Waves ? templates.Count == 0 : living.Count == 0 && (boss == null || boss.health == null))
        { Fail(); return; }
        if (boss != null && boss.health != null && !living.Contains(boss.health)) living.Add(boss.health);
        GameEvents.EnemyKilled += OnKill;
        if (ArcadeModes.Kind == ArcadeKind.Waves) { intermission = true; waitUntil = 3f; }
        ready = true;
        RefreshLabel();
    }

    private void Fail()
    {
        ready = false;
        ArcadeModes.Abort("На этаже не настроены цели режима. Рекорд не изменён.");
    }

    private void OnDestroy() { GameEvents.EnemyKilled -= OnKill; }
    private void OnKill(EnemyHealth enemy) { if (enemy != null) living.Remove(enemy); }

    private void LateUpdate()
    {
        if (!ready || !ArcadeModes.Active || Time.timeScale <= 0f) return;
        for (int i = living.Count - 1; i >= 0; --i)
        {
            var hp = living[i];
            if (hp == null) { Fail(); return; } // don't award an accidentally despawned target
            if (hp.IsDead || (boss != null && hp == boss.health && boss.IsDefeated)) living.RemoveAt(i);
        }
        if (ArcadeModes.Kind == ArcadeKind.FloorTrial)
        {
            if (living.Count == 0) { ready = false; ArcadeModes.CompleteTrial(); return; }
        }
        else UpdateArena();
        RefreshLabel();
    }

    private void UpdateArena()
    {
        float now = GameState.RunTime;
        if (intermission)
        {
            if (now < waitUntil) return;
            intermission = false;
            ++ArcadeModes.Wave;
            target = ArcadeModes.WavePopulation(ArcadeModes.Wave);
            issued = 0;
            nextSpawn = now;
            blockedSince = -1f;
        }
        // Wait until Start has assigned the player's Transform and the agent has joined its NavMesh.
        for (int i = waking.Count - 1; i >= 0; --i)
        {
            var ai = waking[i];
            if (ai == null || !ai.isActiveAndEnabled) { waking.RemoveAt(i); continue; }
            if (ai.CurrentState == null || ai.player == null || !ai.agent.isOnNavMesh) continue;
            ai.OnDamageTaken();
            waking.RemoveAt(i);
        }
        if (issued < target && living.Count < ArcadeModes.WaveConcurrency(ArcadeModes.Wave) && now >= nextSpawn)
        {
            if (Spawn())
            {
                ++issued;
                blockedSince = -1f;
                nextSpawn = now + .85f;
            }
            else
            {
                nextSpawn = now + 1f;
                if (blockedSince < 0f) blockedSince = now;
                if (now - blockedSince > 25f) { ready = false; ArcadeModes.Abort("Не найдена доступная точка арены. Рекорд волн сохранён."); }
            }
        }
        if (issued == target && living.Count == 0)
        {
            ArcadeModes.WaveCleared();
            PlayerHealth.Current?.Heal(12f);
            waitUntil = now + 4f;
            intermission = true;
            lastCount = -1;
        }
    }

    private bool Spawn()
    {
        if (player == null && PlayerHealth.Current != null) player = PlayerHealth.Current.transform;
        if (player == null) return false;
        var source = templates[(issued + ArcadeModes.Wave - 1) % templates.Count];
        var agent = source.GetComponentInChildren<EnemyStateManager>(true).agent;
        var filter = new NavMeshQueryFilter {agentTypeID = agent.agentTypeID, areaMask = agent.areaMask};
        Vector3 eye = Camera.main != null ? Camera.main.transform.position : player.position;
        // Project the head to the walkable surface; respect room-scale movement inside the XR origin.
        if (!NavMesh.SamplePosition(eye - Vector3.up, out var from, 3f, filter)) return false;
        path ??= new NavMeshPath(); // Unity native allocation belongs on the game thread, not in the component constructor.
        for (int i = 0; i < 22 + templates.Count; ++i)
        {
            float angle = i * 2.4f + issued * 1.57f + ArcadeModes.Wave;
            Vector3 candidate = i < 22 ? from.position + new Vector3(Mathf.Sin(angle),0f,Mathf.Cos(angle)) * (10f + i % 4 * 3f)
                : templates[i - 22].transform.position;
            if (!NavMesh.SamplePosition(candidate, out var hit, 2.5f, filter)) continue;
            if ((from.position - hit.position).sqrMagnitude < 49f || Mathf.Abs(hit.position.y - from.position.y) > 3.2f) continue;
            bool overlaps = false;
            foreach (var hp in living) if (hp != null && (hp.transform.position - hit.position).sqrMagnitude < 4f) { overlaps = true; break; }
            if (overlaps || !NavMesh.CalculatePath(hit.position, from.position, filter, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            var facing = from.position - hit.position;
            facing.y = 0f;
            var clone = Instantiate(source, hit.position, Quaternion.LookRotation(facing), source.transform.parent);
            var health = clone.GetComponentInChildren<EnemyHealth>(true);
            var ai = health.GetComponent<EnemyStateManager>();
            health.maxHealth *= ArcadeModes.WaveHealth(ArcadeModes.Wave);
            ai.enabled = true;
            ai.agent.enabled = true;
            clone.SetActive(true);
            living.Add(health);
            waking.Add(ai);
            return true;
        }
        return false;
    }

    private void RefreshLabel()
    {
        int sec = Mathf.FloorToInt(GameState.RunTime);
        int n = living.Count + (ArcadeModes.Kind == ArcadeKind.Waves && !intermission ? target - issued : 0);
        if (sec == lastSecond && n == lastCount && ArcadeModes.Wave == lastWave) return;
        lastSecond = sec; lastCount = n; lastWave = ArcadeModes.Wave;
        ArcadeModes.HudLabel = ArcadeModes.Kind == ArcadeKind.FloorTrial
            ? $"Э{ArcadeModes.Floor}  {sec / 60:00}:{sec % 60:00}  Цели: {n}"
            : intermission ? $"Волна {ArcadeModes.Wave + 1} через {Mathf.Max(0, Mathf.CeilToInt(waitUntil - GameState.RunTime))}"
                           : $"Волна {ArcadeModes.Wave}  Цели: {n}";
    }
}
