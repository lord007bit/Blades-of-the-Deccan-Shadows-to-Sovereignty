namespace BladesOfTheDeccan.Core.Cinematic;

/// <summary>Immutable cinematic event payload.</summary>
/// <param name="Kind">Event category.</param>
/// <param name="CueId">Stable beat identifier.</param>
/// <param name="AnimationCue">Optional animation cue.</param>
/// <param name="SubtitleLocalizationKey">Optional subtitle key.</param>
/// <param name="SpeakerTag">Optional speaker tag.</param>
/// <param name="AudioCue">Optional audio cue.</param>
public readonly record struct CinematicEvent(
    CinematicEventKind Kind,
    string? CueId,
    string? AnimationCue,
    string? SubtitleLocalizationKey,
    string? SpeakerTag,
    string? AudioCue
);
