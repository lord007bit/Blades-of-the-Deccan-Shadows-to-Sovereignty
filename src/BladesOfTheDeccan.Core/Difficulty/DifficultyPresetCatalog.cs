namespace BladesOfTheDeccan.Core.Difficulty;

using System;
using BladesOfTheDeccan.Core.Contracts;

/// <summary>Data-driven Story/Scout, Standard/Mavla, and Master/Subedar presets.</summary>
public static class DifficultyPresetCatalog
{
    /// <summary>Story / Scout difficulty identifier.</summary>
    public const string StoryScoutId = "story_scout";

    /// <summary>Standard / Mavla difficulty identifier.</summary>
    public const string StandardMavlaId = "standard_mavla";

    /// <summary>Master / Subedar difficulty identifier.</summary>
    public const string MasterSubedarId = "master_subedar";

    /// <summary>Creates independent copies of the three default presets.</summary>
    /// <returns>Three presets in deterministic difficulty order.</returns>
    public static DifficultyPresetContract[] CreateDefaults() => new[]
    {
        new DifficultyPresetContract(StoryScoutId, 0.28f, 0.65f, 0.60f)
        {
            DisplayName = "Story / Scout",
            PostureMultiplier = 0.75f,
            ParryWindowMultiplier = 1.35f,
            TelegraphWindowMultiplier = 1.25f,
            StealthPerceptionMultiplier = 0.75f,
        },
        new DifficultyPresetContract(StandardMavlaId, 0.18f, 1.0f, 1.0f)
        {
            DisplayName = "Standard / Mavla",
        },
        new DifficultyPresetContract(MasterSubedarId, 0.10f, 1.35f, 1.45f)
        {
            DisplayName = "Master / Subedar",
            PostureMultiplier = 1.25f,
            ParryWindowMultiplier = 0.80f,
            TelegraphWindowMultiplier = 0.85f,
            StealthPerceptionMultiplier = 1.30f,
        },
    };

    /// <summary>Finds a default preset by identifier or legacy alias.</summary>
    /// <param name="id">Preset identifier or legacy alias.</param>
    /// <returns>The preset, or null when unknown.</returns>
    public static DifficultyPresetContract? FindDefault(string? id)
    {
        string normalized = NormalizeId(id);
        foreach (DifficultyPresetContract preset in CreateDefaults())
        {
            if (string.Equals(preset.Id, normalized, StringComparison.Ordinal))
            {
                return preset;
            }
        }

        return null;
    }

    /// <summary>Checks whether an identifier names a default preset.</summary>
    /// <param name="id">Preset identifier or legacy alias.</param>
    /// <returns>True for a known preset.</returns>
    public static bool IsKnown(string? id) => FindDefault(id) is not null;

    private static string NormalizeId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return string.Empty;
        }

        return id.Trim() switch
        {
            "story" => StoryScoutId,
            "mavla" => StandardMavlaId,
            "swarajya" => MasterSubedarId,
            "subedar" => MasterSubedarId,
            string value => value,
        };
    }
}
