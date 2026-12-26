namespace BladesOfTheDeccan.Core.Combat;

/// <summary>Notifications emitted by the deterministic combat state machine.</summary>
public enum CombatEventType
{
    /// <summary>An attack entered windup.</summary>
    AttackStarted,
    /// <summary>An attack entered its active frames.</summary>
    AttackActivated,
    /// <summary>An attack entered recovery.</summary>
    AttackRecovered,
    /// <summary>A hit landed.</summary>
    HitLanded,
    /// <summary>A directional block absorbed a hit.</summary>
    Blocked,
    /// <summary>A parry succeeded.</summary>
    Parried,
    /// <summary>Posture broke.</summary>
    PostureBroken,
    /// <summary>Hitstop started.</summary>
    HitstopStarted,
    /// <summary>Hitstop ended.</summary>
    HitstopEnded,
}
