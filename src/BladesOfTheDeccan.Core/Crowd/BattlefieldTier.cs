namespace BladesOfTheDeccan.Core.Crowd;

/// <summary>Concentric battlefield presentation and simulation tiers.</summary>
public enum BattlefieldTier
{
    /// <summary>Inner bubble with full AI, capped at twenty active fighters.</summary>
    TierA,
    /// <summary>Mid-range instanced crowd with deterministic kinematics.</summary>
    TierB,
    /// <summary>Far vista and pooled reserve.</summary>
    TierC,
}
