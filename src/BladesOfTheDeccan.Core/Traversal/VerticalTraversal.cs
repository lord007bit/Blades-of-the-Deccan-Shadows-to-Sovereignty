namespace BladesOfTheDeccan.Core.Traversal;

using System;
using System.Numerics;

/// <summary>High-level vertical traversal states shared by gameplay adapters.</summary>
public enum VerticalTraversalState
{
    /// <summary>Standing on a supporting surface.</summary>
    Grounded,
    /// <summary>Climbing a rope anchor.</summary>
    RopeClimbing,
    /// <summary>Climbing a cliff anchor.</summary>
    CliffClimbing,
    /// <summary>Mantling onto a ledge.</summary>
    LedgeMantle,
}

/// <summary>Rope anchor data required for a climbing transition.</summary>
/// <param name="Id">Stable anchor identifier.</param>
/// <param name="Position">Anchor position in world metres.</param>
/// <param name="MaxReach">Maximum interaction distance in metres.</param>
/// <param name="DurationSeconds">Nominal transition duration.</param>
public readonly record struct RopeAnchorContract(
    int Id,
    Vector3 Position,
    float MaxReach = 2.0f,
    float DurationSeconds = 1.0f
);

/// <summary>Cliff anchor data required for a climbing transition.</summary>
/// <param name="Id">Stable anchor identifier.</param>
/// <param name="Position">Anchor position in world metres.</param>
/// <param name="Normal">Outward cliff normal.</param>
/// <param name="MaxReach">Maximum interaction distance in metres.</param>
/// <param name="DurationSeconds">Nominal transition duration.</param>
public readonly record struct CliffAnchorContract(
    int Id,
    Vector3 Position,
    Vector3 Normal,
    float MaxReach = 2.0f,
    float DurationSeconds = 1.0f
);

/// <summary>Ledge data required for a mantle transition.</summary>
/// <param name="Id">Stable ledge identifier.</param>
/// <param name="Position">Ledge position in world metres.</param>
/// <param name="Forward">Direction onto the ledge.</param>
/// <param name="MaxReach">Maximum interaction distance in metres.</param>
/// <param name="DurationSeconds">Nominal transition duration.</param>
public readonly record struct LedgeContract(
    int Id,
    Vector3 Position,
    Vector3 Forward,
    float MaxReach = 2.0f,
    float DurationSeconds = 0.8f
);

/// <summary>Deterministic state foundation for rope, cliff, and ledge traversal.</summary>
public sealed class TraversalStateMachine
{
    /// <summary>Gets the current traversal state.</summary>
    public VerticalTraversalState State { get; private set; } = VerticalTraversalState.Grounded;

    /// <summary>Gets the active anchor or ledge identifier, or minus one.</summary>
    public int ActiveAnchorId { get; private set; } = -1;

    /// <summary>Gets the remaining nominal transition time.</summary>
    public float RemainingSeconds { get; private set; }

    /// <summary>Starts rope climbing from the grounded state.</summary>
    /// <param name="anchor">Rope anchor contract.</param>
    /// <param name="position">Player position in world metres.</param>
    /// <returns>True when the transition started.</returns>
    public bool BeginRopeClimb(RopeAnchorContract anchor, Vector3 position)
    {
        if (State != VerticalTraversalState.Grounded)
        {
            return false;
        }

        ValidateAnchor(anchor.Position, anchor.MaxReach, anchor.DurationSeconds, position);
        State = VerticalTraversalState.RopeClimbing;
        ActiveAnchorId = anchor.Id;
        RemainingSeconds = anchor.DurationSeconds;
        return true;
    }

    /// <summary>Starts cliff climbing from the grounded state.</summary>
    /// <param name="anchor">Cliff anchor contract.</param>
    /// <param name="position">Player position in world metres.</param>
    /// <returns>True when the transition started.</returns>
    public bool BeginCliffClimb(CliffAnchorContract anchor, Vector3 position)
    {
        if (State != VerticalTraversalState.Grounded)
        {
            return false;
        }

        ValidateDirection(anchor.Normal, nameof(anchor));
        ValidateAnchor(anchor.Position, anchor.MaxReach, anchor.DurationSeconds, position);
        State = VerticalTraversalState.CliffClimbing;
        ActiveAnchorId = anchor.Id;
        RemainingSeconds = anchor.DurationSeconds;
        return true;
    }

    /// <summary>Starts a ledge mantle from an active climbing state.</summary>
    /// <param name="ledge">Ledge contract.</param>
    /// <param name="position">Player position in world metres.</param>
    /// <returns>True when the transition started.</returns>
    public bool BeginLedgeMantle(LedgeContract ledge, Vector3 position)
    {
        if (State is not VerticalTraversalState.RopeClimbing and not VerticalTraversalState.CliffClimbing)
        {
            return false;
        }

        ValidateDirection(ledge.Forward, nameof(ledge));
        ValidateAnchor(ledge.Position, ledge.MaxReach, ledge.DurationSeconds, position);
        State = VerticalTraversalState.LedgeMantle;
        ActiveAnchorId = ledge.Id;
        RemainingSeconds = ledge.DurationSeconds;
        return true;
    }

    /// <summary>Advances the nominal transition timer.</summary>
    /// <param name="deltaSeconds">Non-negative elapsed time.</param>
    /// <returns>The resulting state; completed transitions return to Grounded.</returns>
    public VerticalTraversalState Tick(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        if (State == VerticalTraversalState.Grounded)
        {
            return State;
        }

        RemainingSeconds = MathF.Max(0.0f, RemainingSeconds - deltaSeconds);
        if (RemainingSeconds <= 0.0f)
        {
            State = VerticalTraversalState.Grounded;
            ActiveAnchorId = -1;
        }

        return State;
    }

    /// <summary>Cancels the active transition and returns to grounded.</summary>
    public void Cancel()
    {
        State = VerticalTraversalState.Grounded;
        ActiveAnchorId = -1;
        RemainingSeconds = 0.0f;
    }

    private static void ValidateAnchor(
        Vector3 anchorPosition,
        float maxReach,
        float durationSeconds,
        Vector3 position
    )
    {
        ValidateVector(anchorPosition, nameof(anchorPosition));
        ValidateVector(position, nameof(position));
        if (!float.IsFinite(maxReach) || maxReach <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(maxReach));
        }

        if (!float.IsFinite(durationSeconds) || durationSeconds <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        }

        if ((anchorPosition - position).Length() > maxReach)
        {
            throw new ArgumentException("The traversal anchor is beyond MaxReach.", nameof(position));
        }
    }

    private static void ValidateDirection(Vector3 direction, string name)
    {
        ValidateVector(direction, name);
        if (direction.LengthSquared() <= 0.000001f)
        {
            throw new ArgumentException("Traversal direction must be non-zero.", name);
        }
    }

    private static void ValidateVector(Vector3 value, string name)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z))
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }
}
