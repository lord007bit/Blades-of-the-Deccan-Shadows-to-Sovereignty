namespace BladesOfTheDeccan.Core.Campaign;

using System;
using System.Collections.Generic;

/// <summary>Immutable mission statistics and replay-medal result.</summary>
public sealed record MissionDebrief
{
    /// <summary>Creates a mission debrief.</summary>
    /// <param name="missionId">Stable mission identifier.</param>
    /// <param name="stats">Mission statistics.</param>
    /// <param name="medals">Earned replay medals.</param>
    /// <param name="isReplay">Whether this mission was already completed.</param>
    public MissionDebrief(string missionId, MissionStats stats, IEnumerable<ReplayMedal> medals, bool isReplay = false)
    {
        if (string.IsNullOrWhiteSpace(missionId))
        {
            throw new ArgumentException("A mission id is required.", nameof(missionId));
        }

        MissionId = missionId;
        Stats = stats ?? throw new ArgumentNullException(nameof(stats));
        ArgumentNullException.ThrowIfNull(medals);
        var unique = new HashSet<ReplayMedal>();
        foreach (ReplayMedal medal in medals)
        {
            if (!Enum.IsDefined(medal))
            {
                throw new ArgumentOutOfRangeException(nameof(medals));
            }

            _ = unique.Add(medal);
        }

        Medals = new ReplayMedal[unique.Count];
        unique.CopyTo(Medals);
        Array.Sort(Medals);
        IsReplay = isReplay;
    }

    /// <summary>Gets the stable mission identifier.</summary>
    public string MissionId { get; }

    /// <summary>Gets the mission statistics.</summary>
    public MissionStats Stats { get; }

    /// <summary>Gets earned medals in stable enum order.</summary>
    public ReplayMedal[] Medals { get; }

    /// <summary>Gets whether this was a replay.</summary>
    public bool IsReplay { get; }
}
