namespace BladesOfTheDeccan.Core.Audio;

using System;

/// <summary>Deterministic adaptive soundscape state, intensity, and cue controller.</summary>
public sealed class SoundscapeStateMachine
{
    /// <summary>Default seconds for a cue to become available again.</summary>
    public const float CueCooldownSeconds = 2.0f;

    private const float TransitionSpeed = 0.75f;
    private readonly float[] _lastCueTime = new float[3];
    private SoundscapeState _state = SoundscapeState.CampAmbience;
    private float _intensity = 0.25f;
    private float _targetIntensity = 0.25f;
    private float _time;
    private ulong _revision;
    private SoundscapeCue? _lastCue;

    /// <summary>Creates a soundscape in <see cref="SoundscapeState.CampAmbience"/>.</summary>
    public SoundscapeStateMachine()
    {
        Array.Fill(_lastCueTime, float.NegativeInfinity);
    }

    /// <summary>Gets the current state.</summary>
    public SoundscapeState State => _state;

    /// <summary>Gets current intensity.</summary>
    public float Intensity => _intensity;

    /// <summary>Gets target intensity.</summary>
    public float TargetIntensity => _targetIntensity;

    /// <summary>Gets the transition revision.</summary>
    public ulong Revision => _revision;

    /// <summary>Gets the current simulation time.</summary>
    public float CurrentTime => _time;

    /// <summary>Gets the last musical cue, or null.</summary>
    public SoundscapeCue? LastCue => _lastCue;

    /// <summary>Gets a value-type snapshot.</summary>
    public SoundscapeSnapshot Snapshot => new(_state, _intensity, _targetIntensity, _revision, _lastCue);

    /// <summary>Transitions to a state and selects its default intensity target.</summary>
    /// <param name="next">Requested state.</param>
    public void TransitionTo(SoundscapeState next)
    {
        ValidateState(next);
        if (_state == next)
        {
            return;
        }

        _state = next;
        _targetIntensity = DefaultIntensity(next);
        _revision++;
    }

    /// <summary>Transitions to a state with an explicit intensity target.</summary>
    /// <param name="next">Requested state.</param>
    /// <param name="targetIntensity">Target intensity from zero through one.</param>
    public void TransitionTo(SoundscapeState next, float targetIntensity)
    {
        ValidateState(next);
        _targetIntensity = ClampIntensity(targetIntensity);
        if (_state != next)
        {
            _state = next;
            _revision++;
        }
    }

    /// <summary>Sets a custom intensity target without changing state.</summary>
    /// <param name="intensity">Target intensity from zero through one.</param>
    public void SetIntensity(float intensity) => _targetIntensity = ClampIntensity(intensity);

    /// <summary>Adjusts the intensity target by a deterministic delta.</summary>
    /// <param name="delta">Intensity delta.</param>
    public void AddIntensity(float delta)
    {
        if (!float.IsFinite(delta))
        {
            throw new ArgumentOutOfRangeException(nameof(delta));
        }

        SetIntensity(_targetIntensity + delta);
    }

    /// <summary>Advances intensity toward its target without allocating.</summary>
    /// <param name="deltaSeconds">Non-negative elapsed seconds.</param>
    public void Tick(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        _time += deltaSeconds;
        float difference = _targetIntensity - _intensity;
        float step = TransitionSpeed * deltaSeconds;
        if (MathF.Abs(difference) <= step)
        {
            _intensity = _targetIntensity;
        }
        else
        {
            _intensity += MathF.Sign(difference) * step;
        }
    }

    /// <summary>Triggers a musical cue when its per-instrument cooldown has elapsed.</summary>
    /// <param name="instrument">Tutari, Nagada, or Shankha.</param>
    /// <returns>The cue, or null when on cooldown or invalid.</returns>
    public SoundscapeCue? TriggerCue(SoundscapeInstrument instrument)
    {
        if (!Enum.IsDefined(instrument))
        {
            return null;
        }

        int index = (int)instrument;
        if (_time - _lastCueTime[index] < CueCooldownSeconds)
        {
            return null;
        }

        _lastCueTime[index] = _time;
        _lastCue = new SoundscapeCue(instrument, _state, _time, _intensity);
        return _lastCue;
    }

    /// <summary>Resets state, intensity, revision, time, and cue cooldowns.</summary>
    public void Reset()
    {
        _state = SoundscapeState.CampAmbience;
        _intensity = 0.25f;
        _targetIntensity = 0.25f;
        _time = 0.0f;
        _revision = 0;
        _lastCue = null;
        Array.Fill(_lastCueTime, float.NegativeInfinity);
    }

    private static float DefaultIntensity(SoundscapeState state) => state switch
    {
        SoundscapeState.CampAmbience => 0.25f,
        SoundscapeState.StealthTension => 0.45f,
        SoundscapeState.Skirmish => 0.80f,
        SoundscapeState.SiegeRally => 1.0f,
        SoundscapeState.VictoryDebrief => 0.55f,
        _ => throw new ArgumentOutOfRangeException(nameof(state)),
    };

    private static float ClampIntensity(float value)
    {
        if (!float.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        return Math.Clamp(value, 0.0f, 1.0f);
    }

    private static void ValidateState(SoundscapeState state)
    {
        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(nameof(state));
        }
    }
}
