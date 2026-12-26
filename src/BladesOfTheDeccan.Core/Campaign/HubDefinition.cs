namespace BladesOfTheDeccan.Core.Campaign;

using System;
using System.Collections.Generic;

/// <summary>Immutable hub definition with plug-and-play interactive stations.</summary>
public sealed record HubDefinition
{
    /// <summary>Creates a hub definition.</summary>
    /// <param name="id">Stable hub identifier.</param>
    /// <param name="displayName">Human-readable hub name.</param>
    /// <param name="stations">Interactive station definitions.</param>
    public HubDefinition(string id, string displayName, IEnumerable<HubStationDefinition> stations)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A hub id is required.", nameof(id));
        }

        Id = id;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? throw new ArgumentException("A hub name is required.", nameof(displayName)) : displayName;
        ArgumentNullException.ThrowIfNull(stations);
        Stations = new List<HubStationDefinition>(stations).AsReadOnly();
    }

    /// <summary>Gets the stable hub identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the human-readable hub name.</summary>
    public string DisplayName { get; }

    /// <summary>Gets station metadata in stable order.</summary>
    public IReadOnlyList<HubStationDefinition> Stations { get; }

    /// <summary>Creates the Rajgad Foothills War Camp metadata slot.</summary>
    /// <returns>A four-station hub definition.</returns>
    public static HubDefinition CreateRajgadWarCamp() => new(
        "rajgad_foothills_war_camp",
        "Rajgad Foothills War Camp",
        new[]
        {
            new HubStationDefinition("war_table", "War Table", "assets/blockout/wave5a_war_table.glb"),
            new HubStationDefinition("armory", "Armory", "assets/blockout/wave5a_armory.glb"),
            new HubStationDefinition("barracks", "Barracks", "assets/blockout/wave5a_barracks.glb"),
            new HubStationDefinition("camp_environment", "Camp Environment", "assets/blockout/wave5a_camp_environment.glb"),
        }
    );
}
