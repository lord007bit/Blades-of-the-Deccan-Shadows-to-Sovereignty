namespace BladesOfTheDeccan.Core.Save;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>Deterministic versioned JSON serialization with migration and fallback.</summary>
public static class CampaignSaveSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    /// <summary>Gets the schema version emitted by this serializer.</summary>
    public static SaveVersion CurrentVersion => SaveVersion.Current;

    /// <summary>Serializes a campaign save with stable property and collection ordering.</summary>
    /// <param name="data">Campaign payload.</param>
    /// <returns>Deterministic UTF-8 JSON text.</returns>
    public static string Serialize(CampaignSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        data.Normalize();
        var document = new SaveDocument
        {
            SchemaVersion = FormatVersion(CurrentVersion),
            Payload = data,
        };
        return JsonSerializer.Serialize(document, JsonOptions);
    }

    /// <summary>Loads a save, applying registered migration hooks when needed.</summary>
    /// <param name="json">Versioned JSON text; null, empty, and corrupt input use fallback.</param>
    /// <param name="migrators">Optional ordered migration-hook seam.</param>
    /// <returns>A loaded, migrated, or fallback result.</returns>
    public static CampaignSaveLoadResult Load(
        string? json,
        IEnumerable<ISaveMigrator>? migrators = null
    )
    {
        try
        {
            return LoadDocument(json, migrators);
        }
        catch (Exception exception) when (exception is JsonException
            or FormatException
            or InvalidOperationException
            or ArgumentException
            or NotSupportedException
            or OverflowException)
        {
            return new CampaignSaveLoadResult(
                CampaignSaveData.CreateDefault().Normalize(),
                SaveLoadStatus.Fallback,
                exception.Message
            );
        }
    }

    /// <summary>Strictly deserializes a save and throws when recovery is required.</summary>
    /// <param name="json">Versioned JSON text.</param>
    /// <param name="migrators">Optional migration hooks.</param>
    /// <returns>The normalized campaign payload.</returns>
    /// <exception cref="InvalidDataException">The input could not be loaded safely.</exception>
    public static CampaignSaveData Deserialize(
        string json,
        IEnumerable<ISaveMigrator>? migrators = null
    )
    {
        CampaignSaveLoadResult result = Load(json, migrators);
        if (result.UsedFallback)
        {
            throw new InvalidDataException(result.Error ?? "The save could not be loaded.");
        }

        return result.Data;
    }

    private static CampaignSaveLoadResult LoadDocument(
        string? json,
        IEnumerable<ISaveMigrator>? migrators
    )
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new JsonException("The save file is empty.");
        }

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The save root must be an object.");
        }

        SaveVersion sourceVersion = ReadVersion(root);
        if (!root.TryGetProperty("payload", out JsonElement payloadElement))
        {
            throw new JsonException("The save payload is missing.");
        }

        List<ISaveMigrator> hooks = migrators is null
            ? new List<ISaveMigrator>()
            : new List<ISaveMigrator>(migrators);
        string payloadJson = MigratePayload(payloadElement.GetRawText(), sourceVersion, hooks, out int migrationCount);
        CampaignSaveData? data = JsonSerializer.Deserialize<CampaignSaveData>(payloadJson, JsonOptions)
            ?? throw new JsonException("The save payload is null.");
        data.Normalize();
        return new CampaignSaveLoadResult(
            data,
            migrationCount == 0 ? SaveLoadStatus.Loaded : SaveLoadStatus.Migrated,
            null
        );
    }

    private static string MigratePayload(
        string payloadJson,
        SaveVersion sourceVersion,
        List<ISaveMigrator> hooks,
        out int migrationCount
    )
    {
        SaveVersion version = sourceVersion;
        migrationCount = 0;
        while (version != CurrentVersion)
        {
            ISaveMigrator? hook = FindHook(hooks, version);
            if (hook is null)
            {
                throw new JsonException($"No migration hook for schema {FormatVersion(version)}.");
            }

            payloadJson = hook.Migrate(payloadJson)
                ?? throw new JsonException("A migration hook returned null.");
            version = hook.TargetVersion;
            migrationCount++;
            if (migrationCount > 32)
            {
                throw new JsonException("The save migration chain is too long or cyclic.");
            }
        }

        return payloadJson;
    }

    private static ISaveMigrator? FindHook(List<ISaveMigrator> hooks, SaveVersion version)
    {
        foreach (ISaveMigrator candidate in hooks)
        {
            if (candidate is not null && candidate.SourceVersion == version)
            {
                return candidate;
            }
        }

        return null;
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = false,
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false));
        return options;
    }

    private static SaveVersion ReadVersion(JsonElement root)
    {
        if (!root.TryGetProperty("schemaVersion", out JsonElement element))
        {
            throw new JsonException("The schema version is missing.");
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            return ParseVersion(element.GetString());
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            int major = ReadInt32(element, "major");
            int minor = ReadInt32(element, "minor");
            int patch = ReadInt32(element, "patch");
            return new SaveVersion(major, minor, patch);
        }

        throw new JsonException("The schema version has an invalid format.");
    }

    private static int ReadInt32(JsonElement element, string name)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)
                && property.Value.TryGetInt32(out int value))
            {
                return value;
            }
        }

        throw new JsonException($"The schema version is missing {name}.");
    }

    private static SaveVersion ParseVersion(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new JsonException("The schema version is empty.");
        }

        string[] parts = text.Split('.');
        if (parts.Length != 3
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int patch))
        {
            throw new JsonException("The schema version must use major.minor.patch format.");
        }

        return new SaveVersion(major, minor, patch);
    }

    private static string FormatVersion(SaveVersion version) =>
        string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}", version.Major, version.Minor, version.Patch);

    private sealed class SaveDocument
    {
        public string SchemaVersion { get; set; } = "1.0.0";

        public CampaignSaveData Payload { get; set; } = CampaignSaveData.CreateDefault();
    }
}
