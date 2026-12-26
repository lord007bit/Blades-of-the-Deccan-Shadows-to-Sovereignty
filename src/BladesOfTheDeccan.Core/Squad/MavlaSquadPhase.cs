namespace BladesOfTheDeccan.Core.Squad;

/// <summary>High-level deterministic phase of the Mavla squad state machine.</summary>
public enum MavlaSquadPhase
{
    /// <summary>The squad is holding its assigned defensive anchors.</summary>
    Holding,
    /// <summary>The squad is splitting into its flanking formation.</summary>
    Flanking,
    /// <summary>The squad is waiting for the next coordinated salvo.</summary>
    VolleyWindup,
    /// <summary>The squad is recovering from the most recent salvo.</summary>
    VolleyRecovery,
    /// <summary>The squad is following at low profile.</summary>
    Shadowing,
}
