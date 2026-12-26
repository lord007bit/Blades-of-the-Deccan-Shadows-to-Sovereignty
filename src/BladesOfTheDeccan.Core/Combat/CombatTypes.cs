namespace BladesOfTheDeccan.Core.Combat;

using BladesOfTheDeccan.Core.Contracts;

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

/// <summary>Visual language for an incoming attack.</summary>
public enum TelegraphKind
{
    /// <summary>A conventional blockable attack.</summary>
    Neutral,
    /// <summary>A gold attack that can be parried with correct timing.</summary>
    GoldParryable,
    /// <summary>A red attack that cannot be blocked or parried.</summary>
    RedUnblockable,
}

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

/// <summary>An immutable telegraph description derived from move data.</summary>
/// <param name="Kind">Gold, red, or neutral presentation.</param>
/// <param name="WindupSeconds">Time before active frames.</param>
/// <param name="IsParryable">Whether timed parry input can negate the move.</param>
/// <param name="IsBlockable">Whether a matching directional guard can absorb the move.</param>
public readonly record struct CombatTelegraph(
    TelegraphKind Kind,
    float WindupSeconds,
    bool IsParryable,
    bool IsBlockable
)
{
    /// <summary>Creates telegraph data from an attack move.</summary>
    /// <param name="move">Move frame data.</param>
    /// <returns>Presentation and defensive rules for the move.</returns>
    public static CombatTelegraph FromMove(AttackMoveContract move)
    {
        TelegraphKind kind = !move.IsBlockable
            ? TelegraphKind.RedUnblockable
            : move.IsParryable
                ? TelegraphKind.GoldParryable
                : TelegraphKind.Neutral;
        return new CombatTelegraph(kind, move.WindupSeconds, move.IsParryable, move.IsBlockable);
    }
}

/// <summary>A value-type snapshot suitable for UI and telemetry without allocation.</summary>
/// <param name="Phase">Current combat phase.</param>
/// <param name="Direction">Current attack or guard direction.</param>
/// <param name="PhaseRemainingSeconds">Time left in the current phase.</param>
/// <param name="Health">Current health.</param>
/// <param name="Posture">Current posture pressure.</param>
/// <param name="MaxPosture">Posture required for a break.</param>
/// <param name="Momentum">Normalized footwork momentum.</param>
/// <param name="IsBlocking">Whether a manual guard is held.</param>
/// <param name="StreamlinedGuard">Whether directional guarding is replaced by timing parries.</param>
/// <param name="HitstopRemainingSeconds">Remaining impact freeze time.</param>
public readonly record struct CombatSnapshot(
    CombatPhase Phase,
    CombatDirection Direction,
    float PhaseRemainingSeconds,
    float Health,
    float Posture,
    float MaxPosture,
    float Momentum,
    bool IsBlocking,
    bool StreamlinedGuard,
    float HitstopRemainingSeconds
);

/// <summary>The result of an outgoing active-frame hit.</summary>
/// <param name="Outcome">Hit category.</param>
/// <param name="TargetId">Godot-independent target identifier supplied by the adapter.</param>
/// <param name="Damage">Health damage to apply to the target.</param>
/// <param name="PostureDamage">Posture damage to apply to the target.</param>
/// <param name="HitstopSeconds">Impact freeze requested by the hit.</param>
/// <param name="Direction">Attack direction.</param>
/// <param name="Momentum">Momentum used for this hit.</param>
public readonly record struct CombatHitResult(
    CombatOutcome Outcome,
    ulong TargetId,
    float Damage,
    float PostureDamage,
    float HitstopSeconds,
    CombatDirection Direction,
    float Momentum
);

/// <summary>The result of an incoming attack resolved against the local defender.</summary>
/// <param name="Outcome">Defensive result category.</param>
/// <param name="HealthDamage">Health damage applied to the local defender.</param>
/// <param name="PostureDamage">Posture pressure applied to the local defender.</param>
/// <param name="AttackerPostureDamage">Posture damage reflected to the attacker after a parry.</param>
/// <param name="HitstopSeconds">Impact freeze requested by the resolution.</param>
/// <param name="Telegraph">Incoming attack presentation.</param>
public readonly record struct CombatResolution(
    CombatOutcome Outcome,
    float HealthDamage,
    float PostureDamage,
    float AttackerPostureDamage,
    float HitstopSeconds,
    CombatTelegraph Telegraph
);

/// <summary>A allocation-free event payload for combat presentation adapters.</summary>
/// <param name="Type">Event category.</param>
/// <param name="Direction">Related direction, or <see cref="CombatDirection.None"/>.</param>
/// <param name="Value">Optional numeric magnitude.</param>
/// <param name="TargetId">Related target, or zero when not applicable.</param>
public readonly record struct CombatEvent(
    CombatEventType Type,
    CombatDirection Direction,
    float Value,
    ulong TargetId
);
