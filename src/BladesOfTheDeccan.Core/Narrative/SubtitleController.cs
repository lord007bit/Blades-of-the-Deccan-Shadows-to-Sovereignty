namespace BladesOfTheDeccan.Core.Narrative;

using System;
using System.Collections.Generic;

/// <summary>Deterministic fixed-buffer subtitle cue scheduler.</summary>
public sealed class SubtitleController
{
    private readonly SubtitleCue[] _cues;
    private readonly SubtitleCue[] _due;
    private int _nextCue;
    private int _dueCount;
    private float _time;

    /// <summary>Creates a scheduler and orders cues by start time.</summary>
    /// <param name="cues">Subtitle cues.</param>
    public SubtitleController(IEnumerable<SubtitleCue> cues)
    {
        ArgumentNullException.ThrowIfNull(cues);
        _cues = new List<SubtitleCue>(cues).ToArray();
        Array.Sort(_cues, static (left, right) => left.StartSeconds.CompareTo(right.StartSeconds));
        _due = new SubtitleCue[Math.Max(1, _cues.Length)];
    }

    /// <summary>Gets the current schedule time.</summary>
    public float CurrentTime => _time;

    /// <summary>Advances time and queues every newly due cue in stable order.</summary>
    /// <param name="deltaSeconds">Non-negative elapsed seconds.</param>
    public void Advance(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        _time += deltaSeconds;
        while (_nextCue < _cues.Length && _cues[_nextCue].StartSeconds <= _time)
        {
            if (_dueCount < _due.Length)
            {
                _due[_dueCount++] = _cues[_nextCue];
            }

            _nextCue++;
        }
    }

    /// <summary>Drains due cues into caller-owned storage.</summary>
    /// <param name="destination">Destination cue span.</param>
    /// <returns>The number of cues copied.</returns>
    public int DrainDue(Span<SubtitleCue> destination)
    {
        int count = Math.Min(_dueCount, destination.Length);
        _due.AsSpan(0, count).CopyTo(destination);
        if (count < _dueCount)
        {
            _due.AsSpan(count, _dueCount - count).CopyTo(_due);
        }

        _dueCount -= count;
        return count;
    }

    /// <summary>Finds the cue active at the current time, if any.</summary>
    /// <returns>The active cue, or null.</returns>
    public SubtitleCue? ActiveCue
    {
        get
        {
            SubtitleCue? active = null;
            foreach (SubtitleCue cue in _cues)
            {
                if (cue.StartSeconds > _time)
                {
                    break;
                }

                if (_time < cue.StartSeconds + cue.DurationSeconds)
                {
                    active = cue;
                }
            }

            return active;
        }
    }

    /// <summary>Resets schedule time and queued cues.</summary>
    public void Reset()
    {
        _time = 0.0f;
        _nextCue = 0;
        _dueCount = 0;
    }

    /// <summary>Creates sample cinematic subtitle cues.</summary>
    /// <returns>Three cues with speaker tags and localization keys.</returns>
    public static SubtitleCue[] CreateDefaultCues() => new[]
    {
        new SubtitleCue(0.0f, 2.5f, "Mavla", "cinematic.rajgad.arrival"),
        new SubtitleCue(2.5f, 2.5f, "Shivaji Maharaj", "cinematic.rajgad.council"),
        new SubtitleCue(5.0f, 3.0f, "Mavla", "cinematic.rajgad.camp"),
    };
}
