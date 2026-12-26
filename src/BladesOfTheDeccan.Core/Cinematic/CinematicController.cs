namespace BladesOfTheDeccan.Core.Cinematic;

using System;

/// <summary>Deterministic play, pause, skip, beat, and completion controller.</summary>
public sealed class CinematicController
{
    private readonly CinematicTimeline _timeline;
    private readonly CinematicEvent[] _events;
    private float _time;
    private int _nextBeat;
    private bool _completionQueued;

    /// <summary>Creates a controller for a timeline.</summary>
    /// <param name="timeline">Timeline to control.</param>
    public CinematicController(CinematicTimeline timeline)
    {
        _timeline = timeline ?? throw new ArgumentNullException(nameof(timeline));
        _events = new CinematicEvent[Math.Max(16, timeline.Beats.Length + 1)];
    }

    /// <summary>Gets the current timeline time.</summary>
    public float CurrentTime => _time;

    /// <summary>Gets whether playback is active.</summary>
    public bool IsPlaying { get; private set; }

    /// <summary>Gets whether playback is paused.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>Gets the current interpolated frame.</summary>
    public CinematicFrame CurrentFrame => _timeline.Sample(_time);

    /// <summary>Starts or restarts the timeline from zero.</summary>
    public void Play()
    {
        _time = 0.0f;
        _nextBeat = 0;
        _completionQueued = false;
        IsPlaying = true;
        IsPaused = false;
        _eventCount = 0;
        while (_nextBeat < _timeline.Beats.Length && _timeline.Beats[_nextBeat].TimeSeconds <= 0.0f)
        {
            QueueBeat(_timeline.Beats[_nextBeat]);
            _nextBeat++;
        }
    }

    /// <summary>Pauses active playback.</summary>
    public void Pause()
    {
        if (IsPlaying)
        {
            IsPaused = true;
        }
    }

    /// <summary>Resumes paused playback.</summary>
    public void Resume()
    {
        if (IsPlaying && IsPaused)
        {
            IsPaused = false;
        }
    }

    /// <summary>Skips to the end and queues completion exactly once.</summary>
    public void Skip()
    {
        if (!IsPlaying && _completionQueued)
        {
            return;
        }

        _time = _timeline.Duration;
        IsPlaying = false;
        IsPaused = false;
        QueueCompletion();
    }

    /// <summary>Advances playback and queues due beats without allocating.</summary>
    /// <param name="deltaSeconds">Non-negative elapsed seconds.</param>
    public void Advance(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        if (!IsPlaying || IsPaused || deltaSeconds == 0.0f)
        {
            return;
        }

        float previous = _time;
        _time = Math.Min(_timeline.Duration, _time + deltaSeconds);
        while (_nextBeat < _timeline.Beats.Length && _timeline.Beats[_nextBeat].TimeSeconds <= _time)
        {
            if (_timeline.Beats[_nextBeat].TimeSeconds > previous)
            {
                QueueBeat(_timeline.Beats[_nextBeat]);
            }

            _nextBeat++;
        }

        if (_time >= _timeline.Duration)
        {
            IsPlaying = false;
            QueueCompletion();
        }
    }

    /// <summary>Drains due events into caller-owned storage.</summary>
    /// <param name="destination">Destination event span.</param>
    /// <returns>The number of events copied.</returns>
    public int ReadEvents(Span<CinematicEvent> destination)
    {
        int count = Math.Min(_eventCount, destination.Length);
        _events.AsSpan(0, count).CopyTo(destination);
        if (count < _eventCount)
        {
            _events.AsSpan(count, _eventCount - count).CopyTo(_events);
        }

        _eventCount -= count;
        return count;
    }

    private int _eventCount;

    private void QueueBeat(CinematicBeat beat) => QueueEvent(new CinematicEvent(
        CinematicEventKind.Beat,
        beat.CueId,
        beat.AnimationCue,
        beat.SubtitleLocalizationKey,
        beat.SpeakerTag,
        beat.AudioCue
    ));

    private void QueueCompletion()
    {
        if (_completionQueued)
        {
            return;
        }

        _completionQueued = true;
        QueueEvent(new CinematicEvent(CinematicEventKind.Completed, null, null, null, null, null));
    }

    private void QueueEvent(CinematicEvent eventData)
    {
        if (_eventCount < _events.Length)
        {
            _events[_eventCount++] = eventData;
        }
    }
}
