namespace BladesOfTheDeccan.Core.Tests;

using System;
using BladesOfTheDeccan.Core.Campaign;
using Xunit;

public sealed class Wave5ACampaignTests
{
    [Fact]
    public void CatalogExposesTenChapterSlotsAndThreeEras()
    {
        CampaignCatalog catalog = CampaignCatalog.CreateDefaults();

        Assert.Equal(10, catalog.Chapters.Length);
        Assert.Equal(3, catalog.Eras.Length);
        Assert.True(catalog.FindChapter("ch01_torna_rajgad") is { IsContentAvailable: true });
        Assert.True(catalog.FindChapter("ch07_sinhagad") is { IsContentAvailable: false });
        Assert.Equal(4, HubDefinition.CreateRajgadWarCamp().Stations.Count);
    }

    [Fact]
    public void FlowFollowsMenuHubPrepMissionDebriefHub()
    {
        var flow = new CampaignFlowStateMachine();
        flow.EnterWarCampHub();
        flow.PrepareMission("ch01_torna_rajgad", "zunjar_machi", "talwar_dhaal", "mavla_cloth", "standard_mavla");
        Assert.Equal(CampaignPhase.MissionPrep, flow.Phase);
        flow.BeginMission();
        Assert.Equal(CampaignPhase.ActiveMission, flow.Phase);

        MissionDebrief debrief = flow.CompleteMission(Stats());
        Assert.Equal(CampaignPhase.MissionDebrief, flow.Phase);
        Assert.Contains(ReplayMedal.ShadowOfTheGhats, debrief.Medals);
        flow.ReturnToWarCampHub();
        Assert.Equal(CampaignPhase.WarCampHub, flow.Phase);
        Assert.Throws<InvalidOperationException>(flow.BeginMission);
    }

    [Fact]
    public void ReplayIsRememberedAcrossHubVisits()
    {
        var flow = new CampaignFlowStateMachine();
        flow.EnterWarCampHub();
        PrepareAndComplete(flow);
        flow.ReturnToWarCampHub();
        PrepareAndComplete(flow);

        Assert.True(flow.LastDebrief is { IsReplay: true });
    }

    [Fact]
    public void MedalRulesAreDeterministicAndIndependent()
    {
        MissionDebrief all = ReplayMedalEvaluator.Evaluate(new MissionStats
        {
            MissionId = "ch01_torna_rajgad",
            EnemiesDefeated = 10,
            DamageTaken = 10.0f,
            PostureBreaks = 0,
            StealthDetections = 0,
            CompletionSeconds = 90.0f,
            OptionalObjectiveCompleted = true,
            IsStealthApproach = true,
        });
        Assert.Equal(3, all.Medals.Length);

        MissionDebrief none = ReplayMedalEvaluator.Evaluate(new MissionStats
        {
            MissionId = "ch01_torna_rajgad",
            EnemiesDefeated = 2,
            DamageTaken = 80.0f,
            PostureBreaks = 2,
            StealthDetections = 1,
            CompletionSeconds = 180.0f,
        });
        Assert.Empty(none.Medals);
    }

    private static void PrepareAndComplete(CampaignFlowStateMachine flow)
    {
        flow.PrepareMission("ch01_torna_rajgad", "zunjar_machi", "talwar_dhaal", "mavla_cloth", "standard_mavla");
        flow.BeginMission();
        _ = flow.CompleteMission(Stats());
    }

    private static MissionStats Stats() => new()
    {
        MissionId = "ch01_torna_rajgad",
        EntryRouteId = "zunjar_machi",
        EnemiesDefeated = 9,
        DamageTaken = 10.0f,
        StealthDetections = 0,
        CompletionSeconds = 90.0f,
        OptionalObjectiveCompleted = true,
        IsStealthApproach = true,
    };
}
