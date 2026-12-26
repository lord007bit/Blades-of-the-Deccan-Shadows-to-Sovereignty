namespace BladesOfTheDeccan.Game.Data;

using System;
using Godot;

/// <summary>Godot resource for a hub and its interactive station slots.</summary>
[GlobalClass]
public partial class HubDefinitionData : Resource
{
    [Export]
    public string Id { get; set; } = "rajgad_foothills_war_camp";

    [Export]
    public string DisplayName { get; set; } = "Rajgad Foothills War Camp";

    [Export]
    public string[] StationIds { get; set; } = Array.Empty<string>();

    [Export]
    public string[] StationNames { get; set; } = Array.Empty<string>();

    [Export]
    public string[] StationAssetPaths { get; set; } = Array.Empty<string>();
}
