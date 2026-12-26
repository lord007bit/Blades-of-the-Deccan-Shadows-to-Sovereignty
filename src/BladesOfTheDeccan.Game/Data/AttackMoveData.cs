namespace BladesOfTheDeccan.Game.Data;

using Godot;

[GlobalClass]
public partial class AttackMoveData : Resource
{
    [Export]
    public string Id { get; set; } = "talwar_left";

    [Export]
    public string Direction { get; set; } = "Left";

    [Export]
    public float DamageMultiplier { get; set; } = 1.0f;

    [Export]
    public float PostureMultiplier { get; set; } = 1.0f;

    [Export]
    public bool IsParryable { get; set; } = true;

    [Export]
    public bool IsBlockable { get; set; } = true;

    [Export]
    public float WindupSeconds { get; set; } = 0.20f;

    [Export]
    public float ActiveSeconds { get; set; } = 0.10f;

    [Export]
    public float RecoverySeconds { get; set; } = 0.30f;

    [Export]
    public float HitstopSeconds { get; set; } = 0.08f;

    [Export]
    public bool IsBlock { get; set; }
}
