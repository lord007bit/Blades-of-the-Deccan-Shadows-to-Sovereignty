namespace BladesOfTheDeccan.Game.Data;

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
    public PackedStringArray StationIds { get; set; } = new();

    [Export]
    public PackedStringArray StationNames { get; set; } = new();

    [Export]
    public PackedStringArray StationAssetPaths { get; set; } = new();
}
