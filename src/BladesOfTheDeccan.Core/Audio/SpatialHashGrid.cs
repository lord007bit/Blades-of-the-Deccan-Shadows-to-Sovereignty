namespace BladesOfTheDeccan.Core.Audio;

using System;
using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>
/// Fixed-capacity spatial hash grid for acoustic events. Storage is allocated by
/// the constructor; publishing and querying reuse cells and event slots.
/// </summary>
public sealed class SpatialHashGrid
{
    private const int MaxQueryCellsPerAxis = 64;
    private readonly float _cellSize;
    private readonly int _eventsPerCell;
    private readonly int[] _table;
    private readonly GridCell[] _cells;
    private readonly AcousticEvent[] _events;
    private int _cellCount;

    /// <summary>Creates a grid with deterministic open-addressed cells.</summary>
    /// <param name="cellSizeMeters">Positive grid cell width in metres.</param>
    /// <param name="capacity">Maximum number of occupied cells.</param>
    /// <param name="eventsPerCell">Number of recent events retained per cell.</param>
    public SpatialHashGrid(int cellSizeMeters = 4, int capacity = 256, int eventsPerCell = 8)
    {
        if (cellSizeMeters <= 0 || capacity <= 0 || eventsPerCell <= 0)
        {
            throw new ArgumentOutOfRangeException(
                cellSizeMeters <= 0.0f ? nameof(cellSizeMeters) : capacity <= 0 ? nameof(capacity) : nameof(eventsPerCell)
            );
        }

        _cellSize = cellSizeMeters;
        _eventsPerCell = eventsPerCell;
        _table = new int[capacity];
        _cells = new GridCell[capacity];
        _events = new AcousticEvent[checked(capacity * eventsPerCell)];
        Array.Fill(_table, -1);
    }

    /// <summary>Adds or replaces the oldest event slot in the source cell.</summary>
    /// <param name="eventData">Event to retain.</param>
    public void Add(AcousticEvent eventData)
    {
        ValidateEvent(eventData);
        GridCellLocation location = LocationFor(eventData.Position);
        int cellIndex = FindCell(location);
        if (cellIndex < 0)
        {
            cellIndex = AddCell(location);
        }

        GridCell cell = _cells[cellIndex];
        int slot = cell.NextSlot;
        _events[(cellIndex * _eventsPerCell) + slot] = eventData;
        cell.NextSlot = (slot + 1) % _eventsPerCell;
        if (cell.Count < _eventsPerCell)
        {
            cell.Count++;
        }

        _cells[cellIndex] = cell;
    }

    /// <summary>Clears all cells and retained events without allocating.</summary>
    public void Clear()
    {
        Array.Fill(_table, -1);
        Array.Clear(_cells);
        Array.Clear(_events);
        _cellCount = 0;
    }

    /// <summary>Copies events in a spherical query into caller-owned storage.</summary>
    /// <param name="center">Query center in world metres.</param>
    /// <param name="radius">Non-negative query radius in metres.</param>
    /// <param name="destination">Output span; it must have enough room for all matches.</param>
    /// <returns>Number of events written to the span.</returns>
    public int Query(Vector3 center, float radius, Span<AcousticEvent> destination)
    {
        ValidateVector(center, nameof(center));
        if (!float.IsFinite(radius) || radius < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius));
        }

        int minX = CellCoordinate(center.X - radius);
        int maxX = CellCoordinate(center.X + radius);
        int minY = CellCoordinate(center.Y - radius);
        int maxY = CellCoordinate(center.Y + radius);
        int minZ = CellCoordinate(center.Z - radius);
        int maxZ = CellCoordinate(center.Z + radius);
        if (maxX - minX >= MaxQueryCellsPerAxis || maxY - minY >= MaxQueryCellsPerAxis
            || maxZ - minZ >= MaxQueryCellsPerAxis)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), "Query spans too many grid cells.");
        }

        float radiusSquared = radius * radius;
        int count = 0;
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    int cellIndex = FindCell(new GridCellLocation(x, y, z));
                    if (cellIndex < 0)
                    {
                        continue;
                    }

                    GridCell cell = _cells[cellIndex];
                    for (int slot = 0; slot < cell.Count; slot++)
                    {
                        AcousticEvent eventData = _events[(cellIndex * _eventsPerCell) + slot];
                        if ((eventData.Position - center).LengthSquared() > radiusSquared)
                        {
                            continue;
                        }

                        if (count == destination.Length)
                        {
                            throw new ArgumentException("Acoustic query destination is too small.", nameof(destination));
                        }

                        destination[count] = eventData;
                        count++;
                    }
                }
            }
        }

        return count;
    }

    private int FindCell(GridCellLocation location)
    {
        int slot = location.Hash % _table.Length;
        for (int probe = 0; probe < _table.Length; probe++)
        {
            int cellIndex = _table[slot] - 1;
            if (cellIndex < 0)
            {
                return -1;
            }

            GridCell cell = _cells[cellIndex];
            if (cell.Hash == location.Hash && cell.X == location.X && cell.Y == location.Y && cell.Z == location.Z)
            {
                return cellIndex;
            }

            slot = (slot + 1) % _table.Length;
        }

        return -1;
    }

    private int AddCell(GridCellLocation location)
    {
        if (_cellCount == _cells.Length)
        {
            throw new InvalidOperationException("SpatialHashGrid cell capacity was exceeded.");
        }

        int slot = location.Hash % _table.Length;
        while (_table[slot] >= 0)
        {
            slot = (slot + 1) % _table.Length;
        }

        int cellIndex = _cellCount;
        _cells[cellIndex] = new GridCell
        {
            Hash = location.Hash,
            X = location.X,
            Y = location.Y,
            Z = location.Z,
        };
        _table[slot] = cellIndex + 1;
        _cellCount++;
        return cellIndex;
    }

    private GridCellLocation LocationFor(Vector3 position)
    {
        ValidateVector(position, nameof(position));
        int x = CellCoordinate(position.X / _cellSize);
        int y = CellCoordinate(position.Y / _cellSize);
        int z = CellCoordinate(position.Z / _cellSize);
        return new GridCellLocation(x, y, z);
    }

    private static int CellCoordinate(float value)
    {
        if (!float.IsFinite(value) || value > int.MaxValue || value < int.MinValue)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        return (int)MathF.Floor(value);
    }

    private static int HashCell(int x, int y, int z)
    {
        unchecked
        {
            int hash = 17;
            hash = (hash * 31) + x;
            hash = (hash * 31) + y;
            hash = (hash * 31) + z;
            return hash & int.MaxValue;
        }
    }

    private static void ValidateEvent(AcousticEvent eventData)
    {
        if (eventData.Kind is not AcousticEventKind.Footstep and not AcousticEventKind.Armor
            and not AcousticEventKind.SwordClash and not AcousticEventKind.ToradarGunshot
            and not AcousticEventKind.TutariHorn and not AcousticEventKind.TorchExtinguished)
        {
            throw new ArgumentOutOfRangeException(nameof(eventData));
        }

        if (eventData.ArmorWeightClass is not ArmorWeightClass.None and not ArmorWeightClass.Light
            and not ArmorWeightClass.Medium and not ArmorWeightClass.Heavy)
        {
            throw new ArgumentOutOfRangeException(nameof(eventData));
        }

        if (!float.IsFinite(eventData.Loudness) || eventData.Loudness < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(eventData));
        }

        ValidateVector(eventData.Position, nameof(eventData));
    }

    private static void ValidateVector(Vector3 value, string name)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z))
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct GridCellLocation
    {
        public GridCellLocation(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
            Hash = HashCell(x, y, z);
        }

        public int X { get; }

        public int Y { get; }

        public int Z { get; }

        public int Hash { get; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GridCell
    {
        public int Hash;
        public int X;
        public int Y;
        public int Z;
        public int Count;
        public int NextSlot;
    }
}
