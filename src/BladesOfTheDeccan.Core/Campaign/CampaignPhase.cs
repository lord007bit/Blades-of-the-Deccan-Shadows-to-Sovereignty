namespace BladesOfTheDeccan.Core.Campaign;

/// <summary>Deterministic top-level campaign and hub flow phases.</summary>
public enum CampaignPhase
{
    /// <summary>The initial main-menu phase.</summary>
    MainMenu = 0,

    /// <summary>The Rajgad war-camp hub phase.</summary>
    WarCampHub = 1,

    /// <summary>Mission chapter, route, loadout, and difficulty preparation.</summary>
    MissionPrep = 2,

    /// <summary>An active mission simulation.</summary>
    ActiveMission = 3,

    /// <summary>Mission statistics and replay-medal review.</summary>
    MissionDebrief = 4,
}
