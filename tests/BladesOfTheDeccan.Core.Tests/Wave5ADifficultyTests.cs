namespace BladesOfTheDeccan.Core.Tests;

using System;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Difficulty;
using Xunit;

public sealed class Wave5ADifficultyTests
{
    [Fact]
    public void ThreePresetsScaleAllRequestedCombatAndStealthValues()
    {
        DifficultyPresetContract[] presets = DifficultyPresetCatalog.CreateDefaults();
        Assert.Equal(3, presets.Length);
        Assert.Equal("Story / Scout", presets[0].DisplayName);
        Assert.Equal("Standard / Mavla", presets[1].DisplayName);
        Assert.Equal("Master / Subedar", presets[2].DisplayName);

        DifficultyPresetContract story = presets[0];
        DifficultyPresetContract master = presets[2];
        Assert.True(story.ScaleDamage(100.0f) < 100.0f);
        Assert.True(master.ScaleDamage(100.0f) > 100.0f);
        Assert.True(master.ScalePosture(100.0f) > 100.0f);
        Assert.True(story.ScaleParryWindow(0.18f) > 0.18f);
        Assert.True(master.ScaleParryWindow(0.18f) < 0.18f);
        Assert.True(master.ScaleTelegraphWindow(1.0f) < 1.0f);
        Assert.True(master.ScalePerceptionRate(1.0f) > 1.0f);
    }

    [Fact]
    public void LegacyIdsRemainReadableAndInvalidNumbersAreRejected()
    {
        Assert.Equal(DifficultyPresetCatalog.StoryScoutId, DifficultyPresetCatalog.FindDefault("story")?.Id);
        Assert.Equal(DifficultyPresetCatalog.StandardMavlaId, DifficultyPresetCatalog.FindDefault("mavla")?.Id);
        Assert.Equal(DifficultyPresetCatalog.MasterSubedarId, DifficultyPresetCatalog.FindDefault("swarajya")?.Id);
        Assert.Throws<ArgumentOutOfRangeException>(() => DifficultyPresetCatalog.CreateDefaults()[0].ScaleDamage(-1.0f));
    }
}
