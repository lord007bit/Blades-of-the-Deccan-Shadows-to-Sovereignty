namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Immutable squad-unit tuning data consumed by Core squad rules.</summary>
/// <param name="Id">Stable squad-unit identifier.</param>
/// <param name="MaxCount">Maximum number of units in the formation.</param>
/// <param name="MoveSpeedMetersPerSecond">Formation movement speed in meters per second.</param>
/// <param name="NoiseRadiusMeters">Sound radius emitted by the formation.</param>
public readonly record struct SquadUnitContract(
    string Id,
    int MaxCount,
    float MoveSpeedMetersPerSecond,
    float NoiseRadiusMeters
);

/// <summary>Immutable difficulty tuning data consumed by Core rules.</summary>
/// <param name="Id">Stable difficulty preset identifier.</param>
/// <param name="ParryWindowSeconds">Timing window for a successful parry.</param>
/// <param name="EnemyAggression">Enemy aggression multiplier.</param>
/// <param name="DamageMultiplier">Damage multiplier applied to incoming attacks.</param>
public readonly record struct DifficultyPresetContract(
    string Id,
    float ParryWindowSeconds,
    float EnemyAggression,
    float DamageMultiplier
);

/// <summary>Immutable campaign manifest data for launch chapters and expansion slots.</summary>
/// <param name="Id">Stable mission identifier.</param>
/// <param name="ChapterNumber">One-based campaign chapter number.</param>
/// <param name="Era">Campaign era identifier.</param>
/// <param name="Title">Localized-or-stable mission title.</param>
/// <param name="IsLaunchChapter">Whether the chapter is in the initial two-chapter launch.</param>
/// <param name="IsExpansionSlot">Whether the chapter is reserved for a future expansion.</param>
public readonly record struct MissionManifestContract(
    string Id,
    int ChapterNumber,
    string Era,
    string Title,
    bool IsLaunchChapter,
    bool IsExpansionSlot
);
