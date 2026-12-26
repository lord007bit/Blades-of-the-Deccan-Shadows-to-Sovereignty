namespace BladesOfTheDeccan.Core.Campaign;

/// <summary>Immutable statistics used for deterministic mission debriefs.</summary>
public sealed record MissionStats
{
    /// <summary>Gets or initializes the stable mission identifier.</summary>
    public string MissionId { get; init; } = string.Empty;

    /// <summary>Gets or initializes the selected entry route.</summary>
    public string EntryRouteId { get; init; } = string.Empty;

    /// <summary>Gets or initializes the number of defeated enemies.</summary>
    public int EnemiesDefeated { get; init; }

    /// <summary>Gets or initializes damage taken.</summary>
    public float DamageTaken { get; init; }

    /// <summary>Gets or initializes successful parries.</summary>
    public int Parries { get; init; }

    /// <summary>Gets or initializes posture breaks suffered.</summary>
    public int PostureBreaks { get; init; }

    /// <summary>Gets or initializes stealth detections.</summary>
    public int StealthDetections { get; init; }

    /// <summary>Gets or initializes completion time in seconds.</summary>
    public float CompletionSeconds { get; init; }

    /// <summary>Gets or initializes whether the optional objective was completed.</summary>
    public bool OptionalObjectiveCompleted { get; init; }

    /// <summary>Gets or initializes whether the route was a stealth approach.</summary>
    public bool IsStealthApproach { get; init; }
}
