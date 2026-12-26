namespace BladesOfTheDeccan.Core.Campaign;

using System;
using System.Collections.Generic;

/// <summary>Deterministic Main Menu, War Camp, mission, and debrief flow.</summary>
public sealed class CampaignFlowStateMachine
{
    private readonly CampaignCatalog _catalog;
    private readonly HashSet<string> _completedMissionIds = new(StringComparer.Ordinal);

    /// <summary>Creates a flow machine in <see cref="CampaignPhase.MainMenu"/>.</summary>
    /// <param name="catalog">Optional chapter/era metadata catalog.</param>
    public CampaignFlowStateMachine(CampaignCatalog? catalog = null)
    {
        _catalog = catalog ?? CampaignCatalog.CreateDefaults();
    }

    /// <summary>Gets the current flow phase.</summary>
    public CampaignPhase Phase { get; private set; } = CampaignPhase.MainMenu;

    /// <summary>Gets the selected chapter, if mission preparation has started.</summary>
    public ChapterDefinition? SelectedChapter { get; private set; }

    /// <summary>Gets the selected entry route.</summary>
    public string? EntryRouteId { get; private set; }

    /// <summary>Gets the equipped weapon identifier.</summary>
    public string? WeaponId { get; private set; }

    /// <summary>Gets the equipped armor identifier.</summary>
    public string? ArmorId { get; private set; }

    /// <summary>Gets the selected difficulty preset identifier.</summary>
    public string? DifficultyPresetId { get; private set; }

    /// <summary>Gets the latest mission debrief.</summary>
    public MissionDebrief? LastDebrief { get; private set; }

    /// <summary>Enters the War Camp from the main menu or a debrief.</summary>
    public void EnterWarCampHub()
    {
        RequirePhase(CampaignPhase.MainMenu, CampaignPhase.MissionDebrief);
        Phase = CampaignPhase.WarCampHub;
        ClearMissionSelection();
    }

    /// <summary>Prepares a mission using data-driven chapter, route, loadout, and difficulty slots.</summary>
    /// <param name="chapterId">Stable chapter identifier.</param>
    /// <param name="entryRouteId">Allowed entry-route identifier.</param>
    /// <param name="weaponId">Equipped weapon identifier.</param>
    /// <param name="armorId">Equipped armor identifier.</param>
    /// <param name="difficultyPresetId">Difficulty preset identifier.</param>
    public void PrepareMission(
        string chapterId,
        string entryRouteId,
        string weaponId,
        string armorId,
        string difficultyPresetId
    )
    {
        RequirePhase(CampaignPhase.WarCampHub);
        ChapterDefinition? chapter = _catalog.FindChapter(chapterId)
            ?? throw new ArgumentException("Unknown campaign chapter.", nameof(chapterId));
        if (!chapter.IsContentAvailable)
        {
            throw new InvalidOperationException("The selected chapter is still a metadata slot.");
        }

        if (!ContainsRoute(chapter, entryRouteId))
        {
            throw new ArgumentException("The entry route is not valid for this chapter.", nameof(entryRouteId));
        }

        WeaponId = Required(weaponId, nameof(weaponId));
        ArmorId = Required(armorId, nameof(armorId));
        DifficultyPresetId = Required(difficultyPresetId, nameof(difficultyPresetId));
        SelectedChapter = chapter;
        EntryRouteId = Required(entryRouteId, nameof(entryRouteId));
        LastDebrief = null;
        Phase = CampaignPhase.MissionPrep;
    }

    /// <summary>Starts the prepared mission.</summary>
    public void BeginMission()
    {
        RequirePhase(CampaignPhase.MissionPrep);
        Phase = CampaignPhase.ActiveMission;
    }

    /// <summary>Completes the active mission and evaluates replay medals.</summary>
    /// <param name="stats">Mission statistics; its mission id must match the selection.</param>
    /// <returns>The deterministic debrief.</returns>
    public MissionDebrief CompleteMission(MissionStats stats)
    {
        RequirePhase(CampaignPhase.ActiveMission);
        ArgumentNullException.ThrowIfNull(stats);
        if (SelectedChapter is null || !string.Equals(stats.MissionId, SelectedChapter.Id, StringComparison.Ordinal))
        {
            throw new ArgumentException("Mission statistics do not match the active chapter.", nameof(stats));
        }

        bool isReplay = _completedMissionIds.Contains(stats.MissionId);
        LastDebrief = ReplayMedalEvaluator.Evaluate(stats, isReplay);
        _completedMissionIds.Add(stats.MissionId);
        Phase = CampaignPhase.MissionDebrief;
        return LastDebrief;
    }

    /// <summary>Returns from a debrief to the War Camp.</summary>
    public void ReturnToWarCampHub()
    {
        RequirePhase(CampaignPhase.MissionDebrief);
        Phase = CampaignPhase.WarCampHub;
        ClearMissionSelection();
    }

    /// <summary>Returns to the main menu without abandoning an active mission.</summary>
    public void ReturnToMainMenu()
    {
        RequirePhase(CampaignPhase.MainMenu, CampaignPhase.WarCampHub, CampaignPhase.MissionPrep, CampaignPhase.MissionDebrief);
        Phase = CampaignPhase.MainMenu;
        ClearMissionSelection();
    }

    /// <summary>Resets the flow to its initial main-menu state.</summary>
    public void Reset()
    {
        Phase = CampaignPhase.MainMenu;
        ClearMissionSelection();
    }

    private static string Required(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("A stable identifier is required.", name) : value;

    private static bool ContainsRoute(ChapterDefinition chapter, string routeId)
    {
        if (string.IsNullOrWhiteSpace(routeId))
        {
            return false;
        }

        foreach (string candidate in chapter.EntryRouteIds)
        {
            if (string.Equals(candidate, routeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private void RequirePhase(params CampaignPhase[] allowed)
    {
        foreach (CampaignPhase phase in allowed)
        {
            if (Phase == phase)
            {
                return;
            }
        }

        throw new InvalidOperationException($"Campaign transition from {Phase} is not allowed.");
    }

    private void ClearMissionSelection()
    {
        SelectedChapter = null;
        EntryRouteId = null;
        WeaponId = null;
        ArmorId = null;
        DifficultyPresetId = null;
    }
}
