namespace BladesOfTheDeccan.Game.Data;

using Godot;

[GlobalClass]
public partial class SquadUnitData : Resource
{
    [Export]
    public string Id { get; set; } = "mavla_squad";

    [Export]
    public string DisplayName { get; set; } = "Mavla Squad";

    [Export]
    public int MaxCount { get; set; } = 8;

    [Export]
    public float MoveSpeedMetersPerSecond { get; set; } = 3.2f;

    [Export]
    public float NoiseRadiusMeters { get; set; } = 6.0f;
}
