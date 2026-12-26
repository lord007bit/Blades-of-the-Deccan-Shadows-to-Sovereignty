namespace BladesOfTheDeccan.Core.Narrative;

/// <summary>Result of a reactive bark request.</summary>
public enum BarkRequestResult
{
    /// <summary>The bark was played or preempted a lower-priority bark.</summary>
    Played = 0,

    /// <summary>The bark is unknown.</summary>
    UnknownBark = 1,

    /// <summary>The bark is on cooldown.</summary>
    CooldownActive = 2,

    /// <summary>An active bark has equal or higher priority.</summary>
    LowerPriority = 3,
}
