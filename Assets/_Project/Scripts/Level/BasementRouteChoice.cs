using System.Collections.Generic;
using UnityEngine;

/// Routes are per visit, not per profile. Continue re-enters the floor and rolls back its rewards.
/// In arcade both passages remain open and all authored enemies stay in the standard roster.
public sealed class BasementRouteChoice : MonoBehaviour
{
    public enum Path { Unchosen, Server, Service }

    public LevelManager manager;
    public GameObject[] serverEnemies, serviceEnemies;
    public GameObject[] serverBarriers, serviceBarriers;
    public GameObject serviceStash;
    public BoxCollider serverThreshold, serviceThreshold;
    public Path Selected { get; private set; }

    private void Awake()
    {
        if (ArcadeModes.Active) return;
        Set(serverEnemies, false);
        Set(serviceEnemies, false);
        Set(serverBarriers, false);
        Set(serviceBarriers, false);
        if (serviceStash != null) serviceStash.SetActive(false);
    }

    private void Update()
    {
        if (Selected != Path.Unchosen || ArcadeModes.Active || manager == null || !manager.isActiveAndEnabled) return;
        var player = PlayerHealth.Current;
        if (player == null || player.IsPaused || player.gameObject.scene != gameObject.scene) return;
        // Room-scale movement as well as stick locomotion enter the full-width threshold.
        var view = Camera.main;
        Vector3 p = player.transform.position;
        if (view != null) { p.x = view.transform.position.x; p.z = view.transform.position.z; }
        p.y += .8f;
        if (serverThreshold != null && serverThreshold.bounds.Contains(p)) Select(Path.Server);
        else if (serviceThreshold != null && serviceThreshold.bounds.Contains(p)) Select(Path.Service);
        else
        {
            // Accessibility teleport can skip thin entrance triggers. If it lands beyond the merge,
            // infer the branch from the arrival side rather than leaving the shared lift blocked.
            Vector3 local = transform.InverseTransformPoint(p);
            if (local.z >= 19.1f && local.z <= 26.8f && Mathf.Abs(local.x) <= 7f)
                Select(local.x > 0 ? Path.Service : Path.Server);
        }
    }

    public bool Select(Path path)
    {
        if (ArcadeModes.Active || path == Path.Unchosen || Selected != Path.Unchosen) return false;
        Selected = path;
        bool service = path == Path.Service;
        Set(serverEnemies, !service);
        Set(serviceEnemies, service);
        Set(serverBarriers, service);
        Set(serviceBarriers, !service);
        if (serviceStash != null) serviceStash.SetActive(service);
        manager?.OnBasementRouteChosen(path);
        return true;
    }

    public GameObject[] Roster(GameObject[] all)
    {
        if (ArcadeModes.Active || all == null) return all;
        var valid = new List<GameObject>(all.Length);
        foreach (var actor in all)
        {
            if (Contains(serverEnemies, actor) && Selected != Path.Server) continue;
            if (Contains(serviceEnemies, actor) && Selected != Path.Service) continue;
            if (actor != null) valid.Add(actor);
        }
        return valid.ToArray();
    }

    public bool AllowsReserveAt(Vector3 position)
    {
        Vector3 p = transform.InverseTransformPoint(position);
        if (p.z < 6.62f || p.z > 19.38f) return true;
        return Selected == Path.Service ? p.x >= .2f : Selected == Path.Server && p.x <= -.2f;
    }

    private static bool Contains(GameObject[] items, GameObject target)
    {
        if (items == null) return false;
        foreach (var item in items) if (item == target) return true;
        return false;
    }

    private static void Set(GameObject[] objects, bool enable)
    {
        if (objects == null) return;
        foreach (var item in objects) if (item != null) item.SetActive(enable);
    }
}
