namespace BladesOfTheDeccan.Game.Data;

using Godot;

[GlobalClass]
public partial class WeaponData : Resource
{
    [Export]
    public string Id { get; set; } = "talwar_dhaal";

    [Export]
    public string DisplayName { get; set; } = "Maratha Talwar + Dhaal";

    [Export]
    public float Damage { get; set; } = 24.0f;

    [Export]
    public float ReachMeters { get; set; } = 0.85f;

    [Export]
    public float WindupSeconds { get; set; } = 0.20f;

    [Export]
    public float ActiveSeconds { get; set; } = 0.10f;

    [Export]
    public float RecoverySeconds { get; set; } = 0.30f;

    [Export]
    public float PostureDamage { get; set; } = 8.0f;

    [Export]
    public float BlockStability { get; set; } = 1.0f;

    [Export]
    public float ParryWindowSeconds { get; set; } = 0.18f;

    [Export]
    public float MomentumDamageScale { get; set; } = 1.0f;

    [Export]
    public float MomentumPostureScale { get; set; } = 1.0f;
}
