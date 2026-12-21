using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public sealed class FloorSupplyCache : MonoBehaviour
{
    private LevelManager owner;
    private GameObject physicalLoot;
    private string contents;
    private bool taken;
    private TextMeshPro plaque;
    private Transform eyes;
    private const float Width = 0.72f;
    private const int Credits = 25;

    public readonly struct Spot
    {
        public readonly Vector3 PathStart, PathEnd, Position;
        public readonly int LootRoll;
        public Spot(Vector3 start, Vector3 end, Vector3 position, int lootRoll)
        { PathStart = start; PathEnd = end; Position = position; LootRoll = lootRoll; }
    }

    public static bool Place(LevelManager floor, EnemyHealth[] guards, int seed, int number, Vector3 entrance)
    {
        Camera view = Camera.main;
        FloorSupplyKit kit = Resources.Load<FloorSupplyKit>("FloorSupplyKit");
        if (view == null || kit == null || kit.crate == null ||
            !TryFindSpot(floor, guards, seed, number, entrance, out var spot)) return false;
        Spawn(floor, kit, spot.Position, view.transform, spot.LootRoll);
        return true;
    }

    public static bool TryFindSpot(LevelManager floor, EnemyHealth[] guards, int seed, int number,
        Vector3 entrance, out Spot spot)
    {
        spot = default;
        if (!NavMesh.SamplePosition(entrance, out var start, 3.5f, NavMesh.AllAreas)) return false;
        var physics = floor.gameObject.scene.GetPhysicsScene();
        var occupied = new Collider[1];
        var rng = FloorRules.Stream(seed, number, 18839);
        var anchors = new List<Vector3>();
        foreach (var guard in guards)
        {
            if (guard == null) continue;
            anchors.Add(guard.transform.position);
            if (guard.TryGetComponent<EnemyStateManager>(out var state) && state.patrolPoints != null)
                foreach (var p in state.patrolPoints) if (p != null) anchors.Add(p.position);
        }
        // Try authored guard/patrol neighbourhoods, not arbitrary 3D space. Exclude spawn and
        // optional pickup; require a complete path and physical space for the actual crate.
        var route = new NavMeshPath();
        for (int i = anchors.Count - 1; i > 0; --i)
        {
            int j = rng.Next(i + 1);
            var t = anchors[i]; anchors[i] = anchors[j]; anchors[j] = t;
        }
        foreach (var anchor in anchors)
        {
            float angle0 = (float)rng.NextDouble() * 2f * Mathf.PI;
            for (int k = 0; k < 8; ++k)
            {
                float a = angle0 + k * Mathf.PI / 4f;
                Vector3 probe = anchor + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.3f;
                if (!NavMesh.SamplePosition(probe, out var end, 1.1f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(end.position.y - anchor.y) > 1.4f ||
                    (entrance - end.position).sqrMagnitude < 16f || (start.position - end.position).sqrMagnitude < 16f ||
                    floor.optionalItem != null && (floor.optionalItem.transform.position - end.position).sqrMagnitude < 3f) continue;
                if (!physics.Raycast(end.position + Vector3.up * 0.45f, Vector3.down, out var contact,
                    0.85f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    contact.normal.y < 0.82f || Mathf.Abs(contact.point.y - end.position.y) > 0.25f) continue;
                var position = contact.point;
                // The model's longest side is at most Width. Check its complete volume, with
                // extra room at the sides and a hair above the surface to avoid testing the floor itself.
                if (physics.OverlapBox(position + Vector3.up * 0.4f, new Vector3(0.39f, 0.37f, 0.39f), occupied,
                    Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) != 0) continue;
                if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, route) ||
                    route.status != NavMeshPathStatus.PathComplete) continue;
                spot = new Spot(start.position, end.position, position, rng.Next(3));
                return true;
            }
        }
        return false;
    }

    private static void Spawn(LevelManager owner, FloorSupplyKit kit, Vector3 p, Transform eyes, int roll)
    {
        var root = new GameObject("Hidden service cache");
        root.transform.SetParent(owner.transform, true); root.transform.position = p;
        var cache = root.AddComponent<FloorSupplyCache>(); cache.owner = owner; cache.eyes = eyes;
        var model = Instantiate(kit.crate, p, Quaternion.identity, root.transform);
        foreach (var c in model.GetComponentsInChildren<Collider>()) c.enabled = false;
        var r = model.GetComponentInChildren<Renderer>();
        if (r != null)
        {
            Vector3 size = r.bounds.size;
            model.transform.localScale *= Width / Mathf.Max(size.x, size.y, size.z, 0.01f);
            var b = r.bounds;
            model.transform.position += p - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        WeaponSpawnManager depot = null;
        foreach (var candidate in FindObjectsByType<WeaponSpawnManager>(FindObjectsSortMode.None))
            if (candidate.gameObject.scene == owner.gameObject.scene) { depot = candidate; break; }
        cache.contents = string.Empty;
        if (depot != null && roll == 1)
        {
            cache.physicalLoot = GameState.CurrentGun switch {
                0 => depot.AKMAmmoPrefab, 3 => depot.pistolAmmoPrefab, 5 => depot.P40AmmoPrefab,
                6 => depot.shotgunAmmoPrefab, _ => null
            };
            if (cache.physicalLoot != null) cache.contents = "Магазин";
        }
        if (depot != null && roll == 2 && depot.GrenadePrefab != null)
        {
            cache.physicalLoot = depot.GrenadePrefab;
            cache.contents = "Граната";
        }

        var zone = root.AddComponent<BoxCollider>(); zone.isTrigger = true;
        zone.center = Vector3.up * 0.7f; zone.size = new Vector3(1.35f, 1.4f, 1.35f);
        var body = root.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
        var panel = new GameObject("Supply tag");
        panel.transform.SetParent(root.transform, false);
        panel.transform.position = p + Vector3.up * ((r == null ? 0.35f : r.bounds.size.y) + 0.09f);
        cache.plaque = panel.AddComponent<TextMeshPro>();
        var font = Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        if (font != null) cache.plaque.font = font;
        cache.plaque.alignment = TextAlignmentOptions.Center;
        cache.plaque.rectTransform.sizeDelta = new Vector2(0.65f,0.12f);
        cache.plaque.fontSize = 0.57f;
        cache.plaque.color = new Color(0.32f, 1f, 0.82f);
        cache.plaque.text = "ТАЙНИК";
    }

    private void LateUpdate()
    {
        if (eyes == null || plaque == null) return;
        var away = plaque.transform.position - eyes.position;
        bool near = away.sqrMagnitude < 30f;
        if (plaque.enabled != near) plaque.enabled = near;
        if (!near) return;
        away.y = 0;
        if (away.sqrMagnitude > 0.0001f) plaque.transform.rotation = Quaternion.LookRotation(away);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (taken || owner == null || other.GetComponentInParent<PlayerHealth>() == null) return;
        taken = true;
        if (physicalLoot != null)
            Instantiate(physicalLoot, transform.position + Vector3.up * 0.7f, transform.rotation);
        else
        {
            int before = GameState.Eddies;
            GameState.AddEddies(Credits);
            contents = "+" + (GameState.Eddies - before) + " эдди";
        }
        owner.Notify("Тайник: " + contents);
        Destroy(gameObject);
    }
}
