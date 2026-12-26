namespace BladesOfTheDeccan.Core.Combat;

using System.Runtime.InteropServices;
using BladesOfTheDeccan.Core.Contracts;

/// <summary>An immutable telegraph description derived from move data.</summary>
/// <param name="Kind">Gold, red, or neutral presentation.</param>
/// <param name="WindupSeconds">Time before active frames.</param>
/// <param name="IsParryable">Whether timed parry input can negate the move.</param>
/// <param name="IsBlockable">Whether a matching directional guard can absorb the move.</param>
[StructLayout(LayoutKind.Sequential)]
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
