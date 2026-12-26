namespace BladesOfTheDeccan.Core.Narrative;

using System;

/// <summary>Immutable subtitle cue with speaker and localization metadata.</summary>
public sealed record SubtitleCue
{
    /// <summary>Creates a subtitle cue.</summary>
    /// <param name="startSeconds">Cue start time.</param>
    /// <param name="durationSeconds">Cue display duration.</param>
    /// <param name="speakerTag">Speaker tag shown with the line.</param>
    /// <param name="localizationKey">Stable localization key.</param>
    public SubtitleCue(float startSeconds, float durationSeconds, string speakerTag, string localizationKey)
    {
        if (!float.IsFinite(startSeconds) || startSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(startSeconds));
        }

        if (!float.IsFinite(durationSeconds) || durationSeconds <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        }

        SpeakerTag = string.IsNullOrWhiteSpace(speakerTag) ? throw new ArgumentException("A speaker tag is required.", nameof(speakerTag)) : speakerTag;
        LocalizationKey = string.IsNullOrWhiteSpace(localizationKey) ? throw new ArgumentException("A localization key is required.", nameof(localizationKey)) : localizationKey;
        StartSeconds = startSeconds;
        DurationSeconds = durationSeconds;
    }

    /// <summary>Gets the cue start time.</summary>
    public float StartSeconds { get; }

    /// <summary>Gets the cue display duration.</summary>
    public float DurationSeconds { get; }

    /// <summary>Gets the speaker tag.</summary>
    public string SpeakerTag { get; }

    /// <summary>Gets the stable localization key.</summary>
    public string LocalizationKey { get; }
}
