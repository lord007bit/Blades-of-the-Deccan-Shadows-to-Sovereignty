namespace BladesOfTheDeccan.Core.Combat;

using System;

/// <summary>Owns a fixed set of attack tokens for readable group duels.</summary>
public sealed class AttackTokenCoordinator
{
    private readonly ulong[] _holders;
    private int _count;

    /// <summary>Creates a coordinator with a fixed number of attack tokens.</summary>
    /// <param name="capacity">Maximum simultaneous attackers, from one through eight.</param>
    public AttackTokenCoordinator(int capacity = 1)
    {
        if (capacity < 1 || capacity > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _holders = new ulong[capacity];
    }

    /// <summary>Gets the fixed token capacity.</summary>
    public int Capacity => _holders.Length;

    /// <summary>Gets the number of tokens currently held.</summary>
    public int HolderCount => _count;

    /// <summary>Acquires a token, returning false when all tokens are occupied.</summary>
    /// <param name="duelistId">Stable engine-independent duelist identifier.</param>
    /// <returns>True when this duelist owns or receives a token.</returns>
    public bool TryAcquire(ulong duelistId)
    {
        for (int index = 0; index < _count; index++)
        {
            if (_holders[index] == duelistId)
            {
                return true;
            }
        }

        if (_count == _holders.Length)
        {
            return false;
        }

        _holders[_count++] = duelistId;
        return true;
    }

    /// <summary>Releases a duelist's token if it currently owns one.</summary>
    /// <param name="duelistId">Stable engine-independent duelist identifier.</param>
    public void Release(ulong duelistId)
    {
        for (int index = 0; index < _count; index++)
        {
            if (_holders[index] != duelistId)
            {
                continue;
            }

            _count--;
            _holders[index] = _holders[_count];
            _holders[_count] = 0;
            return;
        }
    }

    /// <summary>Tests whether a duelist currently owns a token.</summary>
    /// <param name="duelistId">Stable engine-independent duelist identifier.</param>
    /// <returns>True when the identifier owns a token.</returns>
    public bool IsHeldBy(ulong duelistId)
    {
        for (int index = 0; index < _count; index++)
        {
            if (_holders[index] == duelistId)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Releases every token during an encounter reset.</summary>
    public void Clear()
    {
        Array.Clear(_holders);
        _count = 0;
    }
}
