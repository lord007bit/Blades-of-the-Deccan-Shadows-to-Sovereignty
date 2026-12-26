namespace BladesOfTheDeccan.Game.Tests;

using System;
using BladesOfTheDeccan.Core.Campaign;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Codex;
using BladesOfTheDeccan.Core.Save;
using BladesOfTheDeccan.Game.Audio;
using BladesOfTheDeccan.Game.Cinematic;
using BladesOfTheDeccan.Game.Data;
using BladesOfTheDeccan.Game.Save;
using BladesOfTheDeccan.Game.UI;
using Chickensoft.GoDotTest;
using Godot;

public sealed class Wave5ASmokeTest : TestClass
{
    public Wave5ASmokeTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void Wave5AResourcesMapToCoreContracts()
    {
        string sceneName = TestScene.Name;
        string[] difficultyPaths =
        {
            "res://Data/Resources/difficulty_story.tres",
            "res://Data/Resources/difficulty_mavla.tres",
            "res://Data/Resources/difficulty_swarajya.tres",
        };
        string[] expectedIds = { "story_scout", "standard_mavla", "master_subedar" };
        for (int index = 0; index < difficultyPaths.Length; index++)
        {
            DifficultyPreset? resource = GD.Load<DifficultyPreset>(difficultyPaths[index]);
            if (resource is null)
            {
                throw new InvalidOperationException($"Missing difficulty resource {difficultyPaths[index]} in {sceneName}.");
            }

            DifficultyPresetContract contract = DataResourceMapper.ToContract(resource);
            if (!string.Equals(contract.Id, expectedIds[index], StringComparison.Ordinal)
                || contract.PostureMultiplier <= 0.0f || contract.StealthPerceptionMultiplier <= 0.0f)
            {
                throw new InvalidOperationException($"Incomplete difficulty contract {contract.Id}.");
            }
        }

        ArmorData? armor = GD.Load<ArmorData>("res://Data/Resources/armor_mavla_cloth.tres");
        HubDefinitionData? hub = GD.Load<HubDefinitionData>("res://Data/Resources/hub_rajgad_war_camp.tres");
        CodexEntryData? codex = GD.Load<CodexEntryData>("res://Data/Resources/codex_rajgad_foothills.tres");
        if (armor is null || hub is null || codex is null)
        {
            throw new InvalidOperationException("Wave 5A armor, hub, or Codex resource is missing.");
        }

        ArmorContract armorContract = DataResourceMapper.ToContract(armor);
        HubDefinition hubContract = DataResourceMapper.ToHubDefinition(hub);
        HistoricalCodexEntry codexContract = DataResourceMapper.ToCodexEntry(codex);
        if (!string.Equals(armorContract.Id, "mavla_cloth", StringComparison.Ordinal)
            || hubContract.Stations.Count != 4
            || !string.Equals(codexContract.Id, "rajgad_foothills", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Wave 5A resource mapping failed.");
        }

        MissionManifest? chapter = GD.Load<MissionManifest>("res://Data/Resources/mission_ch07_sinhagad.tres");
        if (chapter is null || DataResourceMapper.ToChapterDefinition(chapter).IsContentAvailable)
        {
            throw new InvalidOperationException("Chapter 7 must remain a reserved metadata slot.");
        }
    }

    [Test]
    public void Wave5ASaveAdapterRoundTripsAndFallsBack()
    {
        const string path = "user://wave5a_smoke_save.json";
        var adapter = new SavePersistenceAdapter(path);
        adapter.DeleteSave();
        try
        {
            CampaignSaveData data = CampaignSaveData.CreateDefault();
            data.DifficultyPresetId = "master_subedar";
            if (!adapter.Save(data))
            {
                throw new InvalidOperationException($"Save failed in {TestScene.Name}: {adapter.LastError}");
            }

            CampaignSaveLoadResult loaded = adapter.LoadOrCreate();
            if (loaded.UsedFallback || !string.Equals(loaded.Data.DifficultyPresetId, "master_subedar", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Save adapter round-trip failed.");
            }

            using (FileAccess? file = FileAccess.Open(path, FileAccess.ModeFlags.Write))
            {
                file?.StoreString("not json");
            }

            CampaignSaveLoadResult recovered = adapter.LoadOrCreate();
            if (!recovered.UsedFallback || !string.Equals(recovered.Data.CurrentChapterId, "ch01_torna_rajgad", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Corrupt save did not use the default fallback.");
            }
        }
        finally
        {
            adapter.DeleteSave();
        }
    }

    [Test]
    public void Wave5AUiAndAudioBridgesAreLifecycleSafe()
    {
        long before = OrphanCount();
        var ui = new Wave5AUiBridge();
        var audio = new Wave5ASoundscapeController();
        TestScene.AddChild(ui);
        TestScene.AddChild(audio);
        try
        {
            ui.ShowSubtitle("cinematic.rajgad.arrival", "Mavla");
            if (ui.SubtitlePanel?.Visible != true)
            {
                throw new InvalidOperationException("Subtitle bridge did not show a line.");
            }

            ui.ShowSpatialBark("mavla_archers", Vector3.Zero);
            if (ui.SpatialBark?.Visible != true || !ui.OpenCodex("rajgad_foothills") || ui.CodexPanel?.Visible != true)
            {
                throw new InvalidOperationException("Bark or Codex bridge smoke check failed.");
            }

            audio.SetState(BladesOfTheDeccan.Core.Audio.SoundscapeState.Skirmish);
            if (audio.Soundscape.State != BladesOfTheDeccan.Core.Audio.SoundscapeState.Skirmish
                || !audio.TriggerCue("tutari"))
            {
                throw new InvalidOperationException("Adaptive audio bridge smoke check failed.");
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread();
            ui._PhysicsProcess(0.016);
            audio._PhysicsProcess(0.016);
            if (GC.GetAllocatedBytesForCurrentThread() != allocated)
            {
                throw new InvalidOperationException("Wave 5A physics callbacks allocated managed memory.");
            }
        }
        finally
        {
            ui.Free();
            audio.Free();
        }

        AssertNoOrphanGrowth(before);
    }

    [Test]
    public void Wave5ACinematicDirectorSkipsAndHandsOffSafely()
    {
        long before = OrphanCount();
        var director = new CinematicDirector { AutoPlay = false };
        TestScene.AddChild(director);
        try
        {
            director.Play();
            if (!director.IsPlaying || director.GetNodeOrNull("CinematicCamera") is null
                || director.GetNodeOrNull("CinematicLetterbox") is null)
            {
                throw new InvalidOperationException("Cinematic presentation was not built.");
            }

            director.Skip();
            if (director.IsPlaying)
            {
                throw new InvalidOperationException("Cinematic skip did not finish playback.");
            }
        }
        finally
        {
            director.Free();
        }

        AssertNoOrphanGrowth(before);
    }

    private static long OrphanCount() => (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);

    private static void AssertNoOrphanGrowth(long before)
    {
        long after = OrphanCount();
        if (after != before)
        {
            throw new InvalidOperationException($"Orphan node count changed from {before} to {after}.");
        }
    }
}
