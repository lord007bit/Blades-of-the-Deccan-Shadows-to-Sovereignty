namespace BladesOfTheDeccan.Game.Save;

using System;
using BladesOfTheDeccan.Core.Save;
using Godot;

/// <summary>Safe atomic JSON persistence under Godot's user:// directory.</summary>
public sealed class SavePersistenceAdapter
{
    /// <summary>Creates an adapter for a user:// save path.</summary>
    /// <param name="savePath">Destination path; must use user://.</param>
    public SavePersistenceAdapter(string savePath = "user://wave5a_campaign_save.json")
    {
        if (!savePath.StartsWith("user://", StringComparison.Ordinal))
        {
            throw new ArgumentException("Save persistence requires a user:// path.", nameof(savePath));
        }

        SavePath = savePath;
    }

    /// <summary>Gets the destination path.</summary>
    public string SavePath { get; }

    /// <summary>Gets the latest load status.</summary>
    public SaveLoadStatus LastLoadStatus { get; private set; } = SaveLoadStatus.Loaded;

    /// <summary>Gets the latest persistence diagnostic.</summary>
    public string? LastError { get; private set; }

    /// <summary>Loads the save or returns a fresh default when no file exists.</summary>
    /// <returns>The loaded or fallback result.</returns>
    public CampaignSaveLoadResult LoadOrCreate()
    {
        if (!FileAccess.FileExists(SavePath))
        {
            LastLoadStatus = SaveLoadStatus.Loaded;
            LastError = null;
            return new CampaignSaveLoadResult(CampaignSaveData.CreateDefault().Normalize(), LastLoadStatus, null);
        }

        CampaignSaveLoadResult result = CampaignSaveSerializer.Load(FileAccess.GetFileAsString(SavePath));
        LastLoadStatus = result.Status;
        LastError = result.Error;
        return result;
    }

    /// <summary>Writes and atomically replaces the save, retaining a rollback backup on failure.</summary>
    /// <param name="data">Campaign payload to serialize.</param>
    /// <returns>True only when the destination was replaced successfully.</returns>
    public bool Save(CampaignSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        string temporaryPath = SavePath + ".tmp";
        string backupPath = SavePath + ".bak";
        string json = CampaignSaveSerializer.Serialize(data);
        if (!WriteTemporary(temporaryPath, json))
        {
            return false;
        }

        bool hadDestination = FileAccess.FileExists(SavePath);
        if (hadDestination)
        {
            Error backupError = Rename(SavePath, backupPath);
            if (backupError != Error.Ok)
            {
                LastError = $"Unable to create save backup: {backupError}";
                Remove(temporaryPath);
                return false;
            }
        }

        Error moveError = Rename(temporaryPath, SavePath);
        if (moveError != Error.Ok)
        {
            LastError = $"Unable to replace save: {moveError}";
            Remove(temporaryPath);
            if (hadDestination)
            {
                _ = Rename(backupPath, SavePath);
            }

            return false;
        }

        if (hadDestination)
        {
            Remove(backupPath);
        }

        LastError = null;
        return true;
    }

    /// <summary>Removes save, temporary, and backup files for deterministic tests.</summary>
    public void DeleteSave()
    {
        Remove(SavePath);
        Remove(SavePath + ".tmp");
        Remove(SavePath + ".bak");
        LastError = null;
    }

    private static bool WriteTemporary(string path, string json)
    {
        FileAccess? file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (file is null)
        {
            return false;
        }

        using (file)
        {
            if (!file.StoreString(json))
            {
                return false;
            }

            file.Flush();
        }

        return true;
    }

    private static Error Rename(string from, string to) =>
        DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(from), ProjectSettings.GlobalizePath(to));

    private static void Remove(string path)
    {
        if (FileAccess.FileExists(path))
        {
            _ = DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
        }
    }
}
