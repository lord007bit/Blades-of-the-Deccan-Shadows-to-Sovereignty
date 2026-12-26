namespace BladesOfTheDeccan.Core.Combat;

/// <summary>A deterministic action requested by a duelist AI.</summary>
public enum DuelistAction
{
    /// <summary>Take no new action this frame.</summary>
    None,
    /// <summary>Move using the command's planar vector.</summary>
    Move,
    /// <summary>Start the attack at the command's move index.</summary>
    Attack,
    /// <summary>Hold the guard at the command's move index.</summary>
    Block,
    /// <summary>Release the current directional guard.</summary>
    ReleaseBlock,
    /// <summary>Start a timing parry window.</summary>
    Parry,
}
