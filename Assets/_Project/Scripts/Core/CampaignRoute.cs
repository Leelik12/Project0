public enum CampaignBranch { Unchosen, HighFloor, Atrium }

/// <summary>Separate physical scene indices from logical campaign floor numbers.</summary>
public static class CampaignRoute
{
    public const int Basement = 3;
    public const int HighFloor = 4;
    public const int Hall = 5;
    public const int Roof = 6;
    public const string AtriumPath = "Assets/_Project/Scenes/Atrium.unity";

    public static bool IsCombatScene(int scene) => scene >= GameState.FirstFloorScene && scene <= Roof || scene == GameState.AtriumScene;
    public static int FloorForScene(int scene) => scene switch
    {
        Basement => 2,
        HighFloor or GameState.AtriumScene => 3,
        Hall => 4,
        >= Roof => GameState.FloorCount, // Atrium is handled above; preserve the legacy upper clamp.
        _ => 1,
    };

    public static bool CanChoose(int activeScene, int clearedScene, bool arcade) =>
        !arcade && activeScene == GameState.UpgradeShopScene && clearedScene == Basement;

    public static int NextCombatScene(int clearedScene, CampaignBranch branch) => clearedScene switch
    {
        GameState.FirstFloorScene => Basement,
        Basement => branch switch
        {
            CampaignBranch.HighFloor => HighFloor,
            CampaignBranch.Atrium => GameState.AtriumScene,
            _ => -1, // after the basement, wait for a real choice
        },
        HighFloor or GameState.AtriumScene => Hall,
        Hall => Roof,
        _ => -1,
    };

    public static CampaignBranch RestoreBranch(int value, int current, int continuation, bool hasContinue)
    {
        if (value >= (int)CampaignBranch.Unchosen && value <= (int)CampaignBranch.Atrium)
            return (CampaignBranch)value;
        // Only a combat checkpoint can override the last physical scene during migration. A shop
        // checkpoint keeps the scene the player just completed, plus the choice.
        int lastCombat = hasContinue && IsCombatScene(continuation) ? continuation : current;
        if (lastCombat == GameState.AtriumScene) return CampaignBranch.Atrium;
        if (lastCombat == HighFloor) return CampaignBranch.HighFloor;
        return lastCombat is Hall or Roof ? CampaignBranch.HighFloor : CampaignBranch.Unchosen;
    }

    public static string Destination(int scene) => scene switch
    {
        Basement => "ПОДВАЛ",
        HighFloor => "ВЫСОТКА",
        GameState.AtriumScene => "АТРИУМ",
        Hall => "ЗАЛ К-04",
        Roof => "КРЫША",
        _ => "ВХОД",
    };
}
