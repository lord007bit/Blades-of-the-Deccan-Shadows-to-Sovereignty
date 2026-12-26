namespace BladesOfTheDeccan.Game.Data;

using Godot;

/// <summary>Godot resource for the three data-driven Core difficulty presets.</summary>
[GlobalClass]
public partial class DifficultyPreset : Resource
{
    [Export]
    public string Id { get; set; } = "standard_mavla";

    [Export]
    public string DisplayName { get; set; } = "Standard / Mavla";

    [Export]
    public float ParryWindowSeconds { get; set; } = 0.18f;

    [Export]
    public float EnemyAggression { get; set; } = 1.0f;

    [Export]
    public float DamageMultiplier { get; set; } = 1.0f;

    [Export]
    public float PostureMultiplier { get; set; } = 1.0f;

    [Export]
    public float ParryWindowMultiplier { get; set; } = 1.0f;

    [Export]
    public float TelegraphWindowMultiplier { get; set; } = 1.0f;

    [Export]
    public float StealthPerceptionMultiplier { get; set; } = 1.0f;
}
