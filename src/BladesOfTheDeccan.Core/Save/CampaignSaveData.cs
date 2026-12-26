namespace BladesOfTheDeccan.Core.Save;

using System;
using BladesOfTheDeccan.Core.Campaign;
using BladesOfTheDeccan.Core.Codex;

/// <summary>Versioned campaign progress and player-preference payload.</summary>
public sealed class CampaignSaveData
{
    /// <summary>Gets or initializes the current chapter identifier.</summary>
    public string CurrentChapterId { get; set; } = "ch01_torna_rajgad";

    /// <summary>Gets or initializes the current era identifier.</summary>
    public string CurrentEraId { get; set; } = "era1_foundations";

    /// <summary>Gets or initializes the current campaign flow phase.</summary>
    public CampaignPhase CurrentPhase { get; set; } = CampaignPhase.WarCampHub;

    /// <summary>Gets or initializes completed chapter identifiers.</summary>
    public string[] CompletedChapterIds { get; set; } = Array.Empty<string>();

    /// <summary>Gets or initializes unlocked era identifiers.</summary>
    public string[] UnlockedEraIds { get; set; } = Array.Empty<string>();

    /// <summary>Gets or initializes unlocked chapter identifiers.</summary>
    public string[] UnlockedChapterIds { get; set; } = Array.Empty<string>();

    /// <summary>Gets or initializes the equipped loadout.</summary>
    public EquippedLoadout EquippedLoadout { get; set; } = new();

    /// <summary>Gets or initializes replay-medal awards.</summary>
    public ReplayMedalRecord[] ReplayMedals { get; set; } = Array.Empty<ReplayMedalRecord>();

    /// <summary>Gets or initializes Codex unlock/read states.</summary>
    public CodexProgressEntry[] CodexEntries { get; set; } = Array.Empty<CodexProgressEntry>();

    /// <summary>Gets or initializes the difficulty preset identifier.</summary>
    public string DifficultyPresetId { get; set; } = "standard_mavla";

    /// <summary>Gets or initializes input, subtitle, and audio settings.</summary>
    public PlayerSettings Settings { get; set; } = new();

    /// <summary>Creates a deterministic new-campaign save.</summary>
    /// <returns>A normalized save with Chapter 1 and Era 1 unlocked.</returns>
    public static CampaignSaveData CreateDefault() => new()
    {
        UnlockedEraIds = new[] { "era1_foundations" },
        UnlockedChapterIds = new[] { "ch01_torna_rajgad" },
        CodexEntries = new[]
        {
            new CodexProgressEntry { EntryId = "rajgad_foothills", IsUnlocked = true },
            new CodexProgressEntry { EntryId = "torna_fort", IsUnlocked = true },
        },
    };

    /// <summary>Sorts, deduplicates, and repairs missing values for deterministic JSON.</summary>
    /// <returns>This save instance.</returns>
    public CampaignSaveData Normalize()
    {
        if (string.IsNullOrWhiteSpace(CurrentChapterId))
        {
            CurrentChapterId = "ch01_torna_rajgad";
        }

        if (string.IsNullOrWhiteSpace(CurrentEraId))
        {
            CurrentEraId = "era1_foundations";
        }

        if (!Enum.IsDefined(CurrentPhase))
        {
            CurrentPhase = CampaignPhase.WarCampHub;
        }

        CompletedChapterIds = NormalizeStrings(CompletedChapterIds);
        UnlockedEraIds = NormalizeStrings(UnlockedEraIds);
        UnlockedChapterIds = NormalizeStrings(UnlockedChapterIds);
        EquippedLoadout ??= new EquippedLoadout();
        EquippedLoadout.Normalize();
        Settings ??= new PlayerSettings();
        Settings.Normalize();
        if (string.IsNullOrWhiteSpace(DifficultyPresetId))
        {
            DifficultyPresetId = "standard_mavla";
        }

        ReplayMedals = NormalizeMedals(ReplayMedals);
        CodexEntries = NormalizeCodex(CodexEntries);
        return this;
    }

    private static string[] NormalizeStrings(string[]? values)
    {
        if (values is null || values.Length == 0)
        {
            return Array.Empty<string>();
        }

        Array.Sort(values, StringComparer.Ordinal);
        int count = 0;
        for (int index = 0; index < values.Length; index++)
        {
            string value = values[index] ?? string.Empty;
            if (value.Length == 0 || (count > 0 && string.Equals(values[count - 1], value, StringComparison.Ordinal)))
            {
                continue;
            }

            values[count++] = value;
        }

        Array.Resize(ref values, count);
        return values;
    }

    private static ReplayMedalRecord[] NormalizeMedals(ReplayMedalRecord[]? values)
    {
        if (values is null || values.Length == 0)
        {
            return Array.Empty<ReplayMedalRecord>();
        }

        int validCount = 0;
        for (int index = 0; index < values.Length; index++)
        {
            ReplayMedalRecord? value = values[index];
            if (value is not null && !string.IsNullOrWhiteSpace(value.MissionId) && Enum.IsDefined(value.Medal))
            {
                values[validCount++] = value;
            }
        }

        Array.Resize(ref values, validCount);
        if (validCount == 0)
        {
            return Array.Empty<ReplayMedalRecord>();
        }

        Array.Sort(values, static (left, right) =>
        {
            int result = string.CompareOrdinal(left.MissionId, right.MissionId);
            return result != 0 ? result : left.Medal.CompareTo(right.Medal);
        });
        int count = 0;
        for (int index = 0; index < values.Length; index++)
        {
            ReplayMedalRecord value = values[index];
            if (count > 0
                && string.Equals(values[count - 1].MissionId, value.MissionId, StringComparison.Ordinal)
                && values[count - 1].Medal == value.Medal)
            {
                continue;
            }

            values[count++] = value;
        }

        Array.Resize(ref values, count);
        return values;
    }

    private static CodexProgressEntry[] NormalizeCodex(CodexProgressEntry[]? values)
    {
        if (values is null || values.Length == 0)
        {
            return Array.Empty<CodexProgressEntry>();
        }

        int validCount = 0;
        for (int index = 0; index < values.Length; index++)
        {
            CodexProgressEntry? value = values[index];
            if (value is not null && !string.IsNullOrWhiteSpace(value.EntryId))
            {
                values[validCount++] = value;
            }
        }

        Array.Resize(ref values, validCount);
        if (validCount == 0)
        {
            return Array.Empty<CodexProgressEntry>();
        }

        Array.Sort(values, static (left, right) =>
        {
            int result = string.CompareOrdinal(left.EntryId, right.EntryId);
            if (result != 0)
            {
                return result;
            }

            result = right.IsUnlocked.CompareTo(left.IsUnlocked);
            return result != 0 ? result : right.IsRead.CompareTo(left.IsRead);
        });
        int count = 0;
        for (int index = 0; index < values.Length; index++)
        {
            CodexProgressEntry value = values[index];
            if (count > 0 && string.Equals(values[count - 1].EntryId, value.EntryId, StringComparison.Ordinal))
            {
                continue;
            }

            values[count++] = value;
        }

        Array.Resize(ref values, count);
        return values;
    }
}
