namespace BladesOfTheDeccan.Core.Contracts;

using System;

/// <summary>Immutable data-driven difficulty tuning consumed by Core rules.</summary>
/// <param name="Id">Stable difficulty preset identifier.</param>
/// <param name="ParryWindowSeconds">Base timing window for a successful parry.</param>
/// <param name="EnemyAggression">Enemy aggression multiplier.</param>
/// <param name="DamageMultiplier">Damage multiplier applied to incoming attacks.</param>
public readonly record struct DifficultyPresetContract(
    string Id,
    float ParryWindowSeconds,
    float EnemyAggression,
    float DamageMultiplier
)
{
    /// <summary>Gets the human-readable preset name.</summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Gets the incoming posture-pressure multiplier.</summary>
    public float PostureMultiplier { get; init; } = 1.0f;

    /// <summary>Gets the parry-window multiplier.</summary>
    public float ParryWindowMultiplier { get; init; } = 1.0f;

    /// <summary>Gets the enemy telegraph-window multiplier.</summary>
    public float TelegraphWindowMultiplier { get; init; } = 1.0f;

    /// <summary>Gets the stealth-perception-rate multiplier.</summary>
    public float StealthPerceptionMultiplier { get; init; } = 1.0f;

    /// <summary>Scales incoming damage using this preset.</summary>
    /// <param name="baseDamage">Unscaled damage.</param>
    /// <returns>Scaled, finite damage.</returns>
    public float ScaleDamage(float baseDamage) => Scale(baseDamage, DamageMultiplier, nameof(baseDamage));

    /// <summary>Scales incoming posture pressure using this preset.</summary>
    /// <param name="basePosture">Unscaled posture pressure.</param>
    /// <returns>Scaled posture pressure.</returns>
    public float ScalePosture(float basePosture) => Scale(basePosture, PostureMultiplier, nameof(basePosture));

    /// <summary>Scales a parry window using this preset.</summary>
    /// <param name="baseWindowSeconds">Unscaled window in seconds.</param>
    /// <returns>Scaled window in seconds.</returns>
    public float ScaleParryWindow(float baseWindowSeconds) => Scale(baseWindowSeconds, ParryWindowMultiplier, nameof(baseWindowSeconds));

    /// <summary>Scales an enemy telegraph window using this preset.</summary>
    /// <param name="baseWindowSeconds">Unscaled window in seconds.</param>
    /// <returns>Scaled window in seconds.</returns>
    public float ScaleTelegraphWindow(float baseWindowSeconds) => Scale(baseWindowSeconds, TelegraphWindowMultiplier, nameof(baseWindowSeconds));

    /// <summary>Scales a stealth perception rate using this preset.</summary>
    /// <param name="baseRate">Unscaled perception rate.</param>
    /// <returns>Scaled perception rate.</returns>
    public float ScalePerceptionRate(float baseRate) => Scale(baseRate, StealthPerceptionMultiplier, nameof(baseRate));

    private static float Scale(float value, float multiplier, string parameterName)
    {
        if (!float.IsFinite(value) || value < 0.0f)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }

        if (!float.IsFinite(multiplier) || multiplier < 0.0f)
        {
            throw new InvalidOperationException("Difficulty multipliers must be finite and non-negative.");
        }

        return value * multiplier;
    }
}
