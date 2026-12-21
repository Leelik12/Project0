using System.Collections.Generic;
using UnityEngine;

public enum ImplantSlot { None, Arms, Legs, Neural, Optics }

// The existing GameState fields remain the source of truth for gameplay and saves.
// Older saves can have several implants in a slot; they keep the old build until
// the next purchase in that slot, when the preview explicitly lists the replacements.
public static class ImplantLoadout
{
    public static bool BorgSynergy => GameState.StrongArms && GameState.StrongLegs;
    public static bool OpticsSynergy => GameState.OpticalCamo && (GameState.HeadshotAmmo > 0 || GameState.ShortCircuit);
    private static readonly ImplantSlot[] Slots = { ImplantSlot.Arms, ImplantSlot.Legs, ImplantSlot.Neural, ImplantSlot.Optics };
    public static int Count
    {
        get
        {
            int count=0;
            foreach(var slot in Slots) if (Occupied(slot)) count++;
            return count;
        }
    }

    public static ImplantSlot SlotOf(UpgradeEffect effect) => effect switch
    {
        UpgradeEffect.StrongArms or UpgradeEffect.Katana => ImplantSlot.Arms,
        UpgradeEffect.StrongLegs or UpgradeEffect.SpeedAfterDamage => ImplantSlot.Legs,
        UpgradeEffect.Propital or UpgradeEffect.Sandevistan or UpgradeEffect.OpticalCamo or UpgradeEffect.Kerenzikov => ImplantSlot.Neural,
        UpgradeEffect.HeadshotAmmo or UpgradeEffect.ShortCircuit => ImplantSlot.Optics,
        _ => ImplantSlot.None // systemic boosters (+HP, armor, regeneration, kill-heal) are not slot implants
    };
    public static bool Occupied(ImplantSlot slot) => slot switch
    {
        ImplantSlot.Arms => GameState.StrongArms || GameState.Katana,
        ImplantSlot.Legs => GameState.StrongLegs || GameState.SpeedBuffAfterDamage,
        ImplantSlot.Neural => GameState.PropitalHeal || GameState.Sandevistan || GameState.OpticalCamo || GameState.Kerenzikov,
        ImplantSlot.Optics => GameState.HeadshotAmmo > 0 || GameState.ShortCircuit,
        _ => false
    };
    public static string Describe(UpgradeEffect effect)
    {
        var slot = SlotOf(effect);
        if (slot == ImplantSlot.None) return "";
        string label = slot switch
        { ImplantSlot.Arms => "Руки", ImplantSlot.Legs => "Ноги", ImplantSlot.Neural => "Нервная система", _ => "Оптика" };
        var old = new List<string>(4);
        switch (slot)
        {
            case ImplantSlot.Arms:
                if (GameState.StrongArms) old.Add("Сильные руки");
                if (GameState.Katana) old.Add("Катана");
                break;
            case ImplantSlot.Legs:
                if (GameState.StrongLegs) old.Add("Сильные ноги");
                if (GameState.SpeedBuffAfterDamage) old.Add("Ускорение после урона");
                break;
            case ImplantSlot.Neural:
                if (GameState.PropitalHeal) old.Add("Пропитал");
                if (GameState.Sandevistan) old.Add("Сандевистан");
                if (GameState.OpticalCamo) old.Add("Камуфляж");
                if (GameState.Kerenzikov) old.Add("Керензиков");
                break;
            case ImplantSlot.Optics:
                if (GameState.HeadshotAmmo > 0) old.Add("Патроны за хедшот");
                if (GameState.ShortCircuit) old.Add("Взлом");
                break;
        }
        int after = Count + (old.Count == 0 ? 1 : 0);
        string info = old.Count>0 ? $"{label}: заменит {string.Join(", ",old)}" : $"{label}: свободный слот";
        bool borgAfter = (slot == ImplantSlot.Arms ? effect == UpgradeEffect.StrongArms : GameState.StrongArms)
            && (slot == ImplantSlot.Legs ? effect == UpgradeEffect.StrongLegs : GameState.StrongLegs);
        bool opticsAfter = (slot == ImplantSlot.Neural ? effect == UpgradeEffect.OpticalCamo : GameState.OpticalCamo)
            && (slot == ImplantSlot.Optics || GameState.HeadshotAmmo > 0 || GameState.ShortCircuit);
        if (borgAfter != BorgSynergy) info += borgAfter ? "\nСвязка: рывок в движении, клик левого стика / 6 с" : "\nРывок отключится";
        if (opticsAfter != OpticsSynergy) info += opticsAfter ? "\nСвязка: метки при камуфляже" : "\nМетки отключатся";
        if (after >= 3)
            info += $"\nУрон +{Mathf.RoundToInt((CyberStrain.Multiplier(after)-1)*100)}% / сбой {Mathf.RoundToInt(CyberStrain.Chance(after)*100)}% от урона";
        else if (after == 2) info += "\nУрон +10%";
        return info;
    }

    public static void ClearSlot(ImplantSlot slot)
    {
        switch (slot)
        {
            case ImplantSlot.Arms:
                GameState.StrongArms = GameState.Katana = false;
                GameState.StrongArmsMultiplier = 1f;
                break;
            case ImplantSlot.Legs:
                GameState.StrongLegs = GameState.SpeedBuffAfterDamage = false;
                GameState.StrongLegsMultiplier = GameState.SpeedAfterDamageValue = 1f;
                GameState.SpeedTimeAfterDamage = 0f;
                break;
            case ImplantSlot.Neural:
                GameState.Sandevistan = GameState.PropitalHeal = GameState.OpticalCamo = GameState.Kerenzikov = false;
                GameState.PropitalHealValue = GameState.SandevistanTime = GameState.SandevistanTimeSlower = GameState.OpticalCamoTime = 0f;
                break;
            case ImplantSlot.Optics:
                GameState.HeadshotAmmo = 0;
                GameState.ShortCircuit = false;
                GameState.ShortCircuitDamage = GameState.ShortCircuitStunTime = 0f;
                break;
        }
    }
}

public static partial class GameState
{
    public static bool Kerenzikov;
}
