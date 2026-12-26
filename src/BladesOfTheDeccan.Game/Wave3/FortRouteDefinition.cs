namespace BladesOfTheDeccan.Game.Wave3;

using System;
using Godot;

/// <summary>Describes one route and its reset/checkpoint shortcuts.</summary>
public sealed class FortRouteDefinition
{
    /// <summary>Creates a route definition.</summary>
    public FortRouteDefinition(
        FortRouteId id,
        string name,
        string description,
        Vector3[] checkpoints
    )
    {
        ArgumentNullException.ThrowIfNull(checkpoints);
        if (checkpoints.Length < 2)
        {
            throw new ArgumentException("A route needs a start and an objective checkpoint.", nameof(checkpoints));
        }

        Id = id;
        Name = name;
        Description = description;
        Checkpoints = checkpoints;
    }

    /// <summary>Gets the stable route identifier.</summary>
    public FortRouteId Id { get; }

    /// <summary>Gets the player-facing route name.</summary>
    public string Name { get; }

    /// <summary>Gets the route description shown in the HUD.</summary>
    public string Description { get; }

    /// <summary>Gets start, intermediate, and courtyard checkpoints.</summary>
    public Vector3[] Checkpoints { get; }

    /// <summary>Gets the route start position.</summary>
    public Vector3 Start => Checkpoints[0];

    /// <summary>Gets the shared inner-courtyard objective position.</summary>
    public Vector3 Objective => Checkpoints[^1];
}
