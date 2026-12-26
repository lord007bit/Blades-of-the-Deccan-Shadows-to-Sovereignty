namespace BladesOfTheDeccan.Core.Cinematic;

using System;
using System.Collections.Generic;
using System.Numerics;

/// <summary>Deterministic shot/beat timeline with allocation-free sampling.</summary>
public sealed class CinematicTimeline
{
    private readonly CinematicShot[] _shots;
    private readonly CinematicBeat[] _beats;

    /// <summary>Creates and validates a timeline.</summary>
    /// <param name="shots">Shot definitions.</param>
    /// <param name="beats">Optional beat definitions.</param>
    public CinematicTimeline(IEnumerable<CinematicShot> shots, IEnumerable<CinematicBeat>? beats = null)
    {
        ArgumentNullException.ThrowIfNull(shots);
        var shotList = new List<CinematicShot>(shots);
        if (shotList.Count == 0)
        {
            throw new ArgumentException("A cinematic needs at least one shot.", nameof(shots));
        }

        shotList.Sort(static (left, right) => left.StartSeconds.CompareTo(right.StartSeconds));
        _shots = shotList.ToArray();
        float previousEnd = 0.0f;
        for (int index = 0; index < _shots.Length; index++)
        {
            CinematicShot shot = _shots[index] ?? throw new ArgumentException("A shot cannot be null.", nameof(shots));
            ValidateShot(shot, index == 0 ? 0.0f : previousEnd);
            previousEnd = shot.StartSeconds + shot.DurationSeconds;
        }

        _beats = beats is null ? Array.Empty<CinematicBeat>() : new List<CinematicBeat>(beats).ToArray();
        Array.Sort(_beats, static (left, right) => left.TimeSeconds.CompareTo(right.TimeSeconds));
        foreach (CinematicBeat beat in _beats)
        {
            if (beat is null || string.IsNullOrWhiteSpace(beat.CueId) || !float.IsFinite(beat.TimeSeconds)
                || beat.TimeSeconds < 0.0f || beat.TimeSeconds > Duration)
            {
                throw new ArgumentException("A cinematic beat is invalid.", nameof(beats));
            }
        }
    }

    /// <summary>Gets the timeline duration in seconds.</summary>
    public float Duration => _shots[^1].StartSeconds + _shots[^1].DurationSeconds;

    /// <summary>Gets shot definitions in timeline order.</summary>
    public ReadOnlySpan<CinematicShot> Shots => _shots;

    /// <summary>Gets beat definitions in timeline order.</summary>
    public ReadOnlySpan<CinematicBeat> Beats => _beats;

    /// <summary>Samples camera, depth-of-field, and letterbox values.</summary>
    /// <param name="timeSeconds">Timeline time; values are clamped to the timeline.</param>
    /// <returns>An interpolated frame.</returns>
    public CinematicFrame Sample(float timeSeconds)
    {
        if (!float.IsFinite(timeSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(timeSeconds));
        }

        float time = Math.Clamp(timeSeconds, 0.0f, Duration);
        int shotIndex = _shots.Length - 1;
        for (int index = 0; index < _shots.Length; index++)
        {
            if (time <= _shots[index].StartSeconds + _shots[index].DurationSeconds)
            {
                shotIndex = index;
                break;
            }
        }

        CinematicShot shot = _shots[shotIndex];
        float end = shot.StartSeconds + shot.DurationSeconds;
        float amount = time <= shot.StartSeconds ? 0.0f : Math.Clamp((time - shot.StartSeconds) / shot.DurationSeconds, 0.0f, 1.0f);
        if (time >= end)
        {
            amount = 1.0f;
        }

        return new CinematicFrame(
            Vector3.Lerp(shot.CameraStart, shot.CameraEnd, amount),
            Vector3.Lerp(shot.LookAtStart, shot.LookAtEnd, amount),
            shot.DepthOfFieldStart + ((shot.DepthOfFieldEnd - shot.DepthOfFieldStart) * amount),
            shot.LetterboxStart + ((shot.LetterboxEnd - shot.LetterboxStart) * amount),
            shotIndex,
            time >= Duration
        );
    }

    /// <summary>Creates a compact two-shot Rajgad arrival cinematic.</summary>
    /// <returns>A self-contained procedural timeline.</returns>
    public static CinematicTimeline CreateDefault() => new(
        new[]
        {
            new CinematicShot
            {
                Id = "rajgad_arrival",
                StartSeconds = 0.0f,
                DurationSeconds = 4.0f,
                CameraStart = new Vector3(7.0f, 4.0f, 9.0f),
                CameraEnd = new Vector3(3.0f, 2.5f, 5.0f),
                LookAtStart = new Vector3(0.0f, 1.0f, 0.0f),
                LookAtEnd = new Vector3(0.0f, 1.2f, 0.0f),
                DepthOfFieldStart = 0.05f,
                DepthOfFieldEnd = 0.18f,
                LetterboxStart = 0.0f,
                LetterboxEnd = 1.0f,
            },
            new CinematicShot
            {
                Id = "war_camp_reveal",
                StartSeconds = 4.0f,
                DurationSeconds = 4.0f,
                CameraStart = new Vector3(3.0f, 2.5f, 5.0f),
                CameraEnd = new Vector3(-3.0f, 3.5f, 7.0f),
                LookAtStart = new Vector3(0.0f, 1.2f, 0.0f),
                LookAtEnd = new Vector3(0.0f, 0.8f, 0.0f),
                DepthOfFieldStart = 0.18f,
                DepthOfFieldEnd = 0.08f,
                LetterboxStart = 1.0f,
                LetterboxEnd = 0.65f,
            },
        },
        new[]
        {
            new CinematicBeat { TimeSeconds = 0.0f, CueId = "arrival", AnimationCue = "arrival", SubtitleLocalizationKey = "cinematic.rajgad.arrival", SpeakerTag = "Mavla", AudioCue = "shankha" },
            new CinematicBeat { TimeSeconds = 4.0f, CueId = "camp", AnimationCue = "camp_reveal", SubtitleLocalizationKey = "cinematic.rajgad.camp", SpeakerTag = "Mavla", AudioCue = "tutari" },
        }
    );

    private static void ValidateShot(CinematicShot shot, float earliestStart)
    {
        if (string.IsNullOrWhiteSpace(shot.Id) || !float.IsFinite(shot.StartSeconds)
            || !float.IsFinite(shot.DurationSeconds) || shot.DurationSeconds <= 0.0f
            || shot.StartSeconds < earliestStart
            || !IsFinite(shot.CameraStart) || !IsFinite(shot.CameraEnd)
            || !IsFinite(shot.LookAtStart) || !IsFinite(shot.LookAtEnd)
            || !IsUnitInterval(shot.DepthOfFieldStart) || !IsUnitInterval(shot.DepthOfFieldEnd)
            || !IsUnitInterval(shot.LetterboxStart) || !IsUnitInterval(shot.LetterboxEnd))
        {
            throw new ArgumentException("A cinematic shot is invalid or overlaps another shot.", nameof(shot));
        }
    }

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);

    private static bool IsUnitInterval(float value) => float.IsFinite(value) && value >= 0.0f && value <= 1.0f;
}
