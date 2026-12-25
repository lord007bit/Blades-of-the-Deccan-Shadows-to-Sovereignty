namespace BladesOfTheDeccan.Game.Data;

using Godot;

[GlobalClass]
public partial class DifficultyPreset : Resource
{
    [Export]
    public string Id { get; set; } = "mavla";

    [Export]
    public string DisplayName { get; set; } = "Mavla";

    [Export]
    public float ParryWindowSeconds { get; set; } = 0.18f;

    [Export]
    public float EnemyAggression { get; set; } = 1.0f;

    [Export]
    public float DamageMultiplier { get; set; } = 1.0f;
}
