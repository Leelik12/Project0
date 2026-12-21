using NUnit.Framework;

public sealed class CampaignRouteTests
{
    [Test]
    public void BranchOnlyAppearsInCampaignShopAfterBasement()
    {
        Assert.That(CampaignRoute.CanChoose(GameState.UpgradeShopScene,CampaignRoute.Basement,false),Is.True);
        Assert.That(CampaignRoute.CanChoose(GameState.UpgradeShopScene,CampaignRoute.Basement,true),Is.False);
        Assert.That(CampaignRoute.CanChoose(CampaignRoute.Basement,CampaignRoute.Basement,false),Is.False);
        Assert.That(CampaignRoute.CanChoose(GameState.UpgradeShopScene,GameState.FirstFloorScene,false),Is.False);
        Assert.That(CampaignRoute.CanChoose(GameState.UpgradeShopScene,GameState.AtriumScene,false),Is.False);
    }

    [TestCase(CampaignBranch.HighFloor,CampaignRoute.HighFloor)]
    [TestCase(CampaignBranch.Atrium,GameState.AtriumScene)]
    public void SeparatePhysicalScenesShareLogicalFloorAndThenMerge(CampaignBranch branch,int selected)
    {
        Assert.That(CampaignRoute.NextCombatScene(GameState.FirstFloorScene,CampaignBranch.Unchosen),Is.EqualTo(CampaignRoute.Basement));
        Assert.That(CampaignRoute.NextCombatScene(CampaignRoute.Basement,CampaignBranch.Unchosen),Is.EqualTo(-1));
        Assert.That(CampaignRoute.NextCombatScene(CampaignRoute.Basement,branch),Is.EqualTo(selected));
        Assert.That(GameState.FloorForScene(selected),Is.EqualTo(3));
        Assert.That(CampaignRoute.NextCombatScene(selected,branch),Is.EqualTo(CampaignRoute.Hall));
        Assert.That(CampaignRoute.NextCombatScene(CampaignRoute.Hall,branch),Is.EqualTo(CampaignRoute.Roof));
        Assert.That(CampaignRoute.NextCombatScene(CampaignRoute.Roof,branch),Is.EqualTo(-1));
    }

    [Test]
    public void RestoreOldSavesAndNewShopChoiceWithoutLosingDifficulty()
    {
        Assert.That(CampaignRoute.RestoreBranch(-1,CampaignRoute.Basement,GameState.UpgradeShopScene,true),Is.EqualTo(CampaignBranch.Unchosen));
        Assert.That(CampaignRoute.RestoreBranch(-1,CampaignRoute.Hall,GameState.UpgradeShopScene,true),Is.EqualTo(CampaignBranch.HighFloor));
        Assert.That(CampaignRoute.RestoreBranch(-1,CampaignRoute.Basement,GameState.AtriumScene,true),Is.EqualTo(CampaignBranch.Atrium));
        using var sandbox=new GameStateSandbox();
        GameState.ResetRun();
        GameState.CurrentLevel=CampaignRoute.Basement;
        GameState.ContinueScene=GameState.UpgradeShopScene;
        GameState.RunInProgress=true;
        GameState.Branch=CampaignBranch.Atrium;
        GameState.Difficulty=true;
        GameState.SaveData();
        GameState.Branch=CampaignBranch.Unchosen;
        GameState.Difficulty=false;
        GameState.LoadData();
        Assert.That(GameState.Branch,Is.EqualTo(CampaignBranch.Atrium));
        Assert.That(GameState.CurrentLevel,Is.EqualTo(CampaignRoute.Basement));
        Assert.That(CampaignRoute.NextCombatScene(GameState.CurrentLevel,GameState.Branch),Is.EqualTo(GameState.AtriumScene));
        Assert.That(GameState.Difficulty,Is.True);
        Assert.That(GameState.ContinueScene,Is.EqualTo(GameState.UpgradeShopScene));
        GameState.BeginNewRun();
        Assert.That(GameState.Branch,Is.EqualTo(CampaignBranch.Unchosen));
    }

    [Test]
    public void InAtriumCheckpointRetainsActualSceneButKeepsFloorThree()
    {
        using var sandbox=new GameStateSandbox();
        GameState.ResetRun();
        GameState.CurrentLevel=GameState.AtriumScene;
        GameState.ContinueScene=GameState.AtriumScene;
        GameState.Branch=CampaignBranch.Atrium;
        GameState.RunInProgress=true;
        GameState.SaveData();
        GameState.CurrentLevel=CampaignRoute.Basement;
        GameState.Branch=CampaignBranch.Unchosen;
        GameState.ContinueScene=GameState.UpgradeShopScene;
        GameState.LoadData();
        Assert.That(GameState.RunInProgress,Is.True);
        Assert.That(GameState.ContinueScene,Is.EqualTo(GameState.AtriumScene));
        Assert.That(GameState.CurrentLevel,Is.EqualTo(GameState.AtriumScene));
        Assert.That(GameState.CurrentFloor,Is.EqualTo(3));
        Assert.That(CampaignRoute.NextCombatScene(GameState.CurrentLevel,GameState.Branch),Is.EqualTo(CampaignRoute.Hall));
    }

    [Test]
    public void BuildOrderPreservesCampaignAndArcadeIndicesAndAppendsAtrium()
    {
        var scenes=System.Array.FindAll(UnityEditor.EditorBuildSettings.scenes,s=>s.enabled);
        Assert.That(scenes.Length,Is.GreaterThan(GameState.AtriumScene));
        string[] names={"LobbyScene","Lobby","TheFirstLevel","Basement","HighFloor","HappyRoomAndSmallBossfight","BossFight","Atrium"};
        for(int i=0;i<names.Length;i++)
            Assert.That(scenes[i].path,Is.EqualTo($"Assets/_Project/Scenes/{names[i]}.unity"));
        Assert.That(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(CampaignRoute.AtriumPath),Is.Not.Null);
    }
}
