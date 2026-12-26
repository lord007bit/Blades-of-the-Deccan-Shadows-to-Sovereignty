namespace BladesOfTheDeccan.Game.Data;

using Godot;

[GlobalClass]
public partial class EnemyArchetype : Resource
{
    [Export]
    public string Id { get; set; } = "mavla_guard";

    [Export]
    public string DisplayName { get; set; } = "Mavla Guard";

    [Export]
    public float MaxHealth { get; set; } = 100.0f;

    [Export]
    public float Damage { get; set; } = 12.0f;

    [Export]
    public float DetectionRadiusMeters { get; set; } = 18.0f;

    [Export]
    public float HearingRadiusMeters { get; set; } = 10.0f;

    [Export]
    public float Aggression { get; set; } = 1.0f;
}
