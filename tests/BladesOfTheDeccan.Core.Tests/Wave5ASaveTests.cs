namespace BladesOfTheDeccan.Core.Tests;

using System;
using BladesOfTheDeccan.Core.Campaign;
using BladesOfTheDeccan.Core.Codex;
using BladesOfTheDeccan.Core.Save;
using Xunit;

public sealed class Wave5ASaveTests
{
    [Fact]
    public void SaveRoundTripIsDeterministicAndCoversEveryContract()
    {
        CampaignSaveData original = CampaignSaveData.CreateDefault();
        original.CurrentChapterId = "ch07_sinhagad";
        original.CurrentEraId = "era2_swarajya";
        original.CompletedChapterIds = new[] { "ch01_torna_rajgad", "ch01_torna_rajgad" };
        original.UnlockedChapterIds = new[] { "ch07_sinhagad", "ch01_torna_rajgad" };
        original.EquippedLoadout = new EquippedLoadout { WeaponId = "khanda", ArmorId = "char_aina" };
        original.ReplayMedals = new[]
        {
            new ReplayMedalRecord { MissionId = "ch01_torna_rajgad", Medal = ReplayMedal.IronWall },
            new ReplayMedalRecord { MissionId = "ch01_torna_rajgad", Medal = ReplayMedal.ShadowOfTheGhats },
        };
        original.CodexEntries = new[]
        {
            new CodexProgressEntry { EntryId = "mavla_squad", IsUnlocked = true, IsRead = true },
            new CodexProgressEntry { EntryId = "rajgad_foothills", IsUnlocked = true, IsRead = false },
        };
        original.DifficultyPresetId = "master_subedar";
        original.Settings = new PlayerSettings { InputDevice = "gamepad", SubtitleLanguage = "mr", SubtitlesEnabled = false };

        string first = CampaignSaveSerializer.Serialize(original);
        string second = CampaignSaveSerializer.Serialize(original);
        Assert.Equal(first, second);
        Assert.Contains("\"schemaVersion\":\"1.0.0\"", first, StringComparison.Ordinal);

        CampaignSaveData loaded = CampaignSaveSerializer.Deserialize(first);
        Assert.Equal("ch07_sinhagad", loaded.CurrentChapterId);
        Assert.Equal("khanda", loaded.EquippedLoadout.WeaponId);
        Assert.Equal("char_aina", loaded.EquippedLoadout.ArmorId);
        Assert.Equal(2, loaded.ReplayMedals.Length);
        Assert.True(loaded.CodexEntries[0].IsRead);
        Assert.False(loaded.CodexEntries[1].IsRead);
        Assert.Equal("gamepad", loaded.Settings.InputDevice);
        Assert.Equal("mr", loaded.Settings.SubtitleLanguage);
        Assert.False(loaded.Settings.SubtitlesEnabled);
        Assert.Equal(first, CampaignSaveSerializer.Serialize(loaded));
    }

    [Fact]
    public void CorruptSaveReturnsFreshDefaultInsteadOfThrowing()
    {
        CampaignSaveLoadResult result = CampaignSaveSerializer.Load("{ definitely not json");

        Assert.True(result.UsedFallback);
        Assert.Equal(SaveLoadStatus.Fallback, result.Status);
        Assert.Equal("ch01_torna_rajgad", result.Data.CurrentChapterId);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
        Assert.Throws<System.IO.InvalidDataException>(() => CampaignSaveSerializer.Deserialize("null"));
    }

    [Fact]
    public void MigrationHookSeamProducesCurrentSchema()
    {
        string oldJson = CampaignSaveSerializer.Serialize(CampaignSaveData.CreateDefault())
            .Replace("1.0.0", "0.9.0", StringComparison.Ordinal)
            .Replace("standard_mavla", "legacy_mavla", StringComparison.Ordinal);
        var migrator = new LegacyMigrator();

        CampaignSaveLoadResult result = CampaignSaveSerializer.Load(oldJson, new ISaveMigrator[] { migrator });

        Assert.Equal(SaveLoadStatus.Migrated, result.Status);
        Assert.Equal("standard_mavla", result.Data.DifficultyPresetId);
        Assert.Equal(1, migrator.Calls);
    }

    private sealed class LegacyMigrator : ISaveMigrator
    {
        public SaveVersion SourceVersion => new(0, 9, 0);

        public SaveVersion TargetVersion => SaveVersion.Current;

        public int Calls { get; private set; }

        public string Migrate(string payloadJson)
        {
            Calls++;
            return payloadJson.Replace("legacy_mavla", "standard_mavla", StringComparison.Ordinal);
        }
    }
}
