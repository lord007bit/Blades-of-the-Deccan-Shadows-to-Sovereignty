namespace BladesOfTheDeccan.Core.Narrative;

using System;
using System.Collections.Generic;

/// <summary>Deterministic priority, preemption, duration, and cooldown rules for Mavla barks.</summary>
public sealed class MavlaBarkController
{
    private readonly DiegeticBark[] _barks;
    private readonly float[] _lastPlayed;
    private int _activeIndex = -1;
    private float _activeRemaining;
    private float _time;

    /// <summary>Creates a bark controller with stable bark definitions.</summary>
    /// <param name="barks">Bark definitions.</param>
    public MavlaBarkController(IEnumerable<DiegeticBark> barks)
    {
        ArgumentNullException.ThrowIfNull(barks);
        _barks = new List<DiegeticBark>(barks).ToArray();
        Array.Sort(_barks, static (left, right) => string.CompareOrdinal(left.Id, right.Id));
        _lastPlayed = new float[_barks.Length];
        for (int index = 0; index < _lastPlayed.Length; index++)
        {
            if (_barks[index] is null)
            {
                throw new ArgumentException("A bark cannot be null.", nameof(barks));
            }

            _lastPlayed[index] = float.NegativeInfinity;
            for (int other = 0; other < index; other++)
            {
                if (string.Equals(_barks[index].Id, _barks[other].Id, StringComparison.Ordinal))
                {
                    throw new ArgumentException("Bark identifiers must be unique.", nameof(barks));
                }
            }
        }
    }

    /// <summary>Gets the current simulation time.</summary>
    public float CurrentTime => _time;

    /// <summary>Gets the active bark, or null.</summary>
    public DiegeticBark? ActiveBark => _activeIndex >= 0 ? _barks[_activeIndex] : null;

    /// <summary>Gets remaining active-bark display time.</summary>
    public float ActiveRemainingSeconds => _activeRemaining;

    /// <summary>Requests a bark using current priority and cooldown rules.</summary>
    /// <param name="barkId">Stable bark identifier.</param>
    /// <returns>The deterministic request result.</returns>
    public BarkRequestResult Request(string barkId)
    {
        int index = Find(barkId);
        if (index < 0)
        {
            return BarkRequestResult.UnknownBark;
        }

        DiegeticBark bark = _barks[index];
        if (_time - _lastPlayed[index] < bark.CooldownSeconds)
        {
            return BarkRequestResult.CooldownActive;
        }

        if (_activeIndex >= 0 && _activeRemaining > 0.0f)
        {
            if (bark.Priority <= _barks[_activeIndex].Priority)
            {
                return BarkRequestResult.LowerPriority;
            }
        }

        _lastPlayed[index] = _time;
        _activeIndex = index;
        _activeRemaining = bark.DurationSeconds;
        return BarkRequestResult.Played;
    }

    /// <summary>Advances bark duration and cooldown time.</summary>
    /// <param name="deltaSeconds">Non-negative elapsed seconds.</param>
    public void Advance(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        _time += deltaSeconds;
        if (_activeIndex >= 0)
        {
            _activeRemaining = MathF.Max(0.0f, _activeRemaining - deltaSeconds);
            if (_activeRemaining == 0.0f)
            {
                _activeIndex = -1;
            }
        }
    }

    /// <summary>Resets active playback and all cooldowns.</summary>
    public void Reset()
    {
        _time = 0.0f;
        _activeIndex = -1;
        _activeRemaining = 0.0f;
        Array.Fill(_lastPlayed, float.NegativeInfinity);
    }

    /// <summary>Creates reactive archery, mashal, and rally barks.</summary>
    /// <returns>Three default bark definitions.</returns>
    public static DiegeticBark[] CreateDefaultBarks() => new[]
    {
        new DiegeticBark("mavla_archers", "Mavla", "bark.archers", BarkPriority.Urgent, 8.0f, 2.5f),
        new DiegeticBark("mavla_mashal", "Mavla", "bark.mashal", BarkPriority.Tactical, 12.0f, 2.0f),
        new DiegeticBark("mavla_rally", "Mavla", "bark.rally", BarkPriority.Critical, 20.0f, 3.0f),
    };

    private int Find(string barkId)
    {
        if (barkId is null)
        {
            return -1;
        }

        for (int index = 0; index < _barks.Length; index++)
        {
            if (string.Equals(_barks[index].Id, barkId, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
