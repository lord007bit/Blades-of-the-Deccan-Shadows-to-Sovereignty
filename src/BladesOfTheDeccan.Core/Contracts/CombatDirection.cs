namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Directions supported by Mardani Khel attacks and blocks.</summary>
public enum CombatDirection
{
    /// <summary>No directional input.</summary>
    None = 0,

    /// <summary>A left-side attack or block.</summary>
    Left = 1,

    /// <summary>A right-side attack or block.</summary>
    Right = 2,

    /// <summary>An overhead attack or block.</summary>
    Overhead = 3,

    /// <summary>A thrust attack or block.</summary>
    Thrust = 4,
}
