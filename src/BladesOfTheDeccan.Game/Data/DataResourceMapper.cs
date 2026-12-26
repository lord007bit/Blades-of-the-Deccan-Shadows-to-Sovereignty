namespace BladesOfTheDeccan.Game.Data;

using System;
using BladesOfTheDeccan.Core.Contracts;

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
        );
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
