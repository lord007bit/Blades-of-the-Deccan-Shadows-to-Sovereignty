namespace BladesOfTheDeccan.Core.Campaign;

using System;
using System.Collections.Generic;

/// <summary>Deterministic replay-medal rules for mission debriefs.</summary>
public static class ReplayMedalEvaluator
{
    /// <summary>Maximum damage for the Iron Wall medal.</summary>
    public const float IronWallMaxDamage = 25.0f;

    /// <summary>Maximum completion time for the Lightning Raid medal.</summary>
    public const float LightningRaidMaxSeconds = 120.0f;

    /// <summary>Minimum enemies for the Lightning Raid medal.</summary>
    public const int LightningRaidMinEnemies = 8;

    /// <summary>Evaluates all replay medals without engine dependencies.</summary>
    /// <param name="stats">Mission statistics.</param>
    /// <param name="isReplay">Whether the mission was previously completed.</param>
    /// <returns>A debrief containing the earned medals.</returns>
    public static MissionDebrief Evaluate(MissionStats stats, bool isReplay = false)
    {
        ArgumentNullException.ThrowIfNull(stats);
        if (string.IsNullOrWhiteSpace(stats.MissionId))
        {
            throw new ArgumentException("Mission statistics need a mission id.", nameof(stats));
        }

        var medals = new List<ReplayMedal>(3);
        if (stats.IsStealthApproach
            && stats.StealthDetections == 0
            && stats.OptionalObjectiveCompleted)
        {
            medals.Add(ReplayMedal.ShadowOfTheGhats);
        }

        if (stats.DamageTaken <= IronWallMaxDamage && stats.PostureBreaks == 0)
        {
            medals.Add(ReplayMedal.IronWall);
        }

        if (stats.CompletionSeconds > 0.0f
            && stats.CompletionSeconds <= LightningRaidMaxSeconds
            && stats.EnemiesDefeated >= LightningRaidMinEnemies)
        {
            medals.Add(ReplayMedal.LightningRaid);
        }

        return new MissionDebrief(stats.MissionId, stats, medals, isReplay);
    }
}
