namespace BladesOfTheDeccan.Core.Combat;

/// <summary>High-level phases of a directional combat action.</summary>
public enum CombatPhase
{
    /// <summary>Ready for a new action.</summary>
    Idle,
    /// <summary>The attack is telegraphing before its active frames.</summary>
    Windup,
    /// <summary>The attack can register hits.</summary>
    Active,
    /// <summary>The attack is recovering.</summary>
    Recovery,
    /// <summary>A directional guard is held.</summary>
    Blocking,
    /// <summary>Posture has been broken and the combatant is exposed.</summary>
    PostureBroken,
    /// <summary>Impact time is frozen for hitstop.</summary>
    Hitstop,
    /// <summary>Health has reached zero.</summary>
    Defeated,
}
