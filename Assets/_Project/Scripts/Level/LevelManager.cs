using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// Цели этажа: уничтожить всех врагов (обязательно) и найти предмет (опционально).
/// При старте делает случайного врага элитным, за зачистку и предмет начисляет эдди.
/// </summary>
[DefaultExecutionOrder(-20)]
public class LevelManager : MonoBehaviour
{
    private const int MinEnemiesForElite = 3;

    /// <summary>Сколько врагов на этаже ещё живы (для HUD). 0 — этаж зачищен или менеджера нет.</summary>
    public static int EnemiesRemaining { get; private set; }

    [Header("Настройки уровня")]
    public GameObject[] enemies;      // все враги на уровне
    public GameObject optionalItem;   // опциональный предмет (может быть null)

    [Header("UI элементы")]
    public Text progressText;
    [SerializeField] private BasementRouteChoice basementRoute;
    private GameObject[] routeAuthoredRoster;
    private bool WaitingForRoute => basementRoute != null && basementRoute.Selected == BasementRouteChoice.Path.Unchosen;

    private bool itemPickedUp;
    private bool levelCompleted;
    private EnemyHealth[] healths; // враг считается побеждённым сразу при смерти, не дожидаясь удаления трупа
    private int shownRemaining = -1;
    private FloorChallenge challenge;
    private TowerEpisode episode;
    private bool WaitingForEpisode => !ArcadeModes.Active && episode && episode.IsConfigured && !episode.IsComplete;
    private float? episodeCombatClearedAt;
    private float nextStatusRefresh;
    private static LevelManager active;
    public static void ReportNonMelee() => active?.challenge?.OnNonMelee();
    public static bool WristJammed => active != null && !active.levelCompleted &&
        active.rules.Kind == FloorRules.Hazard.RadioSilence && GameState.RunTime >= active.enteredAt + 9f;
    private FloorRules rules;
    private FloorExitGuide guide;
    private GameObject reserve;
    private GameObject[] wave;
    private readonly List<GameObject> deployedReserve = new();
    private NavMeshPath reservePath;
    private NavMeshTriangulation reserveMesh;
    private int reserveAttempts, reserveCursor;
    private float nextReserveAttempt;
    private bool reserveStarted;
    private UnityEngine.Rendering.VolumeProfile blackout;
    private bool hadEnemies, floorDamaged;
    private float enteredAt, noticeUntil;
    private string notice;

    public void Notify(string message, float seconds = 4f)
    {
        notice = message;
        noticeUntil = GameState.RunTime + seconds;
    }

    /// The wrist is present on every campaign floor, unlike the optional legacy progress Text.
    public static string WristObjective(Transform eyes)
    {
        if (active == null) return string.Empty;
        var a = active;
        if (GameState.RunTime < a.noticeUntil) return a.notice;
        if (a.WaitingForRoute) return "Выберите маршрут";
        if (a.levelCompleted) return a.guide != null ? a.guide.Describe(eyes) : "Этаж зачищен";
        int slot = Mathf.FloorToInt(Mathf.Max(0, GameState.RunTime - a.enteredAt) / 4f) % 4;
        if (a.WaitingForEpisode && (EnemiesRemaining == 0 || slot == 1)) return a.episode.Describe(eyes);
        if (slot == 0) return a.ModifierLabel();
        if (slot == 2 && a.challenge != null) return a.challenge.Describe(GameState.RunTime).Replace("Испытание: зачистка ", "").Replace("Испытание не выполнено","Испытание сорвано");
        return "Врагов: " + EnemiesRemaining;
    }

    private void BindHealths()
    {
        healths = new EnemyHealth[enemies.Length];
        for (int i = 0; i < enemies.Length; ++i)
            if (enemies[i] != null) healths[i] = enemies[i].GetComponentInChildren<EnemyHealth>(true);
    }

    private void TuneEnemies()
    {
        var seen = new HashSet<EnemyHealth>();
        foreach (var h in healths)
            if (h != null && seen.Add(h)) TuneEnemy(h);
    }

    private void TuneEnemy(EnemyHealth h)
    {
        if (h == null || !h.TryGetComponent<EnemyStateManager>(out var state)) return;
        h.maxHealth *= rules.Health;
        h.currentHealth = h.maxHealth;
        if (rules.Kind == FloorRules.Hazard.Overdrive)
        {
            state.walkSpeed *= 1.23f;
            state.runSpeed *= 1.23f;
        }
        foreach (var gun in h.GetComponentsInChildren<EnemyGun>(true)) gun.FloorSpreadMultiplier = rules.Spread;
    }

    private void PrepareReserve()
    {
        // Clone before any ordinary EnemyHealth.Start/Elite.Make adds runtime effects. Keep this
        // group inactive (no navigation, AI, physics or draw calls) until wave one has ended.
        reserve = new GameObject("Inactive second shift");
        reserve.transform.SetParent(transform, true);
        reserve.SetActive(false);
        var copies = new List<GameObject>();
        var seen = new HashSet<EnemyHealth>();
        for (int i = 0; i < healths.Length; ++i)
        {
            var h = healths[i];
            if (h == null || !seen.Add(h) || !h.TryGetComponent<EnemyStateManager>(out _)) continue;
            var clone = Instantiate(enemies[i], reserve.transform, true);
            clone.SetActive(false);
            copies.Add(clone);
        }
        wave = copies.ToArray();
    }

    private bool EligibleSpawn(Vector3 p, Vector3 player, Vector3 authentic, NavMeshQueryFilter filter)
    {
        if ((basementRoute != null && !basementRoute.AllowsReserveAt(p)) ||
            Vector3.ProjectOnPlane(p - player, Vector3.up).sqrMagnitude < 12.25f ||
            Mathf.Abs(p.y - authentic.y) > 2.2f ||
            Physics.CheckCapsule(p + Vector3.up * .39f, p + Vector3.up * 1.5f, .32f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        foreach (var existing in deployedReserve)
            if (existing != null && (existing.transform.position - p).sqrMagnitude < 1.4f) return false;
        return NavMesh.CalculatePath(authentic, p, filter, reservePath) &&
            reservePath.status == NavMeshPathStatus.PathComplete;
    }

    private bool TryDeployReserve(GameObject member, Vector3 player)
    {
        var h = member.GetComponentInChildren<EnemyHealth>(true);
        if (h == null || !h.TryGetComponent<EnemyStateManager>(out var state) || state.agent == null) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = state.agent.agentTypeID, areaMask = state.agent.areaMask };
        if (!NavMesh.SamplePosition(h.transform.position, out var from, 2.5f, filter)) return false;

        // Test the authored slot first, followed by two rings. If it is still obstructed
        // (e.g. ragdolls or the player), defer that unit while others can deploy independently.
        if (EligibleSpawn(from.position, player, from.position, filter)) return Place(from.position);
        for (int i = 0; i < 16; ++i)
        {
            float angle = (i % 8) * (Mathf.PI / 4f) + reserveAttempts * .3f;
            Vector3 p = from.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (i < 8 ? 4.5f : 7f);
            if (NavMesh.SamplePosition(p, out var to, 1.2f, filter) &&
                EligibleSpawn(to.position, player, from.position, filter)) return Place(to.position);
        }
        if (reserveAttempts < 3) return false;

        // Long obstruction: search a bounded slice of the real baked polygons each retry so it
        // eventually finds an alternate room without spawning inside surfaces or skipping the enemy.
        var verts = reserveMesh.vertices;
        var ids = reserveMesh.indices;
        if (ids == null || ids.Length < 3) return false;
        int n = ids.Length / 3;
        for (int i = 0; i < Mathf.Min(32, n); ++i)
        {
            int k = (reserveCursor++ % n) * 3;
            Vector3 p = (verts[ids[k]] + verts[ids[k+1]] + verts[ids[k+2]]) / 3;
            if ((p - from.position).sqrMagnitude > 400f) continue;
            if (NavMesh.SamplePosition(p, out var to, .6f, filter) &&
                EligibleSpawn(to.position, player, from.position, filter)) return Place(to.position);
        }
        return false;

        bool Place(Vector3 position)
        {
            member.transform.position += position - h.transform.position;
            TuneEnemy(h);
            deployedReserve.Add(member);
            member.SetActive(true);
            return true;
        }
    }

    private int UpdateReserve(int live)
    {
        if (wave == null || wave.Length == 0) return live;
        if (!reserveStarted)
        {
            if (live > 0) return live + wave.Length;
            reserveStarted = true;
            reservePath = new NavMeshPath();
            reserveMesh = NavMesh.CalculateTriangulation();
            reserve.SetActive(true);
            Notify("Прибыло подкрепление");
        }
        if (Time.time >= nextReserveAttempt)
        {
            nextReserveAttempt = Time.time + .6f;
            reserveAttempts++;
            var player = PlayerHealth.Current;
            if (player != null)
            {
                for (int i = 0; i < wave.Length; ++i)
                    if (wave[i] != null && TryDeployReserve(wave[i], player.transform.position)) wave[i] = null;
                enemies = deployedReserve.ToArray();
                BindHealths();
                live = CountAlive();
            }
        }
        int pending = 0;
        foreach (var member in wave) if (member != null) ++pending;
        if (pending == 0) wave = null;
        return live + pending;
    }

    private void Blackout()
    {
        // Halve exposure instead of switching lights off: baked illumination dims as well
        // and VR users keep door edges, warning lasers and readable silhouettes.
        var go = new GameObject("Emergency lighting");
        go.transform.SetParent(transform, false);
        var volume = go.AddComponent<UnityEngine.Rendering.Volume>();
        volume.isGlobal = true; volume.priority = 500f;
        blackout = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
        var color = blackout.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(false);
        color.postExposure.Override(-0.9f);
        volume.sharedProfile = blackout;
    }

    private string ModifierLabel() => rules.Name + " | +" + rules.ClearBonus * (GameState.HardcoreRun ? 2 : 1);

    private System.Collections.IEnumerator PlaceCache(Vector3 entrance)
    {
        // Let XR origin and baked NavMeshSurface finish entering play before querying either.
        yield return null;
        if (!FloorSupplyCache.Place(this, healths, GameState.RunSeed, GameState.CurrentFloor, entrance))
            Debug.LogWarning("[Floor] No reachable clear spot for the service cache on " + gameObject.scene.name, this);
    }


    private void Start()
    {
        active = this;
        enteredAt = GameState.RunTime;
        if (!ArcadeModes.Active)
            foreach (var candidate in FindObjectsByType<TowerEpisode>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene && candidate.IsConfigured) { episode = candidate; break; }
        rules = new FloorRules(GameState.RunSeed, GameState.CurrentFloor, GameState.Difficulty);
        enemies ??= System.Array.Empty<GameObject>();
        if (basementRoute != null)
        {
            routeAuthoredRoster = enemies;
            enemies = basementRoute.Roster(routeAuthoredRoster);
        }
        BindHealths();
        EnemiesRemaining = CountAlive();
        hadEnemies = EnemiesRemaining > 0;
        if (!WaitingForRoute) ConfigureCombatRoster();
        if (hadEnemies && rules.Kind == FloorRules.Hazard.Blackout) Blackout();
        foreach (var exit in FindObjectsByType<ElevatorController>(FindObjectsSortMode.None))
            if (exit.gameObject.scene == gameObject.scene) { guide = new FloorExitGuide(exit); break; }
        if (hadEnemies && basementRoute == null && PlayerHealth.Current != null)
            StartCoroutine(PlaceCache(PlayerHealth.Current.transform.position));
        Notify(ModifierLabel(), 3f);
        GameState.FloorChallengeReward = false;
        challenge = new FloorChallenge(GameState.CurrentFloor, GameState.RunTime,
            GameState.CurrentGun == 7 || GameState.CurrentGun == 8);
        GameEvents.PlayerDamaged += OnPlayerDamaged;
        UpdateProgressUI();
        GameState.MarkFloorStart();
    }

    private void ConfigureCombatRoster()
    {
        if (hadEnemies && rules.Kind == FloorRules.Hazard.SecondWave) PrepareReserve();
        TuneEnemies();
        MakeElites();
    }

    public void OnBasementRouteChosen(BasementRouteChoice.Path route)
    {
        if (active != this || basementRoute == null || routeAuthoredRoster == null || levelCompleted) return;
        enemies = basementRoute.Roster(routeAuthoredRoster);
        BindHealths();
        EnemiesRemaining = CountAlive();
        hadEnemies |= EnemiesRemaining > 0;
        ConfigureCombatRoster();
        Notify(route == BasementRouteChoice.Path.Service ? "Техпроход | ищите тайник" : "Серверная | короткий путь");
    }

    // Элита: один случайный враг этажа, на сложном — два. На маленьких этажах элиты нет.
    private void MakeElites()
    {
        var candidates = new List<EnemyHealth>();
        foreach (EnemyHealth health in healths)
        {
            if (health != null && !health.IsDead && health.TryGetComponent(out EnemyStateManager _)) candidates.Add(health);
        }
        if (candidates.Count < MinEnemiesForElite) return;

        int count = GameState.Difficulty ? 2 : 1;
        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            int index = Random.Range(0, candidates.Count);
            EliteEnemy.Make(candidates[index]);
            candidates.RemoveAt(index);
        }
    }

    private void OnPlayerDamaged(float amount)
    {
        if (amount > 0 && !levelCompleted) floorDamaged = true;
        challenge?.OnDamage(amount);
    }

    private void OnDestroy()
    {
        GameEvents.PlayerDamaged -= OnPlayerDamaged;
        if (blackout != null)
        {
            foreach (var effect in blackout.components) if (effect != null) Destroy(effect);
            Destroy(blackout);
        }
        if (active != this) return;
        active = null;
        EnemiesRemaining = 0;
        GameState.ClearFloorStart();
    }

    private void Update()
    {
        if (levelCompleted || WaitingForRoute) return;

        EnemiesRemaining = UpdateReserve(CountAlive());
        if (EnemiesRemaining != shownRemaining || GameState.RunTime >= nextStatusRefresh)
        {
            nextStatusRefresh = GameState.RunTime + 1f;
            UpdateProgressUI();
        }

        if (EnemiesRemaining == 0) episodeCombatClearedAt ??= GameState.RunTime;
        else episodeCombatClearedAt = null;

        if (EnemiesRemaining == 0 && !WaitingForEpisode)
        {
            levelCompleted = true;
            GameState.LevelCleared = true;
            if (hadEnemies && !floorDamaged) GameState.FlawlessFloor = true;
            GameState.FloorChallengeReward = hadEnemies && challenge != null && challenge.IsSuccessful(episodeCombatClearedAt ?? GameState.RunTime);
            if (hadEnemies)
            {
                GameState.AddRunScore(GameState.FloorChallengeReward ? 500 : 250);
                int before = GameState.Eddies;
                GameState.AddEddies(UpgradeCatalog.Instance.floorClearReward + rules.ClearBonus);
                Notify("Зачистка | +" + (GameState.Eddies - before), 3f);
            }
            UpdateProgressUI();
        }
    }

    private int CountAlive()
    {
        int alive = 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null) continue; // уничтоженные враги становятся null
            if (healths[i] != null && healths[i].IsDead) continue;
            alive++;
        }
        return alive;
    }

    public void OnItemPickedUp()
    {
        if (!itemPickedUp) GameState.AddEddies(UpgradeCatalog.Instance.itemPickupReward);
        itemPickedUp = true;
        GameState.ItemPickedUp = true;
        UpdateProgressUI();
    }

    private void UpdateProgressUI()
    {
        shownRemaining = EnemiesRemaining;
        if (progressText == null) return;

        string progress = levelCompleted ? "Враги уничтожены! " : $"Уничтожьте всех врагов (осталось: {EnemiesRemaining}). ";
        if (optionalItem != null)
        {
            progress += itemPickedUp ? "Предмет подобран!" : "Найдите предмет.";
        }
        if (challenge != null)
        {
            progress += levelCompleted
                ? (GameState.FloorChallengeReward ? "\nИспытание выполнено. Бонусная карточка в магазине." : "\nИспытание не выполнено.")
                : "\n" + challenge.Describe(GameState.RunTime);
        }
        progressText.text = progress;
    }
}
