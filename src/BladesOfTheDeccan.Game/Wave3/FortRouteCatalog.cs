namespace BladesOfTheDeccan.Game.Wave3;

using System;
using Godot;

/// <summary>Canonical Wave 3 route and checkpoint layout in world metres.</summary>
public static class FortRouteCatalog
{
    private static readonly Vector3 Objective = new(0.0f, 0.0f, 0.0f);
    private static readonly FortRouteDefinition[] Definitions =
    {
        new(
            FortRouteId.Vertical,
            "Vertical ascent",
            "Climb the western rope and cliff, mantle the Tatbandi rampart, then descend into the courtyard.",
            new[]
            {
                new Vector3(-12.0f, 0.0f, 16.0f),
                new Vector3(-10.0f, 4.4f, 8.0f),
                Objective,
            }
        ),
        new(
            FortRouteId.Cave,
            "Chor Darwaja postern",
            "Descend through the basalt cave, pass Chor Darwaja, and rise through the eastern courtyard opening.",
            new[]
            {
                new Vector3(16.0f, 0.0f, 26.0f),
                new Vector3(16.0f, -1.2f, 10.0f),
                new Vector3(10.0f, -1.2f, 4.0f),
                Objective,
            }
        ),
        new(
            FortRouteId.Frontal,
            "Gomukhi assault",
            "Approach the guarded Gomukhi gate directly and fight through to the inner courtyard.",
            new[]
            {
                new Vector3(0.0f, 0.0f, 18.0f),
                new Vector3(0.0f, 0.0f, 10.0f),
                Objective,
            }
        ),
    };

    /// <summary>Gets the number of playable routes.</summary>
    public static int Count => Definitions.Length;

    /// <summary>Gets a route by zero-based index.</summary>
    /// <param name="index">Route index.</param>
    public static FortRouteDefinition Get(int index)
    {
        if (index < 0 || index >= Definitions.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return Definitions[index];
    }

    /// <summary>Gets a route by stable identifier.</summary>
    /// <param name="id">Route identifier.</param>
    public static FortRouteDefinition Get(FortRouteId id) => Get((int)id);
}
