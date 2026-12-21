/// <summary>Лифт магазина: везёт по маршруту кампании после явного выбора на развилке.</summary>
public class UpdateLiftController : SceneLoaderBase
{
    protected override int TargetSceneIndex => CampaignRoute.NextCombatScene(GameState.CurrentLevel, GameState.Branch);

    protected override bool CanEnter() => GameState.UpdateLevelEnd && !ArcadeModes.Active;

    protected override bool CanDepart() => TargetSceneIndex >= 0;

    protected override void OnBeforeLoad()
    {
        GameState.CurrentLevel = TargetSceneIndex;
        GameState.UpdateLevelEnd = false;
        GameState.ItemPickedUp = false;
        GameState.FloorChallengeReward = false;
        GameState.ResetPerLevelFlags();
    }
}
