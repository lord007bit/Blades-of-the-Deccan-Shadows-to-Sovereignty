namespace BladesOfTheDeccan.Core.Combat;

/// <summary>Result category for an attack resolution.</summary>
public enum CombatOutcome
{
    /// <summary>The attack did not connect.</summary>
    Miss,
    /// <summary>The attack connected with health damage.</summary>
    Hit,
    /// <summary>A matching directional guard absorbed most of the hit.</summary>
    Blocked,
    /// <summary>A correctly timed parry negated the hit.</summary>
    Parried,
    /// <summary>A red attack bypassed guard.</summary>
    Unblockable,
    /// <summary>The hit broke the defender's posture.</summary>
    PostureBreak,
    /// <summary>The target was already hit by this active attack.</summary>
    Ignored,
}
