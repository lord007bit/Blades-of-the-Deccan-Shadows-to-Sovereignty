namespace BladesOfTheDeccan.Core.Cinematic;

/// <summary>Immutable timeline beat for animation, subtitles, and audio cues.</summary>
public sealed record CinematicBeat
{
    /// <summary>Gets or initializes the beat time in seconds.</summary>
    public float TimeSeconds { get; init; }

    /// <summary>Gets or initializes the stable beat identifier.</summary>
    public string CueId { get; init; } = string.Empty;

    /// <summary>Gets or initializes an optional AnimationPlayer cue.</summary>
    public string? AnimationCue { get; init; }

    /// <summary>Gets or initializes an optional subtitle localization key.</summary>
    public string? SubtitleLocalizationKey { get; init; }

    /// <summary>Gets or initializes an optional speaker tag.</summary>
    public string? SpeakerTag { get; init; }

    /// <summary>Gets or initializes an optional soundscape cue identifier.</summary>
    public string? AudioCue { get; init; }
}
