namespace BladesOfTheDeccan.Core.Squad;

using System;

/// <summary>Fixed-capacity tactical order bus with deterministic overwrite and read order.</summary>
public sealed class MavlaOrderBus
{
    private readonly MavlaSquadOrder[] _orders;
    private int _start;
    private int _count;

    /// <summary>Creates an order bus with fixed storage.</summary>
    /// <param name="capacity">Maximum retained orders; values from one upward are valid.</param>
    public MavlaOrderBus(int capacity = 16)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity, nameof(capacity));
        _orders = new MavlaSquadOrder[capacity];
    }

    /// <summary>Gets the number of retained orders.</summary>
    public int Count => _count;

    /// <summary>Gets the fixed storage capacity.</summary>
    public int Capacity => _orders.Length;

    /// <summary>Publishes an order, overwriting the oldest order when full.</summary>
    /// <param name="order">Order value to retain.</param>
    public void Publish(MavlaSquadOrder order)
    {
        if (_count < _orders.Length)
        {
            int index = (_start + _count) % _orders.Length;
            _orders[index] = order;
            _count++;
            return;
        }

        _orders[_start] = order;
        _start = (_start + 1) % _orders.Length;
    }

    /// <summary>Reads retained orders from oldest to newest into caller-owned storage.</summary>
    /// <param name="destination">Destination span; it must hold at least <see cref="Count"/> items.</param>
    /// <returns>Number of orders written.</returns>
    public int Read(Span<MavlaSquadOrder> destination)
    {
        if (destination.Length < _count)
        {
            throw new ArgumentException("Destination is smaller than the retained order count.", nameof(destination));
        }

        for (int index = 0; index < _count; index++)
        {
            destination[index] = _orders[(_start + index) % _orders.Length];
        }

        return _count;
    }

    /// <summary>Clears all retained orders without allocating.</summary>
    public void Clear()
    {
        Array.Clear(_orders);
        _start = 0;
        _count = 0;
    }
}
