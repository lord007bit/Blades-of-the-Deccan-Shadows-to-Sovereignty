namespace BladesOfTheDeccan.Core.Combat;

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
