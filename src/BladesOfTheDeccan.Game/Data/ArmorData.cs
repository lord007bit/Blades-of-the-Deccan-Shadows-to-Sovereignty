namespace BladesOfTheDeccan.Game.Data;

using Godot;

/// <summary>Godot resource for an equippable armor/loadout item.</summary>
[GlobalClass]
public partial class ArmorData : Resource
{
    [Export]
    public string Id { get; set; } = "mavla_cloth";

    [Export]
    public string DisplayName { get; set; } = "Mavla Cotton";

    [Export]
    public float DamageResistance { get; set; } = 0.0f;

    [Export]
    public float StealthNoiseMultiplier { get; set; } = 0.75f;

    [Export]
    public float MoveSpeedMultiplier { get; set; } = 1.10f;
}
