namespace BladesOfTheDeccan.Core.Narrative;

using System;

/// <summary>Immutable reactive Mavla squad bark definition.</summary>
public sealed record DiegeticBark
{
    /// <summary>Creates a bark definition.</summary>
    /// <param name="id">Stable bark identifier.</param>
    /// <param name="speakerTag">Speaker tag.</param>
    /// <param name="localizationKey">Stable localization key.</param>
    /// <param name="priority">Reactive priority.</param>
    /// <param name="cooldownSeconds">Minimum seconds between plays.</param>
    /// <param name="durationSeconds">HUD/spatial display duration.</param>
    public DiegeticBark(
        string id,
        string speakerTag,
        string localizationKey,
        BarkPriority priority,
        float cooldownSeconds,
        float durationSeconds
    )
    {
        Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException("A bark id is required.", nameof(id)) : id;
        SpeakerTag = string.IsNullOrWhiteSpace(speakerTag) ? throw new ArgumentException("A speaker tag is required.", nameof(speakerTag)) : speakerTag;
        LocalizationKey = string.IsNullOrWhiteSpace(localizationKey) ? throw new ArgumentException("A localization key is required.", nameof(localizationKey)) : localizationKey;
        if (!Enum.IsDefined(priority))
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        if (!float.IsFinite(cooldownSeconds) || cooldownSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(cooldownSeconds));
        }

        if (!float.IsFinite(durationSeconds) || durationSeconds <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        }

        Priority = priority;
        CooldownSeconds = cooldownSeconds;
        DurationSeconds = durationSeconds;
    }

    /// <summary>Gets the stable bark identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the speaker tag.</summary>
    public string SpeakerTag { get; }

    /// <summary>Gets the stable localization key.</summary>
    public string LocalizationKey { get; }

    /// <summary>Gets the reactive priority.</summary>
    public BarkPriority Priority { get; }

    /// <summary>Gets the per-bark cooldown.</summary>
    public float CooldownSeconds { get; }

    /// <summary>Gets the display duration.</summary>
    public float DurationSeconds { get; }
}
