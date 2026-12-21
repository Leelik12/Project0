using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Replaces presentation only. The source Avatar, bones, weapon mounts and colliders remain authoritative.</summary>
public static class ChromeEnemyPresentation
{
    public enum Style { Runner, Brute, Hunter }

    public static Style Select(EnemyStateManager enemy, SkinnedMeshRenderer[] skins)
    {
        if (enemy.GetComponentInChildren<KamikazeEnemy>(true) ||
            enemy.GetComponentInChildren<MeleeEnemyDamager>(true) ||
            enemy.attackDistance <= 2.1f) return Style.Runner;
        if (enemy.GetComponentInChildren<ShieldEnemy>(true)) return Style.Brute;
        // The sniper is a tuned variant of Rifle2, not a separate source rig.
        if (enemy.attackDistance >= 30f) return Style.Hunter;
        foreach (var skin in skins)
        {
            if (skin.sharedMesh && skin.sharedMesh.name == "vanguard_Mesh")
                return Style.Brute;
        }
        return Style.Hunter;
    }

    private static bool IsSourceSkin(SkinnedMeshRenderer skin)
    {
        if (!skin || !skin.sharedMesh) return false;
        string n = skin.sharedMesh.name;
        return n == "vanguard_Mesh" || n == "vanguard_visor" || n == "Ch44" ||
               n == "ely_vanguardsoldier_kerwinatienza_Mesh";
    }

    public static bool TryApply(EnemyStateManager enemy, out Style style)
    {
        style = Style.Hunter;
        if (!enemy) return false;
        var rig = enemy.animator;
        if (!ChromeRigBones.CanMap(rig)) return false;
        var skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        bool hasSource = Array.Exists(skins, IsSourceSkin);
        if (!hasSource) return false; // Do not suppress a future/custom prefab's body.
        style = Select(enemy, skins);
        if (enemy.transform.Find("Chrome Body [" + style + "]")) return true;

        var before = new HashSet<Renderer>(enemy.GetComponentsInChildren<Renderer>(true));
        var host = new GameObject("Chrome Body [" + style + "]");
        host.layer = enemy.gameObject.layer;
        host.transform.SetParent(enemy.transform, false);
        bool built = false;
        try
        {
            string role = style switch { Style.Runner => "Runner", Style.Brute => "Heavy", _ => "Hunter" };
            bool loaded = SteamHumanArt.TryBuild(rig, host.transform, role);
            foreach (var view in enemy.GetComponentsInChildren<Renderer>(true))
            {
                if (before.Contains(view) || !view.enabled || !view.gameObject.activeSelf) continue;
                if (loaded && view is SkinnedMeshRenderer skinned && skinned.bones.Length >= 12)
                {
                    built = true;
                    view.gameObject.layer = Array.Find(skins, IsSourceSkin).gameObject.layer;
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Chrome replacement failed on " + enemy.name + ": " + exception, enemy);
        }
        if (!built)
        {
            foreach (var view in enemy.GetComponentsInChildren<Renderer>(true))
                if (!before.Contains(view)) view.enabled = false;
            host.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(host);
            else UnityEngine.Object.DestroyImmediate(host);
            return false;
        }

        foreach (var skin in skins)
            if (IsSourceSkin(skin)) skin.enabled = false;
        if (style == Style.Brute) ChromeBruteArt.FitWard(rig);
        if (style == Style.Runner && enemy.TryGetComponent<KamikazeEnemy>(out var charger))
            ChromeRunnerArt.DressCharge(charger.VisualCharge);
        return true;
    }
}
