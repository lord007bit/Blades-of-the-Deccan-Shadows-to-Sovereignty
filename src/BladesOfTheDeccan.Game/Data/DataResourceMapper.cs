namespace BladesOfTheDeccan.Game.Data;

using System;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Campaign;
using BladesOfTheDeccan.Core.Codex;

public static class DataResourceMapper
{
    public static WeaponContract ToContract(WeaponData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new WeaponContract(
            data.Id,
            data.Damage,
            data.ReachMeters,
            data.WindupSeconds,
            data.ActiveSeconds,
            data.RecoverySeconds,
            data.PostureDamage
        ) with
        {
            BlockStability = data.BlockStability,
            ParryWindowSeconds = data.ParryWindowSeconds,
            MomentumDamageScale = data.MomentumDamageScale,
            MomentumPostureScale = data.MomentumPostureScale,
        };
    }

    public static AttackMoveContract ToContract(AttackMoveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new AttackMoveContract(
            data.Id,
            ParseDirection(data.Direction),
            data.DamageMultiplier,
            data.PostureMultiplier,
            data.IsParryable,
            data.IsBlockable
        ) with
        {
            WindupSeconds = data.WindupSeconds,
            ActiveSeconds = data.ActiveSeconds,
            RecoverySeconds = data.RecoverySeconds,
            HitstopSeconds = data.HitstopSeconds,
            IsBlock = data.IsBlock,
        };
    }

    public static EnemyArchetypeContract ToContract(EnemyArchetype data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new EnemyArchetypeContract(
            data.Id,
            data.MaxHealth,
            data.Damage,
            data.DetectionRadiusMeters,
            data.HearingRadiusMeters,
            data.Aggression
        );
    }

    public static SquadUnitContract ToContract(SquadUnitData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new SquadUnitContract(
            data.Id,
            data.MaxCount,
            data.MoveSpeedMetersPerSecond,
            data.NoiseRadiusMeters
        );
    }

    public static DifficultyPresetContract ToContract(DifficultyPreset data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new DifficultyPresetContract(
            data.Id,
            data.ParryWindowSeconds,
            data.EnemyAggression,
            data.DamageMultiplier
        )
        {
            DisplayName = data.DisplayName,
            PostureMultiplier = data.PostureMultiplier,
            ParryWindowMultiplier = data.ParryWindowMultiplier,
            TelegraphWindowMultiplier = data.TelegraphWindowMultiplier,
            StealthPerceptionMultiplier = data.StealthPerceptionMultiplier,
        };
    }

    public static MissionManifestContract ToContract(MissionManifest data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new MissionManifestContract(
            data.Id,
            data.ChapterNumber,
            data.Era,
            data.Title,
            data.IsLaunchChapter,
            data.IsExpansionSlot
        );
    }

    public static ArmorContract ToContract(ArmorData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new ArmorContract(
            data.Id,
            data.DamageResistance,
            data.StealthNoiseMultiplier,
            data.MoveSpeedMultiplier
        );
    }

    public static ChapterDefinition ToChapterDefinition(MissionManifest data)
    {
        ArgumentNullException.ThrowIfNull(data);
        string[] routes = new string[data.EntryRouteIds.Length];
        for (int index = 0; index < routes.Length; index++)
        {
            routes[index] = data.EntryRouteIds[index];
        }

        return new ChapterDefinition(
            data.Id,
            data.ChapterNumber,
            string.IsNullOrWhiteSpace(data.EraId) ? data.Era : data.EraId,
            data.Title,
            routes,
            data.IsContentAvailable,
            data.IsExpansionSlot
        );
    }

    public static HubDefinition ToHubDefinition(HubDefinitionData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.StationIds.Length != data.StationNames.Length
            || data.StationIds.Length != data.StationAssetPaths.Length)
        {
            throw new InvalidOperationException("Hub station metadata arrays must have equal lengths.");
        }

        var stations = new HubStationDefinition[data.StationIds.Length];
        for (int index = 0; index < stations.Length; index++)
        {
            stations[index] = new HubStationDefinition(
                data.StationIds[index],
                data.StationNames[index],
                data.StationAssetPaths[index]
            );
        }

        return new HubDefinition(data.Id, data.DisplayName, stations);
    }

    public static HistoricalCodexEntry ToCodexEntry(CodexEntryData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new HistoricalCodexEntry(
            data.Id,
            data.Title,
            data.Category,
            data.BodyLocalizationKey,
            data.UnlockChapterId,
            data.IsInitiallyUnlocked
        );
    }

    private static CombatDirection ParseDirection(string value)
    {
        if (Enum.TryParse(value, true, out CombatDirection direction)
            && Enum.IsDefined(direction))
        {
            return direction;
        }

        throw new InvalidOperationException($"Unknown combat direction: {value}");
    }
}
