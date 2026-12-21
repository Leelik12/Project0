using NUnit.Framework;
using UnityEngine;

public sealed class MetaProgressionTests
{
    private GameStateSandbox sandbox;
    [SetUp] public void SetUp()
    {
        sandbox=new GameStateSandbox();
        GameState.ShotsFired=GameState.ShotsHit=GameState.LifetimeHeadshots=0;
        GameState.TotalDamage=0;
        GameState.FlawlessFloor=GameState.GrenadeTriple=GameState.CyborgAchieved=false;
        GameState.DiedInCyberpunk=GameState.WonHard=GameState.WonWithoutUpgrades=false;
        GameState.SelectedStarter=GameState.SelectedFinish=0;
        GameState.SelectedHardcore=GameState.GameOver=GameState.PlayerLost=false;
        GameState.Difficulty=false;
    }
    [TearDown] public void TearDown() => sandbox.Dispose();

    [Test] public void OnlyEarnedStarterCanBeSelectedAndOnlyNextRunChanges()
    {
        GameState.BeginNewRun();
        Assert.That(MetaCatalog.TrySelect(false,4),Is.False); // grenade isn't a primary
        GameState.ShotsFired=99; Assert.That(MetaCatalog.TrySelect(false,3),Is.False);
        GameState.ShotsFired++; Assert.That(MetaCatalog.TrySelect(false,3),Is.True);
        Assert.That(GameState.CurrentGun,Is.Zero);
        GameState.BeginNewRun();
        Assert.That(GameState.CurrentGun,Is.EqualTo(3)); Assert.That(GameState.RunSeed,Is.Positive);
    }

    [Test] public void RewardIsOneBlastNotThreeCumulativeAndPaintPersists()
    {
        for(int i=0;i<3;i++) GameState.RegisterGrenadeOutcome(1);
        Assert.That(MetaCatalog.TrySelect(true,4),Is.False);
        GameState.RegisterGrenadeOutcome(3);
        Assert.That(MetaCatalog.TrySelect(true,4),Is.True);
        GameState.BeginNewRun();
        GameState.RunFinish=GameState.SelectedFinish=0; GameState.GrenadeTriple=false;
        GameState.LoadData();
        Assert.That(GameState.GrenadeTriple,Is.True);
        Assert.That(GameState.SelectedFinish,Is.EqualTo(4)); Assert.That(GameState.RunFinish,Is.EqualTo(4));
    }

    [Test] public void HardcoreDoublesEddiesNotSpendingAndCannotResumeAcrossReload()
    {
        GameState.SelectedHardcore=true; GameState.BeginNewRun(); GameState.AddEddies(17);
        Assert.That(GameState.Eddies,Is.EqualTo(34)); Assert.That(GameState.TrySpendEddies(7),Is.True);
        GameState.AddEddies(-2);
        Assert.That(GameState.Eddies,Is.EqualTo(25));
        GameState.SelectedHardcore=false; // changing the next-run preference cannot downgrade the active run
        GameState.RunInProgress=true; GameState.SaveData(); GameState.LoadData();
        Assert.That(GameState.HardcoreRun,Is.True); Assert.That(GameState.RunInProgress,Is.False);
        GameState.BeginNewRun(); GameState.RunInProgress=true; GameState.SaveData(); GameState.LoadData();
        Assert.That(GameState.HardcoreRun,Is.False); Assert.That(GameState.RunInProgress,Is.True);
    }

    [Test] public void VictoryUnlocksRequireTheEntireRunAndAreNotGrantedOnDeath()
    {
        GameState.Difficulty=true; GameState.BeginNewRun(); GameState.MarkFloorStart();
        GameState.Difficulty=false; GameState.MarkFloorStart(); GameState.Difficulty=true;
        GameState.RunBoughtUpgrade=true;
        Assert.That(GameState.TryFinishRun(true),Is.True);
        Assert.That(GameState.WonHard,Is.False); Assert.That(GameState.WonWithoutUpgrades,Is.False);
        GameState.GameOver=false; GameState.BeginNewRun();
        Assert.That(GameState.TryFinishRun(false),Is.True);
        Assert.That(GameState.WonHard,Is.False); Assert.That(GameState.WonWithoutUpgrades,Is.False);
        GameState.PlayerLost=false; GameState.BeginNewRun(); GameState.MarkFloorStart();
        Assert.That(GameState.TryFinishRun(true),Is.True);
        Assert.That(GameState.WonHard,Is.True); Assert.That(GameState.WonWithoutUpgrades,Is.True);
    }

    [Test] public void AppearanceChangesOnlySpawnedInstanceNotSharedMaterial()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Assert.That(shader,Is.Not.Null);
        var mat=new Material(shader);
        var a=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var b=GameObject.CreatePrimitive(PrimitiveType.Cube);
        try {
            var ra=a.GetComponent<Renderer>(); var rb=b.GetComponent<Renderer>();
            ra.sharedMaterial=rb.sharedMaterial=mat;
            int id=Shader.PropertyToID(mat.HasProperty("_BaseColor")?"_BaseColor":"_Color");
            var source=mat.GetColor(id); var block=new MaterialPropertyBlock();
            Assert.That(WeaponFinish.Apply(a,0),Is.Zero);
            Assert.That(WeaponFinish.Apply(a,2),Is.EqualTo(1));
            ra.GetPropertyBlock(block,0); Assert.That(block.GetColor(id),Is.Not.EqualTo(source));
            rb.GetPropertyBlock(block,0); Assert.That(block.isEmpty,Is.True);
            Assert.That(mat.GetColor(id),Is.EqualTo(source));
        } finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(mat); }
    }

    [Test] public void FirstPlayableSceneHasRealStarterAndSixMagazineBindings()
    {
        var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(
            "Assets/_Project/Scenes/TheFirstLevel.unity");
        try {
            WeaponSpawnManager rack=null;
            foreach(var root in scene.GetRootGameObjects())
            {
                rack=root.GetComponentInChildren<WeaponSpawnManager>(true);
                if(rack!=null) break;
            }
            Assert.That(rack,Is.Not.Null);
            var serialized=new UnityEditor.SerializedObject(rack);
            Assert.That(serialized.FindProperty("authoredStarter").objectReferenceValue as GameObject,Is.Not.Null);
            var magazines=serialized.FindProperty("authoredMagazines");
            Assert.That(magazines.arraySize,Is.EqualTo(6));
            for(int i=0;i<magazines.arraySize;i++)
                Assert.That(magazines.GetArrayElementAtIndex(i).objectReferenceValue as GameObject,Is.Not.Null);
            foreach(var asset in new[] {rack.AKM,rack.Pistol,rack.LaserPistol,rack.LaserRifle,rack.P40,
                rack.Shotgun,rack.CopBaton,rack.BaseballBat,rack.pistolAmmoPrefab,rack.shotgunAmmoPrefab,
                rack.AKMAmmoPrefab,rack.P40AmmoPrefab})
                Assert.That(asset,Is.Not.Null);
        } finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test] public void EntireCatalogUnlocksFromItsThirteenDistinctAchievements()
    {
        GameState.ShotsHit=GameState.ShotsFired=500; GameState.TotalDamage=5000;
        GameState.LifetimeHeadshots=100;
        GameState.FlawlessFloor=GameState.GrenadeTriple=GameState.CyborgAchieved=true;
        GameState.DiedInCyberpunk=GameState.WonHard=GameState.WonWithoutUpgrades=true;
        foreach(var c in MetaCatalog.Starters) Assert.That(c.Available,Is.True,c.Name);
        foreach(var c in MetaCatalog.Finishes) Assert.That(c.Available,Is.True,c.Name);
    }
}
