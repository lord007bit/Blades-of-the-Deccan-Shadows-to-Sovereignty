namespace BladesOfTheDeccan.Core.Cinematic;

using System.Numerics;

/// <summary>Immutable camera-rail/crane shot and presentation tuning.</summary>
public sealed record CinematicShot
{
    /// <summary>Gets or initializes the stable shot identifier.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Gets or initializes the shot start time in seconds.</summary>
    public float StartSeconds { get; init; }

    /// <summary>Gets or initializes the shot duration in seconds.</summary>
    public float DurationSeconds { get; init; } = 1.0f;

    /// <summary>Gets or initializes the rail start position.</summary>
    public Vector3 CameraStart { get; init; }

    /// <summary>Gets or initializes the rail end position.</summary>
    public Vector3 CameraEnd { get; init; }

    /// <summary>Gets or initializes the look-at start target.</summary>
    public Vector3 LookAtStart { get; init; }

    /// <summary>Gets or initializes the look-at end target.</summary>
    public Vector3 LookAtEnd { get; init; }

    /// <summary>Gets or initializes depth-of-field blur at shot start.</summary>
    public float DepthOfFieldStart { get; init; }

    /// <summary>Gets or initializes depth-of-field blur at shot end.</summary>
    public float DepthOfFieldEnd { get; init; }

    /// <summary>Gets or initializes letterbox amount at shot start.</summary>
    public float LetterboxStart { get; init; } = 1.0f;

    /// <summary>Gets or initializes letterbox amount at shot end.</summary>
    public float LetterboxEnd { get; init; } = 1.0f;
}
