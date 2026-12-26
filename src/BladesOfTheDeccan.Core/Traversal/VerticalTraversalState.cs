namespace BladesOfTheDeccan.Core.Traversal;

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
