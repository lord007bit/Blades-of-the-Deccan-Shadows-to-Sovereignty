namespace BladesOfTheDeccan.Core.Squad;

using System;
using System.Numerics;

/// <summary>Pure deterministic formation-anchor planning for Mavla tactical commands.</summary>
public static class MavlaFormationPlanner
{
    /// <summary>Writes one formation anchor per requested squad member.</summary>
    /// <param name="command">Tactical command selecting the formation grammar.</param>
    /// <param name="anchor">Formation centre in world metres.</param>
    /// <param name="direction">Requested facing or movement direction.</param>
    /// <param name="targetZone">Focused target-zone centre in world metres.</param>
    /// <param name="unitCount">Number of anchors to write.</param>
    /// <param name="destination">Caller-owned destination storage.</param>
    public static void Plan(
        MavlaCommand command,
        Vector3 anchor,
        Vector3 direction,
        Vector3 targetZone,
        int unitCount,
        Span<MavlaFormationAnchor> destination
    )
    {
        ValidateVector(anchor, nameof(anchor));
        ValidateVector(direction, nameof(direction));
        ValidateVector(targetZone, nameof(targetZone));
        if (unitCount < 0 || destination.Length < unitCount)
        {
            throw new ArgumentException("Destination must hold one anchor per unit.", nameof(destination));
        }

        if (!Enum.IsDefined(command))
        {
            throw new ArgumentOutOfRangeException(nameof(command));
        }

        Vector3 forward = direction.LengthSquared() > 0.000001f
            ? Vector3.Normalize(direction)
            : SafeDirection(targetZone - anchor);
        Vector3 right = RightVector(forward);
        float centre = (unitCount - 1) * 0.5f;
        for (int index = 0; index < unitCount; index++)
        {
            float rank = index / 2;
            float side = index % 2 == 0 ? -1.0f : 1.0f;
            Vector3 offset = command switch
            {
                MavlaCommand.HoldChokepoint =>
                    right * (side * 0.65f) - forward * (rank * 1.35f),
                MavlaCommand.FlankAmbush => FlankOffset(index, unitCount, rank, right, forward),
                MavlaCommand.Volley =>
                    right * ((index - centre) * 1.10f) - forward * (rank * 0.75f),
                MavlaCommand.ShadowStealth =>
                    -forward * (1.5f + (rank * 0.9f)) + right * (side * 0.45f),
                _ => throw new ArgumentOutOfRangeException(nameof(command)),
            };
            destination[index] = new MavlaFormationAnchor(index, anchor + offset, forward);
        }
    }

    private static Vector3 FlankOffset(
        int index,
        int unitCount,
        float rank,
        Vector3 right,
        Vector3 forward
    )
    {
        int halfway = unitCount / 2;
        if (index < halfway)
        {
            return -right * (2.0f + rank) + forward * (rank * 0.65f);
        }

        // The rear pair closes the ambush arc instead of forming a straight line.
        return right * (2.0f + rank) - forward * (1.0f + (rank * 0.55f));
    }

    private static Vector3 RightVector(Vector3 forward)
    {
        Vector3 right = Vector3.Cross(Vector3.UnitY, forward);
        return right.LengthSquared() > 0.000001f
            ? Vector3.Normalize(right)
            : Vector3.UnitX;
    }

    private static Vector3 SafeDirection(Vector3 value) =>
        value.LengthSquared() > 0.000001f ? Vector3.Normalize(value) : -Vector3.UnitZ;

    private static void ValidateVector(Vector3 value, string name)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z))
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }
}
