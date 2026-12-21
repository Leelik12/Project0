
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Animation/encounter profiles, not weapon statistics.</summary>
public enum EnemyRangedRole { Generic, Pistol, Rifle, Sniper }

/// <summary>One major visual warning per scene and tracked player. Never buffers an attack.</summary>
internal static class EnemyRangedCadence
{
    internal const int NoLease = int.MinValue;

    private sealed class Encounter
    {
        internal EnemyGun Owner;
        internal float Until;
        internal float PriorityUntil;
        internal readonly List<(EnemyGun Gun, float Until)> Waiting = new();
    }

    private static readonly Dictionary<(int Scene, int Target), Encounter> Active = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear()
    {
        Active.Clear();
        SceneManager.sceneUnloaded -= ClearScene;
        SceneManager.sceneUnloaded += ClearScene;
    }

    private static void ClearScene(Scene scene)
    {
        var remove = new List<(int Scene, int Target)>();
        foreach (var key in Active.Keys) if (key.Scene == scene.handle) remove.Add(key);
        foreach (var key in remove) Active.Remove(key);
    }

    internal static bool TryBegin(EnemyGun owner, float duration, out (int Scene, int Target) key)
    {
        key = (NoLease, 0);
        if (!owner || !owner.isActiveAndEnabled) return false;
        var scope = (owner.gameObject.scene.handle, owner.WarningTargetId);
        if (!Active.TryGetValue(scope, out var state)) Active[scope] = state = new Encounter();

        float now = Time.time;
        for (int i = state.Waiting.Count - 1; i >= 0; i--)
        {
            var ticket = state.Waiting[i];
            if (!ticket.Gun || ticket.Until <= now || !ticket.Gun.CanWaitForCue) state.Waiting.RemoveAt(i);
        }

        bool busy = state.Owner && state.Owner.isActiveAndEnabled && now < state.Until;
        if (busy || (state.Waiting.Count > 0 && state.Waiting[0].Gun != owner && now < state.PriorityUntil))
        {
            if (state.Waiting.FindIndex(t => t.Gun == owner) < 0)
                state.Waiting.Add((owner, now + 3.2f));
            return false;
        }

        state.Waiting.RemoveAll(t => t.Gun == owner);
        state.Owner = owner;
        state.Until = now + Mathf.Max(.2f, duration) + .4f;
        key = scope;
        return true;
    }

    internal static void End(EnemyGun owner, (int Scene, int Target) key)
    {
        if (key.Scene == NoLease || !Active.TryGetValue(key, out var state) || state.Owner != owner) return;
        if (state.Waiting.Count == 0) { Active.Remove(key); return; }
        state.Owner = null;
        state.Until = 0f;
        // A short time for the oldest still-eligible animation to deliver its own event, never an indefinite reservation.
        state.PriorityUntil = Time.time + .82f;
    }
}
