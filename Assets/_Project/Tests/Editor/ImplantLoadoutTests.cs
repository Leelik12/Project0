using NUnit.Framework;
using UnityEngine;

public sealed class ImplantLoadoutTests
{
    private GameStateSandbox sandbox;
    [SetUp] public void SetUp()
    {
        sandbox=new GameStateSandbox();
        GameState.ResetRun();
        CyberStrain.Reset();
    }
    [TearDown] public void TearDown()
    {
        CyberStrain.Reset();
        sandbox.Dispose();
    }

    private static void Buy(UpgradeEffect effect, float value=1f, float secondary=0f)
    {
        var card=ScriptableObject.CreateInstance<UpgradeCardData>();
        try
        {
            card.effect=effect; card.value=value; card.secondaryValue=secondary;
            UpgradeEffects.Apply(card,1f);
        }
        finally { Object.DestroyImmediate(card); }
    }

    [Test] public void OldHybridSavesKeepEffectsUntilAnExplicitReplacement()
    {
        GameState.Sandevistan=true;
        GameState.SandevistanTime=8;
        GameState.PropitalHeal=true;
        GameState.PropitalHealValue=40;
        GameState.PlayerHPBuff=80;
        GameState.PlayerHealthLeft=47;
        GameState.StrongLegs=true;
        GameState.SaveData();
        GameState.LoadData();
        var preview=ImplantLoadout.Describe(UpgradeEffect.OpticalCamo);
        Assert.That(preview,Does.Contain("Пропитал").And.Contain("Сандевистан"));
        Buy(UpgradeEffect.OpticalCamo,5);
        Assert.That(GameState.PropitalHeal,Is.False);
        Assert.That(GameState.Sandevistan,Is.False);
        Assert.That(GameState.OpticalCamoTime,Is.EqualTo(5));
        Assert.That(GameState.StrongLegs,Is.True);
        Assert.That(GameState.PlayerHPBuff,Is.EqualTo(80));
        Assert.That(GameState.PlayerHealthLeft,Is.EqualTo(47));
    }

    [Test] public void ReplacementOnlyChangesItsSlotAndTurnsOffSynergyImmediately()
    {
        Buy(UpgradeEffect.StrongArms,20);
        Buy(UpgradeEffect.StrongLegs,35);
        Buy(UpgradeEffect.OpticalCamo,5);
        Buy(UpgradeEffect.HeadshotAmmo,2);
        Assert.That(ImplantLoadout.BorgSynergy,Is.True);
        Assert.That(GameState.CyborgAchieved,Is.True);
        Assert.That(ImplantLoadout.OpticsSynergy,Is.True);
        Assert.That(ImplantLoadout.Count,Is.EqualTo(4));
        Assert.That(ImplantLoadout.Describe(UpgradeEffect.Katana),Does.Contain("Рывок отключится"));
        Buy(UpgradeEffect.Katana);
        Buy(UpgradeEffect.Kerenzikov);
        Assert.That(ImplantLoadout.BorgSynergy,Is.False);
        Assert.That(ImplantLoadout.OpticsSynergy,Is.False);
        Assert.That(GameState.StrongArmsMultiplier,Is.EqualTo(1));
        Assert.That(GameState.HeadshotAmmo,Is.EqualTo(2));
        Assert.That(GameState.Katana && GameState.Kerenzikov,Is.True);
        Assert.That(ImplantLoadout.Count,Is.EqualTo(4));
    }

    [Test] public void CatalogContainsRealKerenzikovCardAndSaveRestoresIt()
    {
        Assert.That(UpgradeCatalog.Instance.cards.Exists(c=>c!=null && c.effect==UpgradeEffect.Kerenzikov),Is.True);
        Buy(UpgradeEffect.Kerenzikov);
        GameState.SaveData();
        GameState.Kerenzikov=false;
        GameState.LoadData();
        Assert.That(GameState.Kerenzikov,Is.True);
        GameState.ResetRun();
        Assert.That(GameState.Kerenzikov,Is.False);
    }

    [Test] public void StrainIsBoundedByOccupiedSlotsTimerAndRefractoryPeriod()
    {
        Assert.That(CyberStrain.Multiplier(4),Is.EqualTo(1.2f).Within(.0001f));
        Assert.That(CyberStrain.TryProc(2,10,0),Is.False);
        Assert.That(CyberStrain.TryProc(3,10,.10f),Is.False);
        Assert.That(CyberStrain.TryProc(4,0,.10f),Is.False);
        Assert.That(CyberStrain.TryProc(4,10,.10f),Is.True);
        Assert.That(CyberStrain.Active,Is.True);
        CyberStrain.Tick(2f);
        Assert.That(CyberStrain.Active,Is.False);
        Assert.That(CyberStrain.TryProc(4,10,0),Is.False);
        CyberStrain.Tick(16f);
        Assert.That(CyberStrain.TryProc(4,10,0),Is.True);
    }
}
